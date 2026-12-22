using static MboxPst.Localization;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using MboxPst;

const string envelope = "From - Tue Mar 05 13:18:09 2013\n";
const string headers = "From: ich@example.org\nSubject: Grüße\n\n";
const string simple = envelope + headers + "hello\n\n";
const string prefix = "tests/Source/obj/data";
int assertions = 0;
bool englishByDefault = LanguageCode == "en" && !IsGerman;
int languageArg = Array.IndexOf(args, "--lang");
string selectedLanguage = languageArg >= 0 ? args[languageArg + 1] : "en";
SetLanguage(selectedLanguage);
Check(englishByDefault, T("English by default", "Englisch als Standardsprache"));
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
        Check(rec.Error == null && rec.Warning == null && Decode(input, rec) == (headers + "hello\n").Replace("\n", eol), T("Exact contents and line ending", "genauer Inhalt und Terminator"));
        Check(Decode(input, rec, false) == (headers + "hello\n\n").Replace("\n", eol), T("Raw data includes the padding line", "Rohdaten inklusive Füllzeile"));
    }
    Check(records.Count == 2 && records[1].Offset + records[1].Length == input.Length, T("T001 Byte offsets and boundaries", "T001 Byteposition und Grenzen"));
}
foreach (string body in new[] { "From this day forward\n", "From - text\n", "From x Fri May 02 04:32:10 2025\nText\n", "From Alice\nSubject: Test\n\nText\n" })
{
    using var input = Input(envelope + headers + body + "\n" + simple);
    var records = MboxScanner.Scan(input).ToArray();
    Check(records.Length == 2 && (records[0].Warning != null || records[0].Error != null)
        && Decode(input, records[0], false).EndsWith(body + "\n", StringComparison.Ordinal), T("T030 Preserved From lines in the body", "T030 From im Text bleibt erhalten"));
}
using (var input = Input(envelope + headers + ">>From A\n>From B\nnormal\n\n"))
{
    var rec = MboxScanner.Scan(input).Single();
    Check(Decode(input, rec) == headers + ">From A\nFrom B\nnormal\n", T("mboxrd unescapes exactly one level", "mboxrd entschärft genau eine Ebene"));
    Check(Encoding.UTF8.GetString(MboxScanner.Read(input, rec, MboxQuoting.MboxO)) == headers + ">>From A\nFrom B\nnormal\n", T("mboxo unescapes only single-level quoting", "mboxo nur einfache Maskierung"));
}
{
    const string embedded = "Text\n" + simple + ">From B\n";
    int count = Encoding.UTF8.GetByteCount(embedded);
    string payload = $"Content-Length: {count}\n" + headers + embedded;
    using var input = Input(envelope + payload + "\n" + simple);
    var records = MboxScanner.Scan(input).ToArray();
    Check(records.Length == 2 && Decode(input, records[0]) == payload && records[0].Warning != null, T("mboxcl2 uses the declared length across an embedded separator", "mboxcl2 Länge vor eingebettetem Trenner"));
}
foreach (string length in new[] { "-1", "xyz", "9223372036854775807", "2", "12\nContent-Length: 4" })
{
    using var input = Input(envelope + $"Content-Length: {length}\n" + headers + "hello\n\n" + simple);
    var records = MboxScanner.Scan(input).ToArray();
    Check(records.Length == 2 && records[0].Warning?.Contains("Content-Length", StringComparison.Ordinal) == true, T("T028 Ignored an invalid length", "T028 defekte Längenangabe ignoriert"));
}
foreach (string status in new[] { "X-Mozilla-Status: 0008", "x-mozilla-status2: 00200000", "X-Status: D" })
{
    string body = "Text\n\n" + envelope + status + "\n" + headers + "vertraulich\n\n";
    string payload = $"Content-Length: {Encoding.UTF8.GetByteCount(body)}\n" + headers + body;
    using var input = Input(envelope + payload + simple);
    var records = MboxScanner.Scan(input).ToArray();
    Check(records.Length == 2 && records[0].Error?.Contains(T("storage status", "Speicherstatus"), StringComparison.Ordinal) == true
        && Decode(input, records[0], false) == payload && records[1].Error == null && !Decode(input, records[1]).Contains("vertraulich"),
        T("T027 Isolated Content-Length with embedded status ", "T027 Content-Length mit eingeschlossenem Status isoliert ") + status);
}
using (var input = Input(envelope + headers + "unterbrochen"))
{
    var record = MboxScanner.Scan(input).Single();
    Check(record.Warning != null && Decode(input, record).EndsWith("unterbrochen", StringComparison.Ordinal), T("T029 Missing final blank line", "T029 keine abschließende Leerzeile"));
}
using (var input = Input(envelope + headers + "ohne Trennleerzeile\n" + simple))
{
    var records = MboxScanner.Scan(input).ToArray();
    Check(records.Length == 2 && records[1].Warning != null, T("T030 Reported a missing blank separator line", "T030 fehlende Trennleerzeile wird gemeldet"));
}
using (var input = Input(simple + "From - kaputt\nX-Mozilla-Status: 0008\n\nAltbestand\n\n"))
{
    var records = MboxScanner.Scan(input).ToArray();
    Check(records.Length == 2 && records[1].Warning != null && !Decode(input, records[0]).Contains("Altbestand", StringComparison.Ordinal), T("T027 Kept a weak separator with a deletion flag separate", "T027 schwacher Trenner mit Löschstatus separat behandelt"));
}
using (var input = Input("kaputt\n" + envelope + simple + envelope + "From: a@b.test"))
{
    var records = MboxScanner.Scan(input).ToArray();
    Check(records.Length == 4 && records.Count(r => r.Error != null) == 3 && records[2].Error == null, T("T028 Damaged start, empty message and invalid header", "T028 kaputter Anfang, leere Nachricht und defekter Header"));
}
using (var input = Input(envelope + "From: " + new string('x', 2 * 1024 * 1024) + "\n\nHello\n" + simple))
{
    var records = MboxScanner.Scan(input).ToArray();
    Check(records.Length == 2 && records[0].Error != null && records[1].Error == null, T("Safety limit flags oversized headers", "Sicherheitslimit meldet sehr große Header"));
}
using (var input = Input(envelope + headers + new string('a', 8 * 1024 * 1024) + "\n\n" + simple))
{
    var records = MboxScanner.Scan(input).ToArray();
    Check(records.Length == 2 && records[0].Length > 8 * 1024 * 1024, T("Very long text line", "sehr lange Textzeile"));
}

var profile = Path.GetFullPath("samples/Profil");
var files = Directory.GetFiles(profile, "*", SearchOption.AllDirectories);
var hashes = files.ToDictionary(file => file, Hash);
var discovered = ArchiveDiscovery.Discover([profile]);
var paths = discovered.Mailboxes.Select(b => string.Join("/", b.Segments)).ToArray();
Check(paths.Order().SequenceEqual(new[] { "A/Inbox", "A/Projekte", "A/Projekte/München", "A/Projekte/München/東京", "A/Leer", "B/Inbox", "B/Sent", "B/Archiv" }.Order())
    && discovered.Warnings.Count == 0, T("T002 T003 T004 T005 T007 T008 T031 Profile, accounts, empty folders, sbd and Unicode without an index", "T002 T003 T004 T005 T007 T008 T031 Profil, Konten, Leerordner, sbd, Unicode ohne Index"));
var messages = new List<MboxRecord>();
foreach (var box in discovered.Mailboxes)
{
    using var file = File.OpenRead(box.Path);
    messages.AddRange(MboxScanner.Scan(file));
}
Check(messages.Count == 14 && messages.All(m => m.Error == null), T("14 readable messages in the reference archive", "14 lesbare Quellnachrichten im Sollbestand"));
Check(hashes.All(p => p.Value == Hash(p.Key)), T("T058 All profile hashes unchanged after analysis", "T058 alle Profil-Hashes identisch nach Analyse"));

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
if (hardlink) Check(CreateHardLink(alias, original, IntPtr.Zero), T("Created hard link", "Hardlink angelegt"));
var scan = ArchiveDiscovery.Discover([root, archive]);
Check(scan.Mailboxes.Count == 4 && scan.Mailboxes.Count(b => b.IsVirtual) == 1, T("T044 Orphaned empty .sbd folder and duplicate selection", "T044 verwaister leerer .sbd-Ordner und doppelte Auswahl"));
Check(scan.Mailboxes.Any(b => b.Segments[0] == "Imap (2)") && scan.Mailboxes.Any(b => b.Path.EndsWith(".abc", StringComparison.Ordinal)), T("T044 Kept duplicate account names separate and detected an MBOX with a nonstandard extension", "T044 gleichnamige Konten getrennt, MBOX mit beliebiger Endung"));
foreach (string warning in new[] { "IMAP", T("index", "Index"), "Maildir", T("External account path", "Externer Kontenpfad") })
    Check(scan.Warnings.Any(w => w.Contains(warning, StringComparison.Ordinal)), T("T032 Source warning ", "T032 Quellenwarnung ") + warning);
if (hardlink)
    Check(scan.Warnings.Any(w => w.Contains(T("Skipped hard link", "Hardlink ausgelassen"), StringComparison.Ordinal)), T("Reported duplicate hard link", "Hardlink-Duplikat gemeldet"));
using (var blocked = File.Open(original, FileMode.Open, FileAccess.Read, FileShare.None))
    Check(ArchiveDiscovery.Discover([original]).Warnings.Count > 0, T("T038 Reported locked source", "T038 gesperrte Quelle wird gemeldet"));
string deep = Path.Combine(archive, string.Join('/', Enumerable.Repeat("Ebene", 50)));
Directory.CreateDirectory(deep);
File.WriteAllText(Path.Combine(deep, "Post"), simple);
Check(ArchiveDiscovery.Discover([archive]).Mailboxes.Any(b => b.Path.Length > 260), T("T043 Path longer than 260 characters", "T043 Pfad über 260 Zeichen"));
string prior = Directory.CreateDirectory(Path.Combine(archive, "Migration-Test")).FullName;
File.WriteAllText(Path.Combine(prior, "Auftrag.json"), "{}");
File.WriteAllText(Path.Combine(prior, "Status.json"), "{}");
string restored = Path.Combine(prior, "Archiv.raw");
File.WriteAllText(restored, simple);
Check(!ArchiveDiscovery.Discover([archive, restored]).Mailboxes.Any(b => b.Path.StartsWith(prior, StringComparison.Ordinal)),
    T("T068 Work and result files are excluded from reimport", "T068 keine erneute Übernahme von Arbeits- und Ergebnisdateien"));
string standardRoot = Directory.CreateDirectory(Path.Combine(root, "Thunderbird")).FullName;
string profileOne = Directory.CreateDirectory(Path.Combine(standardRoot, "Profiles", "profil1")).FullName;
string profileTwo = Directory.CreateDirectory(Path.Combine(standardRoot, "Sonderpfad")).FullName;
string profileThree = Directory.CreateDirectory(Path.Combine(standardRoot, "Profiles", "profil3")).FullName;
foreach (string item in new[] { profileOne, profileTwo, profileThree }) File.WriteAllText(Path.Combine(item, "prefs.js"), "");
File.WriteAllText(Path.Combine(standardRoot, "profiles.ini"), $"[Profile0]\nIsRelative=1\nPath=Profiles/profil1\n[Profile1]\nPath={profileTwo}\nIsRelative=0\n[Profile2]\nPath=\\\\server.invalid\\share\nIsRelative=0\n");
Check(ArchiveDiscovery.FindProfiles(standardRoot).Order().SequenceEqual(new[] { profileOne, profileTwo, profileThree }.Order()),
    T("T002 Profile INI paths and fallback to local profile folder", "T002 profilspezifische INI-Pfade und Rückfall auf lokales Profilverzeichnis"));
File.WriteAllText(Path.Combine(profileThree, "Sent"), simple);
Check(ArchiveDiscovery.Discover([profileThree]).Warnings.Any(text => text.Contains(T("separately", "separat auswählen"), StringComparison.Ordinal)),
    T("T002 Highlight potential MBOX files in the profile root", "T002 auf potenzielle MBOX direkt im Profilordner hinweisen"));
string exportedMail = Directory.CreateDirectory(Path.Combine(root, "Export", "Mail")).FullName;
File.WriteAllText(Path.Combine(exportedMail, "Inbox"), simple + simple);
string exportedChild = Directory.CreateDirectory(Path.Combine(exportedMail, "inbox.sbd")).FullName;
File.WriteAllText(Path.Combine(exportedChild, "Kind"), simple);
Check(ArchiveDiscovery.Discover([exportedMail]).Mailboxes.Any(b => string.Join("/", b.Segments) == "Mail/Inbox/Kind"),
    T("T004 Exported Mail folder without an account and with different .sbd file capitalization", "T004 exportierter Mail-Ordner ohne Konto mit abweichender Schreibweise der .sbd-Partnerdatei"));
using (var cts = new CancellationTokenSource())
{
    try
    {
        using var file = File.OpenRead(exportedMail + Path.DirectorySeparatorChar + "Inbox");
        foreach (var record in MboxScanner.Scan(file, cts.Token))
        {
            if (cts.IsCancellationRequested) throw new InvalidDataException(T("Cancellation was ignored.", "Abbruch wurde übergangen."));
            cts.Cancel();
        }
        throw new InvalidDataException(T("Cancellation was not confirmed.", "Abbruch blieb unbestätigt."));
    }
    catch (OperationCanceledException) { Check(Hash(Path.Combine(exportedMail, "Inbox")) == Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(simple + simple))), T("T058 Hash after cancellation", "T058 Hash nach Abbruch")); }
}

if (args.Contains("--large"))
{
    const int count = 100_000;
    const int length = 44 * 1024;
    string large = Path.Combine(root, "Gross");
    long size = (long)length * count;
    if (new DriveInfo(Path.GetPathRoot(root)!).AvailableFreeSpace < size * 2) throw new IOException(T("Insufficient free disk space.", "Speicherreserve zu klein."));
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
                throw new InvalidDataException(T($"Incorrect offset for message {n}", $"Falsche Position bei Nachricht {n}"));
            if (++n % 10000 == 0) Check(Decode(input, item) == Encoding.UTF8.GetString(record, envelope.Length, length - envelope.Length - 1), T($"Contents of message #{n}", $"Inhalt bei #{n}"));
            seen = item.Offset + item.Length;
        }
        watch.Stop();
        cpu.Refresh();
        var seconds = watch.Elapsed.TotalSeconds;
        var alloc = (GC.GetTotalAllocatedBytes(true) - allocated) / 1048576.0;
        var cpuSeconds = (cpu.TotalProcessorTime - initial).TotalSeconds;
        Console.WriteLine(T(
            $"MBOX scan only {size} bytes, {n} messages, {seconds:F3} s, {size / 1048576 / seconds:F1} MiB/s, {n / seconds:F1} msg/s, peak WS {cpu.PeakWorkingSet64 / 1048576.0:F1} MiB, managed alloc {alloc:F1} MiB, CPU {cpuSeconds:F2} s",
            $"Nur MBOX-Scan {size} Byte, {n} Nachrichten, {seconds:F3} s, {size / 1048576 / seconds:F1} MiB/s, {n / seconds:F1} Nachrichten/s, maximaler Arbeitssatz {cpu.PeakWorkingSet64 / 1048576.0:F1} MiB, verwaltete Allokationen {alloc:F1} MiB, CPU {cpuSeconds:F2} s"));
        Check(seen == size && n == count && size > uint.MaxValue, T("T033 T034 Physical MBOX larger than 4 GiB, all offsets verified", "T033 T034 physische MBOX >4 GiB, alle Positionen geprüft"));
    }
    File.Delete(large);
}
foreach (string language in new[] { "en", "de", "en" })
{
    SetLanguage(language);
    bool de = language == "de";
    using var invalid = Input("invalid");
    Check(MboxScanner.Scan(invalid).Single().Error == (de ? "Kein gültiger MBOX-Trenner gefunden." : "No valid MBOX separator found."), $"[{language}] MBOX");
    var localized = ArchiveDiscovery.Discover([root]);
    Check(localized.Mailboxes.Any(b => b.Warning?.StartsWith(de ? "IMAP. Offline-Bestand" : "IMAP data", StringComparison.Ordinal) == true), $"[{language}] IMAP");
    Check(localized.Mailboxes.Any(b => b.IsVirtual && b.Warning?.StartsWith(de ? "Leerer .sbd" : "Empty .sbd", StringComparison.Ordinal) == true), $"[{language}] .sbd");
    Check(ArchiveDiscovery.Discover([profile]).Mailboxes.Select(b => string.Join("/", b.Segments)).SequenceEqual(paths), $"[{language}] A/Projekte/München/東京");
    foreach (var names in new[] { ("Integrity.json", "Messages.jsonl"), ("Integritaet.json", "Nachrichten.jsonl"),
                 ("Job.json", "Status.json"), ("Auftrag.json", "Status.json") })
    {
        string output = Directory.CreateDirectory(Path.Combine(root, "Guard", names.Item1)).FullName;
        File.WriteAllText(Path.Combine(output, names.Item1), "{}");
        File.WriteAllText(Path.Combine(output, names.Item2), "{}");
        string path = Path.Combine(output, "Inbox");
        File.WriteAllText(path, simple);
        var skipped = ArchiveDiscovery.Discover([path]);
        Check(skipped.Mailboxes.Count == 0 && skipped.Warnings.Single().StartsWith(
            de ? "Bereits erzeugtes Auftragsverzeichnis" : "An existing job folder", StringComparison.Ordinal),
            $"[{language}] {names.Item1} / {names.Item2}");
    }
}
SetLanguage(selectedLanguage);
Console.WriteLine(T($"PASS {assertions} assertions", $"BESTANDEN {assertions} Prüfbedingungen"));

[DllImport("kernel32", EntryPoint = "CreateHardLinkW", CharSet = CharSet.Unicode, SetLastError = true)]
static extern bool CreateHardLink(string link, string target, IntPtr reserved);
