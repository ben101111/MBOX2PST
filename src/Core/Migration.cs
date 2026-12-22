using System.Buffers;
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using MimeKit;

namespace MboxPst;

/// <summary>Blocking, UI-independent operations. Call on a worker thread.</summary>
public static partial class Migration
{
    internal const int MiB = 1024 * 1024;
    internal const long MaxRecord = 192L * MiB;
    internal static readonly StringComparer Names = StringComparer.OrdinalIgnoreCase;
    internal static readonly JsonSerializerOptions Pretty = new() { WriteIndented = true };

    public static Analysis Analyze(string[] sources, IProgress<JobProgress>? progress = null, CancellationToken token = default)
    {
        var found = ArchiveDiscovery.Discover(sources, token);
        var warnings = found.Warnings.ToList();
        if (ThunderbirdOpen()) warnings.Add("Thunderbird läuft. Vor der Migration beenden und Analyse wiederholen.");
        var boxes = new List<AnalyzedMailbox>();
        long bytes = 0;
        var targets = new FolderNames(false);
        foreach (var b in found.Mailboxes)
        {
            token.ThrowIfCancellationRequested();
            long count = 0, suspicious = 0;
            DateTime? first = null, last = null;
            string hash = "";
            string folder = targets.Map(b.Segments);
            void Update(long pos) => progress?.Report(new("Analyse", folder, b.Path, boxes.Count, found.Mailboxes.Count, bytes + pos, warnings.Count, 0));
            Update(0);
            try
            {
                if (!b.IsVirtual)
                {
                    using var input = OpenSource(b);
                    hash = Hash(input, token);
                    foreach (var r in MboxScanner.Scan(input, token))
                    {
                        if ((++count & 511) == 0) Update(r.Offset);
                        if (r.Error != null) { suspicious++; continue; }
                        try
                        {
                            var h = Header(input, r);
                            var d = Mapping.Dates(h, r.Envelope, []).Sent;
                            if (d == null || r.Warning != null || r.Length > MaxRecord || (Mapping.Status(h) & 0x400) != 0) suspicious++;
                            if (d != null && (first == null || d < first)) first = d;
                            if (d != null && (last == null || d > last)) last = d;
                        }
                        catch (Exception ex) when (IsBadMail(ex)) { suspicious++; }
                    }
                }
                var note = Join(b.Warning, suspicious == 0 ? null : suspicious == 1 ? "Ein auffälliger Bereich. Details bei Konvertierung." : $"{suspicious:N0} auffällige Bereiche. Details bei Konvertierung.");
                if (note.Length != 0) warnings.Add($"{folder} – {note}");
                if (folder != string.Join('/', b.Segments)) warnings.Add($"Zielname angepasst – {folder}");
                boxes.Add(new(b, count, first, last, note.Length == 0 ? null : note, hash, folder));
                bytes += b.Size;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            { warnings.Add($"Analyse unvollständig – {b.Path} ({e.Message})"); }
        }
        progress?.Report(new("Analyse", "", "", found.Mailboxes.Count, found.Mailboxes.Count, bytes, warnings.Count, 0));
        return new([.. boxes], [.. warnings]);
    }

    internal static bool IsBadMail(Exception e) => e is FormatException or InvalidDataException or ArgumentException or NotSupportedException or OverflowException or MimeKit.ParseException;
    internal static string Join(params string?[] values) => string.Join(" ", values.Where(x => !string.IsNullOrWhiteSpace(x)));
    internal static FileStream OpenSource(Mailbox b)
    {
        RejectLinks(b.Path);
        var f = new FileStream(b.Path, FileMode.Open, FileAccess.Read, FileShare.Read, 65536);
        if (f.Length == b.Size) return f;
        f.Dispose();
        throw new IOException($"Dateigröße geändert – {b.Path}");
    }

    static void RejectLinks(string path)
    {
        for (string? dir = path; dir != null; dir = Path.GetDirectoryName(dir))
            if ((File.GetAttributes(dir) & FileAttributes.ReparsePoint) != 0)
                throw new IOException($"Verknüpfungen werden nicht unterstützt – {dir}");
    }

    // Only the header block is needed for planning. Do not retain decoded message bodies.
    internal static HeaderList Header(Stream input, MboxRecord record)
    {
        input.Position = record.Offset;
        int n = (int)Math.Min(record.Length, MboxScanner.HeaderLimit);
        byte[] buffer = ArrayPool<byte>.Shared.Rent(Math.Min(n, 4096));
        try
        {
            int read = 0;
            while (read < n)
            {
                int size = Math.Min(n - read, 4096);
                if (read + size > buffer.Length)
                {
                    var larger = ArrayPool<byte>.Shared.Rent(Math.Min(n, buffer.Length * 2));
                    buffer.AsSpan(0, read).CopyTo(larger);
                    ArrayPool<byte>.Shared.Return(buffer, true);
                    buffer = larger;
                }
                input.ReadExactly(buffer, read, size);
                int start = Math.Max(0, read - 3);
                read += size;
                var section = buffer.AsSpan(start, read - start);
                if (section.IndexOf("\r\n\r\n"u8) >= 0 || section.IndexOf("\n\n"u8) >= 0 || section.IndexOf("\r\r"u8) >= 0) break;
            }
            using var stream = new MemoryStream(buffer, 0, read, false);
            return HeaderList.Load(stream);
        }
        finally { ArrayPool<byte>.Shared.Return(buffer, true); }
    }

    public static PreviewItem[] Preview(AnalyzedMailbox mailbox)
    {
        if (mailbox.Box.IsVirtual) return [];
        using var f = OpenSource(mailbox.Box);
        var result = new List<PreviewItem>();
        foreach (var r in MboxScanner.Scan(f).Take(10))
        {
            if (r.Error != null) continue;
            try
            {
                var h = Header(f, r);
                if ((Mapping.Status(h) & 0x200008) != 0) continue;
                result.Add(new(h["Subject"] ?? "", h["From"] ?? "", Mapping.Dates(h, r.Envelope, []).Sent));
            }
            catch (Exception ex) when (IsBadMail(ex)) { result.Add(new("Kopfzeile nicht lesbar", "", null)); }
        }
        return [.. result];
    }

    internal static string Hash(Stream f, CancellationToken token)
    {
        f.Position = 0;
        byte[] buffer = ArrayPool<byte>.Shared.Rent(MiB);
        try
        {
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            int read;
            while ((read = f.Read(buffer)) > 0) { token.ThrowIfCancellationRequested(); hash.AppendData(buffer, 0, read); }
            return Convert.ToHexString(hash.GetHashAndReset());
        }
        finally { ArrayPool<byte>.Shared.Return(buffer, true); }
    }

    static bool ThunderbirdOpen()
    {
        var running = Process.GetProcessesByName("thunderbird");
        foreach (var p in running) p.Dispose();
        return running.Length > 0;
    }

    internal static AnalyzedMailbox[] Selected(Analysis analysis, JobOptions o)
    {
        var paths = o.SelectedPaths.ToHashSet(Names);
        var chosen = analysis.Mailboxes.Where(x => paths.Contains(x.Box.Path)).ToArray();
        if (chosen.Length == 0 || chosen.Length != paths.Count) throw new InvalidOperationException("Bitte verfügbare Ordner auswählen und die Analyse prüfen.");
        return chosen;
    }

    public static Plan Preflight(Analysis analysis, JobOptions options)
    {
        var chosen = Selected(analysis, options);
        if (!Enum.IsDefined(options.Split) || !Enum.IsDefined(options.Verification) || options.MaxMiB is < 1 or > 2048 || options.From?.Date > options.To?.Date)
            throw new InvalidOperationException("Ungültige Aufteilung, Prüfstufe, Größen- oder Zeitgrenze.");
        if (!Regex.IsMatch(options.BaseName, @"\A[\p{L}\d_][\p{L}\d _.-]{0,69}\z") || options.BaseName.TrimEnd(' ', '.') != options.BaseName ||
           Regex.IsMatch(options.BaseName, @"^(CON|PRN|AUX|NUL|COM\d|LPT\d)(\.|$)", RegexOptions.IgnoreCase))
            throw new InvalidOperationException("Bitte einen gültigen Basisnamen mit 1–70 Zeichen ohne Pfad angeben.");
        if (!string.IsNullOrWhiteSpace(options.TargetMailbox) &&
           (!Regex.IsMatch(options.TargetMailbox, @"\A[a-zA-Z0-9_][a-zA-Z0-9._+-]*@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}\z") || options.TargetMailbox.Length > 254))
            throw new InvalidOperationException("Zielpostfach für die Zuordnungsdatei prüfen.");
        if (string.IsNullOrWhiteSpace(options.OutputFolder)) throw new IOException("Bitte einen lokalen Zielordner wählen.");
        string dest = Path.TrimEndingDirectorySeparator(Path.GetFullPath(options.OutputFolder));
        if (!Directory.Exists(dest) || dest.StartsWith(@"\\", StringComparison.Ordinal) || dest.AsSpan(2).Contains(':'))
            throw new IOException("Lokalen, vorhandenen Zielordner wählen.");
        RejectLinks(dest);
        foreach (var a in analysis.Mailboxes)
        {
            var source = a.Box.Source;
            if (Names.Equals(dest, source) || dest.StartsWith(Path.EndsInDirectorySeparator(source) ? source : source + "\\", StringComparison.OrdinalIgnoreCase))
                throw new IOException("Ziel außerhalb aller Quellordner wählen.");
        }
        var disk = new DriveInfo(Path.GetPathRoot(dest)!);
        if (!Names.Equals(disk.DriveFormat, "NTFS") || disk.DriveType == DriveType.Network)
            throw new IOException("Für geschützte Aufträge ist ein lokales NTFS-Ziel erforderlich.");
        var warnings = analysis.Warnings.ToList();
        if (ThunderbirdOpen()) warnings.Add("Thunderbird ist geöffnet. Einen konsistenten Stand nur bei geschlossenem Programm übernehmen.");
        if (options.Verification != CheckLevel.Full) warnings.Add("Reduzierte Prüfung. Kein vollständiger Inhaltsnachweis.");
        if (options.RecoverDeleted) warnings.Add("Enthält auch intern gelöschte Datensätze im separaten Ordner Wiederhergestellt.");
        foreach (var entry in chosen)
        {
            if (!entry.Box.IsVirtual) { using var f = OpenSource(entry.Box); }
            else RejectLinks(entry.Box.Path);
        }
        var plan = new Groups(options);
        foreach (var b in chosen)
        {
            plan.Get(b, b.FirstUtc?.Year);
            if (options.Split == SplitMode.Year && b.LastUtc != b.FirstUtc) plan.Get(b, b.LastUtc?.Year);
        }
        long required = checked(chosen.Sum(x => x.Box.Size) * 3 + analysis.Mailboxes.Sum(x => x.Count) * 8192 + (plan.All.Count + 32L) * MiB);
        if (disk.AvailableFreeSpace < required) throw new IOException($"Speicherplatz knapp. Geschätzter Bedarf {required / MiB:N0} MiB.");
        using var probe = new FileStream(Path.Combine(dest, $".mbox-{Guid.NewGuid():N}"), FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, FileOptions.DeleteOnClose);
        probe.WriteByte(1);
        _ = typeof(PstBuilder.Messaging.StoreWriter).Assembly.GetName().Version;
        _ = typeof(Meziantou.Framework.Email.Storage.PstFile).Assembly.GetName().Version;
        return new(plan.All.Select(x => x.Name(1)).ToArray(), warnings.Distinct().ToArray(), required, disk.AvailableFreeSpace);
    }

    public static JobResult Run(Analysis analysis, JobOptions options, IProgress<JobProgress>? progress, ManualResetEventSlim gate, CancellationToken token)
        => new Job(analysis, options, progress, gate, token).Execute();

    public static JobResult Resume(string jobFile, IProgress<JobProgress>? progress, ManualResetEventSlim gate, CancellationToken token)
    {
        var info = new FileInfo(jobFile);
        if (!Names.Equals(info.Name, "Auftrag.json") || info.Length > 64L * MiB) throw new IOException("Ungültige Auftragsdatei.");
        RejectLinks(info.FullName);
        var ticket = Ticket.Unseal(File.ReadAllBytes(jobFile));
        var marker = Path.Combine(info.DirectoryName!, "Fortgesetzt.json");
        using var active = new FileStream(Path.Combine(info.DirectoryName!, "Aktiv.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        if (ticket.Version != 1 || !Names.Equals(info.Directory?.Name, ticket.Id) || Directory.Exists(Path.Combine(info.DirectoryName!, "Ergebnis")) || File.Exists(marker))
            throw new InvalidOperationException("Auftrag bereits abgeschlossen oder ungültig.");
        var fresh = Analyze(ticket.Sources, progress, token);
        var selected = Selected(fresh, ticket.Options);
        if (selected.Length != ticket.Hashes.Count || selected.Any(b => !ticket.Hashes.TryGetValue(b.Box.Path, out var h) || h != b.Sha256 + "|" + b.Folder))
            throw new IOException("Quelle oder Ordnerstruktur geändert. Neuer Auftrag erforderlich.");
        var completed = Run(fresh, ticket.Options, progress, gate, token);
        using var output = File.Open(marker, FileMode.CreateNew, FileAccess.Write);
        JsonSerializer.Serialize(output, new { completed.Directory, completed.Status });
        return completed;
    }

    public static void Verify(string directory, IProgress<JobProgress>? progress = null, CancellationToken token = default)
        => Verification.Recheck(directory, progress, token);
}

internal sealed record Ticket(int Version, string Id, string[] Sources, JobOptions Options, Dictionary<string, string> Hashes)
{
    static readonly byte[] Purpose = "MBOX2PST Auftragsdaten v1"u8.ToArray();
    public static object Seal(Ticket ticket)
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException();
        return new { Version = 1, Auftrag = ProtectedData.Protect(JsonSerializer.SerializeToUtf8Bytes(ticket), Purpose, DataProtectionScope.CurrentUser) };
    }

    public static Ticket Unseal(byte[] json)
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException();
        try
        {
            using var doc = JsonDocument.Parse(json);
            byte[] data = doc.RootElement.GetProperty("Auftrag").GetBytesFromBase64();
            return JsonSerializer.Deserialize<Ticket>(ProtectedData.Unprotect(data, Purpose, DataProtectionScope.CurrentUser))
                ?? throw new InvalidDataException();
        }
        catch (Exception ex) when (ex is CryptographicException or JsonException or KeyNotFoundException or FormatException)
        { throw new InvalidDataException("Auftrag verändert oder anderes Windows-Benutzerkonto.", ex); }
    }
}

