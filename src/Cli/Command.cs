using static MboxPst.Localization;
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

    // Select the language before parsing anything else so help and syntax errors match.
    public static string[] SelectLanguage(string[] args)
    {
        SetLanguage("en");
        int index = Array.IndexOf(args, "--language");
        if (index < 0) return args;
        if (index + 1 == args.Length || args[index + 1].ToLowerInvariant() is not ("en" or "de"))
            throw new UsageException("Use --language en or --language de.");
        SetLanguage(args[index + 1]);
        if (Array.LastIndexOf(args, "--language") != index)
            throw new UsageException(T("Specify --language only once.", "--language nur einmal angeben."));
        return [.. args[..index], .. args[(index + 2)..]];
    }

    public Command(string[] args)
    {
        Name = args[0].ToLowerInvariant();
        if (Name is not ("analyze" or "plan" or "convert" or "verify" or "resume"))
            throw new UsageException(T("Unknown command.", "Unbekannter Befehl."));
        bool writing = Name is "plan" or "convert";
        for (int i = 1; i < args.Length; i++)
        {
            string key = args[i];
            if (string.IsNullOrWhiteSpace(key)) throw new UsageException(T("Empty path.", "Leerer Pfad."));
            if (!key.StartsWith('-')) { Paths.Add(key); continue; }
            bool common = key is "--json" or "--quiet";
            bool flag = key is "--map" or "--deduplicate" or "--recover-deleted" or "--save-errors" or "--archive";
            bool parameter = key is "--folder" or "--output" or "--name" or "--split" or "--max-mib" or "--check"
                or "--from" or "--to" or "--customer" or "--project" or "--technician" or "--mailbox";
            if (!common && (!writing || !(flag || parameter))) throw new UsageException(IsGerman ? $"Option {key} ist hier nicht zulässig." : $"Option {key} is not valid for this command.");
            if (parameter && (++i >= args.Length || string.IsNullOrWhiteSpace(args[i]) || args[i].StartsWith("--", StringComparison.Ordinal)))
                throw new UsageException(IsGerman ? $"Wert für {key} fehlt." : $"Missing value for {key}.");
            if (key == "--folder")
            {
                string root = args[i].Replace('\\', '/').Trim('/');
                if (string.IsNullOrWhiteSpace(root)) throw new UsageException(T("Empty folder name.", "Leerer Ordnername."));
                roots.Add(root);
            }
            else if (!options.TryAdd(key, parameter ? args[i] : ""))
                throw new UsageException(IsGerman ? $"Option {key} mehrfach angegeben." : $"Option {key} was specified more than once.");
        }
        if (Paths.Count == 0 || (Name is "verify" or "resume" && Paths.Count != 1))
            throw new UsageException(T("Missing path or incorrect number of paths.", "Pfad fehlt oder Anzahl der Pfade stimmt nicht."));
        if (writing && !options.ContainsKey("--output")) throw new UsageException(T("Specify the output folder with --output.", "Zielordner mit --output angeben."));
        if (options.ContainsKey("--archive") && !options.ContainsKey("--mailbox"))
            throw new UsageException(T("--archive requires --mailbox.", "--archive erfordert --mailbox."));
        settings = writing ? ParseOptions() : new JobOptions();
    }

    private JobOptions ParseOptions()
    {
        string Option(string key, string fallback = "") => options.GetValueOrDefault(key, fallback);
        DateTime? ReadDate(string key)
        {
            if (!options.TryGetValue(key, out string? input)) return null;
            if (!DateTime.TryParseExact(input, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var value))
                throw new UsageException(IsGerman ? $"Datum für {key} im Format JJJJ-MM-TT angeben." : $"Use the YYYY-MM-DD date format for {key}.");
            return DateTime.SpecifyKind(value, DateTimeKind.Utc);
        }
        if (!int.TryParse(Option("--max-mib", "1024"), NumberStyles.None, CultureInfo.InvariantCulture, out int limit) || limit is < 1 or > 2048)
            throw new UsageException(T("--max-mib requires an integer from 1 to 2048.", "--max-mib erfordert eine ganze Zahl zwischen 1 und 2048."));
        var from = ReadDate("--from");
        var to = ReadDate("--to");
        if (from > to) throw new UsageException(T("The start date is later than the end date.", "Der Beginn des Zeitraums liegt hinter dem Ende."));
        return new()
        {
            OutputFolder = Path.GetFullPath(Option("--output")),
            BaseName = Option("--name", OutputNames.BaseName),
            MaxMiB = limit,
            Split = Option("--split", "together").ToLowerInvariant() switch
            {
                "together" => SplitMode.Together, "account" => SplitMode.Account,
                "archive" => SplitMode.Archive, "topfolder" => SplitMode.TopFolder, "year" => SplitMode.Year,
                _ => throw new UsageException(T("Unknown split mode for --split.", "Unbekannte Aufteilung für --split."))
            },
            Verification = Option("--check", "full").ToLowerInvariant() switch
            {
                "full" => CheckLevel.Full, "metadata" => CheckLevel.Metadata, "structure" => CheckLevel.Structure,
                _ => throw new UsageException(T("Unknown verification level for --check.", "Unbekannte Prüfung für --check."))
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
                throw new UsageException(IsGerman ? $"Ordner {root} nicht gefunden. Pfad aus analyze verwenden." : $"Folder {root} was not found. Use a path from analyze.");
        var selected = analysis.Mailboxes.Where(b => roots.Count == 0 || roots.Any(r => Match(b.Folder, r)));
        return settings with { SelectedPaths = selected.Select(m => m.Box.Path).ToArray() };
    }
}
