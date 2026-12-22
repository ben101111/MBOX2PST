using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;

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

    private IEnumerable<AnalyzedMailbox> Chosen() =>
        entries.Where(n => n.Included).Select(n => n.Mailbox!);

    private void LoadAnalysis(Analysis data)
    {
        analysis = data;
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
            if (current!.Mailbox != null) throw new InvalidDataException("Doppelter Zielordner. Analyse prüfen.");
            current.Mailbox = box;
            entries.Add(current);
        }
        Navigate(1);
        Tree.ItemsSource = roots;
        UpdateSelection();
        SetDetails(null);
        if (entries.Count == 0) Alert("Keine unterstützten Ordner gefunden. Prüfen Sie die Quellen und Hinweise.");
    }

    private void UpdateSelection()
    {
        var list = Chosen().ToArray();
        SelectionInfo.Text = $"{list.Length:N0} von {Number(entries.Count, "Ordner", "Ordnern")}   ·   {Messages(list.Sum(x => x.Count))}";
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

    private void SetDetails(FolderNode? node)
    {
        if (analysis == null) return;
        ++previewGeneration;
        PreviewText.Text = "";
        var box = node?.Mailbox;
        PreviewButton.Visibility = Show(box?.Count > 0);
        PreviewButton.IsEnabled = true;
        var list = box != null ? [box] : node?.Descendants().ToArray() ?? analysis.Mailboxes;
        Summary.Text = node?.Title ?? "Analyseergebnis";
        var first = list.Select(m => m.FirstUtc).Min();
        var last = list.Select(m => m.LastUtc).Max();
        var range = first != null ? $"{first:d} bis {last:d} (UTC)" : "Kein Zeitraum ermittelt";
        string group = node == null ? $"{Number(sources.Count, "Quelle", "Quellen")}   ·   {Number(roots.Count, "Konto", "Konten")}   ·   " : "";
        Details.Text = $"{group}{list.Length:N0} Ordner\n{Messages(list.Sum(x => x.Count))}   ·   {Size(list.Sum(x => x.Box.Size))}\n{range}";
        PathHint.Text = box == null ? "Angaben einschließlich Unterordnern" : $"{box.Box.Path}\nNur dieser Ordner, ohne Unterordner";
        var warnings = analysis.Warnings;
        AnalysisWarnings.Text = (box?.Warning == null ? "" : $"Dieser Ordner\n{box.Warning}\n\n") +
            (warnings.Length == 0 ? "" : $"Hinweise zur Analyse ({warnings.Length:N0})\n" + string.Join("\n", warnings.Take(80)) +
                (warnings.Length > 80 ? "\nWeitere Hinweise in der Vorabprüfung." : ""));
    }

    private async void Preview(object sender, RoutedEventArgs e)
    {
        if (Tree.SelectedItem is not FolderNode { Mailbox: { } box }) return;
        int generation = ++previewGeneration;
        PreviewButton.IsEnabled = false;
        try
        {
            var items = await Task.Run(() => Migration.Preview(box));
            if (generation != previewGeneration) return;
            static string Clean(string text)
            {
                var abbreviated = text.Length > 150 ? text[..150] + "…" : text;
                return new string(abbreviated.Where(c => !char.IsControl(c) && c is not (>= '\u202A' and <= '\u202E')).ToArray());
            }
            PreviewText.Text = items.Length == 0 ? "Keine Vorschau verfügbar." :
                "Auszug der ersten zehn Einträge (UTC)\n\n" + string.Join("\n\n", items.Select(m =>
                    $"{m.SentUtc?.ToString("g") ?? "Datum unbekannt"}   ·   {Clean(m.Sender)}\n{Clean(m.Subject)}"));
        }
        catch (Exception ex) { if (generation == previewGeneration) PreviewText.Text = $"Vorschau nicht möglich. {ex.Message}"; }
        finally { if (generation == previewGeneration) PreviewButton.IsEnabled = true; }
    }
}
