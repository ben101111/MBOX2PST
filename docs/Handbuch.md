# MBOX2PST 0.9.0 · Handbuch für IT-Administratoren

Beim ersten Start ist Englisch eingestellt. Wählen Sie oben rechts **Deutsch**, um diese Anleitung mit den gewohnten Dateinamen zu verwenden. Die Auswahl wird unter `%LOCALAPPDATA%\MBOX2PST\language.txt` gespeichert. Die Kommandozeile startet unabhängig davon auf Englisch. Ergänzen Sie dort `--language de`. Vorhandene `Job.json` und `Auftrag.json` lassen sich in beiden Sprachen fortsetzen.

**Funktionsfähige Entwicklungsversion für Tests mit Archivkopien.** Eine bestandene Prüfung bedeutet, dass die erzeugten Dateien lokal erneut lesbar waren und die jeweils geprüften Felder übereinstimmten. Die praktische Freigabe mit klassischem Outlook, ein echter Exchange-Online-Import und die Abnahme auf einem zweiten sauberen Windows-System stehen aus.

## Vor dem ersten Start

Verwenden Sie Windows 11 x64, ein normales Benutzerkonto und ein lokales, zugriffsgeschütztes NTFS-Ziel mit ausreichend Platz. Die Anwendung bringt ihre .NET-Laufzeit mit. Weder Outlook noch Thunderbird oder ein SDK sind für die Konvertierung erforderlich. Die Anwendung muss vollständig entpackt vorliegen. Verwenden Sie die vorliegende Version zunächst in einer Testumgebung. Die Programme und das MSI sind unsigniert. Prüfen Sie Herkunft, interne Freigabe und SHA-256-Prüfsummen vor dem Start. Falls die Ausführung durch eine Richtlinie blockiert wird, wenden Sie sich an die zuständige Administration.

Installieren Sie das MSI im Benutzerkontext. Sie finden das Programm dann im Startmenü unter MBOX2PST. Alternativ entpacken Sie das portable ZIP in einen eigenen lokalen Ordner und starten darin MBOX2PST.exe. Halten Sie das gesamte Verzeichnis zusammen. Deinstallieren Sie die MSI-Fassung über Windows-Einstellungen → Apps → Installierte Apps. Die Migrationsergebnisse gehören in ein separates Verzeichnis. Weitere Details stehen in [Installer.md](Installer.md).

## Eine erste Testmigration durchführen

1. Im Verzeichnis Beispiel liegt die Testquelle Profil. Kopieren Sie nur diesen Unterordner in einen lokalen Arbeitsbereich. Legen Sie daneben einen leeren Zielordner an.
2. Starten Sie die Anwendung und wählen Sie den Profilordner als Quelle. Starten Sie die Analyse. Erwartet werden zwei Konten, acht Mailboxen, 14 Nachrichten von 2013 bis 2026 und keine IMAP-Warnung. Kontrollieren Sie A/Projekte/München/東京 und A/Leer.
3. Lassen Sie alle Ordner ausgewählt. Wählen Sie eine gemeinsame Ausgabe, den Namen Archiv und die vollständige Prüfung. Lassen Sie Filter, Umbenennung, Dublettenentfernung, Löschwiederherstellung und Rohsicherung ausgeschaltet.
4. Prüfen Sie den Zielpfad und den geschätzten Platzbedarf. Starten Sie die Migration. Im neuen Auftragsordner muss anschließend Ergebnis mit Archiv_001.pst liegen. Die Datei enthält zehn logische Quellordner einschließlich der Konten. Hinzu kommen interne PST-Systemordner. Die Bilanz soll 14 übernommene Nachrichten und drei Anlagen bei null Ausnahmen zeigen.
5. Nutzen Sie „Erneut prüfen“. Vergleichen Sie 2013 mit 13:17:26 UTC Versand und 13:18:09 UTC Empfang am 5. März. Die lokale Anzeige richtet sich nach der Zeitzone des Zielsystems. Prüfen Sie 2014 das Inline-Bild und 2015 die zwei Dateien. Die Sollwerte stehen in Soll.json. Neu erzeugte PSTs haben eigene interne IDs und deshalb andere Dateiprüfsummen.
6. Als Negativtest wählen Sie separat Fehler/Defekt. Die Bilanz muss zwei übernommene und eine fehlerhafte Nachricht zeigen. Die Kennzeichnung lautet „Unvollständig“. Bei aktivierter Rohsicherung enthält Wiederherstellung den betroffenen Bytebereich.

## Einen Thunderbird-Bestand vorbereiten

Beschaffen Sie die Berechtigung zur Verarbeitung und klären Sie die Aufbewahrung intern gelöschter Nachrichten. Führen Sie die eigentliche Migration auf einer konsistenten, freigegebenen Kopie durch. Prüfen Sie für jedes IMAP-Konto im ursprünglichen Thunderbird, ob alle gewünschten Ordner zur lokalen Synchronisation vorgesehen waren. Kontrollieren Sie im Offlinezustand Stichproben aus verschiedenen Jahren einschließlich großer Anlagen. Vergleichen Sie die sichtbaren Nachrichtenanzahlen je Ordner mit dem Server und dokumentieren Sie Lücken. Ein lokaler Index allein enthält keine vollständigen Mails. Ein lokaler Bestand kann weder Vollständigkeit noch Einhaltung von Aufbewahrungsregeln beweisen.

Beenden Sie Thunderbird vor dem Kopieren. Sichern Sie das vollständige Profil und separat konfigurierte Speicherorte. Nehmen Sie keine Komprimierung oder Reparatur des Originalbestandes vor. Lassen Sie die Sicherung unverändert. Nutzen Sie nur Kopien, wenn Sie den Bestand testweise in Thunderbird öffnen, da der Client dabei Dateien aktualisieren kann.

## Quellen und Ordner auswählen

Fügen Sie registrierte Profile, entpackte Profil- oder Archivordner, Mail-Verzeichnisse oder einzelne MBOX-Dateien hinzu. Auch Drag-and-drop ist möglich. Wählen Sie bei vollständigen Profilen den Ordner mit prefs.js. Zusätzliche externe Speicherorte müssen Sie bewusst auswählen. Verwenden Sie keine produktive Netzwerkquelle mit schreibenden Clients. Für entfernte Daten ist eine lokale Kopie vorzuziehen.

Der Ordnerbaum entspricht der Zuordnung aus Dateien und .sbd-Verzeichnissen. Kontrollieren Sie Hinweise auf ausgelassene Verzeichnisse, verwaiste Indizes, Verknüpfungen, IMAP oder Maildir. Maildir wird nicht konvertiert. Nehmen Sie solche Inhalte separat in die Migrationsplanung auf. Ordner mit null Nachrichten können Unterordner besitzen. Suchen Sie nach Ordnernamen und setzen oder entfernen Sie die Häkchen. Die Vorschau zeigt nur ausgewählte Kopfzeilen der ersten Datensätze. Ein Datumsfilter bezieht sich auf den UTC-Kalendertag der ermittelten Versandzeit einschließlich der Grenzen.

## Ausgabe und Sicherheit

Wählen Sie ein bestehendes Ziel außerhalb der Quellverzeichnisse. Pro Lauf wird ein eigener Ordner erstellt. Lassen Sie den Platz für Quelldateien, temporäre Daten, Ausnahmen und spätere PST-Prüfkopien frei. Der Vorabwert ist eine konservative Schätzung. Auch während der Migration kann das Laufwerk voll werden.

- Eine gemeinsame Ausgabe oder getrennte Dateien je Konto, Archiv, Hauptordner oder Jahr sind möglich. Die Vorschau zeigt erste Teile und bei Jahren die Eckwerte. Leere Ordner ohne Datum können im Jahrgang „Ohne_Datum“ erscheinen. Konten und Ordner bleiben als Pfad erhalten.
- Vorgabe sind 1024 MiB Zielgröße, einstellbar von 1 bis 2048 MiB. Zusätzlich gilt eine Grenze von 10.000 geplanten Einträgen je Teil. Die Aufteilung arbeitet mit einer Schätzung. Eine einzelne Nachricht wird nie zerteilt. Bei Überschreitung der Zielgröße wird gewarnt. Kontrollieren Sie die tatsächlichen Größen im Bericht.
- Die Zuordnung von Standardordnern ändert die Namen auf Deutsch. Sie weist keine Outlook-Systemrollen zu.
- Lassen Sie die Dublettenentfernung normalerweise aus. Die Option prüft SHA-256 der aus der MBOX gelösten MIME-Daten je Mailbox. Gleiche Message-IDs alleine lösen keinen Ausschluss aus.
- Interne Löschmarkierungen werden standardmäßig ausgeschlossen. Reguläre Nachrichten im sichtbaren Papierkorb bleiben ausgewählt. Nur bei dokumentierter Berechtigung intern gelöschte Mails zusätzlich unter Wiederhergestellt aufnehmen.
- Fehler-Rohdaten können bei uneindeutigen Bereichen auch gelöschte Inhalte enthalten. Aktivieren Sie die Sicherung nur mit entsprechender Freigabe. Öffnen Sie Rohdaten und Anhänge niemals automatisch.
- Für Abnahmen die volle Prüfung verwenden. Die Strukturprüfung prüft keine Nachrichteninhalte. Die mittlere Stufe ergänzt Metadaten. Die volle Stufe prüft zusätzlich Texte, HTML und dekodierte Anhänge gegen das für die Ausgabe vorbereitete Modell. Für den unabhängigen Vergleich mit der Quelle sind Stichproben oder separate Prüfprogramme erforderlich.

## Pausieren und Wiederanlaufen

Die Anwendung reagiert an sicheren Verarbeitungspunkten. Bei einer großen Einzelmail oder beim Schließen eines Teils kann es bis zur nächsten Reaktion dauern. Nutzen Sie Pause, Fortsetzen und Abbrechen. Nach einem Abbruch oder Absturz bleiben Auftrag.json und ggf. Status.json im Auftragsordner. Halten Sie die unveränderten Quellen unter denselben Pfaden bereit. Öffnen Sie über „Auftrag fortsetzen“ die eigene Auftrag.json im selben Windows-Benutzerkonto auf derselben Maschine. Windows-Datenschutz-API (DPAPI) schützt die Einstellungen.

Jede Wiederaufnahme beginnt nach erneuter Quellenprüfung einen vollständigen Neuaufbau in einem neuen Ordner. Es wird nichts an alte Teile angefügt. Halten Sie dafür Platz für eine weitere Ausgabe frei. Nur den finalen Ordner Ergebnis des abgeschlossenen Versuchs verwenden. Nach einem harten Abbruch können Dateien in Unvollständig zurückbleiben. Sie sind unverifiziert. Sperren Sie alte Versuche für den Import und entfernen Sie sie erst nach Abnahme nach den internen Löschregeln. Bei Änderungen der Quelle erstellen Sie nach Klärung eine neue Analyse.

## Bericht lesen und Ausnahmen klären

Bericht.html ist die druckbare Zusammenfassung. Bei Bedarf über den lokalen Browser als PDF drucken. Der Bericht kann personenbezogene Pfadangaben und Ordnernamen enthalten und muss vor einer Weitergabe geprüft werden. Bericht.json enthält die technischen Daten. Ordner.csv verknüpft Quellnummer, Pfad, Auswahl und SHA-256 der gesamten Mailbox. Nachrichten.csv enthält Referenz, Position und Länge, Ziel, Ergebnis und Hinweise. Nachrichten.jsonl enthält die zugehörigen Prüfwerte. Die Byteposition ist nullbasiert ab Anfang der MBOX. Die Länge kann die MBOX-Füllzeile enthalten. Bei uneindeutigen Bereichen kann ein Fehler mehrere nicht sicher trennbare Nachrichten betreffen.

Erkannt = übernommen + ausgeschlossen + fehlgeschlagen. Die Hinweise sind eine Teilmenge der übernommenen Nachrichten. Prüfen Sie auch die übergeordneten Warnungen. Bereits bei der Analyse ausgelassene Daten sind außerhalb dieser Summe. Bei Fehler E301 sichern Sie den Ausgangsbereich und prüfen ihn auf einer Kopie. Bei fehlendem Speicherplatz, weggefallener Freigabe oder Schreibfehler beheben Sie die Ursache und starten den gesicherten Auftrag erneut. Bei einer Abweichung der Integritätsprüfung sperren Sie die Datei, prüfen die Protokolle und erzeugen eine neue Ausgabe auf Basis der unveränderten Quelle.

Integritaet.json schützt den Vergleich mit den ursprünglichen Dateiprüfsummen, wenn das Manifest selbst aus vertrauenswürdiger Quelle stammt. Bewahren Sie eine kontrollierte Kopie außerhalb des Auftragsordners auf. Diese Prüfwerte ersetzen keine digitale Signatur. Gleichzeitige Manipulation sämtlicher Listen ist dadurch nicht ausgeschlossen.

## Outlook und Microsoft 365

Öffnen Sie in einem isolierten, lizenzierten klassischen Outlook ausschließlich eine Kopie über Datei → Öffnen und Exportieren → Outlook-Datendatei öffnen. Bereits das Öffnen kann die Prüfsumme verändern. Prüfen Sie Ordner, Zähler, Zeitstempel, Bilder, Entwurfsstatus und die aus Outlook gespeicherten Anlagen. Wiederholen Sie das Öffnen nach einem Neustart. Bei Reparaturaufforderung gilt die Probe als fehlgeschlagen. Die genaue Prüffolge steht in [Outlook.md](Outlook.md).

Eine Zieladresse erzeugt eine lokale Purview-CSV für genau dieses Postfach. Prüfen Sie besonders sorgfältig die Zuordnung mehrerer Konten. Führen Sie für verschiedene Zielpostfächer getrennte Aufträge durch. Das Aktivieren des Archivpostfachs erfordert ein vorhandenes freigeschaltetes Archiv. Der Konverter meldet sich nirgends an. Die weitere Durchführung und Rollenprüfung sind in [Purview.md](Purview.md) beschrieben.

## Aufbewahrung

PST, Anhänge, Protokolle und Rohdaten sind vertraulich und liegen außerhalb der DPAPI-Auftragsdatei im Klartext vor. Verwenden Sie verschlüsselte lokale Datenträger, restriktive ACLs und kontrollierte Backups. Vermeiden Sie synchronisierte Verzeichnisse, Cloud-Backups und unbeaufsichtigte Freigaben. Der Konverter rendert keine HTML-Mails. Ein späterer Mailclient kann aktive Inhalte und externe Bilder anders behandeln. Löschen unter NTFS garantiert keine physische Überschreibung auf SSD, in Schattenkopien oder Sicherungen. Bewahren Sie Originale bis zur ausdrücklichen fachlichen und technischen Freigabe auf.
