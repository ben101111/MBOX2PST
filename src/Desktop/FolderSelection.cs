using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using static MboxPst.Localization;

namespace MboxPst;

public partial class MainWindow
{
    // One mailbox may hold messages and contain child mailboxes. Keep the
    // parent's own state apart from the mixed state of its descendants.
    private sealed class FolderNode(string title, FolderNode? parent, Action changed) : INotifyPropertyChanged
    {
        public string Title { get; } = title;
        public List<FolderNode> Children { get; } = [];
        public AnalyzedMailbox? Mailbox { get; set; }
        public string Icon => Mailbox?.Warning != null ? "\uE7BA" : parent == null ? "\uE715" : "\uE8B7";
        public string Tip => Mailbox == null ? Title : $"{Mailbox.Box.Path}\n{Messages(Mailbox.Count)}   ·   {Size(Mailbox.Box.Size)}\n{Mailbox.Warning}".Trim();
        public string CountText => Mailbox?.Count.ToString("N0") ?? "";
        public Visibility Visible { get; private set; } = Visibility.Visible;
        public bool Included { get; private set; } = true;
        public event PropertyChangedEventHandler? PropertyChanged;
        private bool? selected = true;

        public void RefreshText() => PropertyChanged?.Invoke(this, new(null));

        public bool? Selected
        {
            get => selected;
            set
            {
                if (value == selected || value == null) return;
                Choose(value.Value);
                parent?.UpdateParent();
                changed();
            }
        }

        public void Choose(bool value)
        {
            Included = value;
            foreach (var child in Children) child.Choose(value);
            selected = value;
            PropertyChanged?.Invoke(this, new(nameof(Selected)));
        }

        private void UpdateParent()
        {
            bool all = (Mailbox == null || Included) && Children.All(c => c.Selected == true);
            bool none = (Mailbox == null || !Included) && Children.All(c => c.Selected == false);
            selected = all ? true : none ? false : null;
            PropertyChanged?.Invoke(this, new(nameof(Selected)));
            parent?.UpdateParent();
        }

        public bool Filter(string term, bool ancestorMatched = false)
        {
            bool match = ancestorMatched || Title.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                Mailbox?.Folder.Contains(term, StringComparison.OrdinalIgnoreCase) == true;
            bool found = match;
            foreach (var child in Children) found |= child.Filter(term, match);
            Visible = Show(found);
            PropertyChanged?.Invoke(this, new(nameof(Visible)));
            return found;
        }

        public IEnumerable<AnalyzedMailbox> Descendants()
        {
            if (Mailbox != null) yield return Mailbox;
            foreach (var child in Children)
                foreach (var nested in child.Descendants()) yield return nested;
        }
    }

    private readonly List<FolderNode> roots = [];
    private readonly List<FolderNode> entries = [];
    private int previewGeneration;
    private PreviewItem[]? lastPreview;

    private IEnumerable<AnalyzedMailbox> Chosen() =>
        entries.Where(n => n.Included).Select(n => n.Mailbox!);

    private void LoadAnalysis(Analysis data)
    {
        analysis = data;
        analysisLanguage = LanguageCode;
        Tree.ItemsSource = null;
        Search.Clear();
        entries.Clear();
        roots.Clear();
        var paths = new Dictionary<(FolderNode?, string), FolderNode>();
        foreach (var box in data.Mailboxes)
        {
            FolderNode? current = null;
            foreach (var name in box.Folder.Split('/'))
            {
                var key = (current, name);
                if (!paths.TryGetValue(key, out var item))
                {
                    item = new FolderNode(name, current, UpdateSelection);
                    paths.Add(key, item);
                    (current?.Children ?? roots).Add(item);
                }
                current = item;
            }
            if (current!.Mailbox != null) throw new InvalidDataException(T("Duplicate destination folder. Review the analysis.", "Doppelter Zielordner. Analyse prüfen."));
            current.Mailbox = box;
            entries.Add(current);
        }
        Navigate(1);
        Tree.ItemsSource = roots;
        UpdateSelection();
        SetDetails(null);
        if (entries.Count == 0) Alert(T("No supported folders found. Check the sources and warnings.", "Keine unterstützten Ordner gefunden. Prüfen Sie die Quellen und Hinweise."));
    }

    private void UpdateSelection()
    {
        var list = Chosen().ToArray();
        SelectionInfo.Text = $"{list.Length:N0} {T("of", "von")} {Number(entries.Count, T("folder", "Ordner"), T("folders", "Ordnern"))}   ·   {Messages(list.Sum(x => x.Count))}";
        if (page == 1) Next.IsEnabled = list.Length > 0;
    }

    private void SelectAll(bool value)
    {
        foreach (var node in roots) node.Choose(value);
        UpdateSelection();
    }

    private void SetAll(object sender, RoutedEventArgs e) => SelectAll(true);
    private void SetNone(object sender, RoutedEventArgs e) => SelectAll(false);

    private void SearchFolders(object sender, TextChangedEventArgs e)
    {
        foreach (var node in roots) node.Filter(Search.Text.Trim());
    }

    private void ShowFolder(object sender, RoutedPropertyChangedEventArgs<object> e) => SetDetails(e.NewValue as FolderNode);

    private void SetDetails(FolderNode? node, bool keepPreview = false)
    {
        if (analysis == null) return;
        ++previewGeneration;
        if (!keepPreview) lastPreview = null;
        PreviewText.Text = lastPreview == null ? "" : FormatPreview(lastPreview);
        var box = node?.Mailbox;
        PreviewButton.Visibility = Show(box?.Count > 0);
        PreviewButton.IsEnabled = true;
        var list = box != null ? [box] : node?.Descendants().ToArray() ?? analysis.Mailboxes;
        Summary.Text = node?.Title ?? T("Analysis summary", "Analyseergebnis");
        var first = list.Select(m => m.FirstUtc).Min();
        var last = list.Select(m => m.LastUtc).Max();
        var range = first != null ? $"{DateLabel(first)} {T("to", "bis")} {DateLabel(last)} (UTC)" : T("No dates available", "Kein Zeitraum ermittelt");
        string group = node == null ? $"{Number(sources.Count, T("source", "Quelle"), T("sources", "Quellen"))}   ·   {Number(roots.Count, T("account", "Konto"), T("accounts", "Konten"))}   ·   " : "";
        Details.Text = $"{group}{Number(list.Length, T("folder", "Ordner"), T("folders", "Ordner"))}\n{Messages(list.Sum(x => x.Count))}   ·   {Size(list.Sum(x => x.Box.Size))}\n{range}";
        PathHint.Text = box == null ? T("Includes subfolders", "Angaben einschließlich Unterordnern") : $"{box.Box.Path}\n{T("This folder only, excluding subfolders", "Nur dieser Ordner, ohne Unterordner")}";
        var warnings = analysis.Warnings;
        AnalysisWarnings.Text = (box?.Warning == null ? "" : $"{T("This folder", "Dieser Ordner")}\n{box.Warning}\n\n") +
            (warnings.Length == 0 ? "" : $"{T("Analysis warnings", "Hinweise zur Analyse")} ({warnings.Length:N0})\n" + HistoricalNotes(analysisLanguage) + string.Join("\n", warnings.Take(80)) +
                (warnings.Length > 80 ? T("\nSee the preflight check for additional warnings.", "\nWeitere Hinweise in der Vorabprüfung.") : ""));
    }

    private async void Preview(object sender, RoutedEventArgs e)
    {
        if (Tree.SelectedItem is not FolderNode { Mailbox: { } box }) return;
        int generation = ++previewGeneration;
        PreviewButton.IsEnabled = false;
        KeepLanguage();
        try
        {
            var items = await Task.Run(() => Migration.Preview(box));
            if (generation != previewGeneration) return;
            lastPreview = items;
            PreviewText.Text = FormatPreview(items);
        }
        catch (Exception ex) { if (generation == previewGeneration) PreviewText.Text = T("Preview unavailable. ", "Vorschau nicht möglich. ") + ex.Message; }
        finally
        {
            if (generation == previewGeneration) PreviewButton.IsEnabled = true;
            UnlockLanguage();
        }
    }

    private static string FormatPreview(PreviewItem[] items)
    {
        static string Clean(string text)
        {
            var abbreviated = text.Length > 150 ? text[..150] + "…" : text;
            return new string(abbreviated.Where(c => !char.IsControl(c) && c is not (>= '\u202A' and <= '\u202E')).ToArray());
        }
        return items.Length == 0 ? T("No preview available.", "Keine Vorschau verfügbar.") :
            T("Preview of the first ten messages (UTC)\n\n", "Auszug der ersten zehn Einträge (UTC)\n\n") + string.Join("\n\n", items.Select(m =>
                $"{m.SentUtc?.ToString(T("yyyy-MM-dd HH:mm", "dd.MM.yyyy HH:mm")) ?? T("Unknown date", "Datum unbekannt")}   ·   {Clean(m.Sender)}\n{Clean(m.Subject)}"));
    }
}
