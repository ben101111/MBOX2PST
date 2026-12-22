using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using static MboxPst.Localization;

namespace MboxPst;

public partial class MainWindow : Window
{
    private readonly ObservableCollection<SourceEntry> sources = [];
    private readonly FrameworkElement[] pages;
    private Analysis? analysis;
    private JobOptions? options;
    private JobResult? result;
    private int page;
    private bool dark;
    private bool busy;

    private sealed record SourceEntry(string Path, string Name, string Icon);

    public MainWindow(string[] paths)
    {
        InitializeComponent();
        pages = [Sources, Folders, Options, Review, Running, Result];
        Width = Math.Min(Width, SystemParameters.WorkArea.Width);
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        SourceList.ItemsSource = sources;
        InitializeLanguage();
        ApplyTheme();
        Navigate(0);
        AddSources(paths);
    }

    private void ApplyTheme()
    {
        // WPF's built-in Fluent theme also covers keyboard focus and popups.
#pragma warning disable WPF0001
        Application.Current.ThemeMode = dark ? ThemeMode.Dark : ThemeMode.Light;
#pragma warning restore WPF0001
        void ColorPair(string key, string light, string night) =>
            Resources[key] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(dark ? night : light));
        ColorPair("CanvasBrush", "#F5F7FA", "#1C2026");
        ColorPair("Ink", "#192536", "#F0F3F8");
        ColorPair("Surface", "#FFFFFF", "#272C34");
        ColorPair("Over", "#EAF3FF", "#334155");
        ColorPair("Muted", "#536478", "#BDC8D7");
        ColorPair("Edge", "#D7DFE7", "#444F5E");
        ColorPair("Accent", "#165B9F", "#8BC8FF");
        ColorPair("Positive", "#007667", "#66DBCA");
        ColorPair("Caution", "#8F4A03", "#FFCA80");
        ColorPair("Problem", "#AA2530", "#FFA7AB");
        ThemeIcon.Text = dark ? "\uE706" : "\uE708";
        ThemeButton.ToolTip = dark ? T("Switch to light theme", "Helles Design") : T("Switch to dark theme", "Dunkles Design");
        AutomationProperties.SetName(ThemeButton, (string)ThemeButton.ToolTip);
    }

    private void ToggleTheme(object sender, RoutedEventArgs e)
    {
        dark = !dark;
        ApplyTheme();
    }

    private void StepLabels(int active)
    {
        string[] labels = IsGerman
            ? ["Quellen", "Ordner", "Ausgabe", "Vorabprüfung", "Migration", "Ergebnis"]
            : ["Sources", "Folders", "Output", "Preflight", "Migration", "Results"];
        Steps.Children.Clear();
        for (int i = 0; i < labels.Length; i++)
        {
            var color = i == active ? "Accent" : i < active ? "Positive" : "Muted";
            var number = new TextBlock
            {
                Text = i < active ? "\uE73E" : $"{i + 1}",
                FontFamily = i < active ? new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets") : FontFamily,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            number.SetResourceReference(TextBlock.ForegroundProperty, color);
            var circle = new Border
            {
                Width = 23,
                Height = 23,
                CornerRadius = new(12),
                BorderThickness = new(i == active ? 2 : 1),
                Child = number
            };
            circle.SetResourceReference(Border.BorderBrushProperty, i <= active ? color : "Edge");
            var label = new TextBlock
            {
                Text = labels[i],
                FontWeight = i == active ? FontWeights.SemiBold : FontWeights.Normal,
                Margin = new(5, 0, 11, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            label.SetResourceReference(TextBlock.ForegroundProperty, color);
            var group = new StackPanel { Orientation = Orientation.Horizontal };
            group.Children.Add(circle);
            group.Children.Add(label);
            Steps.Children.Add(group);
        }
    }

    private void Navigate(int index, int? active = null)
    {
        page = index;
        Issue.Visibility = Visibility.Collapsed;
        foreach (var panel in pages) panel.Visibility = Show(panel == pages[page]);
        StepLabels(active ?? page);
        Heading.SetResourceReference(TextBlock.ForegroundProperty, "Ink");
        (Heading.Text, Lead.Text, Next.Content) = index switch
        {
            0 => (T("Select sources", "Quellen auswählen"), T("Add Thunderbird profiles, archive folders or individual MBOX files.", "Fügen Sie Thunderbird-Profile, Archivordner oder einzelne MBOX-Dateien hinzu."), T("_Analyze", "_Analysieren")),
            1 => (T("Select folders", "Ordner auswählen"), T("Use the checkboxes to select folders and their subfolders. Select a folder name to see details.", "Kontrollkästchen ändern die Auswahl einschließlich Unterordnern. Klicken Sie für Details auf einen Ordnernamen."), T("_Next", "_Weiter")),
            2 => (T("Configure output", "Ausgabe konfigurieren"), T("Choose a local NTFS folder outside the sources. A preflight check runs before any messages are written.", "Wählen Sie einen lokalen NTFS-Ordner außerhalb der Quellen. Vor dem Schreiben folgt eine Vorabprüfung."), T("Run _preflight", "_Vorabprüfung")),
            3 => (T("Preflight", "Vorabprüfung"), T("Technical checks passed. Review your selection and any warnings before you start.", "Die technischen Voraussetzungen sind erfüllt. Prüfen Sie die Auswahl und alle Hinweise vor dem Start."), T("_Start migration", "Migration _starten")),
            4 => (T("Migration in progress", "Migration läuft"), T("Files will be available after verification. Keep the sources and destination connected.", "Die Ausgabe wird nach der Prüfung freigegeben. Lassen Sie die Quellen und das Ziel verbunden."), T("_Pause", "_Pausieren")),
            _ => (T("Results", "Ergebnis"), T("Review the migration report before using the exported files.", "Prüfen Sie den Migrationsbericht vor der weiteren Verwendung."), T("_New job", "_Neuer Auftrag"))
        };
        Resume.Visibility = Show(index == 0);
        CheckPrevious.Visibility = Show(index == 0);
        Back.Visibility = Show(index is 1 or 2 or 3);
        Cancel.Visibility = Show(index == 4);
        Next.Visibility = Visibility.Visible;
        Next.IsEnabled = index switch { 0 => sources.Count != 0, 1 => Chosen().Any(), _ => true };
    }

    private static Visibility Show(bool visible) => visible ? Visibility.Visible : Visibility.Collapsed;
    private static string Number(long n, string one, string many) => $"{n:N0} {(n == 1 ? one : many)}";
    private static string Messages(long n) => IsGerman ? Number(n, "Nachricht", "Nachrichten") : Number(n, "message", "messages");
    private static string Size(long bytes)
    {
        string[] units = ["B", "KiB", "MiB", "GiB", "TiB"];
        int unit = 0;
        double amount = bytes;
        while (amount >= 1024 && unit < units.Length - 1) { amount /= 1024; unit++; }
        return $"{amount:N1} {units[unit]}";
    }

    private void Alert(string text, string color = "Problem")
    {
        IssueText.Text = text;
        IssueText.ToolTip = null;
        IssueText.SetResourceReference(TextBlock.ForegroundProperty, color);
        Issue.SetResourceReference(Border.BorderBrushProperty, color);
        Issue.Visibility = Visibility.Visible;
    }

    private void HideIssue(object sender, RoutedEventArgs e) => Issue.Visibility = Visibility.Collapsed;

    private void ClosingApp(object? sender, CancelEventArgs e)
    {
        if (!busy) return;
        e.Cancel = true;
        Alert(T("Cancel the current operation or wait for it to finish before closing.", "Bitte den aktuellen Vorgang erst abbrechen oder abschließen lassen."), "Caution");
    }

    private void KeyPressed(object sender, KeyEventArgs e)
    {
        if (busy) return;
        if (e.Key == Key.Delete && page == 0 && SourceList.IsKeyboardFocusWithin)
            RemoveSources(sender, e);
        else if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.O && page == 0)
            ChooseFiles(sender, e);
        else if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.F && page == 1)
            Search.Focus();
        else return;
        e.Handled = true;
    }

    private void AddSources(IEnumerable<string> paths)
    {
        foreach (string input in paths)
        {
            try
            {
                string path = Path.TrimEndingDirectorySeparator(Path.GetFullPath(input));
                if (sources.Any(x => StringComparer.OrdinalIgnoreCase.Equals(x.Path, path))) continue;
                string leaf = Path.GetFileName(path);
                // Do no network I/O here. Discovery validates all paths on a worker.
                sources.Add(new(path, leaf.Length > 0 ? leaf : path, "\uE8B7"));
            }
            catch (Exception ex) when (ex is IOException or ArgumentException or NotSupportedException)
            {
                Alert(T("Invalid source path. ", "Ungültiger Quellpfad. ") + ex.Message);
            }
        }
        DropPrompt.Visibility = Show(sources.Count == 0);
        Next.IsEnabled = sources.Count > 0;
    }

    private void SourceSelected(object sender, SelectionChangedEventArgs e) =>
        Remove.IsEnabled = SourceList.SelectedItems.Count != 0;

    private void RemoveSources(object sender, RoutedEventArgs e)
    {
        foreach (var item in SourceList.SelectedItems.Cast<SourceEntry>().ToArray()) sources.Remove(item);
        AddSources([]);
    }

    private void Dragging(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private void Dropped(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is string[] paths) AddSources(paths);
        e.Handled = true;
    }

    private void ChooseFolder(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = T("Select profile or archive folders", "Profil- oder Archivordner auswählen"), Multiselect = true };
        if (dialog.ShowDialog(this) == true) AddSources(dialog.FolderNames);
    }

    private void ChooseFiles(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = T("Select MBOX files", "MBOX-Dateien auswählen"),
            Multiselect = true,
            Filter = T("All files (*.*)|*.*|MBOX (*.mbox;*.mbx)|*.mbox;*.mbx", "Alle Dateien (*.*)|*.*|MBOX (*.mbox;*.mbx)|*.mbox;*.mbx")
        };
        if (dialog.ShowDialog(this) == true) AddSources(dialog.FileNames);
    }

    private async void FindProfiles(object sender, RoutedEventArgs e)
    {
        Find.IsEnabled = false;
        KeepLanguage();
        try
        {
            var profiles = await Task.Run(ArchiveDiscovery.FindProfiles);
            if (page != 0 || !IsVisible) return;
            if (profiles.Count == 0)
            {
                Alert(T("No local Thunderbird profiles found. Select a profile folder manually.", "Keine lokalen Thunderbird-Profile gefunden. Wählen Sie den Profilordner manuell aus."), "Caution");
                return;
            }
            var menu = new ContextMenu { PlacementTarget = Find, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
            foreach (var path in profiles)
            {
                var item = new MenuItem { Header = new TextBlock { Text = path } };
                item.Click += (_, _) => AddSources([path]);
                menu.Items.Add(item);
            }
            menu.IsOpen = true;
        }
        catch (Exception ex) { Alert(T("Profile search failed. ", "Profilsuche fehlgeschlagen. ") + ex.Message); }
        finally { Find.IsEnabled = true; UnlockLanguage(); }
    }

    private void ChooseTarget(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = T("Select a local destination folder", "Lokalen Zielordner auswählen") };
        if (dialog.ShowDialog(this) == true) Target.Text = dialog.FolderName;
    }

    private void GoBack(object sender, RoutedEventArgs e) => Navigate(page - 1);

    private async void GoNext(object sender, RoutedEventArgs e)
    {
        switch (page)
        {
            case 0:
                string[] paths = sources.Select(x => x.Path).ToArray();
                await Work(T("Analyzing sources", "Quellen analysieren"), 0, false,
                    (progress, _, token) => Migration.Analyze(paths, progress, token), LoadAnalysis);
                break;
            case 1:
                Navigate(2);
                break;
            case 2:
                try { options = BuildOptions(); }
                catch (Exception ex) { Alert(ex.Message); return; }
                await RunPreflight();
                break;
            case 3:
                await Work(T("Migration in progress", "Migration läuft"), 4, true,
                    (progress, gate, token) => Migration.Run(analysis!, options!, progress, gate, token), ShowResult);
                break;
            case 4:
                TogglePause();
                break;
            case 5:
                Application.Current.MainWindow = new MainWindow([]) { dark = dark, Width = Width, Height = Height };
                ((MainWindow)Application.Current.MainWindow).ApplyTheme();
                Application.Current.MainWindow.Show();
                Close();
                break;
        }
    }

    private JobOptions BuildOptions()
    {
        static DateTime? ReadDate(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return null;
            if (!DateTime.TryParseExact(input.Trim(), T("yyyy-MM-dd", "d.M.yyyy"), CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                throw new FormatException(T("Enter a valid date in YYYY-MM-DD format.", "Bitte ein gültiges Datum im Format TT.MM.JJJJ eingeben."));
            return DateTime.SpecifyKind(date, DateTimeKind.Utc);
        }
        if (!int.TryParse(Limit.Text, out int limit) || limit is < 1 or > 2048)
            throw new FormatException(T("Enter a whole number from 1 to 2048 MiB for the target size.", "Zielgröße als ganze Zahl zwischen 1 und 2048 MiB angeben."));
        if (!Path.IsPathFullyQualified(Target.Text.Trim()))
            throw new FormatException(T("Enter the full path to the destination folder.", "Bitte den vollständigen Pfad zum Zielordner angeben."));
        if (Archive.IsChecked == true && string.IsNullOrWhiteSpace(TargetMailbox.Text))
            throw new FormatException(T("Enter the email address for the archive mailbox.", "Für das Archivpostfach die E-Mail-Adresse angeben."));
        return new()
        {
            SelectedPaths = Chosen().Select(x => x.Box.Path).ToArray(),
            OutputFolder = Target.Text.Trim(),
            BaseName = BaseName.Text.Trim(),
            Split = (SplitMode)Split.SelectedIndex,
            MaxMiB = limit,
            Verification = (CheckLevel)Checks.SelectedIndex,
            MapStandardFolders = Map.IsChecked == true,
            Deduplicate = Dedupe.IsChecked == true,
            RecoverDeleted = Deleted.IsChecked == true,
            SaveErrors = Recover.IsChecked == true,
            From = ReadDate(From.Text),
            To = ReadDate(To.Text),
            Customer = Customer.Text.Trim(),
            Project = Project.Text.Trim(),
            Technician = Technician.Text.Trim(),
            TargetMailbox = TargetMailbox.Text.Trim(),
            TargetArchive = Archive.IsChecked == true
        };
    }

    private void ShowPlan(Plan plan)
    {
        Navigate(3);
        var selected = Chosen().ToArray();
        var o = options!;
        PlanText.Text = $"{o.OutputFolder}\n{Number(selected.Length, T("folder", "Ordner"), T("folders", "Ordner"))}   ·   {Messages(selected.Sum(x => x.Count))} {T("before filtering", "vor Filtern")}   ·   {Size(selected.Sum(x => x.Box.Size))}\n" +
            $"{T("Estimated space required", "Geschätzter Platzbedarf")} {Size(plan.RequiredBytes)}   ·   {T("Available", "Verfügbar")} {Size(plan.AvailableBytes)}\n" +
            $"{Choice(Split)}   ·   {T("Target size", "Zielgröße")} {o.MaxMiB:N0} MiB   ·   {Choice(Checks)}\n" +
            T("The preview shows the first part for each group. Yearly archives show the first and last years only. More parts may be created.", "Gezeigt wird jeweils der erste Teil, bei Jahresarchiven die Eckjahre. Weitere Teile sind möglich.");
        var warnings = plan.Warnings.ToList();
        if (o.Deduplicate) warnings.Add(T("Byte-identical MIME duplicates within the same mailbox will be excluded.", "Bytegleiche MIME-Nachrichten innerhalb derselben Mailbox werden ausgeschlossen."));
        if (o.From != null || o.To != null)
            warnings.Add($"{T("UTC date range", "Zeitraum in UTC")}   {(o.From == null ? T("Start", "Anfang") : DateLabel(o.From))} {T("to", "bis")} {(o.To == null ? T("end", "Ende") : DateLabel(o.To))}.");
        if (o.SaveErrors) warnings.Add(T("Raw data from messages with errors will be saved and may contain deleted content.", "Rohdaten fehlerhafter Nachrichten werden gesichert und können gelöschte Inhalte enthalten."));
        PlanWarnings.Text = string.Join("\n", warnings);
        PlanWarnings.Visibility = Show(warnings.Count != 0);
        FileList.Text = string.Join("\n", plan.Files);
    }

    private async void ResumeJob(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Title = T("Select your job file", "Eigene Auftragsdatei auswählen"), Filter = T("MBOX2PST job", "MBOX2PST-Auftrag") + "|Job.json;Auftrag.json" };
        if (dialog.ShowDialog(this) != true) return;
        if (MessageBox.Show(this, T($"Only resume your own trusted jobs. Saved sources and settings will be reused.\n\n{dialog.FileName}\n\nResume this job?", $"Nur eigene, vertraute Aufträge fortsetzen. Die gespeicherten Quellen und Einstellungen werden erneut verwendet.\n\n{dialog.FileName}\n\nFortsetzen?"),
            T("Resume job", "Auftrag fortsetzen"), MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        var path = dialog.FileName;
        options = null;
        await Work(T("Resume job", "Auftrag fortsetzen"), 4, true, (p, g, t) => Migration.Resume(path, p, g, t), ShowResult);
    }

    private void ShowResult(JobResult job)
    {
        if (result != job)
        {
            resultLanguage = LanguageCode;
            hasWarnings = job.Status == OutputNames.WithWarnings;
            incomplete = job.Failed > 0 || (!hasWarnings && job.Status != OutputNames.Completed);
        }
        result = job;
        Navigate(5);
        Heading.Text = incomplete ? OutputNames.Incomplete : hasWarnings ? OutputNames.WithWarnings : OutputNames.Completed;
        Heading.SetResourceReference(TextBlock.ForegroundProperty, incomplete ? "Problem" : hasWarnings ? "Caution" : "Positive");
        if (incomplete)
            Lead.Text = T("Migration is incomplete. Check the errors in the report and keep all source data.", "Keine vollständige Migration. Prüfen Sie die Fehler im Bericht und bewahren Sie alle Quellen auf.");
        if (recheckFailed)
        {
            Heading.Text = T("Verification failed", "Erneute Prüfung fehlgeschlagen");
            Heading.SetResourceReference(TextBlock.ForegroundProperty, "Problem");
            Lead.Text = T("The figures below reflect the original migration. Investigate before using these files.",
                "Die angezeigte Bilanz stammt aus der ursprünglichen Migration. Ausgabe vor Verwendung klären.");
        }
        Outcome.Text = IsGerman
            ? $"Konvertiert {job.Converted:N0}   ·   Davon mit Hinweisen {job.WithWarnings:N0}   ·   Ausgeschlossen {job.Excluded:N0}   ·   Fehler {job.Failed:N0}"
            : $"Converted {job.Converted:N0}   ·   With warnings {job.WithWarnings:N0}   ·   Excluded {job.Excluded:N0}   ·   Errors {job.Failed:N0}";
        string duration = job.Elapsed.TotalSeconds < 60 ? $"{job.Elapsed.TotalSeconds:N2} {T("seconds", "Sekunden")}" : Duration(job.Elapsed);
        string test = options == null ? T("See report for verification level", "Prüfstufe siehe Bericht") : Choice(Checks);
        Destination.Text = $"{Number(job.Files.Length, T("PST file", "PST-Datei"), T("PST files", "PST-Dateien"))}   ·   {Size(job.Files.Sum(x => x.Bytes))}   ·   {T("Duration", "Dauer")} {duration}\n" +
            (job.Files.Length == 0 || recheckFailed ? "" : $"{T("Reopened and verified", "Erneut geöffnet und geprüft")}   ·   {test}\n") + job.Directory;
        CreatedFiles.ItemsSource = job.Files.Select(x => new
        {
            x.Name,
            Size = $"{Messages(x.Count)}   ·   {Size(x.Bytes)}",
            Hash = $"SHA-256  {x.Sha256}"
        });
        FinalWarnings.Text = HistoricalNotes(resultLanguage) + string.Join("\n", job.Warnings.Take(80)) +
            (job.Warnings.Length > 80 ? T("\nSee the report for additional warnings.", "\nWeitere Hinweise stehen im Bericht.") : "");
        FinalWarnings.Visibility = Show(job.Warnings.Length > 0);
    }

    private async void CheckOutput(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = T("Select a trusted results folder containing the integrity manifest", "Vertrauten Ergebnisordner mit Integritätsmanifest auswählen") };
        if (dialog.ShowDialog(this) != true) return;
        string directory = dialog.FolderName;
        await Work(T("Verifying output", "Ausgabe erneut prüfen"), 0, false, (p, _, t) =>
        {
            Migration.Verify(directory, p, t);
            return true;
        }, _ =>
        {
            Navigate(0);
            Alert(T("File hashes and structure match the manifest. Check the original report for completeness.", "Prüfsummen und Struktur gemäß Manifest geprüft. Für die Vollständigkeit den ursprünglichen Bericht lesen.") + "\n" + directory, "Positive");
        });
    }

    private async void Verify(object sender, RoutedEventArgs e)
    {
        await Work(T("Verifying output", "Ausgabe erneut prüfen"), 5, false, (p, _, t) =>
        {
            Migration.Verify(result!.Directory, p, t);
            return true;
        }, _ =>
        {
            recheckFailed = false;
            ShowResult(result!);
            Alert(T("Output passed verification. The original migration result is unchanged.", "Die erneute Prüfung der Ausgabe wurde bestanden. Das ursprüngliche Migrationsergebnis bleibt unverändert."), "Positive");
        });
    }

    private void OpenOutput(object sender, RoutedEventArgs e) => Launch(result!.Directory);
    private void OpenReport(object sender, RoutedEventArgs e) => Launch(Path.Combine(result!.Directory,
        resultLanguage == "de" ? "Bericht.html" : "Report.html"));

    private void Launch(string path)
    {
        try
        {
            if (File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint))
                throw new IOException(T("Cannot open links or junctions.", "Keine Verknüpfungen öffnen."));
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (Exception e) { Alert(T("Could not open the file or folder. ", "Öffnen fehlgeschlagen. ") + e.Message); }
    }
}
