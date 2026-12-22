using static MboxPst.Localization;
using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Win32.SafeHandles;

namespace MboxPst;

/// <summary>Read-only discovery. Does not follow arbitrary paths embedded in imported profiles.</summary>
public static class ArchiveDiscovery
{
    private static readonly StringComparer Names = StringComparer.OrdinalIgnoreCase;
    private static string Imap => T("IMAP data may be incomplete. Only messages stored locally can be verified.",
        "IMAP. Offline-Bestand kann unvollständig sein. Nur lokal vorhandene Nachrichten sind prüfbar.");
    private static readonly HashSet<string> IgnoreFiles = new(Names)
    {
        "prefs.js", "user.js", "logins.json", "logins.db", "key4.db", "cert9.db", "cookies.sqlite", "parent.lock",
        "encrypted-openpgp-passphrase.txt", "pkcs11.txt", "key3.db", "cert8.db", "signons.sqlite", "logins-backup.json",
        "panacea.dat", "popstate.dat", "msgFilterRules.dat", "filterlog.html", "training.dat",
        "feeds.json", "feeditems.json", "desktop.ini", "Thumbs.db"
    };

    private static bool Recoverable(Exception ex) => ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException;

    /// <summary>Registered local profile paths and fallback directories in the default Thunderbird location.</summary>
    public static IReadOnlyList<string> FindProfiles() =>
        FindProfiles(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Thunderbird"));

    internal static IReadOnlyList<string> FindProfiles(string root)
    {
        var profiles = new SortedSet<string>(Names);
        void Register(string? value, bool relative)
        {
            if (string.IsNullOrWhiteSpace(value) || (!relative && !Path.IsPathFullyQualified(value))) return;
            try
            {
                string full = relative ? Path.GetFullPath(value, root) : Path.GetFullPath(value);
                if (!full.StartsWith(@"\\", StringComparison.Ordinal) && Directory.Exists(full) &&
                    !IsLink(full) && File.Exists(Path.Combine(full, "prefs.js"))) profiles.Add(full);
            }
            catch (Exception ex) when (Recoverable(ex)) { /* Ignore obsolete profile registrations. */ }
        }
        try
        {
            string ini = Path.Combine(root, "profiles.ini");
            if (File.Exists(ini) && !IsLink(ini) && new FileInfo(ini).Length <= 1024 * 1024)
            {
                bool profile = false, relative = true;
                string? path = null;
                foreach (string line in File.ReadLines(ini).Append("[End]"))
                {
                    if (line.StartsWith('['))
                    {
                        if (profile) Register(path, relative);
                        profile = line.StartsWith("[Profile", StringComparison.OrdinalIgnoreCase);
                        relative = true;
                        path = null;
                    }
                    else if (line.StartsWith("Path=", StringComparison.OrdinalIgnoreCase)) path = line[5..];
                    else if (line.StartsWith("IsRelative=", StringComparison.OrdinalIgnoreCase)) relative = line[11..] != "0";
                }
            }
            string fallback = Path.Combine(root, "Profiles");
            if (Directory.Exists(fallback) && !IsLink(fallback))
                foreach (string dir in Directory.EnumerateDirectories(fallback)) Register(dir, false);
        }
        catch (Exception ex) when (Recoverable(ex))
        {
            throw new IOException(T("Could not read all registered Thunderbird profiles.", "Die Thunderbird-Profilregistrierung konnte nicht vollständig gelesen werden."), ex);
        }
        return profiles.ToArray();
    }

    /// <summary>Enumerate configured accounts, ordinary archives and selected files. Warnings must be shown to the user.</summary>
    public static DiscoveryResult Discover(IEnumerable<string> sources, CancellationToken token = default)
        => Discover(sources, token, OutputNames.BaseName);

    internal static DiscoveryResult Discover(IEnumerable<string> sources, CancellationToken token, string fallbackAccount)
    {
        var scan = new Scan(token, fallbackAccount);
        foreach (var source in sources)
        {
            token.ThrowIfCancellationRequested();
            try { scan.Visit(Path.TrimEndingDirectorySeparator(Path.GetFullPath(source))); }
            catch (Exception ex) when (Recoverable(ex)) { scan.Warnings.Add(T($"Cannot read source {source} ({ex.Message})", $"Quelle nicht lesbar: {source} ({ex.Message})")); }
        }
        return new(scan.Boxes, scan.Warnings);
    }

    private sealed class Scan(CancellationToken token, string fallbackAccount)
    {
        public readonly List<Mailbox> Boxes = [];
        public readonly List<string> Warnings = [];
        private readonly HashSet<string> directories = new(Names);
        private readonly HashSet<string> files = new(Names);
        private readonly Dictionary<(uint, ulong), string> linked = [];
        private readonly Dictionary<string, string> accounts = new(Names);
        private readonly HashSet<string> names = new(Names);

        private string Account(string path, string name)
        {
            if (accounts.TryGetValue(path, out string? known)) return known;
            if (string.IsNullOrWhiteSpace(name)) name = fallbackAccount;
            string result = name;
            for (int i = 2; !names.Add(result); i++) result = $"{name} ({i})";
            if (name != result) Warnings.Add(T($"Duplicate account name. Renamed {path} to {result}.", $"Kontoname mehrfach vorhanden. {path} → {result}."));
            return accounts[path] = result;
        }

        public void Visit(string source)
        {
            if (IsLink(source))
            {
                Warnings.Add(T($"Skipped link or device path {source}.", $"Verknüpfung oder Gerätepfad wird nicht gelesen: {source}"));
                return;
            }
            for (string? dir = Directory.Exists(source) ? source : Path.GetDirectoryName(source);
                 dir != null; dir = Path.GetDirectoryName(dir))
            {
                if (!IsManagedOutput(dir)) continue;
                Warnings.Add(T($"An existing job folder cannot be used as a source ({dir}).", $"Bereits erzeugtes Auftragsverzeichnis als Quelle gesperrt: {dir}"));
                return;
            }
            if (!Directory.Exists(source))
            {
                string parent = Path.GetDirectoryName(source) ?? source;
                Probe(source, source, [Account(parent, Path.GetFileName(parent)), Path.GetFileName(source)], IsImap(source), true);
                return;
            }

            string prefs = Path.Combine(source, "prefs.js");
            string mail = Path.Combine(source, "Mail"), imap = Path.Combine(source, "ImapMail");
            if (File.Exists(prefs) || Directory.Exists(mail) || Directory.Exists(imap))
            {
                if (File.Exists(prefs))
                {
                    try { ReadPrefs(source, prefs); }
                    catch (Exception ex) when (Recoverable(ex)) { Warnings.Add(T($"Incomplete profile settings in {prefs} ({ex.Message})", $"Profilkonfiguration unvollständig: {prefs} ({ex.Message})")); }
                    // This is a profile, not a general archive. Do not sample unrelated data at
                    // its root, but make standalone exports and orphaned folder trees visible.
                    foreach (string entry in Directory.EnumerateFileSystemEntries(source).Order(Names))
                    {
                        token.ThrowIfCancellationRequested();
                        string name = Path.GetFileName(entry);
                        if (IgnoreFiles.Contains(name) || name.StartsWith('.')) continue;
                        if (Directory.Exists(entry) ? name.EndsWith(".sbd", StringComparison.OrdinalIgnoreCase)
                            : (Path.GetExtension(name).ToLowerInvariant() is "" or ".mbox" or ".mbx"))
                            Warnings.Add(T($"Possible archive in the profile root. Select {entry} separately if needed.", $"Mögliches Archiv direkt im Profilordner. Bei Bedarf separat auswählen: {entry}"));
                    }
                }
                if (Directory.Exists(mail)) Accounts(source, mail, false);
                if (Directory.Exists(imap)) Accounts(source, imap, true);
                if (!File.Exists(prefs)) Walk(source, source, [Account(source, Path.GetFileName(source))], false);
            }
            else if (Names.Equals(Path.GetFileName(source), "Mail") || Names.Equals(Path.GetFileName(source), "ImapMail"))
                Accounts(source, source, IsImap(source));
            else if (source.EndsWith(".sbd", StringComparison.OrdinalIgnoreCase))
            {
                string parent = Path.GetDirectoryName(source) ?? source;
                Walk(source, source, [Account(parent, Path.GetFileName(parent)), Path.GetFileName(source)[..^4]], IsImap(source));
            }
            else Walk(source, source, [Account(source, Path.GetFileName(source))], IsImap(source));
        }

        private void ReadPrefs(string source, string prefs)
        {
            if (IsLink(prefs) || new FileInfo(prefs).Length > 16 * 1024 * 1024)
            {
                Warnings.Add(T($"The profile settings file is too large or is a link ({prefs}).", $"Profilkonfiguration zu groß oder verknüpft: {prefs}"));
                return;
            }
            var servers = new SortedDictionary<string, Dictionary<string, string>>(Names);
            const string prefix = "user_pref(\"mail.server.";
            foreach (string line in File.ReadLines(prefs))
            {
                token.ThrowIfCancellationRequested();
                if (!line.StartsWith(prefix, StringComparison.Ordinal)) continue;
                int dot = line.IndexOf('.', prefix.Length);
                int end = line.IndexOf("\",", StringComparison.Ordinal);
                if (dot < 0 || end <= dot || !line.EndsWith(");", StringComparison.Ordinal)) continue;
                string key = line[(dot + 1)..end];
                if (key is not ("directory" or "directory-rel" or "name" or "type" or "storeContractID")) continue;
                string server = line[prefix.Length..dot];
                if (!servers.TryGetValue(server, out var values)) servers.Add(server, values = []);
                try { values[key] = JsonSerializer.Deserialize<string>(line[(end + 2)..^2]) ?? ""; }
                catch (JsonException) { Warnings.Add(T($"Invalid value for {server}.{key} in the profile.", $"Ungültiger Wert für {server}.{key} im Profil.")); }
            }
            foreach (var (server, settings) in servers)
            {
                string? relative = settings.GetValueOrDefault("directory-rel");
                string? path = relative?.StartsWith("[ProfD]", StringComparison.Ordinal) == true
                    ? relative[7..].TrimStart('/', '\\') : settings.GetValueOrDefault("directory");
                if (string.IsNullOrWhiteSpace(path)) continue;
                try
                {
                    string dir = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path, source));
                    if (!dir.StartsWith(Path.EndsInDirectorySeparator(source) ? source : source + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                    {
                        Warnings.Add(T($"External account path for {server}. Select {dir} as a separate source to include it.", $"Externer Kontenpfad {server}. Nur nach eigener Auswahl als Quelle lesbar: {dir}"));
                        continue;
                    }
                    if (settings.GetValueOrDefault("storeContractID")?.Contains("maildirstore", StringComparison.OrdinalIgnoreCase) == true)
                    {
                        Warnings.Add(T($"Unsupported Maildir account {server} ({dir}).", $"Maildir-Konto nicht unterstützt: {server} ({dir})"));
                        directories.Add(dir);
                        continue;
                    }
                    bool imap = settings.GetValueOrDefault("type") == "imap" || IsImap(dir);
                    string name = settings.GetValueOrDefault("name") ?? Path.GetFileName(dir);
                    if (directories.Contains(dir)) Warnings.Add(T($"The account path for {server} is referenced more than once ({dir}).", $"Mehrfach referenzierter Kontenpfad {server}: {dir}"));
                    else Walk(source, dir, [Account(dir, name)], imap);
                }
                catch (Exception ex) when (Recoverable(ex)) { Warnings.Add(T($"Cannot read the account path for {server} ({ex.Message}).", $"Kontenpfad für {server} nicht lesbar ({ex.Message}).")); }
            }
        }

        private void Accounts(string source, string root, bool imap)
        {
            if (IsLink(root)) { Warnings.Add(T($"Skipped linked account folder {root}.", $"Verknüpftes Kontenverzeichnis übersprungen: {root}")); return; }
            foreach (string dir in Directory.EnumerateDirectories(root).Order(Names))
            {
                if (directories.Contains(dir) || dir.EndsWith(".sbd", StringComparison.OrdinalIgnoreCase)) continue;
                Walk(source, dir, [Account(dir, Path.GetFileName(dir))], imap);
            }
            // Some exports place mailboxes directly in Mail/ rather than account subdirectories.
            if (Directory.EnumerateFiles(root).Any() ||
                Directory.EnumerateDirectories(root).Any(d => d.EndsWith(".sbd", StringComparison.OrdinalIgnoreCase)))
                Walk(source, root, [Account(root, Path.GetFileName(root))], imap);
        }

        private void Walk(string source, string dir, string[] parent, bool imap)
        {
            token.ThrowIfCancellationRequested();
            if (!directories.Add(dir)) return;
            if (parent.Length > 256) { Warnings.Add(T($"Skipped {dir} because the folder hierarchy exceeds 256 levels.", $"Ordnertiefe über 256, Verzeichnis übersprungen: {dir}")); return; }
            try
            {
                if (IsLink(dir)) { Warnings.Add(T($"Skipped link {dir}.", $"Verknüpfung übersprungen: {dir}")); return; }
                if (IsManagedOutput(dir)) { Warnings.Add(T($"Skipped existing job folder {dir}.", $"Bereits erzeugtes Auftragsverzeichnis übersprungen: {dir}")); return; }
                if (Directory.Exists(Path.Combine(dir, "cur")) && (Directory.Exists(Path.Combine(dir, "tmp"))
                    || Directory.Exists(Path.Combine(dir, "new")) || File.Exists(dir + ".msf")))
                {
                    Warnings.Add(T($"Maildir is not supported ({dir}).", $"Maildir wird nicht unterstützt: {dir}"));
                    return;
                }
                if (imap && parent.Length == 1) Warnings.Add($"{dir} • {Imap}");
                var children = Directory.GetDirectories(dir).Order(Names).ToArray();
                var siblings = new HashSet<string>(Names);
                foreach (string path in Directory.EnumerateFiles(dir).Order(Names))
                {
                    string name = Path.GetFileName(path);
                    if (Probe(source, path, [.. parent, name], imap)) siblings.Add(name);
                }
                foreach (string child in children)
                {
                    if (directories.Contains(child)) continue;
                    string name = Path.GetFileName(child);
                    if (name is ".git" or "cache2" or "startupCache" or "extensions") continue;
                    if (name.EndsWith(".mozmsgs", StringComparison.OrdinalIgnoreCase)) continue;
                    bool sbd = name.EndsWith(".sbd", StringComparison.OrdinalIgnoreCase);
                    if (sbd) name = name[..^4];
                    bool paired = sbd && File.Exists(child[..^4]);
                    if (paired && siblings.TryGetValue(name, out string? exactName) && name != exactName)
                    {
                        Warnings.Add(T($"Matched capitalization to the mailbox file. {child} → {exactName}.", $"Schreibweise an Partnerdatei angepasst. {child} → {exactName}."));
                        name = exactName;
                    }
                    if (!paired && !siblings.Add(name))
                    {
                        string original = name;
                        for (int i = 2; !siblings.Add(name = $"{original} ({i})"); i++) { }
                        Warnings.Add(T($"Duplicate folder name. Renamed {child} to {name}.", $"Ordnername mehrfach vorhanden. {child} → {name}."));
                    }
                    string[] parts = [.. parent, name];
                    int previousCount = Boxes.Count;
                    int previousWarnings = Warnings.Count;
                    Walk(source, child, parts, imap);
                    if (sbd && !paired && previousCount == Boxes.Count && previousWarnings == Warnings.Count)
                        Boxes.Add(new Mailbox(source, child, parts, 0, T("Empty .sbd folder without a matching mailbox file.", "Leerer .sbd-Ordner ohne Partnerdatei."), true));
                }
            }
            catch (Exception ex) when (Recoverable(ex)) { Warnings.Add(T($"Could not read all contents of {dir} ({ex.Message})", $"Ordner nicht vollständig lesbar: {dir} ({ex.Message})")); }
        }

        private bool Probe(string source, string path, string[] segments, bool imap, bool direct = false)
        {
            token.ThrowIfCancellationRequested();
            string name = Path.GetFileName(path);
            string ext = Path.GetExtension(path).ToLowerInvariant();
            if (ext == ".msf")
            {
                if (direct || !File.Exists(path[..^4])) Warnings.Add(T($"Thunderbird index without a selected MBOX file ({path}).", $"Thunderbird-Index ohne ausgewählte MBOX-Daten: {path}"));
                return false;
            }
            if (IgnoreFiles.Contains(name) || ext is ".sqlite" or ".sqlite-shm" or ".sqlite-wal" or ".mozmsgs" or ".pst" or ".ost" or ".wdseml")
            {
                if (direct) Warnings.Add(T($"The selected source is not an MBOX file ({path}).", $"Keine MBOX-Quelle: {path}"));
                return false;
            }
            try
            {
                if (IsLink(path)) { Warnings.Add(T($"Skipped link {path}.", $"Verknüpfung übersprungen: {path}")); return false; }
                if (!files.Add(path)) { Warnings.Add(T($"Source already included ({path}).", $"Quelle bereits berücksichtigt: {path}")); return false; }
                using var input = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read);
                bool probable = direct || ext is ".mbox" or ".mbx" || File.Exists(path + ".msf") || Directory.Exists(path + ".sbd");
                byte[] sample = new byte[(int)Math.Min(input.Length, 64 * 1024)];
                input.ReadExactly(sample);
                string? warning = imap ? Imap : null;
                if (!sample.AsSpan().StartsWith("From "u8))
                {
                    if (sample.Length == 0 && (probable || ext == "")) { /* Valid empty mailbox. */ }
                    else if (ext == ".eml")
                    {
                        Warnings.Add(T($"Skipped the individual EML file {path}. Choose an MBOX file.", $"EML-Einzeldatei statt MBOX. Ausgelassen: {path}"));
                        return false;
                    }
                    else if (sample.AsSpan().IndexOf("\nFrom "u8) >= 0 || sample.AsSpan().IndexOf("\rFrom "u8) >= 0 || probable
                        || (ext == "" && !sample.AsSpan().Contains((byte)0)))
                        warning = T($"Unclear start of the MBOX file. Check its contents. {warning}", $"MBOX-Anfang nicht eindeutig. Inhalt prüfen. {warning}").Trim();
                    else
                    {
                        Warnings.Add(T($"Skipped {path} because no MBOX separator was found near the start of the file.", $"Kein MBOX-Trenner im Anfangsbereich. Ausgelassen: {path}"));
                        return false;
                    }
                }
                if (OperatingSystem.IsWindows())
                {
                    if (!GetFileInformationByHandle(input.SafeFileHandle, out var info))
                        Warnings.Add(T($"Cannot verify file identity for {path}.", $"Dateiidentität nicht prüfbar: {path}"));
                    else if (info.Links > 1)
                    {
                        var id = (info.Volume, ((ulong)info.High << 32) | info.Low);
                        if (linked.TryGetValue(id, out string? other))
                        {
                            Warnings.Add(T($"Skipped hard link {path} → {other}.", $"Hardlink ausgelassen. {path} → {other}."));
                            return false;
                        }
                        linked.Add(id, path);
                        Warnings.Add(T($"File has multiple hard links ({path}).", $"Datei besitzt mehrere Hardlinks: {path}"));
                    }
                }
                Boxes.Add(new Mailbox(source, path, segments, input.Length, warning));
                return true;
            }
            catch (Exception ex) when (Recoverable(ex)) { Warnings.Add(T($"Cannot read file {path} ({ex.Message})", $"Datei nicht lesbar: {path} ({ex.Message})")); return false; }
        }
    }

    private static bool IsImap(string path) => path.Split(Path.DirectorySeparatorChar).Contains("ImapMail", Names);

    // Detect both languages independently of the current UI language and across upgrades.
    private static bool IsManagedOutput(string dir)
    {
        bool HasFile(string name) => File.Exists(Path.Combine(dir, name));
        bool HasFolder(string name) => Directory.Exists(Path.Combine(dir, name));
        return ((HasFile("Job.json") || HasFile("Auftrag.json")) &&
                (HasFile("Status.json") || HasFolder("Result") || HasFolder("Ergebnis") ||
                 HasFolder("Incomplete") || HasFolder("Unvollständig")))
            || ((HasFile("Integrity.json") || HasFile("Integritaet.json")) &&
                (HasFile("Messages.jsonl") || HasFile("Nachrichten.jsonl")));
    }

    private static bool IsLink(string path)
    {
        if (path.StartsWith(@"\\?\", StringComparison.Ordinal) || path.StartsWith(@"\\.\", StringComparison.Ordinal)
            || path.AsSpan(Path.GetPathRoot(path)?.Length ?? 0).Contains(':')) return true;
        // Check the ancestors first to avoid stepping into an indirect UNC path via a junction.
        var chain = new Stack<string>();
        for (string? item = path; item != null; item = Path.GetDirectoryName(item)) chain.Push(item);
        foreach (string item in chain)
            if ((File.GetAttributes(item) & FileAttributes.ReparsePoint) != 0) return true;
        return false;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct FileIdentity
    {
        public uint Attributes;
        public System.Runtime.InteropServices.ComTypes.FILETIME Created, Read, Written;
        public uint Volume, SizeHigh, SizeLow, Links, High, Low;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetFileInformationByHandle(SafeFileHandle handle, out FileIdentity data);
}
