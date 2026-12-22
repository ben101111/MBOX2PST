# Lizenzen und Auslieferung

Stand der Prüfung am 22.12.2026 laut VM. Der ausgelieferte Programmordner enthält die verwendeten Drittkomponenten mit ihren Hinweisen im Unterverzeichnis Lizenzen. Die getrennte Komponentenliste SBOM.csv führt die beiden ausführbaren Programme, Projekte, Runtimepacks und NuGet-Abhängigkeiten auf. Ein fehlender SHA-512-Eintrag bei Projekten und Runtimepacks bezeichnet fehlende Paketwerte in der deps-Datei. SHA256SUMS.txt im Lieferordner führt die tatsächlich ausgelieferten Dateien einzeln.

| Komponente im Produkt | Zweck | Lizenzbeleg |
|---|---|---|
| [PstBuilder 1.3.0](https://www.nuget.org/packages/PstBuilder/1.3.0) | Unicode-PST schreiben | [MIT-Text](Lizenzen/PstBuilder.txt) |
| [MimeKit.Core 5.2.0](https://www.nuget.org/packages/MimeKit.Core/5.2.0) | MIME lesen und dekodieren | [MIT-Text](Lizenzen/MimeKit.txt) |
| [Meziantou.Framework.Email 1.0.4](https://www.nuget.org/packages/Meziantou.Framework.Email/1.0.4) | unabhängiger Rücklesepfad innerhalb der Anwendung | [MIT-Text](Lizenzen/Meziantou.txt) |
| [.NET Runtime](https://www.nuget.org/packages/Microsoft.NETCore.App.Runtime.win-x64/10.0.16) und [Windows Desktop](https://www.nuget.org/packages/Microsoft.WindowsDesktop.App.Runtime.win-x64/10.0.16) 10.0.16 | mitgelieferte win-x64-Laufzeit und WPF | MIT und zusätzliche Drittanbieterhinweise der ausgelieferten Pakete |
| [ProtectedData 10.0.16](https://www.nuget.org/packages/System.Security.Cryptography.ProtectedData/10.0.16), [Pkcs 11.0.1](https://www.nuget.org/packages/System.Security.Cryptography.Pkcs/11.0.1), [Asn1 11.0.1](https://www.nuget.org/packages/System.Formats.Asn1/11.0.1) | Windows-Datenschutz und abhängige Bibliotheken | MIT im Paketmanifest, .NET-Lizenz und jeweilige THIRD-PARTY-NOTICES im Lieferumfang |

Die [MIT-Lizenz](https://opensource.org/license/mit) gestattet die gewerbliche Verwendung, Bearbeitung und Weitergabe unter Erhalt der Urheber- und Erlaubnisvermerke. Die Pakettexte und zusätzlichen Hinweise müssen mit dem Produkt weitergegeben werden. Für den geprüften Writer ist keine nutzungsabhängige Lizenzgebühr vorgesehen. Es wurden keine kostenpflichtigen Komponenten erworben. SDK, Build Tools und Windows-Installationswerkzeuge werden nicht als Teil der Anwendung angeboten. Der Test mit nuget.org meldete zu diesem Zeitpunkt für CLI und Desktop keine bekannten verwundbaren Pakete einschließlich der transitiven Abhängigkeiten. Siehe Audit.txt. Das ist eine Momentaufnahme.

## Getrennte Prüfsoftware und Kosten

Thunderbird, CPython und libpff sind reine Prüfwerkzeuge und kein Teil der Binärlieferung. Die Skripte und Nachweise stehen in [Umgebung](Umgebung.md), [Quellen](Quellen.md) und [Unabhaengig](Unabhaengig.md). Die Python- und libpff-Komponenten verbleiben im lokalen Prüfverzeichnis. Eine spätere Bündelung von libpff erfordert die separate Bewertung der LGPL-Pflichten. Das zur Qualitätsprüfung verwendete S/MIME-Testmaterial enthält keine Kundenidentitäten. Das Testzertifikat wird vom Prüfskript erzeugt und verworfen.

Windows, ein lizenzierter Outlook-Arbeitsplatz und berechtigte Microsoft-365-Zielpostfächer unterliegen gesonderten Nutzungsrechten. Der jeweils erforderliche Vertrag, die verwendeten Dienste und gegebenenfalls ein Signaturzertifikat bestimmen die Kosten. Für diese Abnahme wurden keine Konten angelegt und keine Verträge abgeschlossen. Der [Importleitfaden](Purview.md) dokumentiert die von Microsoft genannten Bedingungen.

## Entscheidung des Herausgebers

Das Projekt liefert keine eigene pauschale Lizenz für den Weiterverkauf des Gesamtprodukts. Der Auftraggeber entscheidet über Produktname, eigene Nutzungsbedingungen, Support, Datenschutz, Haftung, Verteilung und Zertifikat. Vor Vertrieb den konkreten Lieferumfang und die anwendbaren Vertrags- und Hinweispflichten fachlich prüfen. Paketänderungen können die Bewertung ändern. Die geprüften Drittkomponenten bleiben unter ihren eigenen Bedingungen.
