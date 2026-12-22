using System.Globalization;

namespace MboxPst;

/// <summary>The desktop and CLI each select a single language before starting any work.</summary>
public static class Localization
{
    public static bool IsGerman { get; private set; }
    public static string LanguageCode => IsGerman ? "de" : "en";
    public static string T(string english, string german) => IsGerman ? german : english;

    public static void SetLanguage(string code)
    {
        IsGerman = string.Equals(code, "de", StringComparison.OrdinalIgnoreCase);
        var culture = CultureInfo.GetCultureInfo(T("en-US", "de-DE"));
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.CurrentUICulture = culture;
    }
}

/// <summary>Names for new jobs. Always look for both languages when reopening an existing job.</summary>
public static class OutputNames
{
    public static string BaseName => Localization.T("Archive", "Archiv");
    public static string JobFile => Localization.T("Job.json", "Auftrag.json");
    public static string ResultDirectory => Localization.T("Result", "Ergebnis");
    public static string ReportHtml => Localization.T("Report.html", "Bericht.html");
    public static string ReportJson => Localization.T("Report.json", "Bericht.json");
    public static string Integrity => Localization.T("Integrity.json", "Integritaet.json");
    public static string MessagesCsv => Localization.T("Messages.csv", "Nachrichten.csv");
    public static string MessagesLog => Localization.T("Messages.jsonl", "Nachrichten.jsonl");
    public static string FoldersCsv => Localization.T("Folders.csv", "Ordner.csv");
    public static string RecoveryDirectory => Localization.T("Recovery", "Wiederherstellung");
    public static string RecoveredFolder => Localization.T("Recovered", "Wiederhergestellt");
    public static string Completed => Localization.T("Completed", "Abgeschlossen");
    public static string WithWarnings => Localization.T("Completed with warnings", "Mit Warnungen");
    public static string Incomplete => Localization.T("Incomplete", "Unvollständig");

    public static string Resolve(string directory, string englishName, string germanName)
    {
        var english = Path.Combine(directory, englishName);
        var german = Path.Combine(directory, germanName);
        if (File.Exists(english))
        {
            if (File.Exists(german))
                throw new InvalidDataException(Localization.T(
                    $"Conflicting report files. Both {englishName} and {germanName} are present.",
                    $"Mehrdeutige Berichtsdateien. Sowohl {englishName} als auch {germanName} sind vorhanden."));
            return english;
        }
        if (File.Exists(german)) return german;
        return Localization.T(english, german);
    }
}
