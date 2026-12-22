using static MboxPst.Localization;
using System.Diagnostics;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using PstBuilder.Foundation;
using PstBuilder.Messaging;
using static MboxPst.Migration;
using static MboxPst.Verification;

namespace MboxPst;

internal sealed record Position(int Box, long Offset, long Length, int Padding, bool ByLength, string Envelope, string? Warning, string Folder)
{
    internal MboxRecord Record => new(Offset, Length, Envelope, Warning, null) { Padding = Padding, LengthDelimited = ByLength };
    internal string Id => $"M{Box:D5}-{Offset:D12}";
}

internal sealed record Entry(string Id, int Box, long Offset, long Length, string Folder, string? File, string Result, string? Note, string? SourceHash, Digest? Checks);

/// <summary>One isolated attempt. Only the final directory rename publishes any output.</summary>
internal sealed class Job(Analysis analysis, JobOptions o, IProgress<JobProgress>? progress, ManualResetEventSlim gate, CancellationToken token)
{
    readonly string id = "Migration-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N")[..12];
    readonly Stopwatch watch = Stopwatch.StartNew();
    readonly Stopwatch checks = new();
    readonly List<string> warnings = [];
    readonly Groups groups = new(o);
    readonly List<OutputFile> files = [];
    readonly Dictionary<Group, string> indexes = [];
    readonly Dictionary<string, string> dupes = [];
    readonly HashSet<string> temporary = [];
    FileStream? locked;
    int lockedBox = -1;
    readonly string[] folders = new string[analysis.Mailboxes.Length];
    readonly long total = analysis.Mailboxes.Sum(m => m.Count);
    long planned, converted, withWarnings, failed, excluded, bytes, attachments, last;
    string root = "", work = "", result = "", currentFile = "", currentFolder = "", phase = "";
    StreamWriter ledger = null!;

    static void PrivateFolder(string path)
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException(T("Windows 11 x64 is required.", "Windows 11 x64 erforderlich."));
        var acl = new DirectorySecurity();
        acl.SetAccessRuleProtection(true, false);
        using var identity = WindowsIdentity.GetCurrent();
        acl.AddAccessRule(new FileSystemAccessRule(identity.User!, FileSystemRights.FullControl,
            InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
        if (Directory.Exists(path)) throw new IOException(T("The job directory already exists.", "Auftragsverzeichnis bereits vorhanden."));
        new DirectoryInfo(path).Create(acl);
    }

    void State(string state, string? error = null)
    {
        var path = Path.Combine(root, "Status.json");
        var tmp = path + "." + Guid.NewGuid().ToString("N") + ".new";
        using (var f = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            JsonSerializer.Serialize(f, new
            {
                Version = 1,
                Id = id,
                State = state,
                UTC = DateTime.UtcNow,
                File = currentFile,
                Folder = currentFolder,
                Total = total,
                Converted = converted,
                WithWarnings = withWarnings,
                Failed = failed,
                Excluded = excluded,
                Pending = total - converted - excluded - failed,
                Error = error
            }, Pretty);
            f.Flush(true);
        }
        // A live status viewer can temporarily hold the previous file without FILE_SHARE_DELETE.
        for (int i = 0; ; i++)
        {
            try { File.Move(tmp, path, true); break; }
            catch (Exception e) when (i < 5 && e is IOException or UnauthorizedAccessException)
            { Thread.Sleep(30 << i); }
        }
    }

    // Keep the read-only, deny-write handle across consecutive parts of the same (possibly huge) MBOX.
    FileStream Source(int box)
    {
        if (lockedBox == box && locked != null) return locked;
        locked?.Dispose();
        var source = analysis.Mailboxes[box];
        locked = OpenSource(source.Box);
        if (Hash(locked, token) != source.Sha256) throw new IOException(T("Source changed before writing – ", "Quelle vor dem Schreiben verändert – ") + source.Box.Path);
        lockedBox = box;
        return locked;
    }

    void Tick(string stage, long done, long goal, bool force = false)
    {
        token.ThrowIfCancellationRequested();
        JobProgress Snapshot(string name) => new(name, currentFolder, currentFile, done, goal, bytes,
            (int)Math.Min(int.MaxValue, warnings.Count + withWarnings), (int)Math.Min(int.MaxValue, failed));
        if (!gate.IsSet)
        {
            State(T("Paused", "Pausiert"));
            progress?.Report(Snapshot(T("Paused", "Pausiert")));
            gate.Wait(token);
            phase = "";
        }
        if (phase != stage) { phase = stage; State(stage); force = true; }
        if (!force && watch.ElapsedMilliseconds - last < 100) return;
        last = watch.ElapsedMilliseconds;
        progress?.Report(Snapshot(stage));
        token.ThrowIfCancellationRequested();
    }

    public JobResult Execute()
    {
        var plan = Preflight(analysis, o);
        warnings.AddRange(plan.Warnings);
        var selected = Selected(analysis, o);
        root = Path.Combine(Path.GetFullPath(o.OutputFolder), id);
        work = Path.Combine(root, OutputNames.Incomplete);
        result = Path.Combine(root, OutputNames.ResultDirectory);
        PrivateFolder(root);
        Directory.CreateDirectory(work);
        var jobFile = Path.Combine(root, OutputNames.JobFile);
        var ticket = new Ticket(1, id, analysis.Mailboxes.Select(m => m.Box.Source).Distinct(Names).ToArray(), o,
            selected.ToDictionary(x => x.Box.Path, x => x.Sha256 + "|" + x.Folder), LanguageCode, analysis.FallbackAccount);
        using (var f = File.Open(jobFile, FileMode.CreateNew, FileAccess.Write))
        { JsonSerializer.Serialize(f, Ticket.Seal(ticket), Pretty); f.Flush(true); }
        using var running = new FileStream(Path.Combine(root, T("Active.lock", "Aktiv.lock")), FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 4096, FileOptions.DeleteOnClose);
        try
        {
            State(T("Created", "Erstellt"));
            var log = Path.Combine(work, OutputNames.MessagesLog);
            temporary.Add(log);
            using (ledger = new StreamWriter(log, false, Encoding.UTF8, 65536))
            {
                PlanTransfers();
                foreach (var group in groups.All) WriteGroup(group);
                ledger.Flush();
            }
            if (converted + failed + excluded != total || files.Sum(x => x.Count) != converted)
                throw new InvalidDataException(T("Message totals do not match. Results were withheld.", "Abweichende Nachrichtenbilanz. Keine Freigabe."));
            currentFile = "";
            foreach (var b in selected)
            {
                currentFolder = b.Folder;
                Tick(T("Finalizing", "Abschluss"), converted + failed + excluded, total);
                if (b.Box.IsVirtual) continue;
                using var f = OpenSource(b.Box);
                if (Hash(f, token) != b.Sha256) throw new IOException(T("Source changed during conversion – ", "Quelle während des Auftrags geändert – ") + b.Box.Path);
            }
            var status = failed > 0 ? OutputNames.Incomplete : warnings.Count > 0 || withWarnings > 0 || converted == 0 ? OutputNames.WithWarnings : OutputNames.Completed;
            if (converted == 0) warnings.Add(T("No messages were converted. Check your selection, filters and errors.", "Keine Nachricht übertragen. Auswahl, Filter und Fehler prüfen."));
            var outcome = new JobResult(status, result, files.ToArray(), converted, withWarnings, excluded, failed, warnings.ToArray(), watch.Elapsed);
            var manifest = new Manifest(1, id, o.Verification.ToString(), outcome.Files, FileHash(log, token), total, converted, withWarnings, failed, excluded, attachments);
            foreach (var f in files)
            {
                var temp = Path.Combine(work, f.Name + ".partial");
                if (FileHash(temp, token) != f.Sha256) throw new InvalidDataException(T("Output file changed – ", "Ausgabedatei verändert – ") + f.Name);
                File.Move(temp, Path.Combine(work, f.Name));
                temporary.Add(Path.Combine(work, f.Name));
            }
            outcome = outcome with { Elapsed = watch.Elapsed };
            foreach (var name in new[] { OutputNames.ReportHtml, OutputNames.ReportJson, OutputNames.FoldersCsv, OutputNames.MessagesCsv, OutputNames.Integrity })
                temporary.Add(Path.Combine(work, name));
            for (int i = 1; i <= (files.Count + 498) / 499; i++) temporary.Add(Path.Combine(work, $"Purview-{i:D3}.csv"));
            Report.Write(work, manifest, outcome, analysis, folders, o, checks.Elapsed, token);
            Tick(T("Finalizing", "Abschluss"), total, total, true);
            Directory.Move(work, result);
            temporary.Clear();
            State(status);
            return outcome with { Elapsed = watch.Elapsed };
        }
        catch (Exception ex)
        {
            try { State(ex is OperationCanceledException ? T("Interrupted", "Unterbrochen") : T("Failed", "Fehlgeschlagen"), ex.Message); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { /* Keep the original error and durable ticket. */ }
            throw;
        }
        finally
        {
            locked?.Dispose();
            foreach (var scratch in indexes.Values.Concat(temporary))
                if (File.Exists(scratch)) File.Delete(scratch);
        }
    }

    void PlanTransfers()
    {
        var names = new FolderNames(o.MapStandardFolders);
        var chosen = o.SelectedPaths.ToHashSet(Names);
        var open = new Dictionary<Group, StreamWriter>();
        try
        {
            for (int i = 0; i < analysis.Mailboxes.Length; i++)
            {
                var b = analysis.Mailboxes[i];
                currentFolder = folders[i] = names.Map(b.Box.Segments);
                bool selected = chosen.Contains(b.Box.Path);
                Tick(T("Planning", "Planung"), planned, total, true);
                if (selected && (b.Count == 0 || o.Split != SplitMode.Year))
                    groups.Get(b, b.FirstUtc?.Year).Folders.Add(currentFolder);
                if (b.Box.IsVirtual) continue;
                using var input = OpenSource(b.Box);
                if (Hash(input, token) != b.Sha256) throw new IOException(T("Source changed since analysis – ", "Quelle seit Analyse geändert – ") + b.Box.Path);
                long count = 0;
                foreach (var r in MboxScanner.Scan(input, token))
                {
                    count++; planned++;
                    Tick(T("Planning", "Planung"), planned, total);
                    var p = new Position(i, r.Offset, r.Length, r.Padding, r.LengthDelimited, r.Envelope, r.Warning, currentFolder);
                    if (!selected) { Skip(p, T("Folder not selected.", "Ordner abgewählt.")); continue; }
                    if (r.Error != null) { Failure(p, r.Error, input); continue; }
                    try
                    {
                        var h = Header(input, r);
                        bool deleted = (Mapping.Status(h) & 0x200008) != 0;
                        if (deleted && !o.RecoverDeleted) { Skip(p, T("Marked as deleted.", "Interne Löschmarkierung.")); continue; }
                        var sent = Mapping.Dates(h, r.Envelope, []).Sent;
                        if (sent?.Date < o.From?.Date || sent?.Date > o.To?.Date) { Skip(p, T("Outside the date range.", "Außerhalb des Zeitraums.")); continue; }
                        if (sent == null) throw new InvalidDataException(T("Could not recover a timestamp.", "Kein rekonstruierbarer Zeitstempel."));
                        if (r.Length > MaxRecord) throw new InvalidDataException(T("Message exceeds 192 MiB. Process it separately.", "Nachricht über 192 MiB. Separat verarbeiten."));
                        if (deleted) p = p with { Folder = OutputNames.RecoveredFolder + "/" + currentFolder, Warning = Join(p.Warning, T("Recovered a message marked as deleted.", "Intern gelöscht, gezielt wiederhergestellt.")) };
                        var group = groups.Get(b, sent.Value.Year);
                        group.Folders.Add(p.Folder);
                        if (!open.TryGetValue(group, out var spool))
                        {
                            if (open.Count >= 32) { var old = open.First(); old.Value.Dispose(); open.Remove(old.Key); }
                            if (!indexes.TryGetValue(group, out var path))
                                indexes.Add(group, path = Path.Combine(root, $"Plan-{indexes.Count:D5}.idx"));
                            open.Add(group, spool = new StreamWriter(path, true));
                        }
                        spool.WriteLine(JsonSerializer.Serialize(p));
                    }
                    catch (Exception ex) when (IsBadMail(ex)) { Failure(p, ex.Message, input); }
                }
                if (count != b.Count) throw new InvalidDataException(T("Message count changed since analysis – ", "Anzahl seit Analyse geändert – ") + currentFolder);
            }
        }
        finally { foreach (var writer in open.Values) writer.Dispose(); }
        if (planned != total) throw new InvalidDataException(T("Source message totals do not match.", "Quellbilanz fehlerhaft."));
    }

    void Record(Position p, string? file, string status, string? note, string? hash = null, Digest? checksums = null)
    {
        ledger.WriteLine(JsonSerializer.Serialize(new Entry(p.Id, p.Box, p.Offset, p.Length, p.Folder, file, status, note, hash, checksums)));
    }
    void Skip(Position p, string reason)
    {
        excluded++;
        Record(p, null, T("Excluded", "Ausgeschlossen"), reason);
    }
    void Failure(Position p, string reason, Stream input)
    {
        failed++;
        if (o.SaveErrors)
        {
            string dir = Directory.CreateDirectory(Path.Combine(work, OutputNames.RecoveryDirectory)).FullName;
            using var output = new FileStream(Path.Combine(dir, p.Id + ".raw"), FileMode.CreateNew, FileAccess.Write);
            temporary.Add(output.Name);
            input.Position = p.Offset;
            var buffer = new byte[65536];
            for (long left = p.Length; left > 0;)
            {
                token.ThrowIfCancellationRequested();
                int n = (int)Math.Min(left, buffer.Length);
                input.ReadExactly(buffer, 0, n);
                output.Write(buffer, 0, n); left -= n;
            }
        }
        Record(p, null, T("Error", "Fehler"), Join("E301", reason, p.Warning));
    }

    void WriteGroup(Group group)
    {
        var lines = indexes.TryGetValue(group, out var index) ? File.ReadLines(index) : Enumerable.Empty<string>();
        var batch = new List<Position>();
        int part = 0;
        long estimate = 300000;
        foreach (var line in lines)
        {
            token.ThrowIfCancellationRequested();
            var pos = JsonSerializer.Deserialize<Position>(line) ?? throw new InvalidDataException();
            // Text may expand to UTF-16. Budget for block padding, tables, headers and the B-trees.
            long cost = pos.Length * 9 / 4 + 6144;
            if (batch.Count > 0 && (estimate + cost > o.MaxMiB * (long)MiB || batch.Count >= 10000))
            {
                WritePart(group, batch, ref part);
                batch.Clear();
                estimate = 300000;
            }
            estimate += cost;
            batch.Add(pos);
        }
        if (batch.Count != 0 || part == 0) WritePart(group, batch, ref part);
        if (index != null) File.Delete(index);
    }

    void WritePart(Group group, List<Position> batch, ref int part)
    {
        ledger.Flush();
        long start = ledger.BaseStream.Position;
        var counters = (bytes, converted, withWarnings, attachments, failed, excluded);
        var added = new List<string>();
        part++;
        currentFile = group.Name(part);
        var path = Path.Combine(work, currentFile + ".partial");
        HashSet<string> paths = part == 1 ? new(group.Folders) : [];
        var expected = new Dictionary<string, Expected>();
        Tick(T("Conversion", "Konvertierung"), converted + excluded + failed, total, true);
        using (var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 65536))
        using (var output = new PstOutputStream(file, true))
        {
            temporary.Add(path);
            var writer = new StoreWriter { StoreDisplayName = Path.GetFileNameWithoutExtension(currentFile) };
            writer.Begin(output);
            foreach (var folder in paths) writer.GetOrCreateFolder(folder, "IPF.Note");
            foreach (var box in batch.GroupBy(p => p.Box))
            {
                var f = Source(box.Key);
                foreach (var p in box)
                {
                    currentFolder = p.Folder;
                    Tick(T("Conversion", "Konvertierung"), converted + excluded + failed, total);
                    var raw = MboxScanner.Read(f, p.Record);
                    bytes += p.Length;
                    var hash = Convert.ToHexString(SHA256.HashData(raw));
                    string key = p.Box + ":" + hash;
                    if (o.Deduplicate && dupes.TryGetValue(key, out var previous)) { Skip(p, T("Byte-for-byte duplicate of MIME message ", "Bytegleiche MIME-Nachricht wie ") + previous); continue; }
                    MessageItem message;
                    string note;
                    try
                    {
                        using var m = Mapping.Parse(raw);
                        var deleted = (Mapping.Status(m.Headers) & 0x200008) != 0;
                        if (deleted && (!o.RecoverDeleted || !p.Folder.StartsWith(OutputNames.RecoveredFolder + "/", StringComparison.Ordinal)))
                            throw new InvalidDataException(T("Conflicting deletion flags.", "Widersprüchliche interne Löschmarkierung."));
                        var segments = analysis.Mailboxes[p.Box].Box.Segments;
                        message = Mapping.Convert(m, segments.Length == 2 ? segments[1] : "", p.Envelope, raw, p.Id, out note);
                        note = Join(p.Warning, note, p.Length > 150_000_000 ? T("Check Exchange Online import size limits.", "Importgröße für Exchange Online prüfen.") : null);
                    }
                    catch (Exception ex) when (IsBadMail(ex)) { Failure(p, ex.Message, f); continue; }
                    paths.Add(p.Folder);
                    var digest = Capture(message);
                    writer.AddMessage(writer.GetOrCreateFolder(p.Folder, "IPF.Note"), message);
                    if (o.Deduplicate) { dupes.Add(key, p.Id); added.Add(key); }
                    expected.Add(p.Id, new(p.Folder, digest));
                    converted++;
                    attachments += message.Attachments.Count;
                    if (note.Length > 0) withWarnings++;
                    Record(p, currentFile, note.Length == 0 ? T("Converted", "Übernommen") : T("Difference", "Abweichung"), note, hash, digest);
                }
            }
            if (expected.Count == 0)
            {
                // In 1.3.0 an entirely empty name map prevents libpff from opening an otherwise empty store.
                var registry = typeof(StoreWriter).GetField("_named", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                    ?.GetValue(writer) as NamedPropertyRegistry ?? throw new InvalidOperationException(T("Cannot initialize the named property registry for an empty PST.", "Registrierung leerer PST nicht verfügbar."));
                registry.Resolve(NamedProperty.String(Mapping.Set, "MboxPstSource", PstBuilder.Ltp.PropertyType.String, []));
            }
            writer.Complete();
            file.Flush(true);
        }
        var length = new FileInfo(path).Length;
        if (length > (long)o.MaxMiB * MiB && expected.Count > 1)
        {
            // Nothing has been published. Roll back this attempt, including its exclusion decisions.
            // Each recursive call has fewer records, even with highly skewed attachment sizes.
            File.Delete(path);
            foreach (var key in added) dupes.Remove(key);
            if (o.SaveErrors)
                foreach (var p in batch)
                {
                    var raw = Path.Combine(work, OutputNames.RecoveryDirectory, p.Id + ".raw");
                    if (temporary.Remove(raw)) File.Delete(raw);
                }
            ledger.Flush();
            ledger.BaseStream.SetLength(start);
            ledger.BaseStream.Position = start;
            (bytes, converted, withWarnings, attachments, failed, excluded) = counters;
            part--;
            int cut = batch.Count / 2;
            WritePart(group, batch.GetRange(0, cut), ref part);
            WritePart(group, batch.GetRange(cut, batch.Count - cut), ref part);
            return;
        }
        if (length > (long)o.MaxMiB * MiB) warnings.Add(IsGerman ? $"{currentFile} überschreitet die Zielgröße durch unteilbare Inhalte oder Verwaltungsdaten ({length:N0} Byte)." : $"{currentFile} exceeds the target size due to indivisible content or overhead ({length:N0} bytes).");
        checks.Start();
        Tick(T("Verification", "Prüfung"), 0, expected.Count, true);
        Read(path, expected, paths, o.Verification, n => Tick(T("Verification", "Prüfung"), n, expected.Count, n == expected.Count), expected.Count);
        files.Add(new(currentFile, length, expected.Count, FileHash(path, token)));
        checks.Stop();
        ledger.Flush();
    }
}
