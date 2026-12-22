# Unabhängige Prüfung und Musterarchiv

**Prüfstand 22.12.2026** · B für selbst ausgeführte Vergleichstests mit technisch unabhängigem Leser. Es liegt keine externe Zertifizierung vor. Der [Outlook-Test](Outlook.md) und der [Exchange-Import](Purview.md) bleiben eigene Abnahmen.

## Sollwerte des synthetischen Profils

Die Zielanwendung soll den Ordner `samples/Profil` mit allen Konten als gemeinsame PST ohne Umbenennung oder Filter übernehmen. Alle Adressen gehören zu Beispieldomänen. `samples/Soll.json` enthält für jede Instanz den erwarteten Ordner, Betreff, Message-ID, UTC-Versand und -Empfang, Absenderadresse, An, Cc, Bcc, Lesestatus, Text, HTML sowie Namen, Längen, Content-IDs und SHA-256-Werte der Anhänge.

| Ordner | Direkte Nachrichten | Jahre |
|---|---:|---|
| A, A/Leer, A/Projekte, B | je 0 | A/Leer bleibt vollständig leer |
| A/Inbox | 2 | 2013, 2014 |
| A/Projekte/München | 1 | 2015 |
| A/Projekte/München/東京 | 4 | 2016–2019 |
| B/Inbox | 3 | 2020–2022 |
| B/Sent | 2 | 2023, 2024 |
| B/Archiv | 2 | 2025, 2026 |

Insgesamt 10 logische Ordner mit 14 Nachrichten und drei Anlagen. Jeder ungerade Jahrgang ist gelesen. 2019 und 2020 verwenden dieselbe Message-ID. 2021 besitzt keine ID. Nachrichtenzeitpunkte nutzen vier Zeitzonenoffsets, der Eingang liegt jeweils 43 Sekunden nach Versand. Die kodierten Inhalte umfassen ISO-8859-1, Windows-1252, ISO-8859-15 und UTF-8. 2014 enthält Text, HTML und ein PNG mit 68 Bytes. 2015 folgen 256 Binärbytes und eine 17-Byte-Textdatei.

Der separate Ordner `samples/Fehler` enthält zwei intakte und eine abgeschnittene dritte Nachricht. Nur die beiden intakten dürfen in die benutzbare PST gelangen. Im Produkt muss die dritte als Fehler dokumentiert werden. Die optionale Großmail liegt bewusst außerhalb der kleinen Auslieferung.

## Ablauf im Quellprojekt

PowerShell 7.4 oder neuer unter Windows x64. Der einmalige Abruf der beiden Prüfwerkzeuge benötigt Internet. Danach läuft der Test offline. Die Skripte verwenden keine Komponenten der Anwendung zur Interpretation der Mails oder der PST. Die normalen Laufzeitdateien enthalten diese Prüfwerkzeuge nicht.

```powershell
./tests/Independent/Install-Reader.ps1
./tests/Independent/New-Reference.ps1
./tests/Independent/New-Reference.ps1 -Destination .work/independent/data -LargeMiB 16
$python = '.work/independent/pypff-20261030/python.exe'
& $python -I tests/Independent/verify.py
dotnet run --project tests/Proof -- samples/Profil/Mail samples/Fehler .work/independent/data/Gross
& $python -I tests/Independent/probes.py --report .work/independent/Nachtest.json
```

`New-Reference.ps1` verweigert das Überschreiben abweichender Dateien. Der technische Prototyp erzeugt seine eigenen Dateien in `.work/poc` neu. Die Gegenprobe mit dem alternativen Writer war negativ. `probes.py` meldet deshalb Exitcode 1, wenn dieser Fehler erneut auftritt. Die vier Resultate einzeln kontrollieren.

Eine fertig erstellte **einzelne** Produkt-PST im unveränderten Ergebnisverzeichnis zum Beispiel so prüfen. `$pst` auf den lokalen Pfad setzen.

```powershell
& $python -I tests/Independent/verify.py $pst --job --report .work/independent/Endkontrolle.json
```

Der Zusatz `--job` vergleicht auch die Berichtsdateien, die Referenzen in der PST, die Zuordnung zu den Nachrichtenzeilen, die Manifestwerte sowie die Prüfsummen von PST und Protokoll. Das Werkzeug ist absichtlich auf dieses kontrollierte Profil beschränkt. Es prüft weder beliebige Kundenarchive noch benutzerdefinierte Aufteilungen.

## Messprotokoll der Machbarkeitsprüfung

Nachweisdatei [PoC-Pruefung.json](PoC-Pruefung.json) mit SHA-256 je damaligem Testlauf. Neue Läufe haben aufgrund unterschiedlicher interner IDs andere PST-Hashes. Keine dieser Dateien wurde vor dem Test mit Outlook geöffnet.

| Datei | Ergebnis mit libpff 20261030 |
|---|---|
| Mail.pst | Zweimal geöffnet, 10 Ordner, 14 Nachrichten, 3 Anlagen, keine Abweichung im Prüfbereich |
| Fehler.pst | Zweimal geöffnet, 1 Ordner, 2 intakte Nachrichten und 1 Anlage entsprechen dem Soll. Der isolierte PoC protokolliert Fehler auf der Konsole |
| Gross.pst | Zweimal gelesen. Anlage mit 16.777.216 Bytes und SHA-256 `E180DC137E701593AF24743C3B4C9C288598DB0789F01DDC2EF331DA40ACB7C2` stimmt. Zeitstempel, Betreff und Text stimmen |
| Alternative.pst | Öffnen mit libpff in beiden Versuchen fehlgeschlagen. Gemeldet wurde ein fehlender Klassenbezeichner-Datenstrom in der Name-to-ID-Tabelle. Das ist ein Befund für diese Datei und Leserversion |

Die Python-Standardbibliothek `email` prüft das Profil gegen die beim Erzeugen vor der MIME-Kodierung festgelegten Sollwerte. Dabei fiel zunächst eine überzählige Leerzeile vor den Base64-Kodierungsangaben normaler Anlagen auf. Nach Korrektur des Generators bestanden Quell- und PST-Vergleich. Die Ermittlung der Nachrichtengrenzen im Testskript ist bewusst nur für die eindeutigen synthetischen Trennzeilen vorgesehen.

Der PST-Vergleich prüft Unicode-Version 23, Pfade, Häufigkeit der pro Testfall eindeutigen Betreffe, Namen und Adressen der Absender, Empfängeradressen nach Typ, IPM.Note, Lese- und Entwurfsflags, Internet-ID, Versand und Eingang, die Transportfelder Subject, Date und Message-ID, Text und HTML, Anlagennamen, Content-IDs, Längen und SHA-256 der binären Inhalte. Bei Text und HTML werden CRLF und LF gleich behandelt und abschließende Nullzeichen und Zeilenenden ignoriert. Keine Aussage über die optische Wiedergabe. libpff liest die PST über native C-Routinen und benötigt weder PstBuilder noch Meziantou oder Outlook. Es ist laut Paketmetadaten im Alpha-Stadium. Ein Lesefehler dieses Werkzeugs allein beweist keine Outlook-Inkompatibilität.

Zusätzliche Diagnose an PstBuilder 1.3.0 mit drei selbst erzeugten Mini-PSTs. Die leere MAPI-Namenstabelle führte zu `missing name to id map entries data`. Mit einem registrierten numerischen oder benannten Feld gelang die Öffnung. Dieses Ergebnis begründet das registrierte Feld `MboxPstSource` im Hauptpfad.

## Werkzeugnachweise

Abruf und praktische Einrichtung am 22.12.2026 in `.work/independent` ohne Systeminstallation. Skript und feste Herstellerprüfsummen siehe `tests/Independent/Install-Reader.ps1`. Quellen und Lizenzstand der tatsächlich eingesetzten Versionen folgen.

- [CPython 3.14.11, Windows Embeddable amd64](https://www.python.org/downloads/release/python-31411/), Python Software Foundation License einschließlich gesonderter Hinweise in LICENSE.txt. SHA-256 übereinstimmend, Authenticode von python.exe gültig mit Python Software Foundation als Herausgeber. Versionsabfrage und Import bestanden.
- [libpff-python 20261030, cp314-win_amd64](https://pypi.org/project/libpff-python/20261030/) aus dem [libyal-Projekt](https://github.com/libyal/libpff), LGPL-3.0-or-later laut Wheel-Metadaten. SHA-256 übereinstimmend, `pypff.get_version()` bestätigt 20261030. Nur lokal zur Qualitätskontrolle eingesetzt. Vor einer etwaigen späteren Weitergabe Lizenzpflichten separat bewerten.

