# MBOX2PST · Thunderbird-Archive in Outlook-PST umwandeln

[English](README.md) · **Deutsch**

**Windows 11 x64** · **Version 0.9.0** · **Englisch und Deutsch** · **Offline-Konvertierung**

Ab Version 0.9.0 startet MBOX2PST auf Englisch. Wähle oben rechts **Deutsch**. Die App merkt sich deine Auswahl. Für die Kommandozeile gibt es `--language de`. Bestehende Aufträge und Ergebnisse kannst du in beiden Sprachen fortsetzen oder prüfen.

MBOX2PST überträgt lokal gespeicherte E-Mails aus Thunderbird in neue Unicode-PST-Dateien. Du kannst ein vollständiges Profil mit mehreren Konten, einzelne MBOX-Dateien oder ausgewählte Ordner übernehmen. Am Ende zeigt ein Bericht, welche Nachrichten im Ziel angekommen sind, welche ausgelassen wurden und wo eine manuelle Prüfung nötig ist.

[Handbuch](docs/Handbuch.md) · [Kommandozeile](docs/CLI.md) · [Testergebnisse](docs/Testergebnisse.md) · [Freigabestand](docs/Freigabe.md)

![Ordnerauswahl in MBOX2PST mit zwei Konten, acht Ordnern und 14 Nachrichten aus dem Testprofil](artifacts/Screenshots/04-Ordner.png)

*Die Ordnerauswahl aus Version 0.8.0 zeigt den Bestand des [mitgelieferten Testprofils](samples/Profil). Auch gleichnamige Posteingänge verschiedener Konten, leere Ordner und Unterordner mit internationalen Zeichen bleiben unterscheidbar.*

> [!IMPORTANT]
> **Funktionsfähige Entwicklungsversion für Tests mit Archivkopien.** Die PST-Dateien wurden mit zwei Lesebibliotheken geprüft. Die Abnahme in klassischem Outlook, der Import in einen Microsoft-365-Testmandanten und der Test auf einem frischen Windows-System stehen aus. Originalarchive aufbewahren.

## So funktioniert die Migration

1. **Quellen einlesen.** Wähle ein Profil, einen Archivordner oder einzelne Dateien mit oder ohne Endung. Die Analyse erkennt die Thunderbird-Ordnerstruktur aus `.sbd`-Verzeichnissen, zeigt die Anzahl der Nachrichten und warnt vor Hinweisen auf unvollständige IMAP-Bestände.
2. **Umfang festlegen.** Suche im Ordnerbaum nach Konten und Ordnern, prüfe die Kopfzeilen einzelner Nachrichten und grenze bei Bedarf den Zeitraum ein. Die Vorschau lädt keine externen Bilder.
3. **Ausgabe planen.** Schreibe eine gemeinsame PST oder trenne die Ausgabe nach Konto, Quellarchiv, Hauptordner oder Jahr. MBOX2PST prüft Schreibrechte und Speicherplatz und teilt große Ausgaben auf. Standardmäßig liegt die Zielgröße pro Teil bei 1.024 MiB.
4. **Nachrichten übertragen.** Der Konverter übernimmt unter anderem Absender, Empfängerrollen, Betreff, Versand- und Empfangszeiten, Lesestatus, Text, HTML, Inline-Bilder und Dateianhänge. Dubletten bleiben standardmäßig erhalten. Intern gelöschte Nachrichten kannst du getrennt wiederherstellen.
5. **Ergebnis kontrollieren.** Ein zweiter PST-Leser öffnet die geschlossenen Dateien. Die voreingestellte Vollprüfung vergleicht Ordner, Nachrichtenreferenzen, Metadaten, Text und HTML sowie SHA-256-Prüfwerte der dekodierten Anlagen. Die Ergebnisse stehen in HTML, JSON, JSONL und CSV bereit.

[Ausgabeoptionen ansehen](artifacts/Screenshots/11-Ausgabe.png) · [Abschlussbericht in der Anwendung](artifacts/Screenshots/13-Ergebnis.png) · [Beispiel mit beschädigter Nachricht](artifacts/Screenshots/20-Unvollständig.png)

### Was passiert bei einem Abbruch?

Du kannst die laufende Migration pausieren und fortsetzen. Nach einem Prozessabbruch prüft die Anwendung die Quellen erneut und baut die Ausgabe in einem neuen Auftragsordner auf. Ein benutzergebundenes Auftragsticket schützt die gespeicherten Einstellungen. Verwende nur einen vollständig geprüften Ergebnissatz.

## Schnellstart aus dem Quellcode

Das Repository enthält den Quellcode, Buildskripte, synthetische Testdaten und Prüfprotokolle. Für den Build brauchst du Windows 11 x64, PowerShell ab 7.4 und das .NET-10-SDK. Die [Einrichtungsanleitung](docs/Umgebung.md) beschreibt den automatisierten Aufbau, die Paketquellen und die optionalen Prüfwerkzeuge.

Im Projektstamm in PowerShell ausführen. Das Zielverzeichnis muss neu sein.

```powershell
./tools/Build.ps1 -Destination artifacts/Lokal
./artifacts/Lokal/Portable/MBOX2PST.exe
```

Der Build erzeugt einen portablen Programmordner, ein ZIP und ein MSI für die Benutzerinstallation. Die veröffentlichte Anwendung bringt ihre .NET-Laufzeit mit. Für die Konvertierung brauchst du weder eine Outlook- noch eine Thunderbird-Installation.

### Erste Testmigration

Wähle [`samples/Profil`](samples/Profil) als Quelle, alle Ordner und die gemeinsame Ausgabe mit vollständiger Prüfung. Lege als Ziel einen separaten lokalen NTFS-Ordner außerhalb der Quelle fest. Belasse Filter, Umbenennung und Dublettenentfernung in der Voreinstellung.

| Prüfpunkt | Erwartetes Ergebnis |
|---|---|
| Bestand | Zwei Konten, acht Mailboxen, 14 Nachrichten aus den Jahren 2013 bis 2026 |
| Ordner | Zehn logische Zielordner einschließlich der Konten und des Leerordners `A/Leer` |
| Anlagen | Ein Inline-Bild und zwei weitere Dateianhänge |
| Abschluss | 14 übernommen, keine Ausschlüsse, keine Fehler |

Die [Sollwerte](samples/Soll.json) enthalten unter anderem die historischen UTC-Zeitpunkte und die Hashwerte der Anlagen. Für einen Fehlerfall kannst du [`samples/Fehler/Defekt`](samples/Fehler/Defekt) separat einlesen. Erwartet werden zwei übernommene Nachrichten und ein dokumentierter Fehler.

Die Analyse ist auch ohne grafische Oberfläche möglich.

```powershell
./artifacts/Lokal/Portable/MBOX2PST.Cli.exe analyze ./samples/Profil
```

## Welche Nachweise liegen vor?

| Test | Gemessenes Ergebnis |
|---|---|
| Unabhängiger Einzelvergleich mit libpff | 14.000 Nachrichten und 3.000 Anlagen in zwei PSTs, keine Abweichung bei den geprüften Feldern |
| Viele kleine Nachrichten | 1.000.100 Nachrichten in 101 PSTs, 89,65 Sekunden einschließlich interner Prüfung |
| Große MBOX-Datei | 10,91 GB, 125.000 Nachrichten in 24 PSTs, 489,36 Sekunden und 180,2 MiB maximaler Arbeitssatz |

Die Messungen stammen aus synthetischen Testläufen auf einer Windows-11-VM. [Messverfahren](docs/Testergebnisse.md), [Testmatrix mit 75 Szenarien](docs/Testmatrix.md) und [technisches Review](docs/Review.md) dokumentieren auch Fehlversuche und offene Prüfungen.

## Datenschutz und Grenzen

- Der Konverter verarbeitet die gewählten Dateien lokal. Er benötigt keine Mailserver-Anmeldung und lädt keine Archive zu einem Cloud-Dienst hoch. Die optionale Purview-CSV bereitet einen späteren Import vor.
- Prüfe bei IMAP vor der Migration, ob alle benötigten Nachrichten und Anlagen lokal vorliegen. Eine vollständige Bilanz der gelesenen Dateien kann fehlende Serverdaten nicht erkennen. Maildir wird nicht konvertiert.
- Einzelne Nachrichten dürfen höchstens 192 MiB Rohdaten umfassen. Mehrdeutige Datumsangaben, beschädigte MIME-Inhalte und Sonderformate erfordern eine Kontrolle im Bericht.
- PSTs, Berichte und gegebenenfalls gesicherte Rohdaten enthalten vertrauliche Informationen. Verwende ein geschütztes Ziel. Halte reale Archive und Kundendaten aus dem Repository heraus.

## Technische Dokumentation

| Thema | Dokumente |
|---|---|
| Installation und Bedienung | [Windows-Installer](docs/Installer.md) · [Bedienkonzept](docs/Bedienkonzept.md) · [CLI](docs/CLI.md) |
| Konvertierungskern in C# und .NET 10 | [MBOX-Erkennung](docs/Quellen.md) · [PST-Writer und MAPI-Zuordnung](docs/Technik.md) · [Unabhängige Prüfung](docs/Unabhaengig.md) |
| Zielsysteme | [Prüfung mit klassischem Outlook](docs/Outlook.md) · [Import in Exchange Online](docs/Purview.md) |
| Einsatzentscheidung | [Anforderungen und Risiken](docs/Anforderungen.md) · [Lizenzen](docs/Lizenzen.md) · [Freigabebericht](docs/Freigabe.md) |

## Entwicklung

MBOX2PST wurde mit Unterstützung von **ChatGPT** programmiert. Die für dieses Projekt angegebene Bezeichnung lautet **„ChatGPT Astra 6.3“**.
