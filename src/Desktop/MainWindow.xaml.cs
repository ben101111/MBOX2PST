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
        ThemeButton.ToolTip = dark ? "Helles Design" : "Dunkles Design";
        AutomationProperties.SetName(ThemeButton, (string)ThemeButton.ToolTip);
    }

    private void ToggleTheme(object sender, RoutedEventArgs e)
    {
        dark = !dark;
        ApplyTheme();
    }

    private void StepLabels(int active)
    {
        string[] labels = ["Quellen", "Ordner", "Ausgabe", "Vorabprüfung", "Migration", "Ergebnis"];
        Steps.Children.Clear();
        for (int i = 0; i < labels.Length; i++)
        {
            var color = i == active ? "Accent" : i < active ? "Positive" : "Muted";
            var number = new TextBlock
            {
                Text = i < active ? "\uE73E" : $"{i + 1}",
                FontFamily = i < active ? new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets") : FontFamily,
                FontSize = 12, FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center
            };
            number.SetResourceReference(TextBlock.ForegroundProperty, color);
            var circle = new Border
            {
                Width = 23, Height = 23, CornerRadius = new(12), BorderThickness = new(i == active ? 2 : 1),
                Child = number
            };
            circle.SetResourceReference(Border.BorderBrushProperty, i <= active ? color : "Edge");
            Steps.Children.Add(circle);
            var label = new TextBlock
            {
                Text = labels[i], FontWeight = i == active ? FontWeights.SemiBold : FontWeights.Normal,
                Margin = new(6, 0, 15, 0), VerticalAlignment = VerticalAlignment.Center
            };
            label.SetResourceReference(TextBlock.ForegroundProperty, color);
            Steps.Children.Add(label);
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
            0 => ("Quellen auswählen", "Fügen Sie Thunderbird-Profile, Archivordner oder einzelne MBOX-Dateien hinzu.", "_Analysieren"),
            1 => ("Ordner auswählen", "Kontrollkästchen ändern die Auswahl einschließlich Unterordnern. Klicken Sie für Details auf einen Ordnernamen.", "_Weiter"),
            2 => ("Ausgabe konfigurieren", "Wählen Sie einen lokalen NTFS-Ordner außerhalb der Quellen. Vor dem Schreiben folgt eine Vorabprüfung.", "_Vorabprüfung"),
            3 => ("Vorabprüfung", "Die technischen Voraussetzungen sind erfüllt. Prüfen Sie die Auswahl und alle Hinweise vor dem Start.", "Migration _starten"),
            4 => ("Migration läuft", "Die Ausgabe wird nach der Prüfung freigegeben. Lassen Sie die Quellen und das Ziel verbunden.", "_Pausieren"),
            _ => ("Ergebnis", "Prüfen Sie den Migrationsbericht vor der weiteren Verwendung.", "_Neuer Auftrag")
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
    private static string Messages(long n) => Number(n, "Nachricht", "Nachrichten");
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
        Alert("Bitte den aktuellen Vorgang erst abbrechen oder abschließen lassen.", "Caution");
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
                Alert($"Ungültiger Quellpfad. {ex.Message}");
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
        var dialog = new OpenFolderDialog { Title = "Profil- oder Archivordner auswählen", Multiselect = true };
        if (dialog.ShowDialog(this) == true) AddSources(dialog.FolderNames);
    }

    private void ChooseFiles(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "MBOX-Dateien auswählen", Multiselect = true,
            Filter = "Alle Dateien (*.*)|*.*|MBOX (*.mbox;*.mbx)|*.mbox;*.mbx"
        };
        if (dialog.ShowDialog(this) == true) AddSources(dialog.FileNames);
    }

    private async void FindProfiles(object sender, RoutedEventArgs e)
    {
        Find.IsEnabled = false;
        try
        {
            var profiles = await Task.Run(ArchiveDiscovery.FindProfiles);
            if (page != 0 || !IsVisible) return;
            if (profiles.Count == 0)
            {
                Alert("Keine lokalen Thunderbird-Profile gefunden. Wählen Sie den Profilordner manuell aus.", "Caution");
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
        catch (Exception ex) { Alert($"Profilsuche fehlgeschlagen. {ex.Message}"); }
        finally { Find.IsEnabled = true; }
    }

    private void ChooseTarget(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "Lokalen Zielordner auswählen" };
        if (dialog.ShowDialog(this) == true) Target.Text = dialog.FolderName;
    }

    private void GoBack(object sender, RoutedEventArgs e) => Navigate(page - 1);

    private async void GoNext(object sender, RoutedEventArgs e)
    {
        switch (page)
        {
            case 0:
                string[] paths = sources.Select(x => x.Path).ToArray();
                await Work("Quellen analysieren", 0, false,
                    (progress, _, token) => Migration.Analyze(paths, progress, token), LoadAnalysis);
                break;
            case 1:
                Navigate(2);
                break;
            case 2:
                try { options = BuildOptions(); }
                catch (Exception ex) { Alert(ex.Message); return; }
                await Work("Voraussetzungen prüfen", 3, false,
                    (_, _, _) => Migration.Preflight(analysis!, options), ShowPlan, canCancel: false);
                break;
            case 3:
                await Work("Migration läuft", 4, true,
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
            if (!DateTime.TryParseExact(input.Trim(), "d.M.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                throw new FormatException("Bitte ein gültiges Datum im Format TT.MM.JJJJ eingeben.");
            return DateTime.SpecifyKind(date, DateTimeKind.Utc);
        }
        if (!int.TryParse(Limit.Text, out int limit) || limit is < 1 or > 2048)
            throw new FormatException("Zielgröße als ganze Zahl zwischen 1 und 2048 MiB angeben.");
        if (!Path.IsPathFullyQualified(Target.Text.Trim()))
            throw new FormatException("Bitte den vollständigen Pfad zum Zielordner angeben.");
        if (Archive.IsChecked == true && string.IsNullOrWhiteSpace(TargetMailbox.Text))
            throw new FormatException("Für das Archivpostfach die E-Mail-Adresse angeben.");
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
        PlanText.Text = $"{o.OutputFolder}\n{selected.Length:N0} Ordner   ·   {Messages(selected.Sum(x => x.Count))} vor Filtern   ·   {Size(selected.Sum(x => x.Box.Size))}\n" +
            $"Geschätzter Platzbedarf {Size(plan.RequiredBytes)}   ·   Verfügbar {Size(plan.AvailableBytes)}\n" +
            $"{Split.Text}   ·   Zielgröße {o.MaxMiB:N0} MiB   ·   {Checks.Text}\n" +
            "Gezeigt wird jeweils der erste Teil, bei Jahresarchiven die Eckjahre. Weitere Teile sind möglich.";
        var warnings = plan.Warnings.ToList();
        if (o.Deduplicate) warnings.Add("Bytegleiche MIME-Nachrichten innerhalb derselben Mailbox werden ausgeschlossen.");
        if (o.From != null || o.To != null) warnings.Add($"Zeitraum in UTC begrenzt auf {o.From?.ToString("d") ?? "Anfang"} bis {o.To?.ToString("d") ?? "Ende"}.");
        if (o.SaveErrors) warnings.Add("Rohdaten fehlerhafter Nachrichten werden gesichert und können gelöschte Inhalte enthalten.");
        PlanWarnings.Text = string.Join("\n", warnings);
        PlanWarnings.Visibility = Show(warnings.Count != 0);
        FileList.Text = string.Join("\n", plan.Files);
    }

    private async void ResumeJob(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Title = "Eigene Auftragsdatei auswählen", Filter = "MBOX2PST-Auftrag|Auftrag.json" };
        if (dialog.ShowDialog(this) != true) return;
        if (MessageBox.Show(this, $"Nur eigene, vertraute Aufträge fortsetzen. Die gespeicherten Quellen und Einstellungen werden erneut verwendet.\n\n{dialog.FileName}\n\nFortsetzen?",
            "Auftrag fortsetzen", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        var path = dialog.FileName;
        options = null;
        await Work("Auftrag fortsetzen", 4, true, (p, g, t) => Migration.Resume(path, p, g, t), ShowResult);
    }

    private void ShowResult(JobResult job)
    {
        result = job;
        Navigate(5);
        Heading.Text = job.Status;
        Heading.SetResourceReference(TextBlock.ForegroundProperty, job.Status switch
        {
            "Abgeschlossen" => "Positive", "Mit Warnungen" => "Caution", _ => "Problem"
        });
        if (job.Failed > 0 || job.Status == "Unvollständig")
            Lead.Text = "Keine vollständige Migration. Prüfen Sie die Fehler im Bericht und bewahren Sie alle Quellen auf.";
        Outcome.Text = $"Konvertiert {job.Converted:N0}   ·   Davon mit Hinweisen {job.WithWarnings:N0}   ·   Ausgeschlossen {job.Excluded:N0}   ·   Fehler {job.Failed:N0}";
        string duration = job.Elapsed.TotalSeconds < 60 ? $"{job.Elapsed.TotalSeconds:N2} Sekunden" : Duration(job.Elapsed);
        string test = options == null ? "Prüfstufe siehe Bericht" : Checks.Text;
        Destination.Text = $"{Number(job.Files.Length, "PST-Datei", "PST-Dateien")}   ·   {Size(job.Files.Sum(x => x.Bytes))}   ·   Dauer {duration}\n" +
            (job.Files.Length == 0 ? "" : $"Erneut geöffnet und geprüft   ·   {test}\n") + job.Directory;
        CreatedFiles.ItemsSource = job.Files.Select(x => new
        {
            x.Name, Size = $"{Messages(x.Count)}   ·   {Size(x.Bytes)}", Hash = $"SHA-256  {x.Sha256}"
        });
        FinalWarnings.Text = string.Join("\n", job.Warnings.Take(80)) +
            (job.Warnings.Length > 80 ? "\nWeitere Hinweise stehen im Bericht." : "");
        FinalWarnings.Visibility = Show(job.Warnings.Length > 0);
    }

    private async void CheckOutput(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "Vertrauten Ergebnisordner mit Integritaet.json auswählen" };
        if (dialog.ShowDialog(this) != true) return;
        string directory = dialog.FolderName;
        await Work("Ausgabe erneut prüfen", 0, false, (p, _, t) =>
        {
            Migration.Verify(directory, p, t);
            return true;
        }, _ =>
        {
            Navigate(0);
            Alert($"Prüfsummen und Struktur gemäß Manifest geprüft. Für die Vollständigkeit den ursprünglichen Bericht lesen.\n{directory}", "Positive");
        });
    }

    private async void Verify(object sender, RoutedEventArgs e)
    {
        await Work("Ausgabe erneut prüfen", 5, false, (p, _, t) =>
        {
            Migration.Verify(result!.Directory, p, t);
            return true;
        }, _ =>
        {
            ShowResult(result!);
            Alert("Die erneute Prüfung der Ausgabe wurde bestanden. Das ursprüngliche Migrationsergebnis bleibt unverändert.", "Positive");
        });
    }

    private void OpenOutput(object sender, RoutedEventArgs e) => Launch(result!.Directory);
    private void OpenReport(object sender, RoutedEventArgs e) => Launch(Path.Combine(result!.Directory, "Bericht.html"));

    private void Launch(string path)
    {
        try
        {
            if (File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint))
                throw new IOException("Keine Verknüpfungen öffnen.");
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (Exception e) { Alert($"Öffnen fehlgeschlagen. {e.Message}"); }
    }
}
