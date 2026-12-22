using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MboxPst;

// Run the established 0.8 behavioral tests in German; exercise cross-language jobs below.
Localization.SetLanguage("de");
string area = Path.GetFullPath(".work/run-" + Guid.NewGuid().ToString("N")[..8]);
Directory.CreateDirectory(area);
Console.WriteLine(area);
void Assert(bool good, string name)
{
    if (!good) throw new Exception(name);
    Console.WriteLine($"PASS {name}");
}
void Reject<T>(Action body, string name) where T : Exception
{
    try { body(); throw new Exception("Fehler nicht erkannt – " + name); }
    catch (T e) { Console.WriteLine($"PASS {name} ({e.Message})"); }
}
string Snap(string file) => Verification.FileHash(file, default);
JobOptions Options(Analysis a) => new() { OutputFolder = area, SelectedPaths = a.Mailboxes.Select(b => b.Box.Path).ToArray() };
JobResult Run(Analysis a, JobOptions? o = null)
{
    using var gate = new ManualResetEventSlim(true);
    var result = Migration.Run(a, o ?? Options(a), null, gate, default);
    Console.WriteLine($"{result.Status} {result.Directory} {result.Converted} / Abweichungen {result.WithWarnings} / Fehler {result.Failed} / Ausgeschlossen {result.Excluded}");
    return result;
}
const string simple = "From - Tue Mar 05 13:18:09 2013\r\nX-Mozilla-Status: 0001\r\nDate: Tue, 05 Mar 2013 14:17:26 +0100\r\nReceived: from a by b; Tue, 05 Mar 2013 13:18:09 +0000\r\nFrom: test@example.org\r\nTo: team@example.org\r\nSubject: Nachricht\r\nContent-Type: text/plain; charset=utf-8\r\n\r\n";
if (args.FirstOrDefault() == "bench")
{
    int count = int.Parse(args[1]), size = int.Parse(args[2]);
    string path = Path.Combine(area, "Archiv");
    if (new DriveInfo(Path.GetPathRoot(path)!).AvailableFreeSpace < 10_000_000_000L + count * (long)(size * 5 + 16000)) throw new IOException();
    using (var file = new StreamWriter(path))
    {
        string pad = new('a', size);
        for (int i = 0; i < count; i++) file.Write($"{simple}{i:D8} {pad}\r\n\r\n");
    }
    var sw = Stopwatch.StartNew();
    var proc = Process.GetCurrentProcess();
    var cpu = proc.TotalProcessorTime;
    Native.GetProcessIoCounters(proc.Handle, out var before);
    long samples = 0, sum = 0, peak = 0, temp = 0;
    using var monitor = new Timer(_ =>
    {
        proc.Refresh(); sum += proc.WorkingSet64; samples++;
        peak = Math.Max(peak, proc.WorkingSet64);
        try { temp = Math.Max(temp, new DirectoryInfo(area).EnumerateFiles("*", SearchOption.AllDirectories).Where(f => f.FullName != path).Sum(f => f.Length)); } catch (IOException) { }
    }, null, 0, 200);
    var a = Migration.Analyze([path]);
    double analysis = sw.Elapsed.TotalSeconds;
    var result = Run(a);
    sw.Stop();
    monitor.Change(-1, -1);
    var seconds = sw.Elapsed.TotalSeconds;
    var length = new FileInfo(path).Length;
    var check = JsonDocument.Parse(File.ReadAllText(Path.Combine(result.Directory, "Bericht.json"))).RootElement.GetProperty("VerificationSeconds").GetDouble();
    Native.GetProcessIoCounters(proc.Handle, out var after);
    Console.WriteLine(JsonSerializer.Serialize(new
    {
        count,
        length,
        analysis,
        seconds,
        check,
        perSec = count / seconds,
        MiBs = length / 1048576d / seconds,
        ioRead = after.ReadBytes - before.ReadBytes,
        ioWrite = after.WriteBytes - before.WriteBytes,
        cpuPercent = 100 * (proc.TotalProcessorTime - cpu).TotalSeconds / seconds / Environment.ProcessorCount,
        averageWSMiB = sum / (double)Math.Max(1, samples) / 1048576,
        peakWSMiB = Math.Max(peak, proc.PeakWorkingSet64) / 1048576d,
        temp,
        output = result.Files.Sum(f => f.Bytes),
        files = result.Files.Length
    }));
    Assert(result.Converted == count && result.Failed == 0 && result.Files.Sum(f => f.Count) == count, "Stress Bilanz");
    Assert(result.Files.All(x => x.Bytes <= 1024L * 1024 * 1024), "Zielgröße je Teil eingehalten");
    return;
}
if (args.FirstOrDefault() is "export" or "crash" or "resume")
{
    using var gate = new ManualResetEventSlim(true);
    if (args[0] == "resume") { Console.WriteLine(Migration.Resume(args[1], null, gate, default)); return; }
    var a = Migration.Analyze([args[1]]);
    var o = Options(a) with { OutputFolder = Path.GetFullPath(args[2]), BaseName = "Archiv", TargetMailbox = "test@example.org" };
    var r = Migration.Run(a, o, new Callback(p => { if (args[0] == "crash" && p.Phase == "Prüfung") Environment.Exit(76); }), gate, default);
    Migration.Verify(r.Directory);
    Console.WriteLine(r.Directory);
    return;
}
var input = Migration.Analyze(["samples/Profil"]);
var opt = Options(input);
var hashes = input.Mailboxes.Select(m => Snap(m.Box.Path)).ToArray();
Assert(input.Mailboxes.Sum(m => m.Count) == 14 && input.Mailboxes.Length == 8, "T002-T008 Referenzprofil");
Assert(input.Mailboxes.Min(m => m.FirstUtc)?.Year == 2013 && input.Mailboxes.Max(m => m.LastUtc)?.Year == 2026, "T006 Analysezeitraum");
var full = Run(input, opt with { Customer = "<script>x</script>", TargetMailbox = "test@example.org" });
Assert(full.Converted == 14 && full.Failed == 0 && full.Excluded == 0 && full.WithWarnings == 0, "T009-T014 T019-T020 T022 T024 T026 MAPI-Inhalte");
Migration.Verify(full.Directory);
Assert(File.ReadAllLines(Path.Combine(full.Directory, "Nachrichten.csv")).Length == 15 && !File.ReadAllText(Path.Combine(full.Directory, "Bericht.html")).Contains("<script>"), "T046 T060 Wiederöffnung und sicherer Bericht");
Assert(File.ReadAllLines(Path.Combine(full.Directory, "Purview-001.csv"))[1].Split(',').Length == 10, "Purview 10 Spalten");
Assert(hashes.SequenceEqual(input.Mailboxes.Select(b => Snap(b.Box.Path))), "T058 unverändert nach Erfolg");
var broken = Migration.Analyze(["samples/Fehler"]);
var partial = Run(broken, Options(broken) with { SaveErrors = true });
var rawFile = Directory.GetFiles(Path.Combine(partial.Directory, "Wiederherstellung")).Single();
Assert(partial.Converted == 2 && partial.Failed == 1 && partial.Status == "Unvollständig" && File.ReadAllBytes(rawFile).SequenceEqual(File.ReadAllBytes("samples/Fehler/Defekt").Skip(1901)), "T028 T029 bytegenauer Rohbereich");
var joint = Migration.Analyze(["samples/Profil", "samples/Fehler"]);
Assert(Run(joint, Options(joint) with { Split = SplitMode.Archive }).Files.Length == 2, "Mehrere Archive");
foreach (var mode in new[] { SplitMode.Account, SplitMode.Year, SplitMode.TopFolder })
{
    var part = Run(input, opt with { Split = mode, MapStandardFolders = true });
    Assert(part.Converted == 14 && (mode == SplitMode.Year ? part.Files.Length >= 14 : part.Files.Length >= 2), "T035 " + mode);
}
var filtered = Run(input, opt with { From = new(2014, 1, 1), To = new(2015, 12, 31) });
Assert(filtered.Converted == 2 && filtered.Excluded == 12, "Datumsfilter");
var box = input.Mailboxes.First(x => x.Count != 0);
Assert(Migration.Preview(box).Length > 0 && Run(input, opt with { SelectedPaths = [box.Box.Path] }).Converted == box.Count, "Ordnerauswahl und Vorschau");
Reject<IOException>(() => Migration.Preflight(input, opt with { OutputFolder = Path.GetFullPath("samples/Profil/Mail") }), "Schutz Quellordner");
Reject<InvalidOperationException>(() => Migration.Preflight(input, opt with { BaseName = @"..\fremd" }), "Pfadschutz");
string sample = Path.Combine(area, "Box");
string original = simple + "Prüfung\r\n\r\n";
File.WriteAllText(sample, original + original + original.Replace("0001", "0009"));
var identities = Migration.Analyze([sample]);
var idopt = Options(identities);
var keep = Run(identities);
var deleted = Run(identities, idopt with { RecoverDeleted = true });
var unique = Run(identities, idopt with { Deduplicate = true });
Assert(keep.Converted == 2 && keep.Excluded == 1 && deleted.Converted == 3 && unique.Converted == 1 && unique.Excluded == 2, "T021 T027 Dubletten und intern gelöschte Mails");
File.WriteAllText(sample, original.Replace("Prüfung", "Anderes") + original + original.Replace("0001", "0009"));
Reject<IOException>(() => Run(identities), "T042 Quelle nach Analyse verändert");
File.WriteAllText(sample, string.Concat(Enumerable.Repeat(simple + new string('X', 64000) + "\r\n\r\n", 11)));
var split = Migration.Analyze([sample]);
var small = Run(split, Options(split) with { MaxMiB = 1 });
Assert(small.Files.Length > 1 && small.Files.All(f => f.Bytes <= 1048576), "T035 Zielgröße");
var refPst = Path.Combine(full.Directory, full.Files[0].Name);
using (var file = File.OpenWrite(refPst)) { file.Position = 450; file.WriteByte(67); }
Reject<InvalidDataException>(() => Migration.Verify(full.Directory), "T045 absichtlich manipulierte PST");
foreach (string stage in new[] { "Konvertierung", "Prüfung" })
{
    using var cts = new CancellationTokenSource();
    using var gate = new ManualResetEventSlim(true);
    var dir = Directory.CreateDirectory(Path.Combine(area, stage)).FullName;
    File.WriteAllText(Path.Combine(dir, "Archiv_001.pst"), "Alt");
    Reject<OperationCanceledException>(() => Migration.Run(input, opt with { OutputFolder = dir }, new Callback(p => { if (p.Phase == stage) cts.Cancel(); }), gate, cts.Token), "T039 T067 Abbruch " + stage);
    string ticket = Directory.GetFiles(dir, "Auftrag.json", SearchOption.AllDirectories).Single();
    Assert(!Directory.Exists(Path.Combine(Path.GetDirectoryName(ticket)!, "Ergebnis")) && hashes.SequenceEqual(input.Mailboxes.Select(x => Snap(x.Box.Path))), "T058 T068 unverändert nach Abbruch");
    var resumed = Migration.Resume(ticket, null, gate, default);
    Assert(resumed.Converted == 14 && resumed.Files.Single().Count == 14 && File.ReadAllText(Path.Combine(dir, "Archiv_001.pst")) == "Alt", "T036 T057 Wiederanlauf ohne Anfügen");
    Reject<InvalidOperationException>(() => Migration.Resume(Path.Combine(resumed.Directory, "..", "Auftrag.json"), null, gate, default), "Wiederaufnahme abgeschlossener Aufträge gesperrt");
}
JobResult Case(string text, string name = "Postfach")
{
    var file = Path.Combine(area, name);
    File.WriteAllText(file, text);
    var a = Migration.Analyze([file]);
    return Run(a, Options(a) with { MapStandardFolders = true });
}
var head = simple.Split("Content-Type:")[0];
var compound = head + "Content-Type: multipart/mixed; boundary=z0\r\n\r\n";
string attachment = "--z0\r\nContent-Disposition: attachment; filename=\"gleich.bin\"\r\nContent-Type: application/octet-stream\r\nContent-Transfer-Encoding: base64\r\n\r\nAQID\r\n";
var many = Case(compound + string.Concat(Enumerable.Repeat(attachment, 100)) + "--z0--\r\n\r\n");
Assert(many.Converted == 1 && File.ReadAllText(Path.Combine(many.Directory, "Integritaet.json")).Contains("\"Attachments\": 100"), "T016 T069 100 gleichnamige Anlagen");
// Small attachment subnodes can cost far more than the source bytes. Include duplicate and
// defective neighbours so that a resize must reproduce the same decisions exactly once.
var hardSplit = Path.Combine(area, "Anlagen");
var packs = Enumerable.Range(1, 18).Select(i => compound.Replace("Nachricht", $"Nachricht {i}")
    + string.Concat(Enumerable.Repeat(attachment, 100)) + "--z0--\r\n\r\n").ToList();
File.WriteAllText(hardSplit, string.Concat(packs) + packs[0] + compound + attachment);
var bulky = Migration.Analyze([hardSplit]);
var bulkyResult = Run(bulky, Options(bulky) with { MaxMiB = 1, Deduplicate = true, SaveErrors = true });
Migration.Verify(bulkyResult.Directory);
Assert(bulkyResult.Converted == 18 && bulkyResult.Excluded == 1 && bulkyResult.Failed == 1
    && File.ReadLines(Path.Combine(bulkyResult.Directory, "Nachrichten.jsonl")).Count() == 20
    && Directory.GetFiles(bulkyResult.Directory, "*.raw", SearchOption.AllDirectories).Length == 1
    && bulkyResult.Files.Length > 1 && bulkyResult.Files.All(f => f.Bytes <= 1048576), "T035 Nachteilung trotz Dubletten und Fehlerbereich");
var empty = Case("");
Assert(empty.Files.Single().Count == 0, "T005 Leere PST");
Console.WriteLine("EMPTY=" + Path.Combine(empty.Directory, empty.Files[0].Name));
Assert(Case(compound + attachment.Replace("AQID", "AQI") + "--z0--\r\n\r\n").Failed == 1, "Ungültiges Base64 isoliert");
Assert(Case(head + "Content-Transfer-Encoding: quoted-printable\r\n\r\nTe=5\r\n\r\n").Failed == 1, "Fehlerhaftes Quoted-Printable isoliert");
Assert(Case(head + "Content-Type: text/plain\r\n\r\n-----BEGIN PGP MESSAGE-----\r\nTest\r\n\r\n").WithWarnings == 1, "T018 PGP-Marker, Zusatzkopie");
Assert(Case(compound + "--z0\r\nContent-Type: message/rfc822\r\n\r\nFrom: kind@example.org\r\nSubject: Kind\r\n\r\nText\r\n--z0--\r\n\r\n").WithWarnings == 1, "T017 EML als Anlage");
Assert(Case(original.Replace("+0100", "+2400")).WithWarnings == 1 && Case(original.Replace("Date:", "X-Datum:")).WithWarnings == 1, "T023 unklarer Versand");
Assert(Case(original.Replace("14:17:26", "25:16:00")).WithWarnings == 1 && Case(original.Replace("14:17:26", "14:19:60")).WithWarnings == 1, "T023 ungültige Uhrzeiten");
Assert(Case(original.Replace("team@example.org", "foo at bar")).WithWarnings == 1, "Nicht lesbare Empfänger");
string nested = "Content-Type: text/plain\r\n\r\nWert\r\n";
for (int i = 0; i < 48; i++) nested = $"Content-Type: multipart/mixed; boundary=b{i}\r\n\r\n--b{i}\r\n" + nested + $"--b{i}--\r\n";
Assert(Case(head + nested).Failed == 1, "T070 tiefe MIME-Struktur erkannt");
foreach (var name in new[] { "Sent", "Drafts" })
{
    var c = Case(original, name);
    using var pst = Meziantou.Framework.Email.Storage.PstFile.Open(Path.Combine(c.Directory, c.Files.Single().Name));
    var msg = pst.Store.IpmSubtree!.Folders.SelectMany(f => f.Folders).SelectMany(f => f.EnumerateItems()).Single();
    Assert((int)msg.Flags == (name == "Sent" ? 33 : 9), "T024 T025 Status bei Umbenennung " + name);
}
var protectedPath = Path.Combine(area, "Postfach");
File.WriteAllText(protectedPath, original);
var fixedSize = Migration.Analyze([protectedPath]);
using (var gate = new ManualResetEventSlim(true))
{
    Reject<IOException>(() => Migration.Run(fixedSize, Options(fixedSize), new Callback(p =>
    {
        if (p.Phase == "Konvertierung") File.WriteAllText(protectedPath, original.Replace("0001", "0009"));
    }), gate, default), "T042 gleich lange Änderung vor Schreiben gesperrt");
    File.WriteAllText(protectedPath, original);
    using var cts = new CancellationTokenSource();
    var scratch = Directory.CreateDirectory(Path.Combine(area, "Spaet")).FullName;
    Reject<OperationCanceledException>(() => Migration.Run(input, opt with { OutputFolder = scratch }, new Callback(p =>
    {
        if (p.Phase == "Abschluss" && Directory.EnumerateFiles(scratch, "Bericht.html", SearchOption.AllDirectories).Any()) cts.Cancel();
    }), gate, cts.Token), "Abbruch vor Freigabe");
    Assert(!Directory.EnumerateFiles(scratch, "*", SearchOption.AllDirectories).Any(f => f.EndsWith(".pst") || f.EndsWith(".html") || f.EndsWith(".partial") || f.EndsWith(".idx")), "T072 Aufräumen nach spätem Abbruch");
    var ticket = Directory.EnumerateFiles(scratch, "Auftrag.json", SearchOption.AllDirectories).Single();
    File.WriteAllText(ticket, "{\"Auftrag\":\"AQID\"}");
    Reject<InvalidDataException>(() => Migration.Resume(ticket, null, gate, default), "Manipulierter DPAPI-Auftrag abgelehnt");
}
// Cancel an English job, resume in German and verify its results in English.
{
    Localization.SetLanguage("en");
    using var gate = new ManualResetEventSlim(true);
    using var cts = new CancellationTokenSource();
    var directory = Directory.CreateDirectory(Path.Combine(area, "English")).FullName;
    var options = Options(input) with { OutputFolder = directory };
    Reject<OperationCanceledException>(() => Migration.Run(input, options, new Callback(p =>
    {
        if (p.Phase == "Conversion") cts.Cancel();
    }), gate, cts.Token), "Cancel during conversion");
    var file = Directory.GetFiles(directory, "Job.json", SearchOption.AllDirectories).Single();
    Localization.SetLanguage("de");
    var resumed = Migration.Resume(file, null, gate, default);
    Assert(resumed.Converted == 14 && resumed.Status == "Abgeschlossen" && resumed.Files.Single().Name == "Archive_001.pst",
        "Resume in German and retain the original output name");
    Localization.SetLanguage("en");
    Migration.Verify(resumed.Directory);
    Reject<InvalidOperationException>(() => Migration.Resume(file, null, gate, default), "Cross-language repeat resume blocked");
    Reject<InvalidOperationException>(() => Migration.Resume(Path.Combine(resumed.Directory, "..", "Auftrag.json"), null, gate, default),
        "Cross-language resume of a completed job blocked");
    var collision = Directory.CreateDirectory(Path.Combine(area, "Recovered")).FullName;
    File.WriteAllText(Path.Combine(collision, "Inbox"), original);
    var reserved = Migration.Analyze([collision]);
    var target = Directory.CreateDirectory(Path.Combine(area, "English-collision")).FullName;
    using var cancel = new CancellationTokenSource();
    Reject<OperationCanceledException>(() => Migration.Run(reserved, Options(reserved) with { OutputFolder = target },
        new Callback(p => { if (p.Phase == "Conversion") cancel.Cancel(); }), gate, cancel.Token), "Interrupt a job with a reserved account name");
    Localization.SetLanguage("de");
    var ticket = Directory.GetFiles(target, "Job.json", SearchOption.AllDirectories).Single();
    Assert(Migration.Resume(ticket, null, gate, default).Converted == 1, "Resume when reserved names differ between languages");
}
var demand = input with { Mailboxes = input.Mailboxes.Select(x => x with { Count = 1000000000 }).ToArray() };
Reject<IOException>(() => Migration.Preflight(demand, opt), "T037 simulierter Platzbedarf über Kapazität");
var scenarios = new[] { "samples/Profil/Mail/A/Inbox", "samples/Profil/Mail/B/Inbox" };
var parallel = scenarios.AsParallel().WithDegreeOfParallelism(2).Select(path => Run(Migration.Analyze([path]))).ToArray();
Assert(parallel.Sum(x => x.Converted) == 5 && parallel[0].Directory != parallel[1].Directory, "T066 getrennte parallele Aufträge");
var crashFolder = Directory.CreateDirectory(Path.Combine(area, "Absturz")).FullName;
var child = new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false, CreateNoWindow = true };
if (Path.GetFileNameWithoutExtension(child.FileName) == "dotnet") child.ArgumentList.Add(typeof(Callback).Assembly.Location);
child.ArgumentList.Add("crash");
child.ArgumentList.Add("samples/Profil");
child.ArgumentList.Add(crashFolder);
using (var p = Process.Start(child)!)
{
    Assert(p.WaitForExit(30000) && p.ExitCode == 76 && Directory.GetFiles(crashFolder, "*.partial", SearchOption.AllDirectories).Length == 1, "T040 Prozessende mitten im Auftrag");
    string file = Directory.GetFiles(crashFolder, "Auftrag.json", SearchOption.AllDirectories).Single();
    using var gate = new ManualResetEventSlim(true);
    Localization.SetLanguage("en");
    var restart = Migration.Resume(file, null, gate, default);
    Assert(restart.Status == "Completed" && Path.GetFileName(restart.Directory) == "Result", "Resume a German job in English");
    Localization.SetLanguage("de");
    Migration.Verify(restart.Directory);
    Assert(restart.Converted == 14 && restart.Failed == 0, "T040 Neuaufbau nach Prozessende");
    Reject<InvalidOperationException>(() => Migration.Resume(file, null, gate, default), "T057 erneute Wiederaufnahme gesperrt");
}
if (OperatingSystem.IsWindows())
{
    var dir = Directory.CreateDirectory(Path.Combine(area, "Gesperrt"));
    var previous = dir.GetAccessControl();
    var deny = dir.GetAccessControl();
    using var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
    deny.AddAccessRule(new System.Security.AccessControl.FileSystemAccessRule(identity.User!,
        System.Security.AccessControl.FileSystemRights.CreateFiles, System.Security.AccessControl.AccessControlType.Deny));
    try
    {
        dir.SetAccessControl(deny);
        Reject<UnauthorizedAccessException>(() => Migration.Preflight(input, opt with { OutputFolder = dir.FullName }), "T038 Ziel ohne Schreibrecht");
    }
    finally { dir.SetAccessControl(previous); }
}
using (var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0))
{
    listener.Start();
    var port = ((System.Net.IPEndPoint)listener.LocalEndpoint).Port;
    var html = Case(head + $"Content-Type: text/html; charset=utf-8\r\n\r\n<img src=\"http://127.0.0.1:{port}/pixel\"><script>throw 123</script>\r\n\r\n");
    Assert(html.Converted == 1 && !listener.Pending(), "T071 HTML ohne automatischen Bildabruf");
}
Console.WriteLine("Regression beendet.");
sealed class Callback(Action<JobProgress> action) : IProgress<JobProgress> { public void Report(JobProgress value) => action(value); }
static class Native
{
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    public struct Io { public ulong Reads, Writes, Other, ReadBytes, WriteBytes, OtherBytes; }
    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    public static extern bool GetProcessIoCounters(IntPtr process, out Io counters);
}
