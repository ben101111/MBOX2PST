using static MboxPst.Localization;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace MboxPst.Cli;

internal static class Program
{
    private static string Version => typeof(Program).Assembly.GetName().Version!.ToString(3);

    private static string EnglishHelp => $"""
        MBOX2PST.Cli {Version} • Local conversion • Pre-release
        Practical Outlook validation is still pending.

        MBOX2PST.Cli analyze SOURCE [SOURCE …]
        MBOX2PST.Cli plan    SOURCE [SOURCE …] --output DIR [options]
        MBOX2PST.Cli convert SOURCE [SOURCE …] --output DIR [options]
        MBOX2PST.Cli verify  RESULT_DIR
        MBOX2PST.Cli resume  PATH_TO_JOB.JSON

        All commands
          --language en|de   English (default) or German for output and reports
          --json             Write the result as JSON to standard output
          --quiet            Suppress progress on standard error
          --help             Show this help

        Planning and conversion
          --output DIR       Existing local NTFS directory outside all sources
          --folder PATH      Logical path from analyze, including subfolders. Repeatable.
          --name NAME        Filename without extension (default Archive)
          --split MODE       together, account, archive, topfolder or year
          --max-mib NUMBER   Target size from 1 to 2048 MiB (default 1024)
          --check LEVEL      full, metadata or structure (default full)
          --from YYYY-MM-DD  First date to include, in UTC
          --to YYYY-MM-DD    Last date to include, in UTC
          --map              Rename standard folders in German
          --deduplicate      Exclude byte-identical MIME duplicates within each mailbox
          --recover-deleted  Recover messages marked as deleted in a separate folder
          --save-errors      Save raw data, which may include deleted content
          --customer TEXT    Customer for the report
          --project TEXT     Project number
          --technician TEXT  Operator
          --mailbox ADDRESS  Prepare a Microsoft 365 mapping file locally
          --archive          Target the online archive (requires --mailbox)

        Without --folder all detected folders are included. Close Thunderbird first.
        Only verify or resume trusted jobs. Press Ctrl+C to cancel.
        Exit codes: 0 success, 1 error, 2 usage, 3 warnings, 4 incomplete, 130 canceled.
        """;

    private static string GermanHelp => $"""
        MBOX2PST.Cli {Version} • Lokale Konvertierung • Entwicklungsversion
        Praktischer Outlook-Nachweis noch offen.

        MBOX2PST.Cli analyze QUELLE [QUELLE …]
        MBOX2PST.Cli plan    QUELLE [QUELLE …] --output ZIEL [Optionen]
        MBOX2PST.Cli convert QUELLE [QUELLE …] --output ZIEL [Optionen]
        MBOX2PST.Cli verify  ERGEBNISORDNER
        MBOX2PST.Cli resume  PFAD_ZU_AUFTRAG.JSON

        Alle Befehle
          --language en|de   Englisch (Standard) oder Deutsch für Ausgabe und Berichte
          --json             Ergebnis als JSON auf Standardausgabe
          --quiet            Fortschritt auf Fehlerkanal unterdrücken
          --help             Diese Hilfe anzeigen

        Planung und Konvertierung
          --output ORDNER    Vorhandener lokaler NTFS-Ordner außerhalb der Quellen
          --folder PFAD      Logischer Pfad aus analyze inkl. Unterordner, wiederholbar
          --name NAME        Basisname ohne Endung (Vorgabe Archiv)
          --split MODUS      together, account, archive, topfolder oder year
          --max-mib ZAHL     Zielgröße 1 bis 2048 MiB (Vorgabe 1024)
          --check STUFE      full, metadata oder structure (Vorgabe full)
          --from JJJJ-MM-TT  Ab diesem Tag in UTC
          --to JJJJ-MM-TT    Bis einschließlich diesem Tag in UTC
          --map              Standardordner deutsch benennen
          --deduplicate      Nur bytegleiche MIME-Dubletten je Mailbox ausschließen
          --recover-deleted  Intern gelöschte Nachrichten separat wiederherstellen
          --save-errors      Rohdaten sichern, ggf. einschließlich gelöschter Inhalte
          --customer TEXT    Kunde für den Bericht
          --project TEXT     Projektnummer
          --technician TEXT  Ausführende Person
          --mailbox ADRESSE  Zuordnung für Microsoft 365 vorbereiten, kein Upload
          --archive          Ziel ist das Archivpostfach (erfordert --mailbox)

        Ohne --folder werden alle erkannten Ordner gewählt. Thunderbird beenden.
        Nur eigene Ergebnisordner und Aufträge prüfen oder fortsetzen. Strg+C bricht ab.
        Exitcodes 0 Erfolg, 1 Fehler, 2 Aufruf, 3 Warnungen, 4 unvollständig, 130 Abbruch.
        """;

    public static int Main(string[] args)
    {
        Console.OutputEncoding = new UTF8Encoding(false);
        using var cts = new CancellationTokenSource();
        void Cancel(object? sender, ConsoleCancelEventArgs e)
        {
            e.Cancel = true;
            cts.Cancel();
        }
        Console.CancelKeyPress += Cancel;
        try
        {
            args = Command.SelectLanguage(args);
            if (args.Length == 0 || args.Any(x => x is "--help" or "-h" or "/?"))
            {
                Console.WriteLine(IsGerman ? GermanHelp : EnglishHelp);
                return args.Length == 0 ? 2 : 0;
            }
            var command = new Command(args);
            return Execute(command, cts.Token);
        }
        catch (UsageException e)
        {
            Console.Error.WriteLine(IsGerman
                ? $"Ungültiger Aufruf. {Clean(e.Message)} Hilfe mit --help."
                : $"Invalid command. {Clean(e.Message)} Use --help for usage.");
            return 2;
        }
        catch (OperationCanceledException)
        {
            Console.Error.WriteLine(T("Canceled. Do not use partial files. To resume, check the corresponding Job.json.", "Abgebrochen. Unvollständige Dateien nicht verwenden. Für eine Wiederaufnahme die zugehörige Auftrag.json prüfen."));
            return 130;
        }
        catch (Exception e)
        {
            Console.Error.WriteLine(IsGerman
                ? $"Vorgang fehlgeschlagen. {Clean(e.Message)} ({e.GetType().Name}, 0x{e.HResult:X8})"
                : $"Operation failed. {Clean(e.Message)} ({e.GetType().Name}, 0x{e.HResult:X8})");
            return 1;
        }
        finally { Console.CancelKeyPress -= Cancel; }
    }

    private static int Execute(Command command, CancellationToken token)
    {
        using var gate = new ManualResetEventSlim(true);
        var progress = command.Quiet ? null : new ConsoleProgress();
        var paths = command.Paths.Select(Path.GetFullPath).ToArray();
        if (command.Name == "verify")
        {
            string path = paths.Single();
            if (!File.Exists(OutputNames.Resolve(path, "Integrity.json", "Integritaet.json")))
                throw new IOException(T("The selected result folder has no Integrity.json or Integritaet.json file.", "Im gewählten Ergebnisordner fehlt Integritaet.json."));
            Migration.Verify(path, progress, token);
            if (command.Json) PrintJson(new { Directory = path, ManifestChecked = true });
            else Console.WriteLine(T("Checksums and structure match the manifest. Review the report for completeness.", "Prüfsummen und Struktur gemäß Manifest geprüft. Vollständigkeit der Migration im Bericht kontrollieren."));
            return 0;
        }
        if (command.Name == "resume")
            return PrintResult(Migration.Resume(paths.Single(), progress, gate, token), command.Json);

        var analysis = Migration.Analyze(paths, progress, token);
        if (command.Name == "analyze")
        {
            if (command.Json) PrintJson(analysis);
            else
            {
                foreach (var b in analysis.Mailboxes)
                    Console.WriteLine(IsGerman
                        ? $"{Clean(b.Folder)}\t{b.Count:N0} Nachrichten\t{b.Box.Size:N0} Byte\t{Clean(b.Box.Path)}"
                        : $"{Clean(b.Folder)}\t{b.Count:N0} messages\t{b.Box.Size:N0} bytes\t{Clean(b.Box.Path)}");
                Console.WriteLine(IsGerman
                    ? $"Ordner {analysis.Mailboxes.Length:N0} • Nachrichten {analysis.Mailboxes.Sum(m => m.Count):N0}"
                    : $"Folders {analysis.Mailboxes.Length:N0} • Messages {analysis.Mailboxes.Sum(m => m.Count):N0}");
                PrintWarnings(analysis.Warnings);
            }
            return analysis.Mailboxes.Length == 0 ? 4 : analysis.Warnings.Length > 0 ? 3 : 0;
        }
        if (analysis.Mailboxes.Length == 0)
        {
            PrintWarnings(analysis.Warnings);
            throw new IOException(T("No supported folders found.", "Keine unterstützten Ordner gefunden."));
        }
        var options = command.Select(analysis);
        token.ThrowIfCancellationRequested();
        if (command.Name == "plan")
        {
            var plan = Migration.Preflight(analysis, options);
            token.ThrowIfCancellationRequested();
            if (command.Json) PrintJson(new { Options = options, Plan = plan });
            else
            {
                Console.WriteLine(IsGerman
                    ? $"Ziel {Clean(options.OutputFolder)} • Ordner {options.SelectedPaths.Length:N0}"
                    : $"Destination {Clean(options.OutputFolder)} • Folders {options.SelectedPaths.Length:N0}");
                Console.WriteLine(IsGerman
                    ? $"Geschätzter Bedarf {plan.RequiredBytes:N0} Byte • Verfügbar {plan.AvailableBytes:N0} Byte"
                    : $"Estimated space required {plan.RequiredBytes:N0} bytes • Available {plan.AvailableBytes:N0} bytes");
                Console.WriteLine(T("Estimated first parts (first and last years only when splitting by year)", "Voraussichtliche erste Teile, bei Jahresarchiven nur Eckjahre"));
                foreach (string file in plan.Files) Console.WriteLine(Clean(file));
                PrintWarnings(plan.Warnings);
            }
            return plan.Warnings.Length == 0 ? 0 : 3;
        }
        return PrintResult(Migration.Run(analysis, options, progress, gate, token), command.Json);
    }

    private static int PrintResult(JobResult job, bool json)
    {
        if (json) PrintJson(job);
        else
        {
            Console.WriteLine(IsGerman
                ? $"{job.Status} • Konvertiert {job.Converted:N0} • Davon mit Hinweisen {job.WithWarnings:N0} • Ausgeschlossen {job.Excluded:N0} • Fehler {job.Failed:N0}"
                : $"{job.Status} • Converted {job.Converted:N0} • With warnings {job.WithWarnings:N0} • Excluded {job.Excluded:N0} • Failed {job.Failed:N0}");
            Console.WriteLine(IsGerman
                ? $"Ergebnisordner {Clean(job.Directory)}"
                : $"Result folder {Clean(job.Directory)}");
            foreach (var file in job.Files) Console.WriteLine(IsGerman
                ? $"{Clean(file.Name)}\t{file.Count:N0} Nachrichten\t{file.Bytes:N0} Byte\tSHA-256 {file.Sha256}"
                : $"{Clean(file.Name)}\t{file.Count:N0} messages\t{file.Bytes:N0} bytes\tSHA-256 {file.Sha256}");
            PrintWarnings(job.Warnings);
        }
        if (job.Failed > 0 || job.Status == OutputNames.Incomplete) return 4;
        return job.Status == OutputNames.Completed && job.WithWarnings == 0 && job.Warnings.Length == 0 ? 0 : 3;
    }

    private static void PrintJson<T>(T value) => Console.WriteLine(JsonSerializer.Serialize(value, JsonSettings));
    private static readonly JsonSerializerOptions JsonSettings = new()
    {
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
    };

    private static string Clean(string text) => new(text.Where(c => !char.IsControl(c) &&
        CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.Format).ToArray());

    private static void PrintWarnings(IEnumerable<string> warnings)
    {
        foreach (var note in warnings) Console.Error.WriteLine(IsGerman
            ? $"Hinweis • {Clean(note)}"
            : $"Warning • {Clean(note)}");
    }

    private sealed class ConsoleProgress : IProgress<JobProgress>
    {
        private readonly Stopwatch timer = Stopwatch.StartNew();
        private string phase = "";

        public void Report(JobProgress value)
        {
            if (phase == value.Phase && timer.ElapsedMilliseconds < 1000) return;
            timer.Restart();
            phase = value.Phase;
            Console.Error.WriteLine(IsGerman
                ? $"{phase} {value.Done}/{value.Total} • {value.Bytes:N0} Byte • Hinweise {value.Warnings} • Fehler {value.Errors}"
                : $"{phase} {value.Done}/{value.Total} • {value.Bytes:N0} bytes • Warnings {value.Warnings} • Errors {value.Errors}");
        }
    }
}
