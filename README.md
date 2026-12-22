# MBOX2PST 0.8.0 für Windows 11 x64

**Funktionsfähige Entwicklungsversion für Tests mit Archivkopien.** Das Programm überträgt lokal gespeicherte Thunderbird-MBOX-Dateien in neue Unicode-PSTs und gleicht die geschriebenen Inhalte mit einem zweiten PST-Leser ab. Die praktische Freigabe mit klassischem Outlook und die unabhängige Abnahme auf einem frischen Windows-System stehen aus.

## Start auf der Entwicklungs-VM

- [Lokale Startseite](Release/Start.html) mit Handbuch, Beispiel und Nachweisen öffnen.
- Den vollständigen Ordner [Release/Portable](Release/Portable) verwenden und MBOX2PST.exe starten oder das MSI im Benutzerkontext installieren. Die eigene ausführbare Software und das Paket sind unsigniert.
- Zum Kennenlernen nur **Release/Beispiel/Profil** wählen. Als Ziel ein separates, geschütztes NTFS-Verzeichnis angeben. Alle Ordner markieren und die gemeinsame Ausgabe mit vollständiger Prüfung verwenden. Erwartet werden zwei Konten, acht Mailboxen, 14 Nachrichten und drei Anlagen bei null Abweichungen. Die Sollwerte stehen in samples/Soll.json.
- Die fertige Datei über „Erneut prüfen“ kontrollieren. Für die spätere Sichtkontrolle in einem isolierten Outlook-Profil eine Kopie verwenden. Alte Daten unverändert behalten.

## Quellen, Technik und Prüfungen

| Aufgabe | Einstieg |
|---|---|
| Inbetriebnahme und Sicherung | [Administratorhandbuch](docs/Handbuch.md), [Installation](docs/Installer.md), [Kommandozeile](docs/CLI.md) |
| Produktentscheidung treffen | [Freigabebericht](docs/Freigabe.md), [Anforderungen und Risiken](docs/Anforderungen.md), [Lizenzen](docs/Lizenzen.md) |
| Quell- und Zielverhalten verstehen | [Technik und MAPI](docs/Technik.md), [MBOX](docs/Quellen.md), [Bedienkonzept](docs/Bedienkonzept.md) |
| Nachweise prüfen | [Testmatrix](docs/Testmatrix.md), [Messungen](docs/Testergebnisse.md), [Review](docs/Review.md), [Unabhängige Gegenprobe](docs/Unabhaengig.md) |
| Externe Abnahmen durchführen | [Outlook](docs/Outlook.md), [Exchange Online](docs/Purview.md) |
| Entwicklung wiederaufnehmen | [VM einrichten und bauen](docs/Umgebung.md) |

## Projektaufbau

- **src/Core** enthält die Quellenanalyse, MIME- und MAPI-Abbildung, Aufträge, Writer-Anbindung, Rückleseverifikation und Berichte. **src/Desktop** und **src/Cli** nutzen dieselbe Bibliothek.
- **tests** enthält Regression, Generatoren, Prüfer, Quelltests, interaktive Desktoptests und den isolierten Machbarkeitsversuch. **samples** enthält nur künstliche Daten. **tools** enthält die Einrichtung, Paketierung und Installationsprüfung.
- **Release** ist die lokale Auslieferung, **artifacts** enthält Messungen und Bilder. Die beiden Verzeichnisse werden separat vom Quellcode gepflegt. Das Quellarchiv enthält alle versionierten Dateien. Nach dem Entpacken auf einer neuen VM sind die Links in den Lieferordner erst nach gesonderter Bereitstellung des Pakets nutzbar.
- **.work** enthält flüchtige lokale Prüfbestände und Werkzeuge. Bei Wiederaufnahme Git-Status, letzte Änderungen, den Freigabebericht und die Testmatrix prüfen. Für Änderungen an den Abhängigkeiten und der Zuordnung stets eine neue Testausgabe erstellen.

Im Projektstamm in PowerShell x64 zuerst `./tools/Setup.ps1 -Independent` und dann in PowerShell 7.4 oder neuer `./tools/Build.ps1 -Destination artifacts/NeuerBuild` ausführen. Für die reine Anwendung ist keine Entwicklungsumgebung erforderlich. Keine realen Kundendaten in Repository, Testprotokolle oder Lieferpakete aufnehmen.
