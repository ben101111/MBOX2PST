# MBOX2PST 0.8.0 · Entwicklungs- und Freigabebericht

**22. Dezember 2026 laut Entwicklungs-VM · Windows 11 x64 · Funktionsfähige Entwicklungsversion**

**Entscheidung für ein IT-Systemhaus**  
Die Ausgabe ist für kontrollierte Testmigrationen mit freigegebenen Archivkopien geeignet. Eine geschäftskritische Kundenmigration mit anschließender Ablösung der Originale würde ich auf diesem Stand nicht verantworten. Es fehlen insbesondere die Prüfung in klassischem Outlook und die unabhängige Installation auf einem sauberen Windows-System. Auch die lokale Vollprüfung kann nicht erkennen, welche Daten bereits vor dem Einlesen im Thunderbird-Archiv fehlten.

Das Testprofil mit zwei Konten wurde zu einer echten Unicode-PST konvertiert. Zwei Lesewege bestätigten die geprüften Nachrichten und Anlagen. Das vergrößerte Mischprofil mit 14.000 Nachrichten und 3.000 Anlagen bestand zusätzlich einen unabhängigen Einzelvergleich. Dies belegt die getestete Abbildung. Eine Freigabe für konkrete Outlook-Versionen setzt ein praktisches Öffnen, Benutzen und erneutes Öffnen ohne Reparatur voraus.

## 1–3 · Architektur, Auswahl und PST-Erzeugung

Die deutschsprachige WPF-Anwendung und die CLI verwenden eine gemeinsame C#-Bibliothek für .NET 10 x64. Der Kern liest lokale Dateien bereichsweise, bildet die MIME-Inhalte mit MimeKit.Core 5.2.0 ab und schreibt mit **PstBuilder 1.3.0** neue Unicode-PSTs der Version 23. Ein Schreiber je Datei arbeitet sequenziell. Meziantou.Framework.Email 1.0.4 öffnet die geschlossenen Dateien und prüft sie vor der Verzeichnisfreigabe. Zusätzlich kam libpff 20261030 nur in der Qualitätssicherung zum Einsatz.

Entscheidend waren die praktische Unicode-Ausgabe ohne lokale Office-Installation, geprüfte historische Zeitwerte, Binärtreue der Testanlagen und mögliche Weitergabe der gebündelten Bibliotheken. Der getestete alternative Writer scheiterte beim unabhängigen Öffnen. WPF ermöglicht die Windows-Integration und einen getrennten Hintergrundablauf. Ein schwerer Fehler im Writer kann weiterhin den ganzen Prozess betreffen. Siehe [gewichteter Vergleich und Feldzuordnung](Technik.md).

Nachweise in diesem Bericht entsprechen A für Herstellerdokumentation, B für eigene Versuche, C für den Kompatibilitätsvergleich über eine unabhängige Implementierung, D für offene Annahmen und E für fehlende externe Voraussetzungen. Auch die Prüfungen mit unabhängigen Bibliotheken wurden auf derselben VM durchgeführt. Es liegt keine externe Zertifizierung vor.

## 4–7 · Umgebung und Kompatibilität

| Bereich | Ergebnis |
|---|---|
| Entwicklungswerkzeuge | B. SDK 10.0.405, Roslyn 5.9, PowerShell 7.7, Git, MakeCab und Windows Installer waren vorhanden. NuGet-Pakete wurden lokal wiederhergestellt. CPython und libpff wurden als Prüfwerkzeuge im Arbeitsbereich entpackt. [Inventar und Einrichtung](Umgebung.md) |
| Änderungen an der VM | B. Mozilla Thunderbird 162.0 x64 Deutsch und Mozilla Maintenance Service 162.0 wurden zur Quellenprüfung installiert und verbleiben in der VM. Die MBOX2PST-Testinstallation wurde entfernt. Keine Kundenkonten eingerichtet, kein Office gekauft, kein Signaturzertifikat installiert |
| Zielsystem | Windows 11 x64, lokales beschreibbares NTFS-Ziel außerhalb der Quellen, gewöhnlicher Benutzer. Laufzeit 10.0.16 im Lieferumfang. Kein Laufzeitdownload vorgesehen. Ausreichend Reserve für Rohdaten, Berichte, Arbeitsstände, mögliche Wiederholungen und Prüfkopien vorsehen. Keine belastbare Mindest-RAM-Grenze ermittelt |
| Thunderbird | B und C für Referenzdaten. Profilordner, Mail, ImapMail, lokale Archive, einzelne Dateien, MBOX mit und ohne Endung, mehrere Konten, Leerordner, Unterordner über .sbd und manuell gewählte Sonderpfade. Test mit echtem Thunderbird 162.0 und isolierter Profilkopie. [Quellen und Grenzen](Quellen.md) |
| Outlook | E. Keine Office-Version für produktive Nutzung freigegeben. Nur neues Outlook 1.2026.1201.200 vorgefunden, keine autorisierte klassische Installation mit isoliertem Profil. Klassisch x64, x86 und neues Outlook bleiben gesonderte Zieltests. Keine Abhängigkeit des Writers von der Office-Architektur. [Prüfplan](Outlook.md) |
| Microsoft 365 | A für das dokumentierte Importverfahren, B für die lokale CSV-Erzeugung, E für einen echten Import. Keine Mandantenanmeldung, kein Upload. [Rollen, Grenzen und Importkontrolle](Purview.md) |

## 8 · Release Notes

- Quellen und Konten per Auswahl oder Profilsuche hinzufügen. Suchbarer Ordnerbaum, Mehrfachwahl, UTC-Datumsfilter, passive Metadatenvorschau, helle und dunkle Darstellung.
- Lokale Analyse, Prüfung von Schreibzugriff und Platzbedarf, gemeinsame oder nach Konto, Archiv, Hauptordner oder Jahr getrennte Ausgabe. Begrenzung auf 1 bis 2.048 MiB als Zielwert, Standard 1.024 MiB. Zusätzliche Teilung nach höchstens 10.000 Positionen je Batch.
- Empfängerrollen, Header, unterstützte Zeit- und Statuswerte, Text, HTML, reguläre Anlagen und Inline-Daten übertragen. Standardmäßig alle Dubletten erhalten. Optional bytegleiche MIME-Inhalte innerhalb einer Mailbox ausschließen, gelöschte Instanzen getrennt retten oder Problemzonen als Rohdaten sichern.
- Pause, Abbruch, geschütztes Auftragsticket und kontrollierter Neuaufbau. Kein Anhängen an eine Teil-PST. Struktur-, Metadaten- und Vollprüfung, Vollprüfung als Vorgabe. Getrennte Folgeprüfung anhand des Manifests.
- Berichte in HTML, JSON und CSV, instanzbezogene Prüfdaten in JSONL, optionale Purview-Zuordnung für eine Zieladresse je Auftrag. PDF-Druck über den Browser. Die Anwendung versendet keine Nachrichten und führt keine Anhänge aus.

## 9–13 · Abnahme und gemessene Leistung

Die [Matrix](Testmatrix.md) weist **64 bestandene, acht blockierte, zwei nicht ausgeführte und einen nicht anwendbaren Fall** im vorgeschriebenen Katalog aus. Sie enthält sechs zusätzliche Risikoprüfungen. Diese Zahlen sind keine Aussage zur prozentualen Produktreife. [Messwerte und Fehlversuche](Testergebnisse.md), [Review](Review.md) und die Rohprotokolle unter Pruefung dokumentieren die Grenzen.

| Nachweis | Tatsächliches Ergebnis |
|---|---|
| B und C, Referenz | Zehn logische Ordner einschließlich der beiden Konten, 14 Nachrichten aus 2013 bis 2026, drei Anlagen, null berichtete Differenzen. Schließen und erneutes Lesen mit libpff. Separate Probe aus der MSI-Installation |
| B und C, Mischprofil | 14.000 einzeln unabhängige Referenzen, alle unterstützten Sollfelder einschließlich Zeiten und 3.000 Anlagen verglichen. Kein veränderter Quellhash |
| B, Last | 100.000 kleine Nachrichten in 12,75 und 13,06 Sekunden. 1.000.100 in 89,65 Sekunden, 101 Teile. 4.427.400.000 Byte in 159,65 Sekunden. Korrigierter 10.909.250.000-Byte-Lauf in 489,36 Sekunden, 24 Teile, 180,2 MiB Spitzenarbeitssatz. Zusätzlicher externer Leser für Zählungen und Stichproben auf ausgewählten Lastläufen |
| B, Fehler und Wiederaufnahme | Unterprozess während Verifikation beendet, neu aufgebaut und weitere Fortsetzung gesperrt. Abbruch, Quellenänderung, unzulässige Pfade, Rechtefehler, defekte Inhalte und manipulierte Ergebnisse gezielt erprobt |
| B, Bedienung und Verteilung | WPF-Ablauf, native Startprobe, 28 Aufnahmen einschließlich zusätzlicher Renderings, zwei Thunderbird-Aufnahmen. Benutzerinstallation, Testupgrade, blockiertes Downgrade, Reparatur, erneute Installation und Entfernung mit Erhalt der erzeugten PST. Nachbildung der Vorversion mit Paketversion 0.7.9 |
| B, Build | ZIP nach Entpacken 280 von 280 Dateien gleich. Neuaufbau mit identischen Eingabebytes und festgelegtem Build-Pfad ebenfalls 280 von 280. Die Container selbst sind nicht byteidentisch |
| Frühere Fehlschläge | Fehler im Referenzgenerator, unlesbare Namenstabelle, Adress- und Datumsgrenzen, Wettlauf bei Quelländerungen, Austausch einer Statusdatei, ungeprüfte Zusatzdatei, ungültige Fenstermessung und zu große Ausgabeteile. Ursachen und durchgeführte Gegenproben im Messbericht und Review |
| Offene Versuche | T041 SMB-Unterbrechung, T047–050 klassisches Outlook, T051 Testmandant, T052 und T061 frisches System ohne SDK. T055 nur nativ 100 %, übrige Skalierungen als Renderings. T056 kein mehrstündiger Dauerlauf. T064 keine COM-Bitness-Abhängigkeit |

## 14–15 · Verbleibende Risiken und Schutzmaßnahmen

**Vollständigkeit.** Eine E-Mail kann außerhalb der Bilanz bleiben, etwa bei widersprüchlichen Trennzeilen, fehlender lokaler IMAP-Kopie, ausgelassenen Verzeichnissen oder nicht lesbaren Dateibereichen. Ein defekter Bereich kann mehrere Instanzen umfassen. Für ein Kundenarchiv sind Konto-, Ordner- und Nachrichtensollzahlen aus einer unabhängigen Bestandsaufnahme erforderlich. Jede Warnung und jede Differenz einzeln klären. Keine Komprimierung oder Reparatur der Originale vornehmen.

**Inhalt und Chronologie.** Binärhashes ab der Dekodierung erkennen spätere Änderungen. Fehler durch bereits falsche MIME-Angaben, uneindeutige Zeichensätze, HTML, proprietäre Anlagen und verlorene Kontextinformationen bleiben möglich. Ohne eindeutige historische Angaben werden Ersatzwerte markiert oder die Nachricht abgewiesen. Die Erstellung und letzte Änderung werden aus der ermittelten Zustellung angenähert. Lokale Anzeige, Antwortverhalten, Mehrfachabsender und Sonderklassen im Client sind offen. Die S/MIME-Probe belegt die Erhaltung zweier Testobjekte. Signaturvertrauen und Darstellung im Ziel sind gesondert zu prüfen.

**Ordner und Grenzen.** Kollisionen führen zu nummerierten Namen und Hinweisen. Eine andere physische Ablage als in der früheren Thunderbird-Ansicht bleibt möglich. Maildir, reine CR-Dateien und vollständige Auswertung von .msf-Metadaten gehören nicht zum freigegebenen Umfang. Höchstens 192 MiB Rohbereich je Nachricht, 1 MiB Kopf, 1.000 Empfänger, 1.000 MIME-Elemente, 32 MIME-Ebenen, 250 reguläre Anlagen. Einzelobjekte und Verwaltungsdaten können das gewählte Teilziel überschreiten. Große Einzelobjekte benötigen zusätzliche Arbeitsspeicherkopien. Keine Freigabe für 50 oder 100 GiB.

**Wiederanlauf.** Ein Ticket gilt im selben Windows-Benutzerkontext. Die neue Ausgabe entsteht nach Prüfung der ausgewählten Quellen vollständig neu. Stromausfall zwischen Veröffentlichung und Kennzeichnung des Vorgängers, absichtlich getrennte Aufträge oder der gemeinsame Import mehrerer Versuche können zu Dubletten führen. Nur einen abgeglichenen Ergebnissatz verwenden. Reste alter Versuche gesondert schützen.

**Fehler und Integrität.** Identität, Bytebereich und Verarbeitungsentscheidung sind für erkannte Datensätze nachvollziehbar. Ungelesene oder nicht erkannte Daten und ein harter Abbruch können Lücken hinterlassen. Eine lokal akzeptierte PST kann in Outlook trotzdem eine Reparatur verlangen. Ein Bericht mit Status Unvollständig oder ungeklärten Hinweisen ist keine Abnahme. Eine spätere erfolgreiche Manifestprüfung ändert daran nichts.

**Datenschutz.** Originale nur auf schreibgeschützter Kopie verarbeiten. App und Prüfwerkzeuge arbeiteten mit künstlichen Daten. E-Mail-Inhalte, PSTs, Rohdaten und Berichte bleiben sensible Klartextdaten. DPAPI schützt das Ticket. Verzeichnisse, Backups, Windows-Diagnosedienste und Zugriff auf den Rechner separat absichern. Eine unabhängige Integritätsliste aufbewahren. Nicht alle gleichzeitig veränderten Vergleichsdaten lassen sich ohne externe Vertrauensbasis erkennen.

## 16 · Lizenzen und Kosten

Die eingesetzten Produktbibliotheken sind mit MIT-Hinweisen und ergänzenden Drittanbietertexten erfasst. Kein kostenpflichtiger Writer und keine erworbene Lizenz. Vor Vertrieb eigene Vertragsbedingungen, Zurechnung der Hinweise, Signatur, Wartung und Zielsystemlizenzen klären. Das vorliegende Programm und das MSI sind unsigniert. Die [Lizenzübersicht](Lizenzen.md) dokumentiert den Nutzungsumfang und die getrennten Prüfwerkzeuge.

## 17–18 · Installation und erste Migration

1. Prüfsummen gegen eine gesicherte Liste vergleichen. Den gesamten Ordner Portable verwenden oder das MSI für den Benutzer installieren. Keine Sicherheitsrichtlinie umgehen.
2. MBOX2PST.exe starten, den mitgelieferten Ordner Beispiel/Profil auswählen und analysieren. Zwei Konten und acht Mailboxen mit insgesamt 14 Nachrichten erwarten.
3. Alle Ordner markieren. Gemeinsame Ausgabe in ein separates lokales NTFS-Ziel, Name Archiv, Vollprüfung ohne Filter und ohne Sonderoptionen. Nach Vorabprüfung starten.
4. Übernahmen, Ausnahmen und Ordner mit Soll.json vergleichen. „Erneut prüfen“ ausführen. Für einen absichtlich fehlerhaften Fall die Datei Beispiel/Fehler/Defekt separat testen. Erwartet werden zwei übernommene und eine fehlgeschlagene Nachricht.
5. Als Nächstes eine Kopie der geprüften PST in einem lizenzierten Testprofil öffnen. Alle Zielprüfungen einschließlich eines Clientneustarts protokollieren. [Vollständiges Handbuch](Handbuch.md).

## 19–20 · Auslieferung in der VM

| Inhalt | Vollständiger lokaler Pfad |
|---|---|
| Einstieg | `C:\Development\MBOX2PST\Release\Start.html` |
| Programm | `C:\Development\MBOX2PST\Release\Portable\MBOX2PST.exe` |
| Konsole | `C:\Development\MBOX2PST\Release\Portable\MBOX2PST.Cli.exe` |
| Installationspaket | `C:\Development\MBOX2PST\Release\MBOX2PST-0.8.0-win-x64.msi` |
| Portable Fassung | `C:\Development\MBOX2PST\Release\MBOX2PST-0.8.0-win-x64-portable.zip` |
| Quellen, Build und Tests | `C:\Development\MBOX2PST\Release\MBOX2PST-0.8.0-Quellcode.zip` |
| Versions- und Komponentenliste | `C:\Development\MBOX2PST\Release\Portable\SBOM.csv` |
| Lizenztexte | `C:\Development\MBOX2PST\Release\Portable\Lizenzen` |
| Prüfsummen | `C:\Development\MBOX2PST\Release\SHA256SUMS.txt` |
| Admin-Handbuch | `C:\Development\MBOX2PST\Release\Dokumentation\Handbuch.html` |
| Freigabebericht | `C:\Development\MBOX2PST\Release\Dokumentation\Freigabe.html` |
| Testmatrix | `C:\Development\MBOX2PST\Release\Dokumentation\Testmatrix.html` |
| Rohprotokolle | `C:\Development\MBOX2PST\Release\Pruefung\Tests` |
| Bildschirmaufnahmen | `C:\Development\MBOX2PST\Release\Pruefung\Screenshots` |
| Synthetisches Profil | `C:\Development\MBOX2PST\Release\Beispiel\Profil` |
| Sollwerte | `C:\Development\MBOX2PST\Release\Beispiel\Soll.json` |
| Beispiel-PST | `C:\Development\MBOX2PST\Release\Beispiel\Ausgabe\Migration-20261222-162115-b795b3657d44\Ergebnis\Archiv_001.pst` |
| Beispielbericht | `C:\Development\MBOX2PST\Release\Beispiel\Ausgabe\Migration-20261222-162115-b795b3657d44\Ergebnis\Bericht.html` |

Das Beispiel ist vollständig synthetisch. Die abgeschlossene Auftragsdatei dient der lokalen Nachvollziehbarkeit und ist benutzergebunden. Für einen neuen Test den Profilordner wählen. Der Prüfwert der ausgelieferten PST lautet `9FA3E0D12B1326841445073721A02484A489B431325ED46F00F083FF6DB5A53F`. Neue Läufe erzeugen eigene interne IDs und damit andere Dateihashes.

## 21–22 · Freigabevoraussetzungen und Einsatzreife

1. Vorrangig eine autorisierte klassische Outlook-Installation mit isoliertem Profil je Zielarchitektur bereitstellen. Kopie öffnen, ohne Reparatur neu öffnen, die Sollwerte einschließlich Zeit, Status, CID und exportierter Anlagen kontrollieren. Bei einer Abweichung die betroffene Ausgabe sperren und den Writer erneut qualifizieren.
2. Den vollständig entpackten Build und die Benutzerinstallation auf einer getrennten, sauberen Windows-11-VM ohne SDK unter Standardrechten und ohne Netzwerk testen. Dort auch native Skalierungen, Unterbrechungen, Wiederherstellung und Verbleib der Daten nach Deinstallation prüfen.
3. Für Netzquellen kontrollierten SMB-Verbindungsverlust prüfen. Einen längeren Wechselbetrieb mit unterschiedlichen Größen, knappem Speicher und Anlagen durchführen. Größere Archivklassen erst nach eigener Prüfung zusagen. Für kommerzielle Verteilung eigene Freigabe und ein autorisiertes Signaturverfahren vorsehen.
4. Für den Exchange-Online-Einsatz separat einen autorisierten Testmandanten, Rollen und ein leeres Testpostfach freigeben. Importbericht und Zielbestand abgleichen.

**Bewertung** · Lokale Konvertierung, separate Inhaltsprüfung, getestete Benutzeroberfläche, Installation und dokumentierte Lastversuche rechtfertigen die Einstufung als funktionsfähige Entwicklungsversion. Die fehlenden P0-Nachweise zu Outlook und zur Integrität im realen Zielsystem sperren die Produktionsfreigabe.
