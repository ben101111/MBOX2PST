using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Interop;
using System.Windows.Media.Imaging;

internal static class Program
{
    [StructLayout(LayoutKind.Sequential)] private struct RectI { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")] private static extern bool GetWindowRect(nint hwnd, out RectI rect);
    [DllImport("user32.dll")] private static extern bool PrintWindow(nint hwnd, nint hdc, uint flags);
    [DllImport("user32.dll")] private static extern nint GetDC(nint hwnd);
    [DllImport("user32.dll")] private static extern int ReleaseDC(nint hwnd, nint hdc);
    [DllImport("gdi32.dll")] private static extern nint CreateCompatibleDC(nint hdc);
    [DllImport("gdi32.dll")] private static extern bool DeleteDC(nint hdc);
    [DllImport("gdi32.dll")] private static extern nint CreateCompatibleBitmap(nint hdc, int width, int height);
    [DllImport("gdi32.dll")] private static extern nint SelectObject(nint hdc, nint handle);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(nint handle);

    private static void Capture(nint hwnd, string file)
    {
        if (!GetWindowRect(hwnd, out var r)) throw new InvalidOperationException("Fenster fehlt.");
        var dc = GetDC(hwnd);
        var memory = CreateCompatibleDC(dc);
        var image = CreateCompatibleBitmap(dc, r.Right - r.Left, r.Bottom - r.Top);
        var previous = SelectObject(memory, image);
        try
        {
            if (!PrintWindow(hwnd, memory, 2)) throw new InvalidOperationException("PrintWindow fehlgeschlagen.");
            var bitmap = Imaging.CreateBitmapSourceFromHBitmap(image, 0, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            Directory.CreateDirectory(".work/desktop/en/Screenshots");
            using var stream = File.Create($".work/desktop/en/Screenshots/{file}.png");
            encoder.Save(stream);
        }
        finally
        {
            SelectObject(memory, previous);
            DeleteObject(image);
            DeleteDC(memory);
            ReleaseDC(hwnd, dc);
        }
    }

    private static void Wait(Func<bool> ready)
    {
        var clock = Stopwatch.StartNew();
        while (!ready())
        {
            if (clock.Elapsed > TimeSpan.FromSeconds(20)) throw new TimeoutException();
            Thread.Sleep(100);
        }
    }

    static void Main(string[] args)
    {
        string exe = Path.GetFullPath(args.Length == 1 ? args[0] : "src/Desktop/bin/Release/net10.0-windows/MBOX2PST.exe");
        var launch = new ProcessStartInfo(exe) { UseShellExecute = false };
        launch.ArgumentList.Add(Path.GetFullPath("samples/Profil"));
        using var proc = Process.Start(launch) ?? throw new InvalidOperationException("Start fehlgeschlagen.");
        try
        {
            Wait(() => { proc.Refresh(); return proc.MainWindowHandle != 0 && proc.Responding; });
            nint hwnd = proc.MainWindowHandle;
            var root = AutomationElement.FromHandle(hwnd);
            AutomationElement? Control(string id) => root.FindFirst(TreeScope.Descendants,
                new PropertyCondition(AutomationElement.AutomationIdProperty, id));
            string Heading() => Control("Heading")?.Current.Name ?? "";
            void Invoke(string id) =>
                ((InvokePattern)Control(id)!.GetCurrentPattern(InvokePattern.Pattern)).Invoke();
            Wait(() => (Heading() is "Select sources" or "Quellen auswählen") && Control("Next")?.Current.IsEnabled == true);
            Console.WriteLine($"PASS  {exe}  {root.Current.Name}");
            Thread.Sleep(300);
            Capture(hwnd, "21-Programmstart");
            Invoke("Next");
            Wait(() => (Heading() is "Select folders" or "Ordner auswählen") && Control("SelectionInfo")?.Current.Name.Contains("14 ") == true);
            Console.WriteLine($"PASS  {Heading()}  {Control("SelectionInfo")!.Current.Name}");
            Thread.Sleep(300);
            Capture(hwnd, "22-Programmfenster");
            Invoke("ThemeButton");
            Thread.Sleep(400);
            Capture(hwnd, "23-Dunkles-Programmfenster");
        }
        finally
        {
            if (!proc.HasExited) proc.CloseMainWindow();
            if (!proc.WaitForExit(5000) || proc.ExitCode != 0) throw new InvalidOperationException("Anwendung nicht regulär beendet.");
            Console.WriteLine("PASS  regulär beendet");
        }
    }
}
