# MBOX2PST für Windows 11 | Anforderungen und Freigabe

Stand 22.12.2026 laut Entwicklungs-VM. Grundlage ist der Projektauftrag V2.0 mit den Abschnitten 1 bis 48. Dieses Dokument legt überprüfbare Ziele fest. Den tatsächlich erreichten Umfang und die aktuelle Testlage weisen Freigabebericht, Testmatrix und Prüfprotokolle aus. Eine Änderung am Writer, der Nachrichtenzuordnung oder den Integritätsregeln erfordert erneute Abnahme der betroffenen Ergebnisse.

## Einsatz und Grenzen

Ein Techniker überführt freigegebene lokale Thunderbird-Bestände unter einem gewöhnlichen Windows-Benutzerkonto in neue Unicode-PST-Dateien. Er muss jeder erkannten Nachrichteninstanz ihre Quelle, den gewählten Umgang und das belegte Ergebnis zuordnen können. Er muss Unklarheiten vor der Weitergabe erkennen. Für die spätere Verwendung in einer Organisation sind Berechtigungen, Aufbewahrung, sichere Datenträger und Postfachzuordnung vom Betreiber zu klären. Der Konverter meldet sich weder bei Thunderbird-Servern noch bei Microsoft 365 an.

Ein E-Mail-Archiv auf dem Datenträger kann Lücken gegenüber dem Server enthalten. Der Nachweis bezieht sich auf den analysierten, lokal lesbaren Bestand. Die Freigabe einer PST im Arbeitsverzeichnis, die Freigabe für eine Outlook-Umgebung und der tatsächliche Import in Exchange Online sind drei getrennte Entscheidungen.

## Bewertung

- **P0** ist für Datenintegrität, Schutz und Einsatzfreigabe verbindlich. Ein offener oder fehlgeschlagener P0-Nachweis sperrt eine uneingeschränkte Produktionsfreigabe.
- **P1** ist für den professionellen Regelbetrieb erforderlich. Abweichungen sind ausdrücklich einzugrenzen und nachzuprüfen.
- **P2** erhöht den Nutzen für Systemhäuser. Ergebnisse sind separat auszuweisen.
- **P3** bezeichnet Folgeprojekte. Sie benötigen einen eigenen Auftrag, sobald externe Systeme oder neue Datenflüsse betroffen sind.

Ein Herstellerbeleg zählt als A, ein eigener Versuch als B, ein Test mit unabhängiger Implementierung als C, eine ungeprüfte Annahme als D und ein wegen fehlender Voraussetzungen unmöglicher Nachweis als E. Nur erfolgreiche zielbezogene Versuche erlauben die jeweilige Funktionsaussage. Eine Quellprüfung belegt keine Konvertierung. Ein zweiter PST-Leser belegt keine Outlook-Freigabe.

## Anforderungskatalog

### P0 | Schutz, Konvertierung und Beweis

| ID | Auftrag | Abnahmebedingung |
|---|---|---|
| A001 | §§ 2–3, 7–8 | Inventar, autorisierte Änderungen, Versionen, Bezugsquellen und Prüfschritte sind lokal nachvollziehbar. Kein veröffentlichter Schlüssel, keine Kundendaten im Repository, keine abgeschwächte VM-Sicherheit. |
| A002 | §§ 15–16 | Ausschließlich lesende Zugriffe auf freigegebene Quellen. Bei Erfolg und Abbruch bleiben Dateiliste und SHA-256 aller Testquellen gleich. Eine während des Laufs geänderte Auswahl verhindert die Freigabe. |
| A003 | §§ 15–16, 32 | Kein unkontrolliertes Folgen von Profilverweisen, Junctions oder Symlinks. Eine doppelt angegebene Datei oder ein bestätigter Hardlink erzeugt keine unbeabsichtigte zweite Migration. Unzugängliche Bereiche werden benannt. |
| A004 | §§ 15, 18 | Zwei Konten mit identischen Posteingangsnamen, Unicode, Leerordnern und verschachtelten `.sbd`-Ordnern bleiben nach der Konvertierung getrennt. Jede Namensanpassung lässt sich vom Ursprung bis zum Ziel verfolgen. |
| A005 | §§ 15–17 | MBOX mit und ohne Endung anhand von Inhalt und Kontext zuordnen. Indizes, Einstellungen und Caches nicht als Nachrichten ausgeben. Für Maildir, unvollständiges IMAP und zweifelhafte Dateien vor dem Export warnen. |
| A006 | § 17 | 64-Bit-Positionen, begrenzte Puffer und überprüfbare Nachrichtenbereiche. Trennzeilen im Text, Zeilenenden, Maskierungen, Content-Length, defekte Header und Dateiende an festgelegten Sollwerten prüfen. Unklare Bereiche müssen im Bericht auffallen. |
| A007 | §§ 19–21 | Betreff, Absender, tatsächlicher Versender, Empfängerrollen einschließlich vorhandener Blindkopien, Internet-Header, Status, Kennungen und unterstützte Nachrichtenklassen anhand fester Beispiele nach dem Schreiben prüfen. Reguläre Nachrichten erscheinen in Outlook als empfangene oder gesendete Nachrichten. Fehlende Daten werden nicht erfunden. |
| A008 | § 20 | Versand und Empfang für historische Fälle mit verschiedenen Offsets als getrennte, korrekte UTC-Zeitpunkte prüfen. Unsicherheit, Widerspruch und Ersatzwert werden kenntlich gemacht. Kein stiller Ersatz durch das Migrationsdatum. In Outlook die lokalen Anzeigen gegen die konfigurierte Zeitzone prüfen. |
| A009 | §§ 19, 24 | Gelesen und ungelesen bleiben unterscheidbar. Interne Löschmarkierungen standardmäßig ausschließen und dokumentieren. Eine ausdrückliche Wiederherstellung führt in einen separaten Bereich. Im Papierkorb sichtbare Nachrichten ohne solche Markierung bleiben erhalten. |
| A010 | §§ 21, 28 | Text, HTML, mehrteilige Nachrichten, Umlaute und internationale Zeichen mit unabhängigen Sollwerten vergleichen. Anzahl, Größe und SHA-256 regulärer Anhänge stimmen vollständig, auch bei gleichem Dateinamen. Inline-Daten und Content-ID bleiben zugeordnet. |
| A011 | §§ 21, 27 | Fehlende, beschädigte, signierte und verschlüsselte Inhalte kontrolliert behandeln. Grenzen einer Signaturerhaltung offenlegen. Bei unklarer Übertragbarkeit das Original sichern oder den betroffenen Bereich separat ausweisen. Keine unbemerkte Veränderung. |
| A012 | §§ 11, 13, 22, 38 | Neue Unicode-PST schließen, erneut unabhängig öffnen, Hierarchie und Inhalte prüfen. Klassisches Outlook jeder freizugebenden Umgebung muss die Kopie ohne Reparatur akzeptieren, nach Neustart wieder öffnen und Zeitstempel, HTML, Status und Anhänge korrekt anzeigen. |
| A013 | §§ 16, 22, 26 | Keine vorhandene Datei ersetzen. Quell- und Arbeitsbereich getrennt halten. Im Fehlerfall nichts als verifiziert ausgeben. Ausgabedateien erst nach erfolgreichem Abschluss und Prüfung freigeben. |
| A014 | §§ 19, 24, 28 | Jede Instanz erhält über Quellenidentität und Byteposition eine eigene Referenz. Gleiche oder fehlende Message-ID führt nie automatisch zum Wegfall. Standardbetrieb erhält alle Dubletten. |
| A015 | §§ 26–28 | Für jeden Auftrag gilt die unten festgelegte Bilanz. Abbruch, Neustart, Zugriffsverlust, volles Laufwerk und Bibliotheksfehler erzeugen nachvollziehbare Zustände. Ein wiederholter Versuch hängt keine Nachrichten an eine unbestätigte Ausgabe an. |
| A016 | §§ 27–28, 31 | Vollprüfung ist Standard. Struktur, Anzahl pro Ordner, Transportinformationen, Status, beide Inhaltsarten und Anhangsdaten entsprechen der Referenz. Bewusste Verfälschungen müssen scheitern. Manifest und Bericht enthalten Version, Prüfart und Prüfsummen. |
| A017 | §§ 30, 32 | Verarbeitung und Nachprüfung gelingen offline ohne Laufzeitdownload oder Telemetrie. Vorschau und Bericht laden keine fremden Bilder und führen weder Anhänge noch eingebettete Skripte oder Tabellenformeln aus. Sensible Arbeitsdaten liegen zugriffsbeschränkt. |
| A018 | §§ 11, 33–34 | Kommerzielle Verwendung und Weitergabe aller gebündelten Komponenten anhand der tatsächlich ausgelieferten Versionen klären. Lizenz- und Hinweisdateien beilegen. Keine Evaluierungsversion als reguläre Produktbasis. |
| A019 | §§ 25, 30, 41 | Große Testarchive einschließlich einer MBOX über 4 GiB und mindestens 100.000 Nachrichten vollständig durch den vorgesehenen Konvertierungspfad führen, Bilanz, Ressourcen und Verifikation auswerten. Ein Scan zählt nur für die Eingabeseite. |

**Bilanz je Auftrag** · Die Menge aller erkannten Instanzen zerfällt disjunkt in vollständig geprüft, mit Abweichung geprüft, bewusst ausgeschlossen, nicht konvertierbar und offen. Die Anzahl der Zielnachrichten entspricht der Summe der beiden geprüften Gruppen. Nicht als Nachricht interpretierbare Bereiche separat mit Datei, Bytebereich und Ursache ausweisen. Ein Abschluss darf nur dann uneingeschränkt erfolgreich sein, wenn keine offenen Vorgänge, Fehler, ungelösten Abweichungen oder Zweifel an der analysierten Quelle verbleiben.

### P1 | Betrieb und Distribution

| ID | Auftrag | Abnahmebedingung |
|---|---|---|
| A101 | §§ 14–15, 30 | Profile aus der Registrierung von Thunderbird und per Auswahl, Mailverzeichnisse, einzelne Dateien, externe Laufwerke und mehrere Archive hinzufügen und wieder abwählen. Konfigurierte Sonderpfade kenntlich machen. Netzwerkquellen auf Erreichbarkeit und Verbindungsabbruch prüfen. |
| A102 | §§ 19–21 | Abbildung von Reply-To, References, Priorität, Vertraulichkeit, Antworten, Weiterleitungen, Tags, Entwurf und Sonderformaten dokumentieren. Getestete Felder benennen, Verluste und unbekannte Informationen nicht verdecken. |
| A103 | §§ 22, 30 | Gemeinsame, konto-, archiv-, ordner- oder jahresbezogene Ausgabe kombiniert mit Größenplanung prüfen. Keine einzelne Nachricht zerteilen. Tatsächliche Größenabweichungen, Reserven und Grenzen offenlegen. |
| A104 | §§ 23, 38 | Aktuelle Microsoft-Vorgaben für Import, Rollen, Größen, Duplikate, Ordner und Archivziele mit Quellen belegen. Aufbau einer Zuordnungsdatei bestätigen. Einen realen Import nur nach Kontrolle von Importprotokoll und Testpostfach behaupten. |
| A105 | §§ 25–27, 30 | Pause, Fortsetzen und Abbruch in relevanten Phasen erproben. Bei Wiederaufnahme Ursprung, Konfiguration und Stand prüfen. Wiederholte Unterbrechungen dürfen in einer freigegebenen Ausgabe keine Duplikate verursachen. |
| A106 | §§ 27–28, 31 | Fehlerstufen, Nachrichtenreferenzen, Dateibereiche, Ursachen und Handlungsempfehlungen nachvollziehbar erfassen. Bei Bedarf problematische Rohbereiche separat speichern. Zwischen Struktur-, Metadaten- und Vollprüfung unterscheiden. |
| A107 | §§ 29–30, 39 | Deutschsprachige Oberfläche mit kontenweiser Baumwahl, Suche, Zeitfilter, sicherer Vorschau, Zielplanung, Vorabprüfung und klarer Abschlussübersicht. Echte Fortschrittsmessung, responsive Bedienung und korrekte Statusmeldungen im praktischen Durchlauf. |
| A108 | §§ 29, 39 | Helles und dunkles Erscheinungsbild, Tastatur, Skalierung von 100 bis 200 Prozent und Auflösungen von 1366 × 768 bis 3840 × 2160 prüfen. Wesentliche Texte und Aktionen sind in allen freigegebenen Einstellungen zugänglich. |
| A109 | §§ 31–32 | Verständlicher Kundenbericht und administrativer Detailnachweis. Optionaler Kunden-, Projekt- und Technikerbezug. Auswahl, Zuordnung, Ausschlüsse, Anzahl, Dateigrößen, Prüfsummen und Abweichungen mit Ergebnis abgleichen. Vertrauliche Inhalte minimieren. |
| A110 | §§ 25, 36–37 | Vergleichbare Messreihen für Durchsatz, Laufzeit, Verifikation, Arbeits- und temporären Speicher, CPU und Datenträger. Längere Läufe beobachten. Unterstützte Größen nur bis zum nachgewiesenen Umfang benennen. |
| A111 | §§ 3, 33–37, 43 | Reproduzierbarer Release-Build und Installation einschließlich Entfernung auf sauberem Windows 11 x64 ohne SDK. Standardnutzerbetrieb, Aktualisierung und Erhalt von PST und Bericht nachweisen. Nur autorisierte Signatur verwenden, sonst Ausgabe ausdrücklich als unsigniert ausweisen. |
| A112 | §§ 7, 35–47 | Code, fixierte Abhängigkeiten, Tests, Abdeckung, offene Fehler, Referenzarchiv mit Sollwerten, Ergebnisdateien, Screenshots, Bedienungsanleitung und Wiederaufnahmepunkt zuordnen. Unabhängige Prüfung und Regression der Korrekturen protokollieren. |

### P2 und P3 | Erweiterungen

| ID | Priorität | Messbarer Zusatznutzen |
|---|---|---|
| A201 | P2 | Bei aktivierter Dublettensuche Gleichheit von Ähnlichkeit unterscheiden. Jede bewusst ausgeschlossene Instanz verweist auf die erhaltene Nachricht. |
| A202 | P2 | Standardordner optional umbenennen. Keine unbeabsichtigte Vereinigung bereits vorhandener gleichnamiger Ordner. |
| A203 | P2 | Installationsfreie Ausführung, CLI, separate Analyse und unabhängige Folgeprüfung anhand derselben Testdaten nachweisen. |
| A204 | P2 | Berichte druckbar und maschinenlesbar ausgeben. Neue Formate müssen mit denselben Sollzahlen und Sonderzeichen geprüft werden. |
| A205 | P2 | Höhere Laststufen von 500.000 und über einer Million Nachrichten sowie 10, 50 und 100 GiB getrennt messen. Kein Ableiten aus Kleinläufen. |
| A301 | P3 | Stapel- und Profilaustausch mit reproduzierbarer Zuordnung und getrennten Kundendaten. |
| A302 | P3 | Zusätzliche Speicherformate und separate EML-Ausgabe erst nach unabhängigen Rundlauf- und Fehlerfalltests. |
| A303 | P3 | Direkter Cloud-Import, zentrale Nutzerverwaltung oder Lizenzserver nur mit gesonderter Beauftragung, Prüfung der Zugriffsrechte und abgeschotteter Testumgebung. |

## Risikoregister

Wahrscheinlichkeit und Schaden sind qualitative Einschätzungen vor Gegenmaßnahmen. **H** steht für hoch, **M** für mittel und **G** für gering. Ein hohes Schadenspotenzial erfordert belastbare Nachweise auch bei seltener Eintrittswahrscheinlichkeit.

| ID | Ereignis | Eintritt | Schaden | Gegenmaßnahme | Geforderter Nachweis |
|---|---|---|---|---|---|
| R01 | PST für Outlook unlesbar oder reparaturbedürftig | M | H | Versionierter Writer, unabhängiger Leser, Ausgabekopie | A012, praktischer Neustart ohne Reparatur |
| R02 | MAPI-Zeit oder Status durch Writer überschrieben | H | H | Explizite Eigenschaften, UTC und Rücklesevergleich | A007–A009, Outlook-Ansicht und Sollwerte |
| R03 | Office-Architektur oder Lizenz verhindert Test | H | H | Offline-Writer ohne Office-Laufzeit, separate Zielmatrix | A012, autorisierte Outlook-Version je Architektur |
| R04 | IMAP nur teilweise synchronisiert oder Maildir erkannt | H | H | Lokalen Umfang sichtbar abgrenzen, Abgleich beim Betreiber | A005, A101, Serverbestand und Quellwarnung |
| R05 | Falsche Grenze verschluckt oder teilt Nachricht | M | H | Trennzeile, Header und Länge gemeinsam bewerten, Problemzone sichern | A006, A015, Offsets und rekonstruierte Beispiele |
| R06 | Indexdaten fehlen, gleichnamige Ordner verschmelzen | H | H | Physische Hierarchie, Namenskonflikte auflösen, Abweichungen melden | A004, A102, Sollbaum vor und nach Export |
| R07 | HTML, Inline-Bild oder Anhang verändert | M | H | Binärvergleich, CID, Hash und Inhaltsvergleich | A010, manipulierter und regulärer Referenzfall |
| R08 | Signatur ungültig oder geschützte Inhalte unbrauchbar | M | H | Original erhalten, fehlende Zusagen klar markieren | A011, Test mit gültigem Material und Zielclient |
| R09 | Gelöschte oder doppelte Nachricht falsch behandelt | M | H | Ausdrückliche Optionen und instanzweise Bilanz | A009, A014, A201, Variantenvergleich |
| R10 | Fremder Profilpfad, Hardlink oder rekursiver Verweis | M | H | Pfadgrenzen, keine Reparsepunkte, Identitätsprüfung | A002–A003, kontrollierter Verweis- und Quellhashtest |
| R11 | Netzabbruch, Programmabsturz oder volles Volume | M | H | Vorprüfung, getrennte Zwischenablage, geprüfter Neustart | A013, A015, A105, Fehler- und Wiederanlauftest |
| R12 | Ressourcenerschöpfung durch große Header, MIME oder Archive | M | H | Streaming, Grenzen, begrenzte Batches, Fehlerbuchung | A006, A019, A110, Speicherverlauf |
| R13 | PST oder Nachricht überschreitet Importgrenzen | M | H | Vorplanung, Größenbericht und dokumentierte Empfängergrenzen | A103–A104, tatsächliche Größen und Importbericht |
| R14 | Preisgabe von Daten über Vorschau, Berichte oder Arbeitsablage | M | H | Passive Darstellung, sichere Ausgabe, restriktive ACL, lokale Pfade | A017, A109, Datenträger- und Netzwerkprüfung |
| R15 | Unerwartete Lizenzpflicht oder verwundbare Komponente | M | H | Paketbindung, Inventar, Lizenztexte, Sicherheitsprüfung vor Auslieferung | A018, A111, Abgleich mit konkretem Build |
| R16 | Betrieb hängt von Entwicklungssystem ab | M | M | Laufzeit bündeln, saubere Testinstallation durchführen | A111, Installations- und Deinstallationsprotokoll |
| R17 | Benutzer übersieht Ausschluss oder Warnung | M | H | Separater Ergebnisstatus, klare Bilanz und Folgeprüfung | A106–A109, UI-Test eines teilweisen Fehlschlags |
| R18 | Manipulierter Auftrag oder verändertes Manifest erzeugt falsches Vertrauen | M | H | Zugriffsrechte, nur eigene Aufträge, Prüfwert separat aufbewahren | A015–A017, kontrollierter Negativtest und externe Referenz |

## Priorisierter Umsetzungs- und Abnahmeplan

Die Reihenfolge beschreibt Abhängigkeiten. Ein Arbeitspaket bleibt offen, solange seine verpflichtenden Nachweise fehlen. Fehlende Lizenzen für externe Prüfungen blockieren deren Abnahme. Unabhängige lokale Arbeiten können fortgesetzt werden.

| Paket | Vorbedingung | Arbeit und Abnahme |
|---|---|---|
| AP00 | isolierte VM | Inventar, Versionsverwaltung, SDK und Buildprobe nach A001. |
| AP01 | AP00 | Writer, unabhängige Leser und Lizenzbedingungen bewerten. Ausschluss bei fehlender Schreibfähigkeit oder ungeklärter Weitergabe nach A018. |
| AP02 | AP01 | Isolierter MBOX-PST-Versuch am zweikontigen Sollbestand plus Fehlerfällen. A004–A012 lokal nachprüfen. Offene externe Zieltests separat führen. |
| AP03 | tragfähiger AP02 | Quellenpfad `ArchiveDiscovery`, `MboxScanner` und schreibgeschützte Analyse gegen A002–A006, A101 absichern. |
| AP04 | AP02, AP03 | MIME, Zeit- und MAPI-Abbildung sowie Dateischreiber isoliert prüfen. A007–A014, A102 abnehmen. |
| AP05 | AP04 | Auftragszählung, Zwischenstände, Abbruch, Wiederanlauf, Prüfsummen, Berichte und Nachprüfung nach A015–A017, A105–A106, A109. |
| AP06 | AP04, AP05 | Bedienoberfläche an Analyse, Planung, Hintergrundprozess und Verifikation anbinden. Sicht- und Bedienprüfungen A107–A108. |
| AP07 | AP05 | Größen- und Zeitaufteilung, Importvorbereitung, Prognoseabgleich, Last-, Fehler- und Wiederanlauftests nach A019, A103–A105, A110. |
| AP08 | AP06, AP07 | Unabhängige Prüfung, Regression und Abhängigkeitsprüfung. Paketierung, lokaler Installationstest und frische VM gemäß A018, A111–A112. |
| AP09 | AP08 und autorisierte Zielumgebung | Kopien in klassischem Outlook prüfen. Microsoft-Import getrennt im freigegebenen Testmandanten nachweisen. Zielmatrix, Einstufung und verbleibende Risiken veröffentlichen. |
| AP10 | nach erfolgreicher Kernprüfung | A201–A205 gezielt ergänzen, betroffene Prüfungen erneut durchführen. A301–A303 getrennt planen. |

Weitere Nachweise enthalten [die Quellendokumentation](Quellen.md), [das Bedienkonzept](Bedienkonzept.md) und [die Importanleitung](Purview.md).
