# PST-Dateien in Exchange Online übernehmen

**Prüfstand vom 22.12.2026** · A für die nachfolgenden Herstellerangaben. E für T051, da kein freigegebener Testmandant mit Zielpostfach bereitstand. Der Konverter arbeitet lokal. Für den nachgelagerten Upload und die Änderung von Postfächern ist eine eigene Freigabe erforderlich. Diese Anleitung beschreibt den Netzwerkimport im Microsoft-Purview-Portal.

## Vor dem Upload

1. Nur abgeschlossene PST-Dateien mit geklärter Nachrichtenbilanz verwenden. SHA-256 am unveränderten Original kontrollieren. Für den Outlook-Test eine Kopie nehmen. Bei aufgeteilten Archiven prüfen, dass alle Teile vorliegen und jede PST nur Daten für das jeweilige Zielpostfach enthält.
2. Zielpostfächer, Belegung, aktive Lizenzen und gegebenenfalls eingeschaltete Onlinearchive prüfen. Archivkapazität und automatische Erweiterung hängen vom Tarif ab. Ein Archiv dient dem jeweiligen Benutzer. Microsoft führt den Netzwerkimport für kommerzielle Lizenzverträge ohne gesonderte Importgebühr und ohne eigenes Azure-Abonnement. Das Zielpostfach benötigt weiterhin die passenden Nutzungsrechte. Siehe [Importübersicht](https://learn.microsoft.com/en-us/purview/pst-import-overview) und [Exchange Online Archiving](https://learn.microsoft.com/en-us/office365/servicedescriptions/exchange-online-archiving-service-description/exchange-online-archiving-service-description).
3. Für das Importkonto gezielt die beiden Exchange-Online-Rollen `Mailbox Import Export` und `Mail Recipients` vorsehen. Microsoft empfiehlt hierfür eine eigene Rollengruppe. Rechte nach Abschluss überprüfen und entziehen, soweit diese nur für den Auftrag nötig waren.
4. Vorhandene Aufbewahrungsregeln, `RetentionHoldEnabled` und `MaxReceiveSize` dokumentieren. Der Importdienst kann bei Elementen über 35 MB das Empfangslimit auf 150 MB setzen und nach dem Import die Verarbeitung von Aufbewahrungsrichtlinien unbefristet aussetzen. Die spätere Aufhebung dieser Pause kann alte Nachrichten zur Löschung bringen. Vorher mit den für Aufbewahrung Verantwortlichen abstimmen. [Planung und Auswirkungen](https://learn.microsoft.com/en-us/purview/pst-import-overview#plan-your-import).

| Prüffeld | Vorgehen |
|---|---|
| Format, Größe | Unicode-PST verwenden. Microsoft empfiehlt höchstens 20 GB je Datei. Mit Reserve planen, dann die tatsächlich erzeugte Größe prüfen. Diese Empfehlung ist eine Leistungsangabe. |
| Nachricht | Der Dienst überspringt Elemente über 150 MB. MBOX-Bytes und PST-Elementgröße können voneinander abweichen. Große Elemente einzeln prüfen und auf einem abgesicherten Alternativweg erhalten. |
| Tiefe | Keine PST mit 300 oder mehr Ordnerebenen. Auch Platz für den Zielstamm einrechnen. |
| Ordnerbelegung | Vorhandene und neue Inhalte gemeinsam betrachten. Regulär höchstens eine Million Nachrichten je Ordner. Je nach Plan 1.000 oder 10.000 direkte Unterordner. |
| Onlinearchiv | Pro Import höchstens 100 GB in das Hauptarchiv eines Nutzers und immer die aktuelle freie Kapazität beachten. Weitere Chargen erst nach nachgewiesener Erweiterung. |
| Zeitbedarf | Microsoft nennt etwa 24 GB pro Tag und Postfach als unverbindliche Orientierung. Für dasselbe Postfach laufen die Teile nacheinander. |

Die Werte stehen in der [Purview-Importübersicht](https://learn.microsoft.com/en-us/purview/pst-import-overview#requirements-and-limits) und den [tarifabhängigen Exchange-Online-Grenzen](https://learn.microsoft.com/en-us/exchange/recipients-in-exchange-online/message-and-recipient-limits#mailbox-folder-limits). Vor jedem Auftrag den aktuellen Stand prüfen.

## Pilot mit synthetischen Daten

1. Im [Purview-Portal](https://purview.microsoft.com/) unter Datenlebenszyklusverwaltung → Microsoft 365 → Import einen Auftrag für den Netzwerk-Upload vorbereiten. Einen eindeutigen Namen aus Kleinbuchstaben, Zahlen, Bindestrichen oder Unterstrichen wählen.
2. Die mandantenspezifische SAS-URL wie ein Kennwort schützen. Sie gehört weder ins Projekt noch in Berichte, Tickets oder Bilder. Nur das vom Importassistenten angebotene AzCopy verwenden. In einem abgesicherten, für diesen Auftrag isolierten Quellverzeichnis ausschließlich freigegebene PST-Kopien bereitstellen. Keine Berichte, Rohdaten oder anderen Mandanten mit ablegen. Nach separater Freigabe gilt das Befehlsschema `azcopy.exe copy "<Quellverzeichnis>" "<SAS-URL>"`. Lokale Befehlsprotokolle und Prozessanzeigen können Geheimnisse enthalten. Zugang und Aufbewahrung vorher regeln.
3. Übertragungsergebnis, Anzahl, Schreibweise und relativen Azure-Pfad kontrollieren. Azure Storage Explorer ist optional zur Sichtprüfung geeignet. Der Upload erfolgt über AzCopy. Die Dateien lassen sich dort nicht selbst löschen. Microsoft beschreibt eine automatische Bereinigung nach 30 Tagen ab Erstellung des letzten Importauftrags, sofern kein Import läuft.
4. Zuordnungsdatei im Texteditor kontrollieren. Maßgeblich sind [Microsofts Upload- und CSV-Anleitung, Schritte 1 bis 5](https://learn.microsoft.com/en-us/purview/pst-import-network-upload). Nur Kommas als Feldtrenner verwenden. Eine sichere Beispielzuordnung mit fiktiven Daten folgt.

```csv
Workload,FilePath,Name,Mailbox,IsArchive,TargetRootFolder,ContentCodePage,SPFileContainer,SPManifestContainer,SPSiteUrl
Exchange,,Archiv_001.pst,test@example.org,FALSE,/Thunderbird,,,,
Exchange,Alt,Archiv_002.pst,test@example.org,TRUE,/Thunderbird,,,,
```

Die unveränderte Kopfzeile einschließlich aller SharePoint-Felder beibehalten. Höchstens 500 Zeilen zulassen, vorsorglich 499 Zuordnungen plus Kopf je Auftrag. `FilePath` bleibt im Containerstamm leer, sonst den relativen Azure-Ordner ohne `ingestiondata` eintragen. Pfad und Dateiname sind groß-/kleinschreibungssensitiv. Die Dateinamen müssen pro Auftrag eindeutig sein. Als `Mailbox` die richtige SMTP-Adresse oder bei inaktiven und uneindeutigen Postfächern die geprüfte Exchange-GUID verwenden. Öffentliche Ordner und Microsoft-365-Gruppen sind keine Ziele. `FALSE` adressiert das Hauptpostfach, `TRUE` das aktivierte Archiv. Die vier letzten Spalten bleiben für diese Unicode-PST leer.

`TargetRootFolder` mit `/Thunderbird` schafft einen nachvollziehbaren eigenen Stamm. Ein leeres Feld legt den Import unter `Imported` ab. Bei `/` können gleichnamige Ordner mit vorhandenen Ordnern verschmelzen. Das Beispiel vor Verwendung für den genehmigten Testmandanten anpassen und die Zuordnung unabhängig gegenlesen lassen.

## Freigabe, Kontrolle und Wiederholung

1. Im Importassistenten den abgeschlossenen Upload bestätigen, CSV auswählen und validieren. Fehlerprotokoll zeilenweise bearbeiten, die Zuordnung erneut validieren und die Bedingungen durch eine berechtigte Person prüfen lassen. Auftrag speichern und die Analyse pro Datei abwarten.
2. Im Pilot alle Testdaten übernehmen. [Importfilter](https://learn.microsoft.com/en-us/purview/pst-import-filter-data) nach Alter, Typ oder Teilnehmern nur aufgrund eines protokollierten Ausschlusses verwenden. Anschließend den Import bewusst starten.
3. Auftrags-ID, Laufzeit, Status, Dateiresultate, Fehler und übersprungene Elemente sichern. In einem zuvor leeren Testziel alle 14 Referenznachrichten, Ordner, Zeitstempel, Adressen, Lesestatus und drei Anhänge anhand von `samples/Soll.json` prüfen. Lokale PST-Erstellung, erneutes Lesen, klassische Outlook-Prüfung und dieser Onlinevergleich erhalten getrennte Abnahmen.
4. Bei Differenzen zuerst Ursache und Zielzustand ermitteln. Laut [Microsofts Import-FAQ](https://learn.microsoft.com/en-us/purview/pst-import-faq) wird innerhalb desselben Ziels eine beim vorherigen Import gespeicherte `SourceEntryId` abgeglichen. Nativ vorhandene Nachrichten, ein anderer Zielordner oder eine neu erzeugte PST können trotz gleichen Inhalts zu Dubletten führen. Einen Wiederholungsimport erst nach dokumentierter Prüfung freigeben.
5. Postfacheinstellungen mit dem Ausgangszustand vergleichen. Den fachlich genehmigten Aufbewahrungszustand herstellen und die Freigabe dokumentieren. Schlüssel, Arbeitskopien und Berichte gemäß den Regeln des Auftraggebers schützen und fristgerecht entfernen.

