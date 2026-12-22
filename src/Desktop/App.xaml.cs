using System.Globalization;
using System.Windows;

namespace MboxPst;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
        CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture;
        base.OnStartup(e);
        new MainWindow(e.Args).Show();
    }
}
