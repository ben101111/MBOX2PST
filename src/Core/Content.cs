using System.Text;
using MimeKit;
using PstBuilder.Messaging;

namespace MboxPst;

internal static partial class Mapping
{
    static void Content(MessageItem item,MimeMessage m,byte[] raw,List<string> warnings)
    {
        bool protectedContent=false;
        int parts=0;
        void Visit(MimeEntity entity,int depth)
        {
            if (++parts>1000 || depth>32) throw new InvalidDataException("MIME-Struktur überschreitet das Sicherheitslimit.");
            var mime = entity.ContentType.MimeType.ToLowerInvariant();
            if (mime is "multipart/signed" or "multipart/encrypted" || mime.Contains("pgp") || mime.Contains("pkcs7")) protectedContent=true;
            if(entity is Multipart multi && !entity.IsAttachment)
            {
                if(string.IsNullOrEmpty(multi.Boundary) || raw.AsSpan().IndexOf(Encoding.ASCII.GetBytes("--"+multi.Boundary+"--")) < 0)
                    throw new InvalidDataException("Multipart-Abschluss fehlt.");
                foreach(var child in multi) Visit(child,depth+1);
                return;
            }
            if(entity is TextPart text && !text.IsAttachment && string.IsNullOrEmpty(text.FileName) &&
                ((mime=="text/plain" && item.Body.Length==0) || (mime=="text/html" && item.BodyHtml==null)))
            {
                var value=text.Text;
                if (value.Contains('\uFFFD') || value.Contains('\0')) warnings.Add("Text enthält Ersatz- oder Nullzeichen.");
                if(value.Contains("-----BEGIN PGP",StringComparison.Ordinal)) protectedContent=true;
                if(mime=="text/plain") item.Body=value;
                else item.BodyHtml=value;
                return;
            }
            using var stream = new MemoryStream();
            string? name=entity.ContentDisposition?.FileName ?? entity.ContentType.Name;
            if(entity is MimePart part && part.Content!=null) part.Content.DecodeTo(stream);
            else if(entity is MessagePart nested && nested.Message!=null)
            {
                nested.Message.WriteTo(stream); name ??= "Nachricht.eml";
                warnings.Add("Eingebettete Nachricht als EML serialisiert.");
            }
            else { entity.WriteTo(stream); warnings.Add("Sonderteil als MIME serialisiert."); }
            if(item.Attachments.Count>=250) throw new InvalidDataException("Mehr als 250 Anhänge.");
            name ??= $"Anlage-{item.Attachments.Count+1:D3}.bin";
            var safe=string.Concat(name.Select(c=>char.IsControl(c) || "<>:\"/\\|?*".Contains(c)?'_':c));
            if (safe!=name) warnings.Add("Anlagenname bereinigt.");
            item.Attachments.Add(new() { FileName=safe,Content=stream.ToArray(),MimeType=mime,ContentId=entity.ContentId,IsInline=!entity.IsAttachment && entity.ContentId!=null });
        }
        if (m.Body!=null) Visit(m.Body,0);
        if(protectedContent)
        {
            item.Attachments.Add(new() { FileName="Original.eml",Content=raw,MimeType="message/rfc822" });
            warnings.Add("Geschützter Inhalt. Original-MIME beigefügt, Signatur und Entschlüsselung ungeprüft.");
        }
    }
}

