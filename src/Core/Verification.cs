using static MboxPst.Localization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Meziantou.Framework.Email.Mapi;
using Meziantou.Framework.Email.Storage;
using PstBuilder.Messaging;

namespace MboxPst;

internal sealed record Digest(string Metadata, string Contents, string[] Attachments);
internal sealed record Expected(string Folder, Digest Hashes);
internal sealed record Manifest(int Version, string Job, string Level, OutputFile[] Files, string LedgerSha256, long Total, long Converted, long WithWarnings, long Failed, long Excluded, long Attachments);
internal static class Verification
{
    static readonly MapiNamedProperty Source = new(Mapping.Set, "MboxPstSource");
    static string Sum(object data) => Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(data)));
    static string Bytes(byte[] data) => Convert.ToHexString(SHA256.HashData(data));
    static string Text(string? text) => Bytes(Encoding.UTF8.GetBytes(text ?? ""));
    static string Attachment(string name, string? mime, string? cid, byte[] data) => Sum(new object[] { name, mime ?? "", cid ?? "", data.LongLength, Bytes(data) });
    static readonly ushort[] Strings = [0x007d, 0x1035, 0x1042, 0x1039, 0x0050, 0x0e03, 0x0e02];
    static readonly ushort[] Integers = [0x1090, 0x1081, 0x3fde];

    public static Digest Capture(MessageItem m)
    {
        string Property(ushort tag)
        {
            var value = m.Properties.FirstOrDefault(x => x.PropId == tag)?.Data;
            return value == null ? "" : Encoding.Unicode.GetString(value);
        }
        int Number(ushort tag)
        {
            var data = m.Properties.FirstOrDefault(x => x.PropId == tag)?.Data;
            return data == null ? 0 : BitConverter.ToInt32(data);
        }
        return new(Sum(new object?[]{m.MessageClass,m.Subject,m.SenderName,m.SenderEmail,m.SubmitTimeUtc.Ticks,m.DeliveryTimeUtc.Ticks,
            m.Flags | (m.Attachments.Count>0?16:0),m.Recipients.Select(x=>new object[]{x.RecipientType,x.DisplayName,x.EmailAddress}),
            Strings.Select(Property),Integers.Select(Number),m.Attachments.Count}),
            Sum(new[] { Text(m.Body), Text(m.BodyHtml) }),
            m.Attachments.Select(a => Attachment(a.FileName, a.MimeType, a.ContentId, a.Content)).ToArray());
    }

    static void Check(MapiMessage m, Digest expected, CheckLevel level, string id)
    {
        if (level == CheckLevel.Structure) return;
        var meta = Sum(new object?[]{m.MessageClass,m.Subject??"",m.SenderName??"",m.SenderEmailAddress??"",m.ClientSubmitTime?.Ticks,m.MessageDeliveryTime?.Ticks,
            (int)m.Flags,m.Recipients.Select(x=>new object[]{(int)x.RecipientType,x.DisplayName??"",x.EmailAddress??""}),
            Strings.Select(t=>m.Properties.GetValueOrDefault<string>(t)??""),Integers.Select(t=>m.Properties.GetValueOrDefault<int>(t)),m.Attachments.Count});
        if (meta != expected.Metadata) throw new InvalidDataException(T($"Metadata mismatch for {id}.", $"Metadaten weichen ab – {id}."));
        if (level != CheckLevel.Full) return;
        if (Sum(new[] { Text(m.Body), Text(m.BodyHtml) }) != expected.Contents) throw new InvalidDataException(T($"Plain text or HTML mismatch for {id}.", $"Text oder HTML weicht ab – {id}."));
        var actual = m.Attachments.Select(a => Attachment(a.Name ?? "", a.MimeType, a.ContentId, a.GetContent()));
        if (!actual.SequenceEqual(expected.Attachments)) throw new InvalidDataException(T($"Attachment verification failed for {id}.", $"Anlagenprüfung fehlgeschlagen – {id}."));
    }

    public static void Read(string file, Dictionary<string, Expected>? expected, HashSet<string>? folders, CheckLevel level,
        Action<long> tick, long count)
    {
        using var pst = PstFile.Open(file, new() { VerifyChecksums = true, MaxPropertySize = 512L * Migration.MiB });
        if (pst.Format != PstFormat.Unicode || pst.IsOfflineFile || pst.Store.IpmSubtree is not { } root)
            throw new InvalidDataException(T("The file is not a Unicode PST with a message hierarchy.", "Keine Unicode-PST mit Nachrichtenstruktur."));
        long n = 0;
        var seen = new HashSet<string>();
        var paths = new HashSet<string>(StringComparer.Ordinal);
        void Walk(PstFolder f, string path, int depth)
        {
            if (depth > 128 || !paths.Add(path)) throw new InvalidDataException(T("The folder hierarchy is invalid or contains duplicates.", "Unzulässige oder doppelte Ordnerstruktur."));
            int local = 0;
            foreach (var m in f.EnumerateItems())
            {
                tick(n);
                var id = m.Properties.GetValueOrDefault<string>(Source);
                if (id == null || !seen.Add(id)) throw new InvalidDataException(T("A message reference is missing or duplicated.", "Fehlende oder doppelte Nachrichtenreferenz."));
                if (expected != null)
                {
                    if (!expected.TryGetValue(id, out var e) || e.Folder != path) throw new InvalidDataException(T("Incorrect message assignment for ", "Falsche Zuordnung – ") + id);
                    Check(m, e.Hashes, level, id);
                }
                n++; local++;
            }
            if (local != f.ContentCount) throw new InvalidDataException(T($"The message count differs for folder {path}.", $"Ordnerzähler weicht ab – {path}."));
            foreach (var c in f.Folders) Walk(c, path.Length == 0 ? c.DisplayName ?? "" : path + "/" + c.DisplayName, depth + 1);
        }
        Walk(root, "", 0);
        if (n != count || (expected != null && n != expected.Count)) throw new InvalidDataException(T("The total message count does not match.", "Nachrichtensumme stimmt nicht."));
        if (folders != null)
        {
            HashSet<string> required = ["", "Deleted Items"];
            foreach (string folder in folders)
            {
                string key = "";
                foreach (var name in folder.Split('/'))
                {
                    key = key.Length == 0 ? name : key + "/" + name;
                    required.Add(key);
                }
            }
            if (!paths.SetEquals(required)) throw new InvalidDataException(T("The folder hierarchy does not match.", "Abweichende Ordnerhierarchie."));
        }
        tick(n);
        var issues = pst.Validate();
        if (issues.Count > 0) throw new InvalidDataException(T($"PST structure errors ({issues.Count}) – {issues[0].Message}", $"PST-Strukturfehler ({issues.Count}) – {issues[0].Message}"));
    }

    internal static string FileHash(string file, CancellationToken token)
    {
        using var stream = File.OpenRead(file);
        return Migration.Hash(stream, token);
    }

    internal static void Recheck(string directory, IProgress<JobProgress>? progress, CancellationToken token)
    {
        using var source = JsonDocument.Parse(File.ReadAllBytes(OutputNames.Resolve(directory, "Integrity.json", "Integritaet.json")));
        var manifest = source.Deserialize<Manifest>() ?? throw new InvalidDataException(T("Invalid integrity manifest.", "Ungültiges Integritätsmanifest."));
        using var report = JsonDocument.Parse(File.ReadAllBytes(OutputNames.Resolve(directory, "Report.json", "Bericht.json")));
        var result = report.RootElement.GetProperty("Result");
        if (!JsonElement.DeepEquals(source.RootElement, report.RootElement.GetProperty("Manifest")) ||
           !JsonElement.DeepEquals(result.GetProperty("Files"), source.RootElement.GetProperty("Files")) ||
           new[] { "WithWarnings", "Converted", "Failed", "Excluded" }.Any(k => result.GetProperty(k).GetInt64() != source.RootElement.GetProperty(k).GetInt64()) ||
           !manifest.Files.Select(f => f.Name).ToHashSet(Migration.Names).SetEquals(Directory.EnumerateFiles(directory, "*.pst").Select(f => new FileInfo(f).Name)))
            throw new InvalidDataException(T("The report or list of PST files differs from the manifest.", "Bericht oder PST-Dateiliste weicht vom Manifest ab."));
        if (manifest.Version != 1 || manifest.Total != manifest.Excluded + manifest.Failed + manifest.Converted ||
           manifest.Files.Sum(x => x.Count) != manifest.Converted || manifest.Files.Select(x => x.Name).Distinct(Migration.Names).Count() != manifest.Files.Length ||
           manifest.LedgerSha256 != FileHash(OutputNames.Resolve(directory, "Messages.jsonl", "Nachrichten.jsonl"), token))
            throw new InvalidDataException(T("The message counts or message log differ from the manifest.", "Bilanz oder Nachrichtenprotokoll stimmt nicht mit Manifest überein."));
        foreach (var f in manifest.Files)
        {
            token.ThrowIfCancellationRequested();
            if (Path.GetFileName(f.Name) != f.Name || !f.Name.EndsWith(".pst", StringComparison.Ordinal) || f.Name.Contains(':'))
                throw new InvalidDataException(T("Invalid PST file name in the manifest.", "Ungültiger PST-Dateiname im Manifest."));
            var path = Path.Combine(directory, f.Name);
            using var guard = File.OpenRead(path);
            if (guard.Length != f.Bytes || Migration.Hash(guard, token) != f.Sha256) throw new InvalidDataException(T("PST file changed – ", "PST verändert – ") + f.Name);
            Read(path, null, null, CheckLevel.Structure, n =>
            {
                token.ThrowIfCancellationRequested();
                if (n % 128 == 0 || n == f.Count) progress?.Report(new(T("Verification", "Prüfung"), "", f.Name, n, f.Count, f.Bytes, 0, 0));
            }, f.Count);
        }
    }
}

