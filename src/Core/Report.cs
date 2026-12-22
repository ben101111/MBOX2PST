using System.Net;
using System.Text;
using System.Text.Json;
using System.Reflection;

namespace MboxPst;

internal static class Report
{
    static string Csv(string? value)
    {
        value = (value ?? "").Replace('\r', ' ').Replace('\n', ' ').Replace('\t', ' ');
        if (value.TrimStart().FirstOrDefault() is '=' or '+' or '-' or '@') value = "'" + value;
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
    static string H(string? s) => WebUtility.HtmlEncode(s) ?? "";
    public static void Write(string dir, Manifest m, JobResult r, Analysis a, string[] folders, JobOptions o, TimeSpan checkTime, CancellationToken token)
    {
        string P(string file) => Path.Combine(dir, file);
        var now = DateTime.UtcNow;
        var selected = o.SelectedPaths.ToHashSet(Migration.Names);
        var sources = a.Mailboxes.Select((b, i) => new
        {
            Box = i,
            b.Box.Source,
            b.Box.Path,
            b.Box.Segments,
            b.Box.Size,
            b.Sha256,
            b.Count,
            b.FirstUtc,
            b.LastUtc,
            Target = folders[i],
            Selected = selected.Contains(b.Box.Path),
            b.Warning
        }).ToList();
        string Version(Type type) => type.Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "";
        var writer = Version(typeof(PstBuilder.Messaging.StoreWriter));
        File.WriteAllText(P("Integritaet.json"), JsonSerializer.Serialize(m, Migration.Pretty));
        File.WriteAllText(P("Bericht.json"), JsonSerializer.Serialize(new
        {
            Version = 1,
            Application = "MBOX2PST 0.8.0",
            Writer = "PstBuilder " + writer,
            Reader = Version(typeof(Meziantou.Framework.Email.Storage.PstFile)),
            Mime = Version(typeof(MimeKit.MimeMessage)),
            FinishedUtc = now,
            VerificationSeconds = checkTime.TotalSeconds,
            Result = r,
            Options = o,
            Sources = sources,
            Manifest = m
        }, Migration.Pretty));
        using (var csv = new StreamWriter(P("Nachrichten.csv"), false, Encoding.UTF8))
        {
            csv.WriteLine("Referenz;Quelle;Startbyte;Länge;Zielordner;PST;Ergebnis;Hinweis;MIME-SHA256");
            foreach (var line in File.ReadLines(P("Nachrichten.jsonl")))
            {
                token.ThrowIfCancellationRequested();
                var e = JsonSerializer.Deserialize<Entry>(line)!;
                csv.WriteLine($"{e.Id};{e.Box};{e.Offset};{e.Length};{Csv(e.Folder)};{Csv(e.File)};{e.Result};{Csv(e.Note)};{e.SourceHash}");
            }
        }
        using (var csv = new StreamWriter(P("Ordner.csv"), false, Encoding.UTF8))
        {
            csv.WriteLine("Quelle;Archiv;Datei;Ursprung;Ziel;Auswahl;Nachrichten;Bytes;SHA256");
            foreach (var b in sources)
                csv.WriteLine($"{b.Box};{Csv(b.Source)};{Csv(b.Path)};{Csv(string.Join('/', b.Segments))};{Csv(b.Target)};{(b.Selected ? "Ja" : "Nein")};{b.Count};{b.Size};{b.Sha256}");
        }
        if (!string.IsNullOrWhiteSpace(o.TargetMailbox))
        {
            int i = 0;
            foreach (var chunk in m.Files.Chunk(499))
            {
                using var map = new StreamWriter(P($"Purview-{++i:D3}.csv"));
                map.WriteLine("Workload,FilePath,Name,Mailbox,IsArchive,TargetRootFolder,ContentCodePage,SPFileContainer,SPManifestContainer,SPSiteUrl");
                foreach (var f in chunk) map.WriteLine($"Exchange,,{f.Name},{o.TargetMailbox},{(o.TargetArchive ? "TRUE" : "FALSE")},/Thunderbird,,,,");
            }
        }
        var level = o.Verification switch { CheckLevel.Full => "Struktur, Metadaten, Text, HTML und SHA-256 der Anlagen", CheckLevel.Metadata => "Struktur und Metadaten", _ => "Nur Struktur" };
        using var html = new StreamWriter(P("Bericht.html"));
        html.WriteLine("""
            <!doctype html><html lang="de"><meta charset="utf-8"><meta name="viewport" content="width=device-width">
            <meta http-equiv="Content-Security-Policy" content="default-src 'none'; style-src 'unsafe-inline'">
            <title>MBOX2PST | Migrationsbericht</title>
            <style>
            body{font:15px/1.5 "Segoe UI",sans-serif;margin:4% auto;padding:0 4%;max-width:980px;color:#192f45}
            header{border-top:5px solid #165b9f;padding-top:12px;color:#165b9f;font-weight:600}h1{font-size:29px}h2{font-size:19px;margin:26px 0 8px}
            table{border-collapse:collapse;width:100%;text-align:left}th,td{border-bottom:1px solid #cad7e1;padding:8px 6px;vertical-align:top}
            th{background:#edf4fa}code{font-size:12px}td,li,p,code{overflow-wrap:anywhere}small{color:#485868}strong{color:#8f4600}
            @media print{body{margin:0;padding:0}tr{break-inside:avoid}}
            </style><header>MBOX2PST &nbsp; / &nbsp; MIGRATIONSBERICHT</header>
            """);
        html.WriteLine($"<h1>{H(r.Status)}</h1><p>{H(string.Join(" · ", new[] { o.Customer, o.Project, o.Technician }.Where(x => x.Length > 0)))}</p><small>{m.Job} · {now:dd.MM.yyyy HH:mm:ss} UTC · Dauer {r.Elapsed.TotalSeconds:N1} s</small>");
        html.WriteLine($"<h2>Nachrichtenbilanz</h2><table><tr><th>Erkannt</th><th>Übernommen</th><th>Davon mit Hinweis</th><th>Ausgeschlossen</th><th>Fehler</th><th>Anlagen</th></tr><tr><td>{m.Total:N0}</td><td>{m.Converted:N0}</td><td>{m.WithWarnings:N0}</td><td>{m.Excluded:N0}</td><td>{m.Failed:N0}</td><td>{m.Attachments:N0}</td></tr></table>");
        if (m.Failed + m.WithWarnings + m.Excluded > 0 || r.Warnings.Length > 0) html.WriteLine("<p><strong>Vor Übernahme die Auswahl, alle Hinweise und Ausnahmen in Nachrichten.csv und Ordner.csv prüfen. Originale behalten.</strong></p>");
        html.WriteLine($"<p>{m.Files.Length} Unicode-PST-Dateien erneut geöffnet. Geprüft wurden {level}. Dauer der Prüfung {checkTime.TotalSeconds:N1} s. Die Bilanz bezieht sich auf erkannte lokale Daten. Sie belegt weder vollständige IMAP-Synchronisation noch die Darstellung in Outlook oder einen Exchange-Import.</p>");
        html.WriteLine("<h2>Ergebnisdateien</h2><table><tr><th>Datei</th><th>Nachrichten</th><th>MiB</th><th>SHA-256 bei Erstellung</th></tr>");
        foreach (var f in m.Files) html.WriteLine($"<tr><td>{H(f.Name)}</td><td>{f.Count:N0}</td><td>{f.Bytes / 1048576d:N2}</td><td><code>{f.Sha256}</code></td></tr>");
        html.WriteLine("</table><h2>Auswahl</h2><table><tr><th>Ordner</th><th>Ausgewählt</th><th>Erkannt</th><th>MiB</th></tr>");
        foreach (var b in sources) html.WriteLine($"<tr><td>{H(b.Target)}</td><td>{(b.Selected ? "Ja" : "Nein")}</td><td>{b.Count:N0}</td><td>{b.Size / 1048576d:N2}</td></tr>");
        html.WriteLine("</table><h2>Prüfhinweise</h2><ul>");
        foreach (var warning in r.Warnings) html.WriteLine($"<li>{H(warning)}</li>");
        html.WriteLine($"<li>Testversion 0.8.0 · PstBuilder {H(writer)}. Outlook nur mit Kopien prüfen. Die Prüfsumme kann sich beim Öffnen ändern.</li><li>Details in Bericht.json, Ordner.csv und Nachrichten.csv schützen und zusammen mit dem Original aufbewahren.</li></ul></html>");
    }
}
