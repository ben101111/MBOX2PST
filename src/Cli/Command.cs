using System.Globalization;

namespace MboxPst.Cli;

internal sealed class UsageException(string message) : Exception(message);

internal sealed class Command
{
    private readonly Dictionary<string, string> options = new(StringComparer.Ordinal);
    private readonly HashSet<string> roots = new(StringComparer.OrdinalIgnoreCase);
    private readonly JobOptions settings;

    public string Name { get; }
    public List<string> Paths { get; } = [];
    public bool Json => options.ContainsKey("--json");
    public bool Quiet => options.ContainsKey("--quiet");

    public Command(string[] args)
    {
        Name = args[0].ToLowerInvariant();
        if (Name is not ("analyze" or "plan" or "convert" or "verify" or "resume"))
            throw new UsageException("Unbekannter Befehl.");
        bool writing = Name is "plan" or "convert";
        for (int i = 1; i < args.Length; i++)
        {
            string key = args[i];
            if (string.IsNullOrWhiteSpace(key)) throw new UsageException("Leerer Pfad.");
            if (!key.StartsWith('-')) { Paths.Add(key); continue; }
            bool common = key is "--json" or "--quiet";
            bool flag = key is "--map" or "--deduplicate" or "--recover-deleted" or "--save-errors" or "--archive";
            bool parameter = key is "--folder" or "--output" or "--name" or "--split" or "--max-mib" or "--check"
                or "--from" or "--to" or "--customer" or "--project" or "--technician" or "--mailbox";
            if (!common && (!writing || !(flag || parameter))) throw new UsageException($"Option {key} ist hier nicht zulässig.");
            if (parameter && (++i >= args.Length || string.IsNullOrWhiteSpace(args[i]) || args[i].StartsWith("--", StringComparison.Ordinal)))
                throw new UsageException($"Wert für {key} fehlt.");
            if (key == "--folder")
            {
                string root = args[i].Replace('\\', '/').Trim('/');
                if (string.IsNullOrWhiteSpace(root)) throw new UsageException("Leerer Ordnername.");
                roots.Add(root);
            }
            else if (!options.TryAdd(key, parameter ? args[i] : ""))
                throw new UsageException($"Option {key} mehrfach angegeben.");
        }
        if (Paths.Count == 0 || (Name is "verify" or "resume" && Paths.Count != 1))
            throw new UsageException("Pfad fehlt oder Anzahl der Pfade stimmt nicht.");
        if (writing && !options.ContainsKey("--output")) throw new UsageException("Zielordner mit --output angeben.");
        if (options.ContainsKey("--archive") && !options.ContainsKey("--mailbox"))
            throw new UsageException("--archive erfordert --mailbox.");
        settings = writing ? ParseOptions() : new JobOptions();
    }

    private JobOptions ParseOptions()
    {
        string Option(string key, string fallback = "") => options.GetValueOrDefault(key, fallback);
        DateTime? ReadDate(string key)
        {
            if (!options.TryGetValue(key, out string? input)) return null;
            if (!DateTime.TryParseExact(input, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var value))
                throw new UsageException($"Datum für {key} im Format JJJJ-MM-TT angeben.");
            return DateTime.SpecifyKind(value, DateTimeKind.Utc);
        }
        if (!int.TryParse(Option("--max-mib", "1024"), NumberStyles.None, CultureInfo.InvariantCulture, out int limit) || limit is < 1 or > 2048)
            throw new UsageException("--max-mib erfordert eine ganze Zahl zwischen 1 und 2048.");
        var from = ReadDate("--from");
        var to = ReadDate("--to");
        if (from > to) throw new UsageException("Der Beginn des Zeitraums liegt hinter dem Ende.");
        return new()
        {
            OutputFolder = Path.GetFullPath(Option("--output")),
            BaseName = Option("--name", "Archiv"),
            MaxMiB = limit,
            Split = Option("--split", "together").ToLowerInvariant() switch
            {
                "together" => SplitMode.Together, "account" => SplitMode.Account,
                "archive" => SplitMode.Archive, "topfolder" => SplitMode.TopFolder, "year" => SplitMode.Year,
                _ => throw new UsageException("Unbekannte Aufteilung für --split.")
            },
            Verification = Option("--check", "full").ToLowerInvariant() switch
            {
                "full" => CheckLevel.Full, "metadata" => CheckLevel.Metadata, "structure" => CheckLevel.Structure,
                _ => throw new UsageException("Unbekannte Prüfung für --check.")
            },
            RecoverDeleted = options.ContainsKey("--recover-deleted"),
            SaveErrors = options.ContainsKey("--save-errors"),
            Deduplicate = options.ContainsKey("--deduplicate"),
            MapStandardFolders = options.ContainsKey("--map"),
            From = from,
            To = to,
            Customer = Option("--customer"),
            Project = Option("--project"),
            Technician = Option("--technician"),
            TargetMailbox = Option("--mailbox"),
            TargetArchive = options.ContainsKey("--archive")
        };
    }

    public JobOptions Select(Analysis analysis)
    {
        static bool Match(string folder, string root) => folder.Equals(root, StringComparison.OrdinalIgnoreCase) ||
            folder.StartsWith(root + "/", StringComparison.OrdinalIgnoreCase);
        foreach (var root in roots)
            if (!analysis.Mailboxes.Any(b => Match(b.Folder, root)))
                throw new UsageException($"Ordner {root} nicht gefunden. Pfad aus analyze verwenden.");
        var selected = analysis.Mailboxes.Where(b => roots.Count == 0 || roots.Any(r => Match(b.Folder, r)));
        return settings with { SelectedPaths = selected.Select(m => m.Box.Path).ToArray() };
    }
}
