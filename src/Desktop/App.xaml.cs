using System.IO;
using System.Windows;
using static MboxPst.Localization;

namespace MboxPst;

public partial class App : Application
{
    // Tests supply a private path so they never replace the operator's preference.
    public string PreferenceFile { get; init; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MBOX2PST", "language.txt");

    protected override void OnStartup(StartupEventArgs e)
    {
        ApplyLanguage(ReadLanguage());
        base.OnStartup(e);
        new MainWindow(e.Args).Show();
    }

    public string ReadLanguage()
    {
        try
        {
            using var file = File.OpenRead(PreferenceFile);
            if (file.Length > 32) return "en";
            using var reader = new StreamReader(file);
            return reader.ReadToEnd().Trim() == "de" ? "de" : "en";
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return "en"; }
    }

    internal void RememberLanguage()
    {
        string directory = Path.GetDirectoryName(PreferenceFile)!;
        Directory.CreateDirectory(directory);
        string temporary = Path.Combine(directory, $"{Guid.NewGuid():N}.tmp");
        try
        {
            File.WriteAllText(temporary, LanguageCode);
            File.Move(temporary, PreferenceFile, overwrite: true);
        }
        finally { File.Delete(temporary); }
    }

    internal void ApplyLanguage(string language)
    {
        SetLanguage(language);
        // DynamicResource keeps the visual tree, selection and bound data intact.
        Resources["UI.WindowTitle"] = T("MBOX2PST   ·   Convert Thunderbird archives", "MBOX2PST   ·   Thunderbird-Archive konvertieren");
        Resources["UI.Dismiss"] = T("Dismiss", "Schließen");
        Resources["UI.FindHint"] = T("List local Thunderbird profiles", "Lokale Thunderbird-Profile auflisten");
        Resources["UI.FindLabel"] = T("Find _profiles", "_Profile suchen");
        Resources["UI.AddFolderHint"] = T("Select a Thunderbird profile or archive folder", "Profilordner oder Archivordner auswählen");
        Resources["UI.AddFolderLabel"] = T("Add _folder", "_Ordner hinzufügen");
        Resources["UI.AddFilesHint"] = T("Select one or more MBOX files (Ctrl+O)", "Eine oder mehrere MBOX-Dateien auswählen (Strg+O)");
        Resources["UI.AddFilesLabel"] = T("Add f_iles", "_Dateien hinzufügen");
        Resources["UI.RemoveHint"] = T("Remove from this job (Delete)", "Aus der Auftragsliste entfernen (Entf)");
        Resources["UI.RemoveLabel"] = T("_Remove", "_Entfernen");
        Resources["UI.SelectedSources"] = T("Selected sources", "Gewählte Quellen");
        Resources["UI.RemoveFromList"] = T("Remove from list", "Aus Liste entfernen");
        Resources["UI.DropPrompt"] = T("Drop files or folders here", "Dateien oder Ordner hier ablegen");
        Resources["UI.DropHint"] = T("MBOX files without an extension are supported", "Auch MBOX-Dateien ohne Dateiendung");
        Resources["UI.SourceAdvice"] = T("Download all IMAP folders, close Thunderbird and use a copy of the profile if possible. MBOX2PST reads local data only and cannot detect messages missing from the local copy.", "IMAP-Ordner vollständig herunterladen, Thunderbird schließen und möglichst eine Profilkopie verwenden. MBOX2PST liest die Quellen nur lokal und kann fehlende Servernachrichten nicht erkennen.");
        Resources["UI.None"] = T("None", "Keine");
        Resources["UI.ClearSelection"] = T("Clear selection", "Auswahl aufheben");
        Resources["UI.All"] = T("All", "Alle");
        Resources["UI.SelectAll"] = T("Select all folders", "Alle Ordner auswählen");
        Resources["UI.SearchShortcut"] = T("Search by folder path (Ctrl+F)", "Nach Ordnerpfad suchen (Strg+F)");
        Resources["UI.SearchFolders"] = T("Search folders", "Ordner suchen");
        Resources["UI.FolderSelection"] = T("Folder selection", "Ordnerauswahl");
        Resources["UI.ShowMetadata"] = T("Show metadata", "Metadaten anzeigen");
        Resources["UI.PreviewHint"] = T("Preview up to ten messages without loading bodies or images", "Bis zu zehn Nachrichten, ohne Inhalte oder Bilder");
        Resources["UI.PstFiles"] = T("PST files", "PST-Dateien");
        Resources["UI.Target"] = T("Destination folder", "Zielordner");
        Resources["UI.Browse"] = T("Browse…", "Auswählen…");
        Resources["UI.SeparateFolder"] = T("A new subfolder will be created for this job.", "Für diesen Auftrag entsteht ein eigener Unterordner.");
        Resources["UI.FileStem"] = T("File name without extension", "Dateiname ohne Endung");
        Resources["UI.FileName"] = T("File name", "Dateiname");
        Resources["UI.Split"] = T("Split output", "Aufteilung");
        Resources["UI.Together"] = T("Combined archive", "Gemeinsames Archiv");
        Resources["UI.Account"] = T("By account", "Pro Konto");
        Resources["UI.SourceArchive"] = T("By source archive", "Pro Quellarchiv");
        Resources["UI.TopFolder"] = T("By top-level folder", "Pro Hauptordner");
        Resources["UI.CalendarYear"] = T("By calendar year", "Pro Kalenderjahr");
        Resources["UI.PartSize"] = T("Target size per part in MiB (1 to 2048)", "Zielgröße je Teil in MiB (1 bis 2048)");
        Resources["UI.MiB"] = T("Target size in MiB", "Zielgröße in MiB");
        Resources["UI.AfterWriting"] = T("Verification after writing", "Prüfung nach dem Schreiben");
        Resources["UI.Verification"] = T("Verification", "Verifikation");
        Resources["UI.Structure"] = T("Structure only", "Nur Struktur");
        Resources["UI.Metadata"] = T("Structure and metadata", "Struktur und Metadaten");
        Resources["UI.Full"] = T("Full check with text, HTML and attachments", "Vollständig mit Text, HTML und Anhängen");
        Resources["UI.ExternalChecks"] = T("Check imports and message display in Outlook separately.", "Importe und die Darstellung in Outlook sind separat zu prüfen.");
        Resources["UI.MessageSelection"] = T("Message selection", "Nachrichtenauswahl");
        Resources["UI.DateRange"] = T("Date range in UTC (optional, YYYY-MM-DD)", "Zeitraum in UTC (optional, TT.MM.JJJJ)");
        Resources["UI.From"] = T("From", "Von");
        Resources["UI.FromHint"] = T("Include this date and all later dates", "Ab diesem Tag");
        Resources["UI.RangeTo"] = T("to", "bis");
        Resources["UI.To"] = T("To", "Bis");
        Resources["UI.ToHint"] = T("Include this date and all earlier dates", "Bis einschließlich diesem Tag");
        Resources["UI.MapHint"] = T("Use German names for the Inbox, Sent, Drafts, Trash and Junk folders under each account.", "Inbox, Sent, Drafts, Trash und Junk unter dem Konto erhalten deutsche Ordnernamen.");
        Resources["UI.Map"] = T("Use German names for standard folders", "Standardordner deutsch benennen");
        Resources["UI.Dedupe"] = T("Exclude duplicates", "Dubletten ausschließen");
        Resources["UI.DedupeHint"] = T("Only byte-identical MIME messages within the same mailbox", "Nur bytegleiche MIME-Nachrichten innerhalb derselben Mailbox");
        Resources["UI.Deleted"] = T("Recover deleted messages separately", "Intern gelöschte E-Mails separat retten");
        Resources["UI.Recover"] = T("Save raw data for messages with errors", "Fehlerhafte Nachrichten als Rohdaten sichern");
        Resources["UI.RecoverHint"] = T("These files may include deleted content.", "Kann auch gelöschte Inhalte enthalten.");
        Resources["UI.CustomizeReport"] = T("Customize report", "Bericht personalisieren");
        Resources["UI.Customer"] = T("Customer", "Kunde");
        Resources["UI.Project"] = T("Project number", "Projektnummer");
        Resources["UI.Technician"] = T("Technician", "Techniker");
        Resources["UI.PrepareM365"] = T("Prepare for Microsoft 365", "Microsoft 365 vorbereiten");
        Resources["UI.MappingHint"] = T("Enter a destination mailbox to create a local mapping file. No data will be uploaded.", "Für eine lokale Zuordnungstabelle ein Zielpostfach angeben. Es findet kein Upload statt.");
        Resources["UI.TargetAddress"] = T("Destination mailbox email address", "E-Mail-Adresse des Zielpostfachs");
        Resources["UI.TargetMailbox"] = T("Destination mailbox", "Zielpostfach");
        Resources["UI.Archive"] = T("Use archive mailbox", "Archivpostfach verwenden");
        Resources["UI.ExpectedOutput"] = T("Expected output", "Voraussichtliche Ausgabe");
        Resources["UI.Progress"] = T("Processing progress", "Verarbeitungsfortschritt");
        Resources["UI.OpenDestination"] = T("Open destination", "Zielordner öffnen");
        Resources["UI.ViewReport"] = T("View report", "Bericht anzeigen");
        Resources["UI.Recheck"] = T("Verify again", "Erneut prüfen");
        Resources["UI.CheckPrevious"] = T("Verify output…", "Ausgabe prüfen…");
        Resources["UI.CheckHint"] = T("Check the hashes and structure of a previous export", "Prüfsummen und Struktur einer früheren Ausgabe kontrollieren");
        Resources["UI.Resume"] = T("Resume job…", "Auftrag fortsetzen…");
        Resources["UI.Back"] = T("_Back", "_Zurück");
        Resources["UI.Cancel"] = T("_Cancel", "_Abbrechen");
        var version = typeof(App).Assembly.GetName().Version!.ToString(3);
        Resources["UI.Footnote"] = T($"Development build {version}   ·   Outlook testing pending", $"Entwicklungsversion {version}   ·   Outlook-Test ausstehend");
        Resources["UI.Language"] = T("Language", "Sprache");
        Resources["UI.FindName"] = T("Find profiles", "Profile suchen");
        Resources["UI.AddFolderName"] = T("Add folder", "Ordner hinzufügen");
        Resources["UI.AddFilesName"] = T("Add files", "Dateien hinzufügen");
        Resources["UI.RemoveName"] = T("Remove", "Entfernen");
    }
}
