# Thunderbird und MBOX | Technische Grundlage und praktische Nachweise

Stand 22.12.2026 laut VM. Der lesende Teil liegt in `src/Core/Source`. Die Tests unter `tests/Source` übersetzen dieselben C#-Dateien getrennt vom PST-Writer. Damit lassen sich Quellenfehler isoliert reproduzieren. Die praktische Gegenprobe nutzt Mozilla Thunderbird selbst.

## Archiv vorbereiten

1. Im ursprünglichen Thunderbird alle benötigten Ordner, den lokalen Nachrichtenabruf und eventuelle Größen- oder Altersgrenzen prüfen. Erst eindeutig vollständige Nachrichten offline gegenprüfen. Bei IMAP kann ein Ordner trotz sichtbarer Betreffzeilen lokal nur Kopfzeilen enthalten. Eine Vollständigkeitszusage gegenüber dem Server setzt einen separaten Abgleich voraus.
2. Im Profil die tatsächlich verwendeten lokalen Speicherorte aller Konten feststellen. Auch außerhalb liegende Archive und lokale Ordner einbeziehen. Thunderbird beenden und eine unveränderte, zugriffsgeschützte Kopie anlegen. Keinen Index auf der Originalquelle erzeugen und vor der Sicherung nicht komprimieren.
3. Das Profil, einzelne Konto- oder Archivordner oder gezielt MBOX-Dateien wählen. Alle Warnungen und die Kontentrennung kontrollieren. Fehlende externe Kontenordner ausdrücklich als zusätzliche Quelle hinzufügen. ZIP-Exporte zuerst in einer getrennten, vertrauenswürdigen Arbeitsumgebung entpacken und deren Inhalt prüfen.
4. Eine unbekannte Nachrichtengrenze oder lokale Lücke erfordert einen Vergleich mit der Quelle. Originale und unveränderte Sicherung bis zur fachlichen Abnahme behalten. Fehler-Rohbereiche können auch intern gelöschte oder zuvor unsichtbare Informationen enthalten. Diese nur mit entsprechender Freigabe sichern und besonders schützen.

Die [Mozilla-Profilhilfe](https://support.mozilla.org/en-US/kb/profiles-where-thunderbird-stores-user-data), [IMAP-Dokumentation](https://support.mozilla.org/en-US/kb/imap-synchronization) und [Beschreibung des alternativen Maildir-Speichers](https://support.mozilla.org/en-US/kb/maildir-thunderbird) erläutern diese Unterschiede. Abruf jeweils am 22.12.2026.

## Dateiauswahl und Ordnerpfade

- `FindProfiles` liest lokale Registrierungen aus `%APPDATA%\Thunderbird\profiles.ini` und sucht zusätzlich unter `Profiles` nach Ordnern mit `prefs.js`. Profilregistrierungen mit UNC-Pfaden werden nicht automatisch geöffnet. Freigaben können als bewusst gewählte Quellen dienen. Bei instabilen Verbindungen ist eine lokale Kopie vorzuziehen.
- `Discover` liest die Servereinstellungen für Speicherort, Typ, Anzeigename und Speicherverfahren zeilenweise aus `prefs.js`. Nur einzelne Zeichenkettenwerte im erwarteten Format werden ausgewertet. Das Skript wird nie ausgeführt. Die Profilkonfiguration ist auf 16 MiB, die INI-Suche auf 1 MiB begrenzt. Ein Sonderpfad außerhalb des ausgewählten Profils wird gemeldet. Die Verweise im Profil allein berechtigen die Anwendung zu keinem fremden Dateizugriff. Bekannte Passwort- und Schlüsselspeicher werden nicht geöffnet.
- Die Zuordnung erfolgt nach den Speicherpfaden der Servereinträge und den vorgefundenen Verzeichnissen in `Mail` und `ImapMail`. Unbenutzte lokale Verzeichnisse können ebenfalls erscheinen. Das Profil wird nicht über E-Mail-Zugangsdaten oder Anmeldungen aufgelöst. Nicht zuordenbare Verzeichnisse tragen zunächst den Dateisystemnamen. Bei doppelten Kontonamen folgt ein nummerierter Zusatz mit Hinweis.
- Bei einer Profilwahl werden mögliche weitere Archive direkt im Profilstamm als zusätzliche Auswahl vorgeschlagen. Dies begrenzt ungezielte Lesezugriffe auf Profildaten. Bei gewöhnlichen Exportverzeichnissen wird rekursiv gesucht. Bekannte Indizes, Caches, Hilfsdateien und PST-Ausgaben werden ausgelassen. Verzeichnisse mit erkennbaren MBOX2PST-Auftrags- oder Manifestdateien sind gegen versehentlichen Wiederimport gesperrt. Trotz dieser Erkennung sind separate Zielordner zwingend.
- Die Erkennung verwendet einen Anfangsbereich bis 64 KiB, den Ablageort, mögliche Partnerdateien und den Namen. Erweiterungen allein belegen keine valide Nachricht. Unklare Kandidaten werden gemeldet oder in der Analyse mit Fehlerbereich erfasst. Eine unbekannte Datei ohne erkennbaren Anfang muss manuell geprüft werden. Keine automatische Reparatur.
- Aus `Projekte` und `Projekte.sbd\München` werden zwei Ordner mit Eltern-Kind-Beziehung. Bei abweichender Schreibung der Partnerdatei folgt die Hierarchie der Datei. Physisch leere MBOX-Dateien bleiben erhalten. Ein allein stehender leerer `.sbd`-Ordner ohne Partner kann als virtueller Ordner erscheinen. Bei verwaisten Ordnern mit Kindern entsteht die Hierarchie aus den übergeordneten Pfadsegmenten. Anzeigebezeichnungen aus `.msf` werden nicht ausgewertet. Gehashte oder verkürzte Dateinamen lassen sich damit nicht generell rückübersetzen.
- Hardlinks mit mehr als einem Verzeichniseintrag werden unter Windows per Volumeseriennummer und Dateiindex erkannt. Bei Mehrfachverweisen wird nur das erste Vorkommen verarbeitet und der zweite Pfad protokolliert. Das gilt unabhängig von der optionalen Nachrichten-Dublettenbehandlung. Bei Netzwerk- und anderen Dateisystemen können diese Angaben fehlen oder vom NTFS-Verhalten abweichen. Siehe [Microsoft BY_HANDLE_FILE_INFORMATION](https://learn.microsoft.com/en-us/windows/win32/api/fileapi/ns-fileapi-by_handle_file_information), abgerufen am 22.12.2026.
- Verweise über Reparsepunkte, Junctions, alternative Datenströme und Gerätepfade werden abgewiesen. Die Rekursion endet spätestens bei 256 logischen Segmenten. Eine Dateisystemprüfung kann aktive Veränderungen zwischen Prüfung und Öffnen nicht absolut verhindern. Nur mit ruhenden, vertrauenswürdig verwalteten Arbeitskopien arbeiten.
- Maildir-Kennungen und typische Maildir-Ordner werden gemeldet und ausgelassen. Eine vollständige Erkennung sämtlicher Maildir-Sonderformen ist nicht nachgewiesen. Ein IMAP-Hinweis erscheint für entsprechend konfigurierte Konten und `ImapMail`-Pfade. Nach dem Verschieben oder Umbenennen einer einzelnen Datei kann diese Herkunft unbekannt sein.

## Nachrichtenbereiche und Grenzfälle

Der Scanner verarbeitet einen lesbaren, positionierbaren Stream mit 64-Bit-Positionen. Er hält ein 128-KiB-Lesefenster und bis zu 4 KiB je geprüftem Zeilenanfang fest. Längere Textzeilen laufen stückweise durch. Der Scanner erkennt CRLF, LF und CR als Zeilenenden. Der [gesonderte Konvertierungstest R11](Review.md) ergab bei ausschließlich CR jedoch eine unvollständige Migration. Dieses Format ist für den Gesamtprozess nicht freigegeben. Bei der Headerprüfung gilt ein Sicherheitslimit von 1 MiB und unter 10.000 Feldern. Der Scanner allein materialisiert keinen Nachrichtenkörper. Erst die Konvertierung liest eine einzelne Nachricht nach der Größenkontrolle.

| Signal | Entscheidung |
|---|---|
| Regulärer `From `-Umschlag mit plausiblem Kalenderformat und folgenden Headern | Wahrscheinliche Trennung. Bei ungewöhnlichem unmittelbarem Anschluss oder ausschließlich unbekannten Kopfzeilen erfolgt ein Hinweis. |
| Abweichendes Umschlagformat | Am Dateianfang, bei Speicherstatus oder mehreren bekannten Kopfzeilen mit weiteren Indizien als Kandidat behandelt. Abweichung melden. |
| Beliebige `From `-Textzeile | Als Inhalt behalten und kenntlich machen. Bei datiertem Trenner ohne erkennbaren Header kann die Grenze so unsicher sein, dass der gesamte Bereich isoliert wird. |
| Gültiges `Content-Length` | Nur übernehmen, wenn die angegebene Anzahl Körperbytes an einem plausiblen Folgeanfang oder am Ende mit zulässiger Auffüllung endet. Ein darin enthaltener weiterer regulärer Trenner löst einen Hinweis aus. Ein eigener X-Mozilla-Status, X-Mozilla-Status2 oder X-Status nach einem solchen Trenner sperrt den vollständigen widersprüchlichen Bereich gegen normale Konvertierung. |
| Ungültige oder mehrfache Länge | Melden und anhand von Trennzeilen fortfahren. Ohne sichere Zuordnung den Bereich prüfen. |
| Leere Nachricht, fehlende Headergrenze, beschädigter Vorspann | Fehlerbereich mit Offset und Länge erfassen. Bei intaktem nächsten Trenner kann die Verarbeitung fortgesetzt werden. Fehlender letzter Zeilenumbruch erzeugt einen Hinweis. |

`Offset` zeigt nach der Umschlagzeile auf den Nachrichtenanfang. `Length` reicht bis vor den nächsten Trenner oder bis zum Dateiende und schließt ggf. die MBOX-Füllzeile ein. Bei unklarem Vorspann beginnt der erste Fehlerbereich bei Byte null. Ein optionaler Rohdatenexport liefert den unveränderten Bereich ohne vorangestellte Umschlagzeile. Für eine exakte Archivkopie einschließlich Umschlag ist die vollständige MBOX aufzubewahren.

Für die MIME-Verarbeitung entfällt eine erkannte abschließende MBOX-Füllzeile. Bei gültiger Längenangabe gilt die Anzahl der Körperbytes. Ohne solche Angabe wird bei Zeilen wie `>From ` und `>>From ` genau ein führendes Zeichen entfernt, entsprechend modernem Thunderbird und mboxrd. Bei bestätigter Längenangabe bleiben solche Zeilen unverändert, wie bei mboxcl2. Beide Interpretationen können bei älteren mboxo- bzw. mboxcl-Varianten mehrdeutig sein. Der Scanner meldet diese Fälle. Die API kann bei bekannter Herkunft auch einfache mboxo-Maskierung oder unveränderte Zeilen verwenden. Der reguläre Migrationspfad verwendet die Automatik. Die MIME-Prüfsumme bezieht sich auf den derart gelesenen Inhalt. Die MBOX-Prüfsumme gilt für die gesamte unveränderte Datei.

Die Grenzen sind bei absichtlich oder historisch unzureichend maskiertem Text prinzipiell nicht immer eindeutig. Ein vollständig nachgebildeter Umschlag mit gültigen Headern kann als eigene Nachricht erscheinen. Ein plausibler, aber falscher Längenwert kann widersprüchliche Grenzen verdecken. Eine validierte PST allein beweist daher keine vollständige Quellinterpretation. Bei Zweifeln die betroffenen Bytebereiche mit der Sicherung und der unabhängigen Thunderbird-Anzeige vergleichen.

## Abgleich mit den Quellen

Alle Verweise wurden am 22.12.2026 geprüft. Die maßgebliche Release-Revision stammt aus `application.ini` der installierten Mozilla-Version 162.0 und lautet `4f1c76d0853703f391527c838ebf861567971702`. Die vier Dateien wurden direkt aus dem Mozilla-Release-Repository gelesen. Der zusätzliche Vergleich mit [comm-central, Revision 9fea77c](https://github.com/mozilla/releases-comm-central/tree/9fea77caa12edf5c5466117dc2093125ac41138a) zeigte bytegleiche Dateien für Schreibregeln und Statusflags. Bei Konten und Ordnern wich der Entwicklungszweig ab, daher beziehen sich die konkreten Aussagen auf den Release-Stand.

| Beleg A | Fachliche Folgerung |
|---|---|
| [Mozilla 162.0, nsMsgIncomingServer.cpp](https://hg.mozilla.org/releases/comm-release/raw-file/4f1c76d0853703f391527c838ebf861567971702/mailnews/base/src/nsMsgIncomingServer.cpp) | `GetLocalPath` verwendet `directory-rel` und `directory`. Die eigene Erkennung wertet den Profilbezug zuerst aus. |
| [Mozilla 162.0, nsMsgBrkMBoxStore.cpp](https://hg.mozilla.org/releases/comm-release/raw-file/4f1c76d0853703f391527c838ebf861567971702/mailnews/local/src/nsMsgBrkMBoxStore.cpp) | Der MBOX-Speicher ordnet Unterordner über gleichnamige Verzeichnisse mit `.sbd` zu. |
| [Mozilla 162.0, MboxMsgOutputStream.cpp](https://hg.mozilla.org/releases/comm-release/raw-file/4f1c76d0853703f391527c838ebf861567971702/mailnews/base/src/MboxMsgOutputStream.cpp) | Thunderbird maskiert auch bereits zitierte From-Zeilen, ergänzt bei Bedarf einen Zeilenabschluss und schreibt zusätzlich eine Leerzeile. Der Umschlag kann UTC-Schreibzeit statt historischer Empfangszeit enthalten. Er ist nur ein unsicherer Ersatz. |
| [Mozilla 162.0, nsMsgMessageFlags.idl](https://hg.mozilla.org/releases/comm-release/raw-file/4f1c76d0853703f391527c838ebf861567971702/mailnews/base/public/nsMsgMessageFlags.idl) | Read 0x1, Replied 0x2, Marked 0x4, Expunged 0x8, Partial 0x400, Forwarded 0x1000 und IMAPDeleted 0x00200000. Der Speicherort und die tatsächliche Verfügbarkeit der Flags sind versions- und kontenabhängig. |
| [RFC 4155, Abschnitt 2 und Anhang A](https://www.rfc-editor.org/rfc/rfc4155.html) | Informative Beschreibung des verbreiteten MBOX-Aufbaus mit mehreren historischen Varianten. Keine universelle Erkennungsregel für beschädigte Daten. |
| [Mutt, Handbuchseite mbox(5)](https://manpages.debian.org/bookworm/mutt/mbox.5.en.html) | Vergleich der Maskierungsregeln von mboxo und mboxrd sowie der Längenangabe bei mboxcl. |

## Durchführung in der VM

### Thunderbird als unabhängige Quelle

Die offizielle [Versionsübersicht](https://product-details.mozilla.org/1.0/thunderbird_versions.json) lieferte 162.0. Verwendet wurde das [Mozilla-Installationspaket x64 Deutsch](https://download-installer.cdn.mozilla.net/pub/thunderbird/releases/162.0/win64/de/Thunderbird%20Setup%20162.0.exe). Die Authenticode-Signatur von Mozilla Corporation war gültig. SHA-512 entsprach dem Eintrag für `win64/de` in den [Mozilla-Prüfsummen](https://archive.mozilla.org/pub/thunderbird/releases/162.0/SHA512SUMS).

```text
41D6FC799622E1B8A2FE307C1B14EE5CEAD0010A41974D9E4EF8E685FE5EE16072082F46BEBC6BE00585E3E1EB325ED999F839F9FF7F293720F8CBB11B09E627
```

Der erste Aufruf mit `-ms` und zusätzlichem Entpackparameter führte eine reguläre Installation unter `C:\Program Files\Mozilla Thunderbird` aus. Die Windows-Softwareliste bestätigte Mozilla Thunderbird x64 de 162.0 und Mozilla Maintenance Service 162.0. Der Wartungsdienst stand auf manuell und war bei der Kontrolle gestoppt. Thunderbird dient nur der Prüfung. Die Anwendung benötigt und bündelt es nicht. Es wurde kein Lizenzschlüssel eingesetzt. Ein Neustart war nicht erforderlich.

Die Testkopie unter `.work\source\TB-Test` enthielt ausschließlich synthetische Nachrichten und Kontoangaben. Sie wurde mit `-no-remote -offline -profile`, deaktiviertem Serverabruf und ohne Zugangsdaten gestartet. Windows UI Automation und Fensteraufnahmen zeigten beide Konten, die leeren Ordner, die Unicode-Hierarchie sowie die Nachrichten der erwarteten Jahrgänge. Nach der Prüfung wurde die Instanz regulär beendet. Thunderbird legte im Testprofil zusätzliche Standardordner und Indexdateien an. Das ist bei einem Vergleich mit den zuvor vorhandenen acht Mailboxen zu berücksichtigen. Ein separater Ladetab meldete im Offlinebetrieb einen Seiten-Ladefehler. Die lokalen Nachrichten ließen sich trotzdem öffnen.

| Ursprüngliche Datei | Beobachtete Nachrichten | Jahrgänge |
|---|---:|---|
| A/Inbox | 2 | 2013 und 2014 |
| A/Leer | 0 | – |
| A/Projekte | 0 | – |
| A/Projekte/München | 1 | 2015 |
| A/Projekte/München/東京 | 4 | 2016 bis 2019 |
| B/Inbox | 3 | 2020 bis 2022 |
| B/Sent | 2 | 2023 und 2024 |
| B/Archiv | 2 | 2025 und 2026 |
| **Summe** | **14** | **2013 bis 2026** |

Die [Aufnahme der 2014er Nachricht](Quellen/Thunderbird-2014.png) zeigt den Betreff, Alex Weiß, zwei Empfänger, CC, BCC und den Text mit Umlauten. Die [Aufnahme des Unterordners 東京](Quellen/Thunderbird-Tokio.png) zeigt die verschachtelte Struktur mit vier Nachrichten sowie gelesene und ungelesene Einträge. Dieser Vergleich ist ein Nachweis für die Quellseite. Für die Zieldarstellung ist ein separater [Outlook-Test](Outlook.md) erforderlich.

Zur Wiederholung legt das folgende Skript unter PowerShell 7 eine neue Testkopie an. `-Open` öffnet diese für die Sichtkontrolle. Die Kopie wurde mit dem Skript erfolgreich erzeugt. Der ursprüngliche Installations- und UI-Test erfolgte separat. Die Option `-InstallMissing` dient nur einer frischen Entwicklungs-VM und lädt bei fehlender Standardinstallation das festgelegte offizielle Paket mit Signatur- und Hashprüfung. Diese Installationsverzweigung wurde nach dem regulären Setup nicht erneut ausgeführt.

```powershell
.\tests\Source\Thunderbird.ps1 -Open
```

### Eingangsprüfung und Lastlauf

Vom Repository-Stamm mit .NET 10 auf Windows NTFS ausführen. Für die vollständige Variante muss das lokale Erstellen von Hardlinks möglich sein und mehr als die doppelte Testdateigröße frei bleiben. Ohne Optionen läuft der schnelle Teil.

```powershell
dotnet run -c Release --project tests/Source -- --large --hardlink
```

Die [letzte Quellenregression](Quellen/Quelltests.txt) bestand alle 65 Prüfbedingungen. Sie deckt unter anderem die Erkennung zweier Konten, zusammengesetzte Ordnerpfade, Profileinträge, kollidierende Namen, Hardlinks, gesperrte Dateien, lange Pfade, abgebrochene Scans, ungültige Content-Length-Werte und die Isolation eingeschlossener Löschmarkierungen ab. Der erste Hardlink-Versuch im eingeschränkten Prozess wurde vom System verweigert. Der native Windows-Test außerhalb dieser Beschränkung gelang. Ein gesonderter [Junction-Test](Quellen/Junction.json) bestätigte, dass sowohl der abgeleitete Ordnerpfad als auch eine explizit darüber adressierte Datei ausgelassen und gemeldet wurden.

Gemessen wurde ausschließlich das Lesen von Nachrichtenbereichen nach dem Schreiben der physischen MBOX mit 100.000 synthetischen Nachrichten zu je 44 KiB, insgesamt 4.505.600.000 Byte. Alle Positionen und der vollständige Inhalt jeder zehntausendsten Nachricht wurden geprüft. Die MBOX wurde danach gelöscht. Die VM konnte den Betriebssystemcache verwenden. Die Werte sind keine Prognose für die PST-Erstellung, MIME-Dekodierung oder die Geschwindigkeit eines realen Datenträgers.

| Lauf | Scanzeit | CPU-Zeit | Spitze des Prozessarbeitssatzes |
|---|---:|---:|---:|
| Erster Lastlauf | 0,917 s | 0,84 s | 106,7 MiB |
| Nach Härtung der Längenprüfung | 0,945 s | 0,86 s | 106,1 MiB |
| Nach zusätzlichen Profil- und Ordnerprüfungen | 1,081 s | 1,02 s | 106,3 MiB |

Der letzte Lauf erreichte 3.974,8 MiB/s beziehungsweise 92.523,8 Nachrichten/s im Scanner. Gemessene kumulierte verwaltete Allokationen während des Scans betrugen 32,0 MiB. Der Spitzenarbeitssatz bezieht sich auf den gesamten Testprozess einschließlich der kleineren Tests. Unterschiede zwischen Läufen erlauben ohne kontrollierte Cache- und VM-Lastbedingungen keine Aussage über Beschleunigung oder Verlangsamung.
