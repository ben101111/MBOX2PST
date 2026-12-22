using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using MboxPst;

const string envelope = "From - Tue Mar 05 13:18:09 2013\n";
const string headers = "From: ich@example.org\nSubject: Grüße\n\n";
const string simple = envelope + headers + "hello\n\n";
const string prefix = ".work/source";
int assertions = 0;
void Check(bool ok, string description)
{
    if (!ok) throw new InvalidDataException(description);
    assertions++;
    Console.WriteLine($"OK {description}");
}
MemoryStream Input(string data) => new(Encoding.UTF8.GetBytes(data));
string Decode(Stream input, MboxRecord rec, bool normalize = true) => Encoding.UTF8.GetString(MboxScanner.Read(input, rec, normalize));
string Hash(string path)
{
    using var file = File.OpenRead(path);
    return Convert.ToHexString(SHA256.HashData(file));
}
foreach (string eol in new[] { "\r\n", "\n", "\r" })
{
    string source = (simple + simple).Replace("\n", eol);
    using var input = Input(source);
    var records = new List<MboxRecord>();
    foreach (var rec in MboxScanner.Scan(input))
    {
        records.Add(rec);
        Check(rec.Error == null && rec.Warning == null && Decode(input, rec) == (headers + "hello\n").Replace("\n", eol), "genauer Inhalt und Terminator");
        Check(Decode(input, rec, false) == (headers + "hello\n\n").Replace("\n", eol), "Rohdaten inklusive Füllzeile");
    }
    Check(records.Count == 2 && records[1].Offset + records[1].Length == input.Length, "T001 Byteposition und Grenzen");
}
foreach (string body in new[] { "From this day forward\n", "From - text\n", "From x Fri May 02 04:32:10 2025\nText\n", "From Alice\nSubject: Test\n\nText\n" })
{
    using var input = Input(envelope + headers + body + "\n" + simple);
    var records = MboxScanner.Scan(input).ToArray();
    Check(records.Length == 2 && (records[0].Warning != null || records[0].Error != null)
        && Decode(input, records[0], false).EndsWith(body + "\n", StringComparison.Ordinal), "T030 From im Text bleibt erhalten");
}
using (var input = Input(envelope + headers + ">>From A\n>From B\nnormal\n\n"))
{
    var rec = MboxScanner.Scan(input).Single();
    Check(Decode(input, rec) == headers + ">From A\nFrom B\nnormal\n", "mboxrd entschärft genau eine Ebene");
    Check(Encoding.UTF8.GetString(MboxScanner.Read(input, rec, MboxQuoting.MboxO)) == headers + ">>From A\nFrom B\nnormal\n", "mboxo nur einfache Maskierung");
}
{
    const string embedded = "Text\n" + simple + ">From B\n";
    int count = Encoding.UTF8.GetByteCount(embedded);
    string payload = $"Content-Length: {count}\n" + headers + embedded;
    using var input = Input(envelope + payload + "\n" + simple);
    var records = MboxScanner.Scan(input).ToArray();
    Check(records.Length == 2 && Decode(input, records[0]) == payload && records[0].Warning != null, "mboxcl2 Länge vor eingebettetem Trenner");
}
foreach (string length in new[] { "-1", "xyz", "9223372036854775807", "2", "12\nContent-Length: 4" })
{
    using var input = Input(envelope + $"Content-Length: {length}\n" + headers + "hello\n\n" + simple);
    var records = MboxScanner.Scan(input).ToArray();
    Check(records.Length == 2 && records[0].Warning?.Contains("Content-Length", StringComparison.Ordinal) == true, "T028 defekte Längenangabe ignoriert");
}
foreach (string status in new[] { "X-Mozilla-Status: 0008", "x-mozilla-status2: 00200000", "X-Status: D" })
{
    string body = "Text\n\n" + envelope + status + "\n" + headers + "vertraulich\n\n";
    string payload = $"Content-Length: {Encoding.UTF8.GetByteCount(body)}\n" + headers + body;
    using var input = Input(envelope + payload + simple);
    var records = MboxScanner.Scan(input).ToArray();
    Check(records.Length == 2 && records[0].Error?.Contains("Speicherstatus", StringComparison.Ordinal) == true
        && Decode(input, records[0], false) == payload && records[1].Error == null && !Decode(input, records[1]).Contains("vertraulich"),
        "T027 Content-Length mit eingeschlossenem Status isoliert " + status);
}
using (var input = Input(envelope + headers + "unterbrochen"))
{
    var record = MboxScanner.Scan(input).Single();
    Check(record.Warning != null && Decode(input, record).EndsWith("unterbrochen", StringComparison.Ordinal), "T029 keine abschließende Leerzeile");
}
using (var input = Input(envelope + headers + "ohne Trennleerzeile\n" + simple))
{
    var records = MboxScanner.Scan(input).ToArray();
    Check(records.Length == 2 && records[1].Warning != null, "T030 fehlende Trennleerzeile wird gemeldet");
}
using (var input = Input(simple + "From - kaputt\nX-Mozilla-Status: 0008\n\nAltbestand\n\n"))
{
    var records = MboxScanner.Scan(input).ToArray();
    Check(records.Length == 2 && records[1].Warning != null && !Decode(input, records[0]).Contains("Altbestand", StringComparison.Ordinal), "T027 schwacher Trenner mit Löschstatus separat behandelt");
}
using (var input = Input("kaputt\n" + envelope + simple + envelope + "From: a@b.test"))
{
    var records = MboxScanner.Scan(input).ToArray();
    Check(records.Length == 4 && records.Count(r => r.Error != null) == 3 && records[2].Error == null, "T028 kaputter Anfang, leere Nachricht und defekter Header");
}
using (var input = Input(envelope + "From: " + new string('x', 2 * 1024 * 1024) + "\n\nHello\n" + simple))
{
    var records = MboxScanner.Scan(input).ToArray();
    Check(records.Length == 2 && records[0].Error != null && records[1].Error == null, "Sicherheitslimit meldet sehr große Header");
}
using (var input = Input(envelope + headers + new string('a', 8 * 1024 * 1024) + "\n\n" + simple))
{
    var records = MboxScanner.Scan(input).ToArray();
    Check(records.Length == 2 && records[0].Length > 8 * 1024 * 1024, "sehr lange Textzeile");
}

var profile = Path.GetFullPath("samples/Profil");
var files = Directory.GetFiles(profile, "*", SearchOption.AllDirectories);
var hashes = files.ToDictionary(file => file, Hash);
var discovered = ArchiveDiscovery.Discover([profile]);
var paths = discovered.Mailboxes.Select(b => string.Join("/", b.Segments)).ToArray();
Check(paths.Order().SequenceEqual(new[] { "A/Inbox", "A/Projekte", "A/Projekte/München", "A/Projekte/München/東京", "A/Leer", "B/Inbox", "B/Sent", "B/Archiv" }.Order())
    && discovered.Warnings.Count == 0, "T002 T003 T004 T005 T007 T008 T031 Profil, Konten, Leerordner, sbd, Unicode ohne Index");
var messages = new List<MboxRecord>();
foreach (var box in discovered.Mailboxes)
{
    using var file = File.OpenRead(box.Path);
    messages.AddRange(MboxScanner.Scan(file));
}
Check(messages.Count == 14 && messages.All(m => m.Error == null), "14 lesbare Quellnachrichten im Sollbestand");
Check(hashes.All(p => p.Value == Hash(p.Key)), "T058 alle Profil-Hashes identisch nach Analyse");

string root = Path.GetFullPath(Path.Combine(prefix, $"test-{Guid.NewGuid():N}"));
string imap = Path.Combine(root, "ImapMail", "Imap");
string archive = Path.Combine(root, "Mail", "pop");
string custom = Path.Combine(root, "Spezialpfad");
string dir = Path.Combine(archive, "NurSbd.sbd");
Directory.CreateDirectory(imap);
Directory.CreateDirectory(dir);
Directory.CreateDirectory(custom);
Directory.CreateDirectory(Path.Combine(archive, "Maildir", "cur"));
Directory.CreateDirectory(Path.Combine(archive, "Maildir", "tmp"));
File.WriteAllText(Path.Combine(imap, "Inbox.msf"), "Keine Nachricht");
File.WriteAllText(Path.Combine(imap, "Leer"), "");
File.WriteAllText(Path.Combine(custom, "Mailbox.abc"), simple);
File.WriteAllText(Path.Combine(root, "prefs.js"), """
user_pref("mail.server.server1.directory-rel", "[ProfD]Spezialpfad");
user_pref("mail.server.server1.name", "Imap");
user_pref("mail.server.server2.directory", "\\\\untrusted.invalid\\share");
""");
string original = Path.Combine(archive, "Inbox");
File.WriteAllText(original, simple);
string alias = Path.Combine(archive, "Kopie");
bool hardlink = args.Contains("--hardlink");
if (hardlink) Check(CreateHardLink(alias, original, IntPtr.Zero), "Hardlink angelegt");
var scan = ArchiveDiscovery.Discover([root, archive]);
Check(scan.Mailboxes.Count == 4 && scan.Mailboxes.Count(b => b.IsVirtual) == 1, "T044 verwaister leerer .sbd-Ordner und doppelte Auswahl");
Check(scan.Mailboxes.Any(b => b.Segments[0] == "Imap (2)") && scan.Mailboxes.Any(b => b.Path.EndsWith(".abc", StringComparison.Ordinal)), "T044 gleichnamige Konten getrennt, MBOX mit beliebiger Endung");
foreach (string warning in new[] { "IMAP", "Index", "Maildir", "Externer Kontenpfad" })
    Check(scan.Warnings.Any(w => w.Contains(warning, StringComparison.Ordinal)), "T032 Quellenwarnung " + warning);
if (hardlink)
    Check(scan.Warnings.Any(w => w.Contains("Hardlink ausgelassen", StringComparison.Ordinal)), "Hardlink-Duplikat gemeldet");
using (var blocked = File.Open(original, FileMode.Open, FileAccess.Read, FileShare.None))
    Check(ArchiveDiscovery.Discover([original]).Warnings.Count > 0, "T038 gesperrte Quelle wird gemeldet");
string deep = Path.Combine(archive, string.Join('/', Enumerable.Repeat("Ebene", 50)));
Directory.CreateDirectory(deep);
File.WriteAllText(Path.Combine(deep, "Post"), simple);
Check(ArchiveDiscovery.Discover([archive]).Mailboxes.Any(b => b.Path.Length > 260), "T043 Pfad über 260 Zeichen");
string prior = Directory.CreateDirectory(Path.Combine(archive, "Migration-Test")).FullName;
File.WriteAllText(Path.Combine(prior, "Auftrag.json"), "{}");
File.WriteAllText(Path.Combine(prior, "Status.json"), "{}");
string restored = Path.Combine(prior, "Archiv.raw");
File.WriteAllText(restored, simple);
Check(!ArchiveDiscovery.Discover([archive, restored]).Mailboxes.Any(b => b.Path.StartsWith(prior, StringComparison.Ordinal)),
    "T068 keine erneute Übernahme von Arbeits- und Ergebnisdateien");
string standardRoot = Directory.CreateDirectory(Path.Combine(root, "Thunderbird")).FullName;
string profileOne = Directory.CreateDirectory(Path.Combine(standardRoot, "Profiles", "profil1")).FullName;
string profileTwo = Directory.CreateDirectory(Path.Combine(standardRoot, "Sonderpfad")).FullName;
string profileThree = Directory.CreateDirectory(Path.Combine(standardRoot, "Profiles", "profil3")).FullName;
foreach (string item in new[] { profileOne, profileTwo, profileThree }) File.WriteAllText(Path.Combine(item, "prefs.js"), "");
File.WriteAllText(Path.Combine(standardRoot, "profiles.ini"), $"[Profile0]\nIsRelative=1\nPath=Profiles/profil1\n[Profile1]\nPath={profileTwo}\nIsRelative=0\n[Profile2]\nPath=\\\\server.invalid\\share\nIsRelative=0\n");
Check(ArchiveDiscovery.FindProfiles(standardRoot).Order().SequenceEqual(new[] { profileOne, profileTwo, profileThree }.Order()),
    "T002 profilspezifische INI-Pfade und Rückfall auf lokales Profilverzeichnis");
File.WriteAllText(Path.Combine(profileThree, "Sent"), simple);
Check(ArchiveDiscovery.Discover([profileThree]).Warnings.Any(text => text.Contains("separat auswählen", StringComparison.Ordinal)),
    "T002 auf potenzielle MBOX direkt im Profilordner hinweisen");
string exportedMail = Directory.CreateDirectory(Path.Combine(root, "Export", "Mail")).FullName;
File.WriteAllText(Path.Combine(exportedMail, "Inbox"), simple + simple);
string exportedChild = Directory.CreateDirectory(Path.Combine(exportedMail, "inbox.sbd")).FullName;
File.WriteAllText(Path.Combine(exportedChild, "Kind"), simple);
Check(ArchiveDiscovery.Discover([exportedMail]).Mailboxes.Any(b => string.Join("/", b.Segments) == "Mail/Inbox/Kind"),
    "T004 exportierter Mail-Ordner ohne Konto mit abweichender Schreibweise der .sbd-Partnerdatei");
using (var cts = new CancellationTokenSource())
{
    try
    {
        using var file = File.OpenRead(exportedMail + Path.DirectorySeparatorChar + "Inbox");
        foreach (var record in MboxScanner.Scan(file, cts.Token))
        {
            if (cts.IsCancellationRequested) throw new InvalidDataException("Abbruch wurde übergangen.");
            cts.Cancel();
        }
        throw new InvalidDataException("Abbruch blieb unbestätigt.");
    }
    catch (OperationCanceledException) { Check(Hash(Path.Combine(exportedMail, "Inbox")) == Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(simple + simple))), "T058 Hash nach Abbruch"); }
}

if (args.Contains("--large"))
{
    const int count = 100_000;
    const int length = 44 * 1024;
    string large = Path.Combine(root, "Gross");
    long size = (long)length * count;
    if (new DriveInfo(Path.GetPathRoot(root)!).AvailableFreeSpace < size * 2) throw new IOException("Speicherreserve zu klein.");
    var record = Encoding.UTF8.GetBytes(envelope + headers + new string('a', length - Encoding.UTF8.GetByteCount(envelope + headers) - 2) + "\n\n");
    using (var output = new FileStream(large, FileMode.CreateNew, FileAccess.Write, FileShare.None, 128 * 1024, FileOptions.SequentialScan))
        for (int i = 0; i < count; i++) output.Write(record);
    using (var input = File.OpenRead(large))
    {
        int n = 0;
        long seen = 0;
        var cpu = Process.GetCurrentProcess();
        var initial = cpu.TotalProcessorTime;
        var watch = Stopwatch.StartNew();
        var allocated = GC.GetTotalAllocatedBytes(true);
        foreach (var item in MboxScanner.Scan(input))
        {
            if (item.Error != null || item.Warning != null || item.Offset != (long)n * length + envelope.Length)
                throw new InvalidDataException($"Falsche Position bei Nachricht {n}");
            if (++n % 10000 == 0) Check(Decode(input, item) == Encoding.UTF8.GetString(record, envelope.Length, length - envelope.Length - 1), $"Inhalt bei #{n}");
            seen = item.Offset + item.Length;
        }
        watch.Stop();
        cpu.Refresh();
        var seconds = watch.Elapsed.TotalSeconds;
        Console.WriteLine($"MBOX scan only {size} bytes, {n} messages, {seconds:F3} s, {size / 1048576 / seconds:F1} MiB/s, {n / seconds:F1} msg/s, peak WS {cpu.PeakWorkingSet64 / 1048576.0:F1} MiB, managed alloc {(GC.GetTotalAllocatedBytes(true) - allocated)/1048576.0:F1} MiB, CPU {(cpu.TotalProcessorTime - initial).TotalSeconds:F2} s");
        Check(seen == size && n == count && size > uint.MaxValue, "T033 T034 physische MBOX >4 GiB, alle Positionen geprüft");
    }
    File.Delete(large);
}
Console.WriteLine($"PASS {assertions} assertions");

[DllImport("kernel32", EntryPoint = "CreateHardLinkW", CharSet = CharSet.Unicode, SetLastError = true)]
static extern bool CreateHardLink(string link, string target, IntPtr reserved);
