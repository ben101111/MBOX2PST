using Meziantou.Framework.Email.Storage;
using Meziantou.Framework.Email.Mapi;
using PstBuilder.Messaging;
using PstBuilder.Foundation;
using MimeKit;
using MboxPst;

Directory.CreateDirectory(".work/poc");
foreach (var folder in args.Length == 0 ? new[] { "samples/Profil/Mail", "samples/Fehler" } : args)
{
    var dest = ".work/poc/" + Path.GetFileName(folder) + ".pst";
    using (var stream = File.Create(dest))
    using (var output = new PstOutputStream(stream))
    {
        var writer = new StoreWriter { StoreDisplayName = "MBOX2PST Test" };
        writer.Begin(output);
        foreach (var file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
        {
            var path = Path.GetRelativePath(folder, file).Replace(".sbd", "").Replace('\\', '/');
            var target = writer.GetOrCreateFolder(path);
            using var input = File.OpenRead(file);
            foreach (var r in MboxScanner.Scan(input))
            {
                try
                {
                    if (r.Error != null) throw new InvalidDataException(r.Error);
                    var raw = MboxScanner.Read(input, r);
                    using var m = Mapping.Parse(raw);
                    var item = Mapping.Convert(m, path, r.Envelope, raw, Guid.NewGuid().ToString("N"), out var notices);
                    Console.WriteLine($"{path} {item.Subject} {notices}");
                    writer.AddMessage(target, item);
                }
                catch (Exception e) when (e is FormatException or InvalidDataException)
                {
                    Console.WriteLine($"Ausnahme {file} {r.Offset} {e.Message}");
                }
            }
        }
        writer.Complete();
    }
    using var pst = PstFile.Open(dest);
    var root = pst.Store.IpmSubtree ?? throw new Exception("IPM");
    int count = 0;
    void Inspect(PstFolder f)
    {
        foreach (var m in f.EnumerateItems())
        {
            count++;
            Console.WriteLine($"{f.Path} {m.Subject} {m.ClientSubmitTime:O} {m.MessageDeliveryTime:O} {m.SenderEmailAddress} {m.Recipients.Count} {m.BodyHtml?.Length} {m.Flags} {m.InternetMessageId} {string.Join(",", m.Attachments.Select(a => a.Name + ":" + a.GetContent().Length))}");
        }
        foreach (var c in f.Folders) Inspect(c);
    }
    Inspect(root);
    var issues = pst.Validate();
    Console.WriteLine($"{dest} {pst.Format} {count} Nachrichten, {issues.Count} Strukturhinweise");
    foreach (var i in issues.Take(3)) Console.WriteLine(i);
    if (pst.Format != PstFormat.Unicode || (folder.EndsWith("Mail") && count != 14)) throw new InvalidDataException();
}
// Gegenprobe mit einem zweiten Writer
var other = ".work/poc/Alternative.pst";
using (var writer = PstWriter.Create(other, new() { Format = PstFormat.Unicode }))
{
    var dt = new DateTime(2013, 3, 5, 13, 17, 26, DateTimeKind.Utc);
    var m = new MapiMessageBuilder { Subject = "Köln 東京", Body = "Grüße", ClientSubmitTime = dt, MessageDeliveryTime = dt.AddSeconds(43), SenderEmailAddress = "alex@example.org" };
    m.Attachments.Add(MapiAttachmentBuilder.FromContent("test.bin", [0, 1, 2], "application/octet-stream"));
    writer.RootFolder.CreateFolder("A").CreateFolder("B").AddItem(m);
    writer.Complete();
}
using var check = PstFile.Open(other);
Console.WriteLine($"Alternative {check.Format}: {check.Validate().Count} Strukturhinweise");
