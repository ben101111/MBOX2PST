using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using MboxPst;

internal static class Program
{
    static MainWindow window = null!;
    static readonly string root = Path.GetFullPath(".work/desktop/test-" + Guid.NewGuid().ToString("N")[..8]);
    static readonly string sample = Path.GetFullPath("samples/Profil");
    static readonly string images = Path.GetFullPath("artifacts/Screenshots");

    [STAThread]
    static int Main()
    {
        if (!Directory.Exists(sample)) throw new DirectoryNotFoundException(sample);
        Directory.CreateDirectory(root);
        Directory.CreateDirectory(images);
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
        CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture;
        var app = new App { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.InitializeComponent();
        app.Startup += async (_, _) =>
        {
            try
            {
                await Exercise();
                Console.WriteLine("PASS  desktop workflow");
                app.Shutdown(0);
            }
            catch (Exception e)
            {
                Console.Error.WriteLine(e);
                if (window?.IsVisible == true)
                {
                    Console.Error.WriteLine(Find<TextBlock>("IssueText").Text);
                    await Capture("Fehlerdiagnose");
                }
                app.Shutdown(1);
            }
        };
        return app.Run();
    }

    static T Find<T>(string name) where T : FrameworkElement => (T)window.FindName(name);
    static bool Shown(string name) => Find<FrameworkElement>(name).IsVisible;
    static async Task Click(string name)
    {
        var control = Find<Button>(name);
        Assert(control.IsVisible && control.IsEnabled, name + " aktiv");
        var peer = new ButtonAutomationPeer(control);
        ((IInvokeProvider)peer.GetPattern(PatternInterface.Invoke)!).Invoke();
        await window.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
    }

    static void Assert(bool condition, string purpose)
    {
        if (!condition) throw new InvalidOperationException(purpose);
        Console.WriteLine($"PASS  {purpose}");
    }

    static async Task Until(Func<bool> condition, string description)
    {
        var timer = Stopwatch.StartNew();
        while (!condition() && timer.Elapsed < TimeSpan.FromSeconds(15)) await Task.Delay(20);
        Assert(condition(), description);
    }

    static async Task Capture(string name, double factor = 1)
    {
        await Task.Delay(120);
        window.UpdateLayout();
        var body = (FrameworkElement)window.Content;
        int w = (int)Math.Ceiling(body.ActualWidth * factor), h = (int)Math.Ceiling(body.ActualHeight * factor);
        var bitmap = new RenderTargetBitmap(w, h, factor * 96, factor * 96, PixelFormats.Pbgra32);
        bitmap.Render(window);
        using var file = File.Create(Path.Combine(images, name + ".png"));
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        encoder.Save(file);
        Console.WriteLine($"PNG   {name}  {w} × {h}, WPF {factor:P0}");
    }

    static void Start(params string[] args)
    {
        window = new MainWindow(args);
        window.Show();
        Console.WriteLine($"VM    {SystemParameters.PrimaryScreenWidth} × {SystemParameters.PrimaryScreenHeight} DIP, {VisualTreeHelper.GetDpi(window).PixelsPerInchX} dpi");
    }

    static IEnumerable<T> Descendants<T>(DependencyObject obj) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(obj); i++)
        {
            var child = VisualTreeHelper.GetChild(obj, i);
            if (child is T t) yield return t;
            foreach (var nested in Descendants<T>(child)) yield return nested;
        }
    }

    static string Snapshot() => string.Join("/", Directory.EnumerateFiles(sample, "*", SearchOption.AllDirectories)
        .Order().Select(f => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(f)))));

    static async Task Exercise()
    {
        var original = Snapshot();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        window = (MainWindow)Application.Current.MainWindow;
        Console.WriteLine($"VM    {SystemParameters.PrimaryScreenWidth} × {SystemParameters.PrimaryScreenHeight} DIP, {VisualTreeHelper.GetDpi(window).PixelsPerInchX} dpi");
        await Capture("01-Start");
        Assert(!Find<Button>("Next").IsEnabled, "Ohne Quelle gesperrt");
        await Click("ThemeButton");
        await Capture("02-Dunkel");
        await Click("ThemeButton");
        if (ArchiveDiscovery.FindProfiles().Count == 0)
        {
            await Click("Find");
            await Until(() => Shown("Issue"), "Keine lokalen Profile");
            await Capture("02-Profilsuche");
        }
        window.Close();

        Start(sample, sample, Path.GetFullPath("samples/Fehler/Defekt"));
        var list = Find<ListBox>("SourceList");
        Assert(list.Items.Count == 2, "Doppelte Quelle unterdrückt");
        list.SelectedIndex = 1;
        await Click("Remove");
        Assert(list.Items.Count == 1, "Quelle entfernt");
        await Capture("03-Quellen");
        await Click("Next");
        await Until(() => Shown("Folders"), "Analyse fertig");
        await Capture("04-Ordner");
        await Click("None");
        Assert(!Find<Button>("Next").IsEnabled, "Keine Ordner gesperrt");
        await Click("All");
        Assert(Find<TextBlock>("SelectionInfo").Text.Contains("14 Nachrichten"), "Referenz enthält 14 Nachrichten");
        var tree = Find<TreeView>("Tree");
        var first = (TreeViewItem)tree.ItemContainerGenerator.ContainerFromIndex(0);
        var check = Descendants<CheckBox>(first).First();
        ((IToggleProvider)new CheckBoxAutomationPeer(check).GetPattern(PatternInterface.Toggle)!).Toggle();
        Assert(!Find<TextBlock>("SelectionInfo").Text.Contains("14 Nachrichten"), "Konto ausgeschaltet");
        await Click("All");
        Find<TextBox>("Search").Text = "Inbox";
        await Capture("05-Suche");
        Find<TextBox>("Search").Text = "";
        window.UpdateLayout();
        foreach (var item in Descendants<TreeViewItem>(tree))
        {
            item.IsSelected = true;
            if (Shown("PreviewButton")) break;
        }
        await Click("PreviewButton");
        await Until(() => Find<TextBlock>("PreviewText").Text.Length > 0, "Vorschau sichtbar");
        await Capture("06-Metadaten");
        await Click("ThemeButton");
        await Capture("07-Ordner-Dunkel");
        await Click("Next");
        await Capture("08-Ausgabe-Dunkel");
        await Click("ThemeButton");
        Find<TextBox>("Target").Text = sample;
        await Click("Next");
        await Until(() => Shown("Issue") && Shown("Options"), "Ziel im Quellordner blockiert");
        await Capture("09-Vorabfehler");
        await Click("Back");
        await Click("Next");
        Find<TextBox>("Target").Text = root;
        Find<ComboBox>("Split").SelectedIndex = 1;
        var normal = (window.Width, window.Height);
        foreach (var (w, h, s) in new[] { (1366, 768, 1d), (1920, 1080, 1.25), (2560, 1440, 1.5), (3840, 2160, 2d) })
        {
            // Geometry/render tests only. Do not change global display settings.
            window.Width = w / s;
            window.Height = h / s - 54;
            await Capture($"10-Ausgabe-{w}-{s * 100:0}", s);
        }
        window.Width = 780;
        window.Height = 525;
        await Capture("10-Kompakt");
        (window.Width, window.Height) = normal;
        await Capture("11-Ausgabe");
        await Click("Next");
        await Until(() => Shown("Review"), "Vorabprüfung erfolgreich");
        await Capture("12-Planung");
        await Click("Next");
        await Until(() => Shown("Result"), "Migration beendet");
        Assert(Find<TextBlock>("Outcome").Text.Contains("Konvertiert 14"), "Anzeige 14 Nachrichten");
        Assert(Directory.GetFiles(root, "*.pst", SearchOption.AllDirectories).Length == 2, "Zwei Konto-PSTs");
        await Capture("13-Ergebnis");
        await Click("VerifyButton");
        await Until(() => Shown("Result") && Shown("Issue"), "Folgeprüfung beendet");
        Assert(Find<TextBlock>("IssueText").Text.Contains("bestanden"), "Folgeprüfung erfolgreich");
        await Capture("14-Prüfung");
        var file = Directory.GetFiles(root, "*.pst", SearchOption.AllDirectories).First();
        using (var stream = new FileStream(file, FileMode.Append)) stream.WriteByte(0);
        await Click("VerifyButton");
        await Until(() => Shown("Result") && Find<TextBlock>("Heading").Text.Contains("fehlgeschlagen"), "Dateiänderung erkannt");
        await Capture("15-Manipulationshinweis");
        window.Close();
        Assert(Snapshot() == original, "Quellbytes identisch");

        string large = Path.Combine(root, "Eingang");
        byte[] source = File.ReadAllBytes(Path.Combine(sample, "Mail", "A", "Inbox"));
        using (var output = new FileStream(large, FileMode.CreateNew))
            for (int i = 0; i < 14000; i++) output.Write(source);
        Start(large);
        await Click("Next");
        await Until(() => Shown("Folders"), "Große Analyse beendet");
        await Click("Next");
        Find<TextBox>("Target").Text = root;
        await Click("Next");
        await Until(() => Shown("Review"), "Große Vorabprüfung erfolgreich");
        await Click("Next");
        await Until(() => Find<TextBlock>("Operation").Text == "Konvertierung", "Schreiben läuft");
        await Until(() => Find<TextBlock>("TimeStats").Text.Contains("Restzeit"), "Gemessener Durchsatz angezeigt");
        await Capture("16-Konvertierung");
        await Click("Next");
        await Until(() => Find<TextBlock>("Operation").Text == "Pausiert", "Pause bestätigt");
        await Capture("17-Pause");
        await Click("Next");
        await Until(() => Find<TextBlock>("Operation").Text == "Konvertierung", "Fortgesetzt");
        await Click("Cancel");
        await Until(() => Shown("Review") && Shown("Issue"), "Abbruch beendet");
        Assert(Find<TextBlock>("IssueText").Text.Contains("abgebrochen"), "Kein Erfolg bei Abbruch");
        await Capture("18-Abbruch");
        window.Close();

        Start(Path.GetFullPath("samples/Fehler/Defekt"));
        await Click("Next");
        await Until(() => Shown("Folders"), "Defektes Archiv analysiert");
        await Capture("19-Analysehinweise");
        await Click("Next");
        Find<TextBox>("Target").Text = root;
        Find<CheckBox>("Recover").IsChecked = true;
        await Click("Next");
        await Until(() => Shown("Review"), "Vorabprüfung bei Schäden");
        await Click("Next");
        await Until(() => Shown("Result"), "Verarbeitung defekter Nachrichten beendet");
        Assert(Find<TextBlock>("Heading").Text == "Unvollständig", "Unvollständigkeit deutlich angezeigt");
        await Capture("20-Unvollständig");
        await Click("Next");
        Assert(!window.IsVisible && Application.Current.MainWindow is MainWindow fresh && fresh.IsVisible, "Neuer Auftrag mit frischem Fenster");
        Application.Current.MainWindow.Close();
    }
}
