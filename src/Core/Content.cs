using System.Text;
using MimeKit;
using PstBuilder.Messaging;

namespace MboxPst;

internal static partial class Mapping
{
    // MimeKit intentionally tolerates malformed encodings. Fail closed before hashing decoded data.
    static void CheckTransfer(MimePart part)
    {
        var encoding = part.ContentTransferEncoding;
        if (part.Headers.Count(h => h.Id == HeaderId.ContentTransferEncoding) > 1 ||
           encoding == ContentEncoding.Unspecified && part.Headers.Contains(HeaderId.ContentTransferEncoding))
            throw new InvalidDataException("Unbekannte oder widersprüchliche Transferkodierung.");
        if (encoding is not (ContentEncoding.Base64 or ContentEncoding.QuotedPrintable) || part.Content == null) return;
        var stream = part.Content.Stream ?? throw new InvalidDataException("MIME-Daten fehlen.");
        stream.Position = 0;
        int length = 0, padding = 0, escape = 0;
        Span<byte> block = stackalloc byte[8192];
        int size;
        while ((size = stream.Read(block)) > 0)
        {
            foreach (var b in block[..size])
            {
                if (encoding == ContentEncoding.QuotedPrintable)
                {
                    escape = escape switch
                    {
                        0 => b == '=' ? 1 : 0,
                        1 when b == 13 => 3,
                        1 or 3 when b == 10 => 0,
                        1 when char.IsAsciiHexDigit((char)b) => 2,
                        2 when char.IsAsciiHexDigit((char)b) => 0,
                        _ => throw new InvalidDataException("Ungültige Quoted-Printable-Kodierung.")
                    };
                    continue;
                }
                if (b is 9 or 10 or 13 or 32) continue;
                length++;
                if (b == '=' && ++padding <= 2) continue;
                if (padding != 0 || !(char.IsAsciiLetterOrDigit((char)b) || b == '+' || b == '/'))
                    throw new InvalidDataException("Ungültige Base64-Zeichen oder Füllzeichen.");
            }
        }
        stream.Position = 0;
        if (escape != 0) throw new InvalidDataException("Unvollständige Quoted-Printable-Kodierung.");
        if (length % 4 != 0) throw new InvalidDataException("Unvollständige Base64-Daten.");
    }

    static void Content(MessageItem item, MimeMessage m, byte[] raw, List<string> warnings)
    {
        bool protectedContent = false;
        int parts = 0;
        void Visit(MimeEntity entity, int depth)
        {
            if (++parts > 1000 || depth > 32) throw new InvalidDataException("MIME-Struktur überschreitet das Sicherheitslimit.");
            var mime = entity.ContentType.MimeType.ToLowerInvariant();
            if (entity is MimePart leaf) CheckTransfer(leaf);
            if (mime is "multipart/signed" or "multipart/encrypted" || mime.Contains("pgp") || mime.Contains("pkcs7")) protectedContent = true;
            if (entity is Multipart multi && !entity.IsAttachment)
            {
                if (multi.Count == 0 || string.IsNullOrEmpty(multi.Boundary) || !HasEnd(raw, multi.Boundary))
                    throw new InvalidDataException("Multipart-Abschluss fehlt.");
                foreach (var child in multi) Visit(child, depth + 1);
                return;
            }
            if (entity is TextPart text && !text.IsAttachment && string.IsNullOrEmpty(text.FileName) &&
                ((mime == "text/plain" && item.Body.Length == 0) || (mime == "text/html" && item.BodyHtml == null)))
            {
                if (text.ContentType.Charset is { } charset)
                {
                    try { _ = Encoding.GetEncoding(charset); }
                    catch (ArgumentException) { warnings.Add("Unbekannter Zeichensatz. Lesbarkeit kontrollieren."); }
                }
                var value = text.Text;
                if (value.Contains('\uFFFD') || value.Contains('\0')) warnings.Add("Text enthält Ersatz- oder Nullzeichen.");
                if (value.Contains("-----BEGIN PGP", StringComparison.Ordinal)) protectedContent = true;
                if (mime == "text/plain") item.Body = value;
                else item.BodyHtml = value;
                return;
            }
            using var stream = new MemoryStream();
            string? name = entity.ContentDisposition?.FileName ?? entity.ContentType.Name;
            if (entity is MimePart part && part.Content != null) part.Content.DecodeTo(stream);
            else if (entity is MessagePart nested && nested.Message != null)
            {
                nested.Message.WriteTo(stream); name ??= "Nachricht.eml";
                warnings.Add("Eingebettete Nachricht als EML serialisiert.");
            }
            else { entity.WriteTo(stream); warnings.Add("Sonderteil als MIME serialisiert."); }
            if (item.Attachments.Count >= 250) throw new InvalidDataException("Mehr als 250 Anhänge.");
            name ??= $"Anlage-{item.Attachments.Count + 1:D3}.bin";
            var safe = string.Concat(name.Select(c => char.IsControl(c) || "<>:\"/\\|?*".Contains(c) ? '_' : c));
            if (string.IsNullOrWhiteSpace(safe) || safe is "." or "..") safe = $"Anlage-{item.Attachments.Count + 1:D3}.bin";
            if (safe != name) warnings.Add("Anlagenname bereinigt.");
            item.Attachments.Add(new() { FileName = safe, Content = stream.ToArray(), MimeType = mime, ContentId = entity.ContentId, IsInline = !entity.IsAttachment && entity.ContentId != null });
        }
        if (m.Body != null) Visit(m.Body, 0);
        if (item.Body.Length == 0 && string.IsNullOrEmpty(item.BodyHtml) && item.Attachments.Count == 0)
            warnings.Add("Kein Text und keine Anlagen erkannt. Vollständigkeit kontrollieren.");
        if (protectedContent)
        {
            item.Attachments.Add(new() { FileName = "Original.eml", Content = raw, MimeType = "message/rfc822" });
            warnings.Add("Geschützter Inhalt. Original-MIME beigefügt, Signatur und Entschlüsselung ungeprüft.");
        }
    }

    static bool HasEnd(ReadOnlySpan<byte> raw, string boundary)
    {
        var marker = Encoding.ASCII.GetBytes("--" + boundary + "--");
        int pos;
        while ((pos = raw.IndexOf(marker)) >= 0)
        {
            bool start = pos == 0 || raw[pos - 1] is 10 or 13;
            raw = raw[(pos + marker.Length)..];
            if (!start) continue;
            int i = 0;
            while (i < raw.Length && raw[i] is 32 or 9) i++;
            if (i == raw.Length || raw[i] is 10 or 13) return true;
        }
        return false;
    }
}


