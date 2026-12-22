using static MboxPst.Localization;
using System.Text.RegularExpressions;
namespace MboxPst;

internal sealed class FolderNames(bool map, bool german)
{
    public FolderNames(bool map) : this(map, IsGerman) { }
    readonly Dictionary<string, string> names = new(StringComparer.Ordinal);
    readonly HashSet<string> used = new(Migration.Names) { "Deleted Items", german ? "Wiederhergestellt" : "Recovered" };
    public string Map(string[] path)
    {
        string key = "", target = "";
        foreach (var s in path)
        {
            key += s.Length + ":" + s;
            if (names.TryGetValue(key, out var existing)) { target = existing; continue; }
            // German standard-folder mapping is an explicit output option, independent of UI language.
            string text = map && target.Length != 0 && !target.Contains('/') ? s.ToLowerInvariant() switch
            {
                "inbox" => "Posteingang",
                "sent" => "Gesendete Elemente",
                "drafts" => "Entwürfe",
                "trash" => "Gelöschte Elemente",
                "junk" => "Junk-E-Mail",
                _ => s
            } : s;
            text = Regex.Replace(text, @"[\\/:*?""<>|\p{Cc}]", "_").Trim();
            if (text.Length == 0) text = german ? "Ordner" : "Folder";
            if (text.Length > 180) text = text[..(char.IsHighSurrogate(text[179]) ? 179 : 180)];
            var prefix = target.Length == 0 ? "" : target + "/";
            target = prefix + text;
            for (int i = 2; !used.Add(target); i++) target = prefix + text + " (" + i + ")";
            names.Add(key, target);
        }
        return target;
    }
}

internal sealed class Group(string stem)
{
    public readonly HashSet<string> Folders = new(StringComparer.Ordinal);
    public string Name(int part) => $"{stem}_{part:D3}.pst";
}

internal sealed class Groups(JobOptions o)
{
    readonly Dictionary<string, Group> entries = new(StringComparer.Ordinal);
    readonly HashSet<string> names = new(Migration.Names);
    public List<Group> All { get; } = [];
    public Group Get(AnalyzedMailbox box, int? year)
    {
        var key = o.Split switch
        {
            SplitMode.Account => box.Folder.Split('/')[0],
            SplitMode.TopFolder => string.Join('/', box.Folder.Split('/').Take(2)),
            SplitMode.Archive => box.Box.Source,
            SplitMode.Year => year?.ToString() ?? T("Undated", "Ohne_Datum"),
            _ => ""
        };
        if (entries.TryGetValue(key, out var group)) return group;
        var label = o.Split == SplitMode.Archive ? Path.GetFileName(key) : key;
        var suffix = Regex.Replace(label, @"[^\p{L}\d_-]", "_");
        var stem = o.BaseName + (suffix == "" ? "" : "_" + suffix[..Math.Min(60, suffix.Length)]);
        string unique = stem;
        for (int i = 2; !names.Add(unique); i++) unique = stem + "_" + i;
        group = new(unique);
        entries.Add(key, group);
        All.Add(group);
        return group;
    }
}
