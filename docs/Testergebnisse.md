# Messbericht und Regressionen

**Windows 11 x64, 22.12.2026 laut VM** · Die [Testmatrix](Testmatrix.md) beschreibt den Prüfgegenstand je Fall. Die Messreihen stammen aus der Entwicklung von 0.8.0. Der korrigierte Stand e5079be wurde separat als Release gebaut und geprüft. Aussagen zu Durchsatz und Stabilität beziehen sich nur auf diese VM und diese Daten.

## Vergleich mit unabhängigen Sollwerten

- Der [kleine Referenzbestand](Unabhaengig.md) kombiniert zwei Konten, Leerordner, internationale Zeichen, getrennte Versand- und Empfangszeiten, fehlende und doppelte IDs, Mehrfachformate und Anlagen. Python prüft die MBOX, libpff die PST. Beim ersten und zweiten Öffnen der Beispiel-PST sowie beim gesonderten MSI-Durchlauf stimmen zehn logische Ordner, 14 Nachrichten und drei Anlagen überein. Alle 14 Ledger-Einträge stimmen mit Ziel, Manifest und Bericht überein. Siehe Endpruefung.json und MSI-Migration.json.
- Der Test mixed.py vervielfältigt jede dieser Mailboxen 1.000-mal, lässt alle Wiederholungen bestehen und prüft jede Instanz unabhängig gegen den zugehörigen Sollwert. Alle 14.000 Referenzen sind verschieden. In zwei PSTs stimmen zehn Ordner, die Häufigkeit jedes Betreffs, alle verglichenen Felder und die 3.000 Anlagen. Kein Unterschied am Quellbestand. Siehe Mischprofil.txt.
- S/MIME wurde mit einem nur im Arbeitsspeicher erstellten Testschlüssel nachgeprüft. Je eine opaque signierte und eine verschlüsselte Nachricht erzeugten wie vorgesehen Warnungen. libpff las jeweils eine bytegleiche Original.eml und die ursprünglichen Binärdaten aus. Nach dem Export prüfte .NET die Signatur und entschlüsselte das zweite Objekt. Beide Nutzinhalte waren gleich. Kein Eintrag im Zertifikatsspeicher, keine produktiven Schlüssel, keine Prüfung einer Zertifikatskette. PGP nur als Marker. Siehe Smime.txt.
- Die getrennten Prüfprogramme melden 65 erfolgreiche Quellprüfungen, 51 erfolgreiche Einzelprüfungen im Regressionstest und 18 erwartungsgemäße CLI-Aufrufe. Die Zahlen überschneiden sich inhaltlich. Das WPF-Protokoll belegt auch den Fehler- und Abbruchpfad. Die Desktopprüfung mit der publizierten EXE meldet den Programmstart, acht gewählte Ordner und 14 Nachrichten sowie das reguläre Ende. Siehe Workflow.txt und Portable-Desktop.txt.

## Lastmessungen

Intel Core i5-14600KF laut Gast, acht Kerne, 16 logische Prozessoren, 48 GiB RAM. Lokales NTFS-Volume C auf der VM, unbekannter physischer Cache und Host-Datenträger. Windows 11 Enterprise Evaluation Build 26300.10251, Release-Kompilat .NET 10 x64. Keine Optimierung durch Anpassen von Sicherheitsdiensten. Die Maschine war während der Messungen auch für Entwicklung in Benutzung.

Zeit vom Analysestart bis zur Rückkehr des Auftrags, einschließlich Prüfung, Berichten und finaler Freigabe. Die Erzeugung der Eingabedatei liegt vor dem Zeitfenster. Prüfung ist der im Bericht separat gemessene Zeitanteil und in der Gesamtdauer enthalten. Durchsatz verwendet die physische MBOX-Bytezahl, 1 MiB = 1.048.576 Byte. Alle abgeschlossenen Reihen erreichten die angegebene Zielanzahl ohne Nachrichtenfehler.

| Protokoll | Nachrichten | MBOX-Byte | Analyse s | Prüfung s | Gesamt s | Mails/s | MiB/s | PSTs |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Basis | 1.000 | 786.000 | 0,09 | 0,14 | 0,55 | 1.814 | 1,36 | 1 |
| Last10000 | 10.000 | 7.860.000 | 0,29 | 1,15 | 3,16 | 3.169 | 2,38 | 1 |
| Last100k | 100.000 | 78.600.000 | 1,73 | 5,39 | 12,75 | 7.846 | 5,88 | 10 |
| Last100k-2 | 100.000 | 78.600.000 | 1,80 | 5,35 | 13,06 | 7.656 | 5,74 | 10 |
| Last500000 | 500.000 | 393.000.000 | 2,80 | 23,93 | 48,12 | 10.391 | 7,79 | 50 |
| Million | 1.000.100 | 574.057.400 | 5,11 | 43,43 | 89,65 | 11.155 | 6,11 | 101 |
| Last4GiB | 100.000 | 4.427.400.000 | 4,31 | 87,57 | 159,65 | 626 | 26,45 | 10 |
| Last10GiB¹ | 125.000 | 10.909.250.000 | 8,70 | 252,47 | 491,90 | 254 | 21,15 | 21 |
| Last10GiB-2 | 125.000 | 10.909.250.000 | 8,85 | 243,06 | 489,36 | 255 | 21,26 | 24 |

**¹ Erster 10-GiB-Versuch mit Größenabweichung.** Bei 20 von 21 fertigen Teilen überschritt der Writer die angestrebten 1.024 MiB. Gemessen wurden 1.087.439.872 Byte pro betroffenem Teil. Die Warnungen standen im Bericht. Die Korrektur nutzt eine vorsichtigere Schätzung sowie erneute Aufteilung zu großer, abgeschlossener Batches. Der gezielte Kleintest erzwingt die Wiederholung mit 1.800 Anlagen, einer Dublette und einem Fehler. Im zweiten großen Versuch blieb der größte der 24 Teile mit **959.194.112 Byte** unter der Grenze. Die Gesamtgröße der PSTs beträgt 22.614.081.536 Byte. Der Vergleich zeigt den Erfolg der Größenkorrektur. Aus der geringen Zeitdifferenz lässt sich keine gesicherte Beschleunigung ableiten.

### Ressourcen

Working Set des Prozesses, Mittelwert aus 200-ms-Abtastung und Maximum einschließlich Betriebssystem-Spitzenwert. CPU gesamt bezogen auf alle 16 logischen Prozessoren. Arbeitsbereich bezeichnet die höchste beobachtete Summe aller erzeugten Dateien einschließlich der PSTs und Berichte, ohne MBOX. Kurze Spitzen zwischen Messpunkten können fehlen. Die Schlussgröße kann deshalb größer sein. Die letzten Spalten zeigen logische Prozess-I/O über GetProcessIoCounters, einschließlich gecachter Zugriffe und mehrerer Lesedurchgänge. Fehlende Messwerte sind mit Strich markiert. Tatsächliche Geräteaktivität wurde im separaten Parallelversuch erfasst.

| Protokoll | RAM Ø MiB | RAM max. MiB | CPU % | Arbeitsbereich MiB | PST MiB | Lesen MiB | Schreiben MiB |
|---|---:|---:|---:|---:|---:|---:|---:|
| Basis | 49,6 | 62,2 | 5,5 | 3,3 | 3,2 | – | – |
| Last10000 | 86,2 | 114,3 | 6,8 | 31,1 | 29,6 | 224,7 | 36,7 |
| Last100k | 95,9 | 118,7 | 6,8 | 350,9 | 295,6 | – | – |
| Last100k-2 | 93,4 | 116,7 | 6,7 | 336,2 | 295,6 | 2.246,4 | 367,0 |
| Last500000 | 102,5 | 136,1 | 6,2 | 1.681,2 | 1.478,2 | 11.232,9 | 1.836,1 |
| Million | 97,6 | 131,0 | 5,9 | 2.927,1 | 2.520,9 | 18.492,8 | 3.236,2 |
| Last4GiB | 102,6 | 178,7 | 4,5 | 8.932,4 | 8.876,3 | – | – |
| Last10GiB¹ | 95,4 | 188,2 | 3,4 | 21.617,1 | 21.565,9 | 195.208,8 | 21.699,4 |
| Last10GiB-2 | 92,6 | 180,2 | 4,0 | 21.617,6 | 21.566,5 | 195.209,9 | 21.700,0 |

Bei festen 512 zusätzlichen Textbytes steigen die Spitzen von 114,3 MiB bei 10.000 auf 136,1 MiB bei 500.000 Nachrichten. Der Standardpfad hält die vollständige Eingabe außerhalb des Arbeitsspeichers. Vergleichbare Zahlen für sehr große Einzelanlagen und die mit der Zahl eindeutiger Nachrichten wachsende optionale Dublettenliste fehlen. Für den Regressionstest auf dieser VM gelten als Richtwerte bei 100.000 Nachrichten mit 512 Zusatzbytes über 5.000 Nachrichten/s und unter 256 MiB Spitze, für große Textkörper über 15 MiB/s und unter 300 MiB. Beide Lastprofile erreichten diese Richtwerte. Die Verifikation benötigt für das größere Textprofil etwa die Hälfte der Laufzeit. Der vollständige Rücklesevergleich bleibt Standard.

### Gegenprobe und Parallelität

Die produktive Vollprüfung läuft für jede Nachricht. Zusätzlich ermittelte libpff auf dem Millionenlauf 1.000.100 Nachrichten und verglich 303 verteilte Textproben. Beim zweiten 10-GiB-Lauf waren es 125.000 und 72 Textproben. Die Nachmessungen mit 10.000 und 500.000 Nachrichten lieferten drei bzw. 150 passende Proben. Jede Probe enthält eine laufende Nummer, die an der erwarteten Position stehen muss. Nachweis in Libpff*.txt. Die komplette zusätzliche Feldprüfung mit libpff bezieht sich auf das Referenzprofil und dessen Mischlauf.

Für zwei getrennte Aufträge zu je 50.000 kleinen Nachrichten mit unterschiedlichen Betreffen misst Parallel.ps1 in der Reihenfolge Serie, parallel, parallel, Serie. Es verwendet jeweils neue CLI-Prozesse, eigene Quelldateien und getrennte Ausgaben. Je Prozess wurden fünf Teile und 50.000 Übernahmen bestätigt. Die Windows-Leistungszähler für C wurden etwa einmal je Sekunde gelesen. Die Aktivität wird aus 100 minus Prozent Leerlauf gebildet. Sie umfasst andere Prozesse der VM.

| Durchlauf | Sekunden für 100.000 | Aktivität C im Mittel |
|---|---:|---:|
| Serie 1 | 16,60 | 9,6 % |
| Parallel 1 | 8,33 | 4,0 % |
| Parallel 2 | 8,44 | 9,9 % |
| Serie 2 | 16,70 | 4,3 % |

Die parallele Laufzeit lag hier im Mittel bei 8,38 gegenüber 16,65 Sekunden. Bei größeren Anlagen, langsamen Laufwerken und gleichzeitigem Platzbedarf kann das anders ausfallen. Ein einzelner Auftrag schreibt weiterhin sequenziell. Keine Parallelzugriffe auf dieselbe PST. Eine automatische Parallelisierung ohne Kenntnis der freien Ressourcen wurde nicht aktiviert.

## Entwicklung, Fehlversuche und Nachprüfung

1. Fehlerhafte Leerzeile vor den Base64-Angaben der Testdaten entdeckt, Generator korrigiert und Quelle mit eigenständigem MIME-Parser nachgeprüft. Die alternative Schreibkonfiguration von Meziantou scheiterte beim externen Öffnen. PstBuilder erzeugte zunächst für leere Namenstabellen nicht lesbare Stores. Der eigene benannte Quellschlüssel bzw. die vorab registrierte Eigenschaft bei leeren Stores löste das Problem im Test. Technische Abhängigkeit von der Writer-Version siehe [Technik](Technik.md).
2. Im ersten Millionenlauf scheiterte der Austausch der Statusdatei nach rund 370.000 Nachrichten bei einem konkurrierenden Zugriff. Ein begrenzter Wiederholungsversuch mit Wartezeiten von 30 bis 480 ms entschärft kurze Sperren. Die Wiederholung mit 1.000.100 Nachrichten lief durch. Anhaltende Fehler bleiben sichtbar. Die ursprüngliche Quelle wurde nie als Schreibziel verwendet.
3. Der unabhängige [Review](Review.md) deckte unter anderem eine Änderung zwischen Planung und tatsächlicher Öffnung, einen widersprüchlichen Content-Length-Bereich, die Statuszuordnung nach Umbenennung und Lücken bei der Folgeprüfung auf. Gezielte Gegenproben und die Regression liefen nach der Korrektur erneut.
4. Eine verweigerte ACL im Sandboxkontext bildete den normalen Benutzer nicht zuverlässig ab. Unter dem regulären gefilterten Windows-Token wurde der Zugriff wie erwartet verweigert. Der erste Installer-Prüfcode wertete ein leeres Handle wegen eines ungeeigneten Typvergleichs vorzeitig als Start. Der korrigierte Test wartet auf ein gültiges Fensterhandle. Das Zwischenergebnis mit HWND 0 gilt als ungültige Messung. Der aktuelle Paketlauf meldet HWND 3473472, Migration, Nachprüfung und Erhalt der PST nach der Entfernung.
5. Ein Git-Archiv änderte bei der Ausgabe Zeilenenden. Außerdem beeinflusst der absolute Quellpfad den generierten Klassennamen des Regex-Generators. Zunächst zwölf, nach bytegetreuem Quellarchiv eine, mit Pfadzuordnung null abweichende Nutzdateien von 280. Die ZIP- und MSI-Container enthalten eigene Zeit- bzw. Paketdaten. Siehe [Build](Umgebung.md).

## Wiederholung und Grenzen

Im Projektstamm nach dem Setup ausführen. Die Aufrufe erzeugen große Dateien in eigenen Verzeichnissen unter .work. Immer nur die gewünschte Stufe starten, die Protokolle sichern und die entbehrlichen Testbestände vor weiteren Laststufen entfernen. Das Programm prüft vor der Erzeugung die Platzreserve.

```powershell
dotnet build tests/Regression -c Release
$run = '.\tests\Regression\bin\Release\net10.0\Regression.exe'
& $run
& $run bench 100000 512
# Weitere Parameterpaare für bench
# 1000 512 | 10000 512 | 500000 512 | 1000100 300 | 100000 44000 | 125000 87000
./tests/Regression/Parallel.ps1
```

Der erste ausgegebene Pfad identifiziert den jeweiligen Lauf. Für die zusätzliche Prüfung den vollständigen Ergebnisordner an scale.py übergeben, gefolgt von genau demselben Parameterpaar. Die 1.000er-, 100.000er-, Millionen- und 4-GiB-Versuche sowie der erste 10-GiB-Versuch stammen von Entwicklungsständen vor der letzten Größenänderung. Die Nachmessungen mit 10.000, 500.000, dem Mischprofil, den parallelen Prozessen und der zweiten 10-GiB-Datei betreffen den korrigierten Stand. Der separate 4.505.600.000-Byte-Quelltest betrifft nur das Scannen.

Große flüchtige Lastarchive wurden nach Sicherung der Berichte entfernt. Protokollpfade in den Berichten sind damit teilweise historisch. Die Daten lassen sich mit den Parametern oben neu erzeugen. Berichte Last-run-43dbc213, -a9514f96, -9b700f6b und -ac18adc7 gehören zu 4 GiB, Million, erstem und zweitem 10-GiB-Versuch. Die Läufe belegen keine allgemeine Obergrenze, keinen mehrstündigen Dauerbetrieb, keine 50- oder 100-GiB-Freigabe und keine Funktionszusage für ungetestete MBOX-Varianten.
