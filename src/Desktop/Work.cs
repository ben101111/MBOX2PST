using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using static MboxPst.Localization;

namespace MboxPst;

public partial class MainWindow
{
    private CancellationTokenSource? cancellation;
    private ManualResetEventSlim? pause;
    private readonly Stopwatch clock = new();

    // Coalesce updates from very small mailboxes. Never enqueue one dispatcher
    // operation per message, even when a provider reports more frequently.
    private sealed class Latest : IProgress<JobProgress>
    {
        private JobProgress? current;
        public JobProgress? Value => Volatile.Read(ref current);
        public void Report(JobProgress value) => Volatile.Write(ref current, value);
    }

    private async Task Work<TResult>(string title, int active, bool pausable,
        Func<IProgress<JobProgress>, ManualResetEventSlim, CancellationToken, TResult> operation,
        Action<TResult> success, bool canCancel = true)
    {
        if (busy) return;
        busy = true;
        KeepLanguage();
        int previous = page;
        using var cts = new CancellationTokenSource();
        using var gate = new ManualResetEventSlim(true);
        cancellation = cts;
        pause = gate;
        Navigate(4, active);
        Heading.Text = title;
        if (!pausable) Lead.Text = T("Processing is local. Keep all source and destination drives connected.", "Die Verarbeitung erfolgt lokal. Bitte lassen Sie die beteiligten Laufwerke verbunden.");
        Next.Visibility = Show(pausable);
        Cancel.Visibility = Show(canCancel);
        Cancel.IsEnabled = true;
        Meter.Value = 0;
        Percent.Text = Totals.Text = TimeStats.Text = CurrentFolder.Text = CurrentFile.Text = Issues.Text = "";
        Operation.Text = T("Preparing", "Vorgang wird vorbereitet");
        var latest = new Latest();
        rateStage = null;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };
        timer.Tick += (_, _) => RenderProgress(latest.Value, title);
        clock.Restart();
        timer.Start();
        try
        {
            var value = await Task.Run(() => operation(latest, gate, cts.Token));
            success(value);
        }
        catch (OperationCanceledException)
        {
            if (previous == 5 && result != null) ShowResult(result);
            else Navigate(previous);
            Alert(pausable
                ? T($"Migration canceled. Select {OutputNames.JobFile} in the destination folder using Resume job. Do not use partial files.",
                    $"Migration abgebrochen. Für einen Neustart über „Auftrag fortsetzen“ die Datei {OutputNames.JobFile} im Zielordner wählen. Unvollständige Dateien nicht verwenden.")
                : T("Operation canceled.", "Vorgang abgebrochen."), "Caution");
        }
        catch (Exception ex)
        {
            if (previous == 5 && result != null)
            {
                recheckFailed = true;
                ShowResult(result);
            }
            else Navigate(previous);
            Alert(T("Operation failed. ", "Vorgang fehlgeschlagen. ") + ex.Message);
            IssueText.ToolTip = $"{ex.GetType().Name} • 0x{ex.HResult:X8}";
        }
        finally
        {
            timer.Stop();
            clock.Stop();
            cancellation = null;
            pause = null;
            busy = false;
            UnlockLanguage();
        }
    }

    private void TogglePause()
    {
        if (pause == null) return;
        if (pause.IsSet)
        {
            pause.Reset();
            Next.Content = T("_Resume", "_Fortsetzen");
            Operation.Text = T("Pause requested", "Pause angefordert");
        }
        else
        {
            pause.Set();
            Next.Content = T("_Pause", "_Pausieren");
            Operation.Text = T("Resume requested", "Fortsetzung angefordert");
        }
    }

    private void StopWork(object sender, RoutedEventArgs e)
    {
        cancellation?.Cancel();
        pause?.Set();
        Operation.Text = T("Cancellation requested", "Abbruch angefordert");
        Cancel.IsEnabled = Next.IsEnabled = false;
    }

    private static string Duration(TimeSpan elapsed) =>
        $"{(int)elapsed.TotalHours:D2}:{elapsed.Minutes:D2}:{elapsed.Seconds:D2}";

    private string? rateStage;
    private long rateStart;
    private TimeSpan rateSince;

    private void RenderProgress(JobProgress? p, string title)
    {
        TimeStats.Text = $"{T("Elapsed", "Laufzeit")} {Duration(clock.Elapsed)}";
        if (p == null) return;
        if (cancellation?.IsCancellationRequested == true) return;
        bool paused = p.Phase == T("Paused", "Pausiert");
        Heading.Text = paused ? T("Migration paused", "Migration pausiert") : title;
        Operation.Text = !pause!.IsSet && !paused ? T("Pause requested", "Pause angefordert") : p.Phase;
        if (p.Total > 0)
        {
            Meter.Value = Math.Clamp((double)p.Done / p.Total, 0, 1);
            Percent.Text = Meter.Value.ToString("P0");
        }
        else
        {
            Meter.Value = 0;
            Percent.Text = "";
        }
        string unit = p.Phase == T("Analysis", "Analyse") ? T(p.Total == 1 ? "folder" : "folders", "Ordner") : p.Total == 1 ? T("message", "Nachricht") : T("messages", "Nachrichten");
        string scope = p.Phase == T("Verification", "Prüfung") ? T("in this part", "im Teil") : T("total", "gesamt");
        Totals.Text = $"{p.Done:N0} {T("of", "von")} {p.Total:N0} {unit} {scope}   ·   {Math.Max(0, p.Total - p.Done):N0} {T("remaining", "verbleibend")}   ·   {Size(p.Bytes)}";
        CurrentFolder.Text = p.Folder;
        CurrentFile.Text = p.File;
        Issues.Text = $"{Number(p.Warnings, T("warning", "Hinweis"), T("warnings", "Hinweise"))}   ·   {Number(p.Errors, T("error", "Fehler"), T("errors", "Fehler"))}";
        Issues.SetResourceReference(System.Windows.Controls.TextBlock.ForegroundProperty, p.Errors > 0 ? "Problem" : p.Warnings > 0 ? "Caution" : "Muted");
        string stage = p.Phase == T("Verification", "Prüfung") ? p.Phase + p.File : p.Phase;
        if (rateStage != stage || rateSince > clock.Elapsed || p.Done < rateStart)
        {
            rateStage = stage;
            rateSince = clock.Elapsed;
            rateStart = p.Done;
        }
        double seconds = (clock.Elapsed - rateSince).TotalSeconds;
        if (paused || p.Done <= rateStart || seconds < 0.6 || p.Done >= p.Total) return;
        double rate = (p.Done - rateStart) / seconds;
        double eta = (p.Total - p.Done) / rate;
        if (eta < TimeSpan.MaxValue.TotalSeconds)
            TimeStats.Text += $"   ·   {rate:N1} {unit}/s   ·   {T("Estimated time left in this phase", "Restzeit dieser Phase ca.")} {Duration(TimeSpan.FromSeconds(eta))}";
    }
}
