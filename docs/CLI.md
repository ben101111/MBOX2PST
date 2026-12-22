# MBOX2PST.Cli 0.9.0 für Windows 11 x64

Die Konsolenanwendung im Programmordner nutzt denselben Konvertierungskern wie die Desktopversion. Sie arbeitet lokal und startet bei `convert` ohne Rückfrage. Zuerst Thunderbird vollständig synchronisieren, schließen und eine Sicherung erstellen. Ein lokales, geschütztes NTFS-Ziel außerhalb aller Quellen wählen. Die praktische Freigabe mit klassischem Outlook steht aus.

Die Standardsprache ist Englisch, unabhängig von der Desktop-Auswahl. `--language de` behält deutsche Meldungen, Statuswerte und Dateinamen bei. Englisch verwendet z. B. `Archive_001.pst`, `Job.json`, `Result` und `Report.html`. Die Datumsangaben bleiben im Format `JJJJ-MM-TT`.

## Erster Durchlauf in PowerShell

Im Verzeichnis der Anwendung ausführen. Die Pfade in den ersten drei Zeilen anpassen. Mehrere Quelldateien, Profilordner oder Archive können gemeinsam angegeben werden. Der Zielordner muss existieren.

```powershell
$cli = '.\MBOX2PST.Cli.exe'
$quellen = @('C:\Migration\Profil', 'D:\Sicherung\Archiv.mbox')
$ziel = 'C:\PST'
& $cli --language de --help
& $cli --language de analyze @quellen
& $cli --language de plan @quellen --output $ziel --split account
```

Die Analyse listet logische Pfade, Stückzahlen, Bytegrößen und Quelldateien auf. Die Vorabprüfung kontrolliert unter anderem Quelldateien, Schreibzugriff und Platzbedarf. Sie legt eine temporäre Schreibprobe im Ziel an. Die Vorschau zeigt nur die ersten Teile und bei Jahresarchiven die Eckjahre. Die Größe einzelner Nachrichten und die PST-Verwaltungsdaten können eine Zielgröße überschreiten.

Erst nach Prüfung der Hinweise konvertieren. Das folgende Beispiel setzt die Kontenaufteilung fort und kontrolliert danach die erzeugten Dateien anhand des Manifests.

```powershell
$antwort = & $cli --language de convert @quellen --output $ziel --split account --json
$code = $LASTEXITCODE
if ($code -notin 0,3,4) { throw "Migration fehlgeschlagen (Exit $code)" }
$auftrag = $antwort | ConvertFrom-Json
$auftrag | Format-List Status, Directory, Converted, WithWarnings, Excluded, Failed
& $cli --language de verify $auftrag.Directory
if ($LASTEXITCODE -ne 0) { throw 'Integritätsprüfung fehlgeschlagen' }
if ($code -ne 0) { Write-Warning 'Vor weiterer Verwendung alle Abweichungen im Bericht klären.' }
```

## Auswahl und Einstellungen

- Ohne `--folder` werden alle erkannten Ordner gewählt. Das Argument nimmt einen logischen Ordnerpfad aus `analyze` inklusive seiner Unterordner an. Mehrfach verwendbar, etwa `--folder A/Projekte --folder B/Inbox`. Für das mitgelieferte Einzelprofil ergibt das acht ausgewählte und sechs ausgeschlossene Nachrichten. Die Reihenfolge der Quellen beibehalten, da gleichnamige Konten Zusätze erhalten können. Keine Platzhalter verwenden.
- `--from 2014-01-01 --to 2016-12-31` begrenzt den Zeitraum auf inklusive UTC-Tage. Ausgeschlossene Nachrichten stehen im Protokoll.
- `--name Archiv` bestimmt den Dateistamm. Für `--split` stehen `together` für eine gemeinsame Ausgabe, `account` pro Konto, `archive` pro Quelle, `topfolder` pro Hauptordner und `year` pro Jahr zur Wahl. `--max-mib` hat den Bereich 1 bis 2048 und die Vorgabe 1024. Auch bei gemeinsamer Ausgabe sind mehrere Teile möglich.
- Standard ist `--check full`. Die reduzierten Prüfungen `metadata` und `structure` ergeben einen Warnhinweis. `--map` benennt Standardordner deutsch.
- `--deduplicate` schließt ausschließlich bytegleiche MIME-Nachrichten innerhalb derselben Mailbox aus. `--recover-deleted` rettet intern gelöschte Nachrichten in einen getrennten Bereich. `--save-errors` legt Rohdaten fehlerhafter Nachrichten ab, die auch gelöschte Inhalte enthalten können. Alle drei Optionen sind standardmäßig aus.
- `--customer`, `--project` und `--technician` ergänzen Berichtsangaben. `--mailbox test@example.org` erzeugt eine lokale Zuordnung für Microsoft 365. Bei zusätzlichem `--archive` ist das Archivpostfach das Ziel. Es erfolgt kein Upload.
- `--json` schreibt das Ergebnis als UTF-8-JSON auf die Standardausgabe. Fortschritt und Fehler laufen über den Fehlerkanal. `--quiet` unterdrückt den Fortschritt. Bei JSON-Ausgabe sind fachliche Warnungen im jeweiligen Ergebnis enthalten. Für Skripte den Exitcode unmittelbar nach jedem Aufruf sichern. Namen und Pfade können über Prozessliste, Konsolenverlauf und umgeleitete Ausgabe sichtbar werden. Keine Geheimnisse übergeben, Protokolle schützen.
- `verify` kontrolliert den eigenen Ergebnisordner gegen sein Manifest, die Bilanz und die PST-Struktur. Ein positives Resultat belegt die geprüfte Konsistenz. Die ursprüngliche Nachrichtenvollständigkeit und frühere Warnungen im Migrationsbericht separat kontrollieren. Ausschließlich vertrauenswürdige Ergebnisordner verwenden.

## Unterbrechung und Exitcodes

Mit Strg+C einen kontrollierten Abbruch anfordern und das Ende des Prozesses abwarten. Bei abrupt geschlossenem Terminal kann ein älterer Status zurückbleiben. Unvollständige Dateien nie als Ergebnis verwenden. Bei vorhandener Auftragsdatei mit demselben Windows-Benutzerkonto fortsetzen. Der Kern prüft die Quellen erneut und erstellt die Ausgabe in einem neuen Auftragsordner. Der ursprüngliche unterbrochene Ordner bleibt erhalten.

```powershell
& $cli --language de resume 'C:\PST\Migration-Beispiel\Auftrag.json'
```

| Exit | Bedeutung |
|---|---|
| 0 | Angeforderter Schritt erfolgreich. Bei `verify` bezieht sich dies ausschließlich auf die Folgeprüfung. |
| 1 | Verarbeitung fehlgeschlagen, etwa ungültiges Ziel, geänderte PST oder bereits abgeschlossener Auftrag |
| 2 | Ungültiger Aufruf oder unbekannte Ordnerauswahl |
| 3 | Ergebnis mit Warnungen oder dokumentierten Abweichungen |
| 4 | Unvollständiges Migrationsergebnis oder Analyse ohne Mailboxen |
| 130 | Durch den Prozess bestätigter Abbruch |

## Lokaler Nachweis am 22.12.2026

Aus dem Projektstamm in PowerShell 7.4 oder neuer. Der Test erzeugt unter `.work/desktop/cli` einen eigenen synthetischen Testbestand und verändert für den letzten Negativtest eine der frisch erzeugten Test-PSTs.

```powershell
dotnet build src/Cli -c Release -m:1
./tests/Cli/Test-Cli.ps1
```

Der optionale Parameter `-Cli` wählt eine eigene veröffentlichte MBOX2PST.Cli.exe. Die ursprünglichen 18 Aufrufe für Version 0.8.0 des Skripts gegen die Release-Kompilierung bestanden. Nachweis in `artifacts/CliTest.txt`. Das Referenzprofil ergab 14 Nachrichten und zwei Konto-PSTs. Die Analyse zweier einzelner Quellen ergab fünf Nachrichten. Der Datumsfilter ergab drei. Die Ordnerauswahl, die Erzeugung der Zuordnungsdatei und die Wiederholungsprüfung bestanden. Erwartete Warnungen, das beschädigte Archiv, fehlerhafte Optionen, Ziel innerhalb der Quelle, fehlendes Manifest, abgeschlossener Auftrag und manipulierte PST ergaben die vorgesehenen abweichenden Exitcodes.

Zusatzprüfung in der VM, Nachweis B. Der mit dem Desktoptest unterbrochene Auftrag über 28.000 synthetische Nachrichten wurde über `resume` abgeschlossen. Die drei Teile enthalten 10.000, 10.000 und 8.000 Nachrichten, ohne gemeldete Fehler. Die Folgeprüfung bestand. Eine weitere Fortsetzung desselben Tickets wurde mit Exit 1 abgelehnt. Lokal liegt die Ausgabe in `.work/desktop/cli/resume.json`. Bei einem Abbruchversuch im Pseudoterminal endete die gesamte Prozessgruppe abrupt und der Status blieb auf Konvertierung. Ein gezielt an eine isolierte Testkonsole gesendetes Windows-Signal CTRL_C_EVENT ergab dagegen Exit 130 und den Status „Unterbrochen“. Protokoll unter `.work/desktop/cli/Interrupt/Signal.log`. Diese Prüfung bestätigt nur die kontrollierte Behandlung des zugestellten Signals.
