# MBOX2PST • Bedienkonzept für die Windows-Anwendung

Ein Techniker arbeitet zunächst mit einer lesbaren Kopie des Thunderbird-Profils. Er muss jederzeit erkennen können, welche Ordner ausgewählt sind, welches Archiv erzeugt wird und welche Ergebnisse er noch prüfen muss. Dieses Konzept benennt Entwicklungsziele. Für den tatsächlichen Prüfstand gelten die Testprotokolle.

## Arbeitsablauf

1. **Quellen**. Profilordner, Archivordner und einzelne Dateien in einer gemeinsamen Liste sammeln. Einträge lassen sich entfernen. Eine automatische Profilsuche braucht eine bewusste Auswahl vor der Analyse. Eine frühere Verarbeitung lässt sich von hier aus wieder aufnehmen. Die Ansicht zeigt die Hinweise zum Beenden von Thunderbird und zum vollständigen lokalen Abruf.
2. **Ordner**. Nach dem Scan einen hierarchischen Baum mit Ankreuzfeldern für Konten und Ordner anzeigen. Ein Klick auf eine Zeile wählt die Detailansicht, ein Klick auf ihr Kontrollkästchen ändert die Auswahl. Alle Nachkommen gemeinsam schalten, gemischte Elternzustände sichtbar machen. Bei einer Suche alle Vorfahren gefundener Knoten beibehalten, die Auswahl unverändert lassen. Größen und Zeiträume mit Bezugsbereich beschriften. Ein Profil kann Maildir, unvollständige IMAP-Ordner oder unbekannte Dateibereiche enthalten. Solche Hinweise müssen vor dem Start sichtbar sein.
3. **Ausgabe**. Ein gemeinsamer Bereich für Zielordner, Dateinamen und Aufteilung. Erweiterte Optionen gruppieren, Wirkung auf Datenumfang klar benennen. Gelöschte Nachrichten nur bei ausdrücklicher Auswahl wiederherstellen, Dubletten im Normalfall erhalten. Größen und Dateinamen vor dem Schreiben als Planung ausweisen. Keine Ausgabe in Quellen. Bei fehlgeschlagener Vorabprüfung die Einstellungen für die Korrektur behalten.
4. **Verarbeitung**. Während der Hintergrundarbeit keine Änderungen an den Quellen oder Optionen zulassen. Jede Anzeige beruht auf Ereignissen oder Zählern aus dem Auftrag. Schätzung erst bei aussagekräftigem Durchsatz. Verifikation als eigene Phase ausweisen. Eine angeforderte Pause oder ein Abbruch ist erst mit Bestätigung des Kerns wirksam. Kein erzwungenes Beenden mit noch offenen Schreibern.
5. **Ergebnis**. Geprüfte, eingeschränkte, ausgeschlossene, fehlgeschlagene und offene Nachrichten getrennt ausweisen. Farbe durch Text und Symbol ergänzen. Zum Ausgabeverzeichnis, zum Bericht und zur Folgeprüfung führen. Bei Abweichungen die kontrollierte Prüfung des Berichts vor jeder weiteren Verwendung empfehlen.

## Interaktion und Gestaltung

- Windows-Standardfenster mit skalierbaren, möglichst nativen WPF-Bedienelementen. Fortschrittsnavigation, Hauptarbeitsbereich und eine feste Aktionszeile. Primäre Aktion rechts. Zurück nur solange gefahrlos möglich. Lange Pfade umbrechen oder im Tooltip vollständig zugänglich machen.
- Segoe UI, abgestufte Schriftgrößen, gut sichtbarer Tastaturfokus. Dunkles und helles Erscheinungsbild. Blau #165B9F für den primären Vorgang, Petrol #008271 für positiv geprüfte Ergebnisse. Gelb und Rot kennzeichnen Hinweise und Fehler.
- Ausschließlich lokale Metadaten und Text anzeigen. Keine Darstellung von E-Mail-HTML, automatischen Bildabrufe oder anklickbaren Anhänge. Anzeigetexte als Daten behandeln. Im sichtbaren Testbestand ausschließlich synthetische Nachrichten verwenden.
- Das eigene Programmsymbol verbindet Briefumschlag und Datenarchiv. Originale Vektorgeometrie und Export mit WPF liegen in `tests/Desktop/Icon`. Neu erzeugen und sämtliche ICO-Auflösungen prüfen mit `dotnet run --project tests/Desktop/Icon -- src/Desktop/App.ico`. 16 bis 256 Pixel, eigenständige vereinfachte Geometrien für kleine Größen.

## Geplante Überprüfung

| ID | Durchführung | Soll |
|---|---|---|
| UI01 | WPF-Release in echter Fenstersitzung ausführen, Tastaturfokus und Startaktionen prüfen | Deutsche Texte und sichtbare Inhalte, Start einer leeren Migration gesperrt |
| UI02 | Synthetisches Profil und Einzeldateien auswählen, Einträge auch wieder entfernen | Keine still hinzugefügten Quellen, keine Änderungen an den Daten |
| UI03 | Profil analysieren, Unterordner abwählen, suchen und Suchbegriff löschen | Passende Anzahl, unveränderte Auswahl durch die Suche, Warnungen und Unicode sichtbar |
| UI04 | Ausgabe in das Profil versuchen, anschließend geeignetes lokales Ziel wählen | Problem verständlich, Korrektur im selben Auftrag möglich |
| UI05 | Wirksame Verarbeitung pausieren, fortsetzen und kontrolliert abbrechen | Fenster reagiert, Pause und Abbruch bestätigt, kein Erfolg bei Abbruch |
| UI06 | Gesamten Ablauf mit Referenzprofil durchführen und Bericht kontrollieren | Anzeige der tatsächlich erzeugten Dateien und Prüfresultate, Folgeverifikation möglich |
| UI07 | Fehlertest mit beschädigtem Bestand und mit geänderter Ausgabe | Keine vorbehaltlose Erfolgsmeldung |
| UI08 | Hell und dunkel, lange Dateinamen, kompakte und große Fenster prüfen | Keine verdeckten Aktionen, notwendige Scrollleisten bedienbar, Kontrast ausreichend |
| UI09 | 1366 × 768, 1920 × 1080, 2560 × 1440, 3840 × 2160 bei verfügbaren DPI prüfen | Native DPI-Tests getrennt von skalierten WPF-Renderings ausweisen |

Für die Abnahme sind reale Datenpfade und Ergebnisse erforderlich. Ein Bildschirmfoto belegt das Layout im aufgenommenen Zustand. Für Funktion, Inhaltsgleichheit und externe Kompatibilität sind zusätzliche Nachweise nötig.

## Durchgeführte Desktopprüfung am 22.12.2026

Auf der Windows-11-VM lief Version 0.8.0 mit .NET 10 im interaktiven Benutzerkonto. Der Monitor war auf 1920 × 1080 bei 96 dpi eingestellt. Die beiden Testprogramme erzeugten zusammen 28 Aufnahmen. `artifacts/Screenshots/21-Programmstart.png`, `22-Programmfenster.png` und `23-Dunkles-Programmfenster.png` stammen direkt aus dem separaten MBOX2PST-Prozess. Windows UI Automation löste dort die Analyse und den Designwechsel aus. Die Aufnahmen per PrintWindow zeigen jeweils das echte Anwendungsfenster einschließlich Titelleiste. Die übrigen Bilder stammen aus WPF RenderTargetBitmap des laufenden Fensters im Testprozess. Sie zeigen den tatsächlich erreichten Zustand der Bedienelemente.

| Test | Ergebnis B | Beleg in artifacts/Screenshots |
|---|---|---|
| UI01 | Ohne Quelle ist die Analyse gesperrt. Die VM hatte kein registriertes Thunderbird-Profil. Der entsprechende Hinweis erschien. Das eigenständige Programm lief, reagierte und wurde regulär beendet. | 01, 02, 21–23 |
| UI02 | Doppelte Pfade wurden nur einmal gelistet. Entfernen der zweiten Quelle gelang. Eingabe über Startargumente, das reguläre Profil blieb bytegleich. | 03, 21 |
| UI03 | 1 Quelle, 2 Konten, 8 Ordner, 14 Nachrichten. Konto abgewählt und erneut ausgewählt, nach Inbox gesucht, erste zwei Nachrichten als Textvorschau mit UTC-Zeit und Unicode kontrolliert. | 04–07 |
| UI04 | Ziel innerhalb des ausgewählten Profilordners blockiert. Lokales separates NTFS-Ziel anschließend akzeptiert. | 08–12 |
| UI05 | Bei einer MBOX mit 28.000 synthetischen Nachrichten während der Konvertierung Durchsatz und Restzeit beobachtet. Pause vom Kern bestätigt, danach erfolgreich fortgesetzt und absichtlich abgebrochen. | 16–18 |
| UI06 | Je Konto eine PST mit 7 Nachrichten. Die Summe entspricht 14 konvertierten Nachrichten, null Fehlern und null Ausschlüssen. Erneute Verifikation bestanden. | 13–14 |
| UI07 | Ein zusätzliches Byte in einer ausschließlich zu diesem Test erzeugten PST wurde erkannt. Fehlerarchiv separat migriert. 2 Nachrichten übernommen und 1 Fehler. Anzeige „Unvollständig“. | 15, 19–20 |
| UI08 | Hell und dunkel, lange Zielpfade und 780 × 525 als minimale Fenstergröße. Bei geringem Platz bleiben die Aktionsknöpfe erreichbar, Einstellungen scrollen. Nachgebessert wurden Kontrast der Befehle im dunklen Modus, Umbruch langer Zielpfade, Singularformen und die Überschrift im Pausenzustand. Danach erneut geprüft. | 01–02, 07–11, 17 |
| UI09 | Für 1366 × 768 bei 100 %, 1920 × 1080 bei 125 %, 2560 × 1440 bei 150 % und 3840 × 2160 bei 200 % wurden Fenstergröße und WPF-Renderauflösung variiert. | 10-Ausgabe-* |

Die vier Geometrieprüfungen berücksichtigen Fensterrahmen und Platz für die Taskleiste. Die erzeugten Bitmaps enthalten die jeweilige Clientfläche. Native DPI-Wechsel und weitere reale Displaykonfigurationen bleiben offen. Die Dateiauswahldialoge, Drag-and-drop, das Menü registrierter Profile, der Wiederaufnahmedialog und die Shell-Aktionen zum Öffnen der Berichte waren außerhalb des automatisierten UI-Ablaufs. Windows-Dialoge folgen der Anzeigesprache des Betriebssystems. Eine vollständige Tastatur- und Screenreader-Abnahme steht aus.

### Erneuter Test

Im Projektstamm in PowerShell mit .NET 10 SDK und interaktiver Windows-Sitzung ausführen. Für den Lastfall rund 500 MiB freien Platz bereithalten. Jeder Durchlauf nutzt einen eigenen Ordner unter `.work/desktop/test-*`. Nur synthetische Quellen verwenden. Eine der eigens erzeugten Test-PSTs wird für die Negativprüfung absichtlich verlängert. Keine dieser Prüfdateien an Kunden ausliefern.

```powershell
New-Item -ItemType Directory -Force artifacts/Screenshots | Out-Null
dotnet build tests/Desktop/Run -c Release -m:1
dotnet build tests/Desktop/Native -c Release -m:1
./tests/Desktop/Run/bin/Release/net10.0-windows/Run.exe 2>&1 | Tee-Object artifacts/DesktopTest.txt
if ($LASTEXITCODE) { throw 'WPF-Test fehlgeschlagen' }
./tests/Desktop/Native/bin/Release/net10.0-windows/Native.exe 2>&1 | Tee-Object artifacts/DesktopNative.txt
if ($LASTEXITCODE) { throw 'EXE-Test fehlgeschlagen' }
```

Der erste Test führt eine reguläre App-Instanz aus und bedient Schaltflächen über WPF-Automation-Peers. Er verwendet die Referenzdaten in `samples/Profil` und `samples/Fehler`. Der zweite Test startet standardmäßig die gebaute EXE des Desktop-Projekts. Optional kann der absolute Pfad zur eigenen veröffentlichten MBOX2PST.exe als einziges Argument übergeben werden. Zeitwerte und Prüfsummen können zwischen Testläufen abweichen. Die Protokolle enthalten auch einzelne technische Zustandsprüfungen wie die Verfügbarkeit einer Schaltfläche. Ihre Zeilenanzahl entspricht keiner Anzahl unabhängiger Testfälle.
