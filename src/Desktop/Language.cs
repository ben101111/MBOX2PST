using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using static MboxPst.Localization;

namespace MboxPst;

public partial class MainWindow
{
    private int languageLocks;
    private bool defaultName = true;
    private string? analysisLanguage;
    private string? resultLanguage;
    private bool incomplete;
    private bool hasWarnings;
    private bool recheckFailed;

    private void KeepLanguage()
    {
        ++languageLocks;
        LanguagePicker.IsEnabled = false;
    }

    private void UnlockLanguage()
    {
        if (--languageLocks == 0) LanguagePicker.IsEnabled = true;
    }

    private void InitializeLanguage()
    {
        LanguagePicker.SelectedIndex = IsGerman ? 1 : 0;
        LanguagePicker.SelectionChanged += ChangeLanguage;
        Language = XmlLanguage.GetLanguage(CultureInfo.CurrentCulture.Name);
        SetDefaultName();
    }

    private void BaseNameChanged(object sender, TextChangedEventArgs e) => defaultName = false;

    private void SetDefaultName()
    {
        BaseName.Text = OutputNames.BaseName;
        defaultName = true;
    }

    private async void ChangeLanguage(object sender, SelectionChangedEventArgs e)
    {
        if (LanguagePicker.SelectedItem is not ComboBoxItem { Tag: string language } || language == LanguageCode) return;
        if (languageLocks != 0)
        {
            LanguagePicker.SelectedIndex = IsGerman ? 1 : 0;
            return;
        }
        var app = (App)Application.Current;
        string previousPattern = T("yyyy-MM-dd", "d.M.yyyy");
        app.ApplyLanguage(language);
        Language = XmlLanguage.GetLanguage(CultureInfo.CurrentCulture.Name);
        foreach (var field in new[] { From, To })
        {
            if (DateTime.TryParseExact(field.Text.Trim(), previousPattern, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                field.Text = date.ToString(T("yyyy-MM-dd", "dd.MM.yyyy"), CultureInfo.InvariantCulture);
        }

        // A preflight plan has already committed the user's chosen base name.
        if (defaultName && page < 3) SetDefaultName();
        ApplyTheme();
        bool review = page == 3;
        // A canceled refresh must return to settings, never to a stale Start button.
        Navigate(review ? 2 : page);
        if (analysis != null && page is >= 1 and <= 3)
        {
            if (NeedsRefresh) await RefreshWarnings();
            foreach (var entry in entries) entry.RefreshText();
            UpdateSelection();
            SetDetails(Tree.SelectedItem as FolderNode, keepPreview: true);
            if (review && !NeedsRefresh) await RunPreflight();
        }
        if (page == 5 && result != null) ShowResult(result);

        try { app.RememberLanguage(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Alert(T("Could not save your language preference. This session will use your selection.",
                "Spracheinstellung konnte nicht gespeichert werden. Die Auswahl gilt für diese Sitzung."), "Caution");
        }
    }

    private bool NeedsRefresh => analysisLanguage != LanguageCode && analysis?.Warnings.Length > 0;

    // Warnings include paths and contextual details assembled by the source reader.
    // Regenerate them in the selected language without reparsing their display text.
    private async Task RefreshWarnings()
    {
        int previous = page;
        string[] paths = sources.Select(x => x.Path).ToArray();
        await Work(T("Refreshing analysis warnings", "Analysehinweise aktualisieren"), 1, false,
            (progress, _, token) => Migration.Analyze(paths, progress, token), fresh =>
            {
                var byPath = fresh.Mailboxes.ToDictionary(b => b.Box.Path, StringComparer.OrdinalIgnoreCase);
                if (entries.Count != byPath.Count || entries.Any(entry =>
                    entry.Mailbox is not { } old || !byPath.TryGetValue(old.Box.Path, out var updated) ||
                    old.Folder != updated.Folder || old.Count != updated.Count || old.Sha256 != updated.Sha256))
                    throw new IOException(T("Source data changed. Return to Sources and run a new analysis.",
                        "Quelldaten geändert. Zu den Quellen zurückkehren und eine neue Analyse starten."));
                analysis = fresh;
                analysisLanguage = LanguageCode;
                foreach (var entry in entries)
                {
                    entry.Mailbox = byPath[entry.Mailbox!.Box.Path];
                    entry.RefreshText();
                }
                Navigate(previous);
                SetDetails(Tree.SelectedItem as FolderNode, keepPreview: true);
            });
    }

    private async Task RunPreflight()
    {
        if (NeedsRefresh) await RefreshWarnings();
        if (NeedsRefresh) return;
        await Work(T("Checking prerequisites", "Voraussetzungen prüfen"), 3, false,
            (_, _, _) => Migration.Preflight(analysis!, options!), ShowPlan, canCancel: false);
    }

    private static string HistoricalNotes(string? code) => code == LanguageCode ? "" :
        T("Notes recorded in German\n", "Hinweise auf Englisch erfasst\n");

    private static string Choice(ComboBox box) => (string)((ComboBoxItem)box.SelectedItem).Content;

    private static string DateLabel(DateTime? date) => date?.ToString(T("yyyy-MM-dd", "dd.MM.yyyy"), CultureInfo.InvariantCulture) ?? "";
}
