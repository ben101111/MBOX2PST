# Testmatrix 0.8.0 für Windows 11 x64

**Stand 22.12.2026 laut VM** · Von 75 vorgegebenen Szenarien sind **64 im angegebenen Umfang bestanden, acht blockiert, zwei nicht ausgeführt und eines nicht anwendbar**. Kein abschließend fehlgeschlagener Fall in diesem Umfang. Die Fehlversuche während der Entwicklung sind im [Messbericht](Testergebnisse.md) und im [Review](Review.md) dokumentiert. Die Zählung stellt keine Produktfreigabe dar.

## So liest sich die Matrix

Die zweite Spalte verweist auf die folgende Zuordnung für Voraussetzungen, Daten und Nachweise. Alle aktiven Tests laufen unter Windows 11 x64 in derselben VM. Datenträger C ist lokal und NTFS-formatiert. Sofern nicht anders angegeben, verwenden die Tests künstliche Nachrichten, alle ausgewählten Ordner, keine Dublettenentfernung und die Vollprüfung. Als bestanden gilt das in der vierten Spalte definierte, tatsächlich geprüfte Ziel. Bei negativen Tests muss der Fehler zuverlässig auffallen. Die vorletzte Spalte nennt das Ergebnis samt Grenzen und Abweichungen. Die detaillierten Aufrufparameter, Eingaben und Sollprüfungen stehen im mitgelieferten Testcode. Ein Treffer für Outlook oder Exchange setzt den realen Zielversuch voraus.

| Kürzel | Voraussetzung, Daten und Verfahren | Nachweis in der Auslieferung |
|---|---|---|
| Q | Testprojekt tests/Source, Grenzfälle als generierte Dateien, Kopien für den isolierten Test mit Thunderbird | [Quellen](Quellen.md), Quellen/Quelltests.txt, Quellen/Junction.json und Thunderbird-Bilder |
| F | Programm aus ZIP oder MSI, samples/Profil und Soll.json, Vergleich über Python und libpff | Endpruefung.json, MSI-Migration.json, [Feldumfang](Unabhaengig.md) |
| R | tests/Regression, lokal erzeugte MBOX-Varianten und absichtlich verfälschte Kopien, regulärer Windows-Benutzer | Regression.txt, 51 Einzelprüfungen |
| S | Test-Smime.ps1 mit kurzlebigem selbstsigniertem Testzertifikat, zwei CMS-Objekte, libpff und .NET | Smime.txt |
| P | tests/Proof und tests/Independent, 16-MiB-Anlage und alternativer Writer | PoC-Pruefung.json, [unabhängiger Vergleich](Unabhaengig.md) |
| V | Isolierter Prüfaufbau mit einzelnen gezielten Veränderungen | [Befunde und Nachtests R01–R13](Review.md) |
| L | Regression bench, generierte Textarchive, ausgewählte Zählungen auch durch scale.py | [Lastbericht](Testergebnisse.md), Last*.txt, Million.txt, Libpff*.txt und zugehörige JSON-Berichte |
| I | Windows Installer 5, Benutzerinstallation, Testvorgänger, Referenzprofil und fremde Markerdatei | Installer-Final.txt, [Paketbeschreibung](Installer.md) |
| U | WPF-Automatisierung und native UI Automation, Referenzprofil, Fehlerquelle und synthetischer 28.000er-Lauf | Workflow.txt, Portable-Desktop.txt, Screenshots, [Bedienkonzept](Bedienkonzept.md) |
| C | Konsolenprogramm, Test-Cli.ps1 mit Beispielprofil und Negativfällen | CLI-Release.txt, [CLI-Zusatzversuche](CLI.md) |
| D | Vollständiger Ordner und isolierter CLI-Host ohne nutzbare Laufzeit | Runtime.txt |
| B | .NET 10.0.405, lokaler Paketcache, separates Quellverzeichnis, vollständige Paketierung | Build3.txt, ZIP.txt, Rebuild.txt, Rebuild-Quelle.txt, Rebuild-Pathmap.txt, [Buildanleitung](Umgebung.md) |
| N | Test-SMB-Freigabe mit steuerbarem Verbindungsabbruch und synthetischem Archiv | Fehlende Umgebung. Erst auf Testfreigabe während Lesen trennen und Ticket nach Wiederverbindung prüfen |
| O | Lizenzierter klassischer Client und getrenntes Profil mit Kopie der mitgelieferten PST | [Inventar und Prüfvorschrift](Outlook.md) |
| X | Freigegebener Testmandant, Rollen, Importauftrag, Testpostfach und Archivkopie | [Importvorbereitung und Sollkontrolle](Purview.md) |

Dateinamen ohne Verzeichnispfad beziehen sich auf `Release/Pruefung/Tests`. Screenshots liegen unter `Release/Pruefung/Screenshots`. Dateien mit Pfad Quellen liegen neben diesem Dokument. Im Projektstamm sind die Rohprotokolle unter `artifacts/Tests` und die Bilder unter `artifacts/Screenshots` abgelegt.

## Szenarien

| Testnummer und Ziel | Bezug | Durchführung und Testdaten | Soll | Ist und Abweichungen | Status |
|---|---|---|---|---|---|
| T001 – Einzelne einfache MBOX-Datei ohne Dateiendung | Q | Datei ohne Endung scannen, Grenzen prüfen | 1 Datei, keine Scheinnachricht | Bytepositionen und Inhalt stimmen | Bestanden |
| T002 – Vollständiges Thunderbird-Profil | Q F | Profil über prefs.js und Mail einlesen | alle Sollordner und Nachrichten | 8 Mailboxen, 14 Nachrichten | Bestanden |
| T003 – Mehrere E-Mail-Konten | F | A und B gemeinsam konvertieren | getrennte Konten | zwei getrennte Konten | Bestanden |
| T004 – Verschachtelte .sbd-Verzeichnisse | Q F | mehrstufige .sbd-Pfade vergleichen | Pfad wie Quelle | A/Projekte/München/東京 vorhanden | Bestanden |
| T005 – Leere Ordner | Q F R | Leerordner und komplett leeren Store prüfen | auch ohne Nachrichten lesbar | A/Leer und eigener leerer Store lesbar | Bestanden |
| T006 – Jahresarchive von 2013 bis 2026 | F | alle vierzehn Jahre gegen Soll.json | alle Jahre | 2013 bis 2026 vollständig | Bestanden |
| T007 – Deutsche Umlaute | F | Köln, München und Grüße prüfen | Originaltext | Unicode-Werte gleich | Bestanden |
| T008 – Internationale Unicode-Zeichen | F | japanische Schrift in Pfad und Betreff | Originalschrift | 東京 gleich | Bestanden |
| T009 – Unterschiedliche Zeichencodierungen | F | vier MIME-Zeichensätze dekodieren | Solltexte | UTF-8, Windows-1252 und ISO-8859-1/-15 stimmen | Bestanden |
| T010 – HTML-Nachrichten | F | HTML des Jahrgangs 2014 vergleichen | HTML-Inhalt gleich | HTML gleich, visuelle Outlook-Prüfung offen | Bestanden |
| T011 – Plaintext-Nachrichten | F | Text aller Instanzen vergleichen | Solltext | keine Differenz nach dokumentierter Normalisierung | Bestanden |
| T012 – Multipart-Nachrichten | F | related, alternative und mixed prüfen | alle unterstützten Varianten | beide Varianten und Dateiteile lesbar | Bestanden |
| T013 – Inline-Bilder | F | PNG mit CID aus 2014 prüfen | CID und Bildhash | 68 Bytes, Hash und CID gleich | Bestanden |
| T014 – Nachrichten mit mehreren Anhängen | F | beide Anlagen aus 2015 vergleichen | zwei richtige Hashwerte | 256 und 17 Bytes, Hashwerte gleich | Bestanden |
| T015 – Sehr große Dateianhänge | P | Großmail mit 16 MiB Binäranlage zweimal auslesen | Binärgleichheit | 16.777.216 Bytes und SHA-256 gleich. Größere Einzelanlagen nicht belegt | Bestanden |
| T016 – Anhänge mit identischen Dateinamen | R | 100 gleichnamige Anlagen einfügen | getrennte Anlagen | alle 100 mit Hash lesbar | Bestanden |
| T017 – Eingebettete E-Mail-Nachrichten | R | message/rfc822 konvertieren | gekennzeichnete EML | EML-Anlage mit Warnung im Ziel, keine native MSG-Einbettung | Bestanden |
| T018 – Digitale Signaturen und verschlüsselte Nachrichten | S R | S/MIME-Signatur und Entschlüsselung nach Übernahme prüfen | geschütztes Original brauchbar, Warnung | je zwei EML- und CMS-Anlagen bytegleich, Signatur gültig und Testinhalt entschlüsselbar. Keine Prüfung der Vertrauenskette oder PGP-Entschlüsselung | Bestanden |
| T019 – Fehlende Message-ID | F | 2021 ohne ID migrieren | ID bleibt leer | keine erfundene ID | Bestanden |
| T020 – Doppelte Message-ID | F | 2019 und 2020 mit gleicher ID | beide vorhanden | beide Instanzen vorhanden | Bestanden |
| T021 – Tatsächlich identische Nachrichten | R | zwei identische MIME-Datensätze behalten, dann explizit filtern | nur explizit filtern | zwei erhalten bzw. genau einer mit Verweis ausgeschlossen | Bestanden |
| T022 – Unterschiedliche historische Zeitzonen | F V | Offset- und Received-Werte vergleichen | korrekte UTC | Versand und Empfang getrennt korrekt | Bestanden |
| T023 – Fehlende und ungültige Datumsangaben | R V | ungültiges oder fehlendes Datum | Hinweis oder definierter Fehler | markierter Ersatz, ungültige Uhrzeiten verworfen | Bestanden |
| T024 – Gesendete Nachrichten | R F | Sent mit und ohne Ordnerumbenennung | kein Entwurf | FromMe ohne Unsent | Bestanden |
| T025 – Entwürfe | R | obersten Drafts-Ordner migrieren | Unsent | Read und Unsent, Herkunftshinweis | Bestanden |
| T026 – Gelesene und ungelesene Nachrichten | F | abwechselnd gesetzt und nicht gesetzt | Sollflags | Flags in allen 14 Nachrichten gleich | Bestanden |
| T027 – Interne Löschmarkierungen | R Q | Status 0009, Wiederherstellung und Content-Length-Konflikt | Ausschluss bzw. getrennte Rettung | Standard ausschließen, gezielt getrennt übernehmen, Widerspruch isolieren | Bestanden |
| T028 – Beschädigte MBOX-Datei | Q R | beschädigten Bestand untersuchen | bilanzierte Teilmigration | zwei intakte und ein gemeldeter Fehler | Bestanden |
| T029 – Abgeschnittene letzte Nachricht | R | abgeschnittenes Multipart mit Rohsicherung | Rohbereich rekonstruierbar | Bytebereich ab Offset 1901 exakt, Status unvollständig | Bestanden |
| T030 – Falsche Nachrichtentrenner innerhalb des Textes | Q | Textzeile From ohne tragfähigen Kopf | kein künstlicher Schnitt | Nachricht bleibt zusammen | Bestanden |
| T031 – Fehlende Thunderbird-Indexdateien | Q F | Profil ohne .msf lesen | ohne Index lesbar | 14 erkannt | Bestanden |
| T032 – Unvollständiger lokaler IMAP-Bestand | Q | IMAP, Teilbestände und verwaiste Indizes prüfen | Warnung | Warnungen, kein Serverabgleich | Bestanden |
| T033 – MBOX-Datei größer als 4 GiB | L | physische 4.427.400.000-Byte-MBOX konvertieren | alle Offsets und Daten | 100.000 in 10 Teilen vollständig zurückgelesen | Bestanden |
| T034 – Mindestens 100.000 Nachrichten | L | 100.000 und 1.000.100 synthetische Nachrichten | korrekte Zählung | Zähler gleich, zusätzlich libpff-Stichproben | Bestanden |
| T035 – Automatische PST-Aufteilung | R L | Größe, Konto, Hauptordner und Jahre aufteilen | Teilgrenzen und Bilanz | 1-MiB-Nachteilung mit 1.800 Anlagen und separatem Fehler bestanden. Großer Vergleich im Lastbericht | Bestanden |
| T036 – Bereits vorhandene Zieldatei | R | vorhandene Archiv_001.pst beibehalten | unverändert | alte Markerdatei unverändert | Bestanden |
| T037 – Unzureichender Speicherplatz | R | simulierte Analysezahl über verfügbarer Kapazität | Start verhindern | Vorprüfung blockiert. Kein physisch vollgeschriebener Datenträger | Bestanden |
| T038 – Fehlende Schreibrechte | Q R | Lesesperre sowie verweigertes Anlegen am Ziel | Fehler erkennen | beides erkannt, Zieltest im regulären Benutzerkontext | Bestanden |
| T039 – Abbruch während der Konvertierung | R U | bei laufender Migration abbrechen | keine Veröffentlichung | kein freigegebener Ergebnisordner | Bestanden |
| T040 – Wiederaufnahme nach einem Programmabsturz | R | Unterprozess bei Prüfung mit Exit 76 beenden, neu starten | ein neuer korrekter Satz | Teilrest erkannt und Neuaufbau mit 14 Nachrichten | Bestanden |
| T041 – Unterbrechung einer Netzwerkquelle | N | SMB-Freigabe während Konvertierung trennen | kein falscher Erfolg | keine isolierte, freigegebene SMB-Teststrecke bereitgestellt | Blockiert |
| T042 – Änderung der Quelldaten während der Verarbeitung | R V | zwischen Analyse und Transfer sowie unmittelbar vor Schreiben gleich lange Änderung | Abbruch | Abbruch, keine Freigabe | Bestanden |
| T043 – Sehr lange Dateipfade | Q | Quellpfad länger als 260 Zeichen | Quelle erkennen | Datei erkannt, durchgehender Zielpfad dieser Länge nicht freigegeben | Bestanden |
| T044 – Namenskollisionen bei Ordnern | Q | mehrdeutige Konto- und .sbd-Namen | keine Verschmelzung | getrennte Konten und korrekte Eltern | Bestanden |
| T045 – Integritätsprüfung mit absichtlich abweichenden Testdaten | R U V | PST verändern sowie Protokoll und Bericht manipulieren | Fehler erkennen | Fehler erkannt | Bestanden |
| T046 – Erneutes Öffnen der fertiggestellten PST-Datei | F | Unicode-PST schließen und erneut öffnen | unveränderte Inhalte | zwei Durchgänge ohne Differenz | Bestanden |
| T047 – Öffnen in klassischem Microsoft Outlook | O | Kopie in klassischem Outlook laden und nach Neustart öffnen | ohne Reparatur | keine lizenzierte Installation | Blockiert |
| T048 – Überprüfung der Outlook-Nachrichtendarstellung | O | HTML, Inline-Bild und Status visuell prüfen | korrekte Ansicht | klassisches Outlook fehlt | Blockiert |
| T049 – Überprüfung der historischen Outlook-Zeitstempel | O | lokalisierte UTC-Zeitpunkte im Client vergleichen | lokale Sollzeiten | klassisches Outlook fehlt | Blockiert |
| T050 – Überprüfung der Anhänge in Outlook | O | aus Outlook gespeicherte Dateien hashen | Originalhashes | klassisches Outlook fehlt | Blockiert |
| T051 – Import über ein offiziell unterstütztes Microsoft-365-Testverfahren | X | Purview-Import mit synthetischer PST und Kontrollzählung | korrekte Zuordnung und Zählung | CSV vorbereitet, kein autorisierter Testmandant | Blockiert |
| T052 – Installation auf einem sauberen Windows-System | I | Installation auf frischem Windows 11 | startfähig | Installation auf Entwicklungs-VM bestanden, saubere zweite Installation fehlt | Blockiert |
| T053 – Deinstallation ohne Verlust erzeugter Kundendaten | I | echte erzeugte PST und Testmarker bei Deinstallation schützen | Daten unverändert | Hashes unverändert | Bestanden |
| T054 – Vollständig offline ausgeführte Migration | F C | lokale Migration in netzbeschränkter Sandbox ohne Dienste | keine externen Dienste nötig | portable CLI erstellt und prüft 14 Mails. Kein physisch getrennter Rechner | Bestanden |
| T055 – Prüfung bei unterschiedlichen Windows-Anzeigeskalierungen | U | native Windows-Skalierung 100 bis 200 Prozent kontrollieren | alle Bedienelemente erreichbar | nativ nur 100 Prozent, zusätzliche WPF-Renderings bis 200 Prozent | Nicht ausgeführt |
| T056 – Langzeittest mit umfangreichen synthetischen Archiven | L | mehrstündiger Dauerlauf mit wechselnden Archivtypen | keine Ressourcenerschöpfung | mehrminütige Lastläufe durchgeführt, kein mehrstündiger Dauertest | Nicht ausgeführt |
| T057 – Mehrfache Wiederaufnahme ohne doppelte Zielnachrichten | R C | mehrfach fortsetzen, Duplikate ausschließen | ein freigegebener Satz | erfolgreich verbrauchtes Ticket gesperrt, 28.000er-Wiederanlauf geprüft | Bestanden |
| T058 – Unveränderte Originaldateien nach erfolgreicher und abgebrochener Migration | Q R U | SHA-256 vor Erfolg und Abbruch vergleichen | Quellhashes gleich | Originaldateien gleich | Bestanden |
| T059 – Nachweis des kontrollierten Speicherverbrauchs | L | Speicher bei wachsender Anzahl messen | begrenzter Arbeitssatz | siehe Lastbericht. Nur Default ohne Dublettenentfernung | Bestanden |
| T060 – Prüfung der tatsächlichen Übereinstimmung von Migrationsbericht und PST-Inhalten | F | Soll, Nachrichtentabelle, Manifest und PST vergleichen | Zähler, Hashes und Inhalte gleich | 14 eindeutige Referenzen, null Differenzen | Bestanden |
| T061 – Anwendung ohne installierte Entwicklungswerkzeuge | I D | Betrieb ohne SDK auf sauberem System | vollständige Funktion | lokaler Runtime-Test unter isoliertem DOTNET_ROOT bestanden, SDK auf VM vorhanden | Blockiert |
| T062 – Anwendung mit normalen Windows-Benutzerrechten | I U | als normaler Benutzer starten und migrieren | kein UAC-Dialog | erfolgreich ohne UAC-Erhöhung | Bestanden |
| T063 – Erkennung fehlender Laufzeitkomponenten | D | CLI ohne Runtime-Ordner und vollständig entpackt starten | klarer Startfehler | Host meldet fehlende Laufzeit, vollständig Exit 0 | Bestanden |
| T064 – Erkennung einer ungeeigneten Outlook-Architektur | O | Office-Bitness als Writer-Voraussetzung prüfen | bei Abhängigkeit abbrechen | kein COM- oder MAPI-Provider im Produkt | Nicht anwendbar |
| T065 – Verhalten bei fehlender Outlook-Installation | F I | Umwandlung ohne klassisches Outlook | erfolgreicher Export | erfolgreich | Bestanden |
| T066 – Gleichzeitige Verarbeitung unabhängiger Quellarchive | R | zwei getrennte Aufträge zeitgleich | unabhängige Ergebnisse | zwei Ausgaben mit zwei bzw. drei Mails | Bestanden |
| T067 – Abbruch während der abschließenden Verifikation | R | während Prüfung und vor Verzeichnisfreigabe abbrechen | keine Freigabe | keine Freigabe | Bestanden |
| T068 – Bereits teilweise erzeugte Ausgabedateien | R Q | abgebrochene Teil-PST neben Folgeversuch | keine Vermischung | kein Anhängen, alte Ergebnisse nicht als Quelle verwendet | Bestanden |
| T069 – Verhalten bei sehr vielen kleinen Anhängen | R | 100 Anlageneinträge und 1.800 über mehrere Mails | vollständige Inhalte | Anzahlen und binäre Prüfungen bestanden | Bestanden |
| T070 – Verhalten bei sehr tief verschachtelten MIME-Nachrichten | R | 48 MIME-Ebenen erzeugen | kontrollierte Ablehnung | kontrollierter Fehler bei Tiefe über Sicherheitslimit | Bestanden |
| T071 – Verhinderung unbeabsichtigter externer Inhaltsabrufe | R | HTML mit Bild auf lokalem Testport | kein Abruf | kein Verbindungsversuch | Bestanden |
| T072 – Bereinigung temporärer Arbeitsdaten | R | sehr später kontrollierter Abbruch | keine unkontrollierten Freigaben | keine Teil-PST, kein Planindex und kein fertiger HTML-Bericht. Harte Prozessabbrüche können Reste hinterlassen | Bestanden |
| T073 – Aktualisierung einer vorherigen Programmversion | I | synthetischer MSI-Vorgänger 0.7.9 auf 0.8.0, Downgrade versuchen | Update und Downgrade-Sperre | Upgrade erfolgreich, Downgrade erwartungsgemäß 1603. Kein historisches Kundenprodukt | Bestanden |
| T074 – Mehrfache Installation und Deinstallation | I | Installation, Reparatur und zwei Deinstallationen | Registrierung korrekt | alle Exit 0, Verknüpfungen und Registrierungen geprüft | Bestanden |
| T075 – Reproduzierbarer vollständiger Release-Build | B | aus lokalem Git-Archiv frisch wiederherstellen und paketieren | wiederholbarer Build | MSI und ZIP neu erstellt. Mit Quellbytes, Revision und Pfadzuordnung 280/280 Programmdateien bytegleich. Container nicht bytegleich | Bestanden |

## Zusätzliche Risikoprüfungen

| ID und Ziel | Bezug | Durchführung und Testdaten | Soll | Ist und Abweichungen | Status |
|---|---|---|---|---|---|
| Z01 Gruppengrenze | R | Größenwiederholung mit identischer Nachricht und Defekt | Zähler und Referenzen einmalig | Bilanz nach Zurücksetzen korrekt | Bestanden |
| Z02 Leerer Store | R P | nur Leerordner, benannte Eigenschaft vorab registrieren | unabhängige Öffnung | libpff akzeptiert die Datei nach Korrektur der Namenstabelle | Bestanden |
| Z03 Mischbestand | F | mixed.py vervielfältigt jede Mailbox 1.000-mal | 14.000 individuelle Referenzen, 3.000 Anlagen und alle Sollwerte | zwei Teile, null Differenzen. Mischprofil.txt | Bestanden |
| Z04 Parallelität | L | Parallel.ps1, zwei CLI-Prozesse auf getrennten synthetischen Archiven | je 50.000 in fünf Teilen, Prozessende ohne Fehler | Vergleichsmessungen in Parallel.txt | Bestanden |
| Z05 Fremde Ergebnisdatei | V | R13, zusätzliche PST-Kopie in Ergebnis | Prüfung verweigert | nach Korrektur erkannt | Bestanden |
| Z06 Ticketveränderung | V | R10, ein Zeichen ändern | Fortsetzung verweigert | fehlerhaftes Ticket abgelehnt | Bestanden |

## Abdeckung des Anforderungskatalogs

Die Zuordnung stellt getrennt dar, was durch die lokalen Tests belegt ist und wo die [Anforderungen](Anforderungen.md) offen bleiben. Die Kennungen T sind in der Tabelle abgekürzt.

| Anforderungen | Tests oder Befund | Abgrenzung |
|---|---|---|
| A001, A018 | Umgebung, Technik, SBOM, Lizenztexte und Audit.txt | Kommerzielle Entscheidung und laufende Pflege beim Herausgeber |
| A002–A006 | 001–005, 027–034, 042–044, 058, Q, R01–R04 | Mehrdeutige Trennung, externe Pfade, IMAP und unzugängliche Bereiche bleiben Risiken |
| A007–A012 | 006–027, 046–050, S, Z02–Z03 | A012 und die Darstellung im Zielclient offen. Einschränkungen bei speziellen MAPI-Feldern und Signaturen |
| A013–A017 | 019–021, 035–046, 054, 057–060, 067–072, Z01, Z05–Z06 | Stromverlust, SMB, physischer Platzmangel und vollständige Netztrennung gesondert absichern |
| A019 | 033–035, 059, L | Große Einzel-MBOX und Mindeststückzahl belegt |
| A101–A104 | 001–032, 035, 041, 051, O, X | Netztest und praktischer Import fehlen |
| A105–A109 | 036–045, 055, 057, 060, 067, 072, U | Native Skalierungen, Abbruch in Fremdcode und Spezialfälle offen |
| A110–A112 | 052–056, 059, 061–066, 073–075, Z04 | Zweitsystem, Dauerlauf und Produktsignatur offen |
| A201–A205 | 021, 024, 034, 060, C, L, R03 | HTML-Druck und CSV/JSON, kein eigener PDF-Generator. 50 und 100 GiB fehlen |
| A301–A303 | mehrere Quellen pro Auftrag und CLI | Keine Kundenprofilverwaltung, kein allgemeiner EML-Export, keine Cloud-Anmeldung |
