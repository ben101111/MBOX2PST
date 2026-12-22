# Entwicklungsumgebung und Wiederaufnahme

Phase 0, 22.12.2026 laut VM. Windows 11 Enterprise Evaluation 26H2, Build 26300.10251, x64, interaktive Sitzung 1, 8 Kerne / 16 logische CPUs (i5-14600KF), 48 GiB RAM (41,6 GiB frei), C: NTFS 254,84 GiB (190,73 GiB frei). Mitglied der Administratorgruppe mit gefiltertem Token, Arbeit ohne UAC-Erhöhung. NuGet per HTTPS außerhalb der Netzwerksandbox erreichbar. Keine Änderungen an Schutzmechanismen.

Vorinstalliert waren Git for Windows 2.56.1, PowerShell 7.7.0, Windows PowerShell, WinGet, curl, NuGet, MSBuild und VS Build Tools 2026 18.13.2, Windows Kits, .NET SDK 10.0.405 und 11.0.101, Core- und Desktop-Runtime 10.0.16 und 11.0.1. SDK per global.json auf 10 festgelegt. Kompilierung und Ausführung der Reflexionsprobe gegen die vier NuGet-Kandidaten erfolgreich. Kein zusätzlicher C++-, Rust- oder Java-Compiler für das Produkt erforderlich.

Neues Outlook Microsoft.OutlookForWindows 1.2026.1201.200, kein klassisches Office oder Thunderbird in der Erstinventur. Keine produktiven Profile erforderlich. Git-Repository lokal initialisiert, kein Remote. Paketquellen auf nuget.org beschränkt. Keine Lizenzschlüssel, kein Neustart.

Bei Wiederaufnahme zuerst README, Freigabebericht, Git-Status, letzte Commits und aktuelle Testprotokolle prüfen. Release und .work sind lokale Ablagen außerhalb der Versionsverwaltung.

## Änderungen an der VM

- Die Produktprojekte verwenden den C#-Compiler Roslyn 5.9.0-1.26570.119 aus SDK 10.0.405, MSBuild aus diesem SDK und die bereits vorhandenen Windows-Werkzeuge makecab 5.0.1.1 und msiexec 5.0.26100.9974. Das Ergebnis enthält die Laufzeit 10.0.16. Der installierte dotnet-Host 11 wählt das SDK nach global.json. Die Testdatei Setup.txt weist die lokale Auswahl nach.
- NuGet stellte die Produkt- und Prüfpakete im Benutzerprofil wieder her. Kein zusätzliches IDE-Paket. Die Prüfwerkzeuge CPython 3.14.11 und libpff-python 20261030 wurden ausschließlich im Projekt unter .work/independent entpackt. [Bezug und Prüfsummen](Unabhaengig.md).
- Für den echten Quellversuch wurde [Thunderbird 162.0](Quellen.md) mit gültiger Mozilla-Signatur als deutsche x64-Fassung unter `C:\Program Files\Mozilla Thunderbird` installiert. Der mitinstallierte Mozilla Maintenance Service 162.0 war bei der Kontrolle auf manuell gestellt und beendet. Beide bleiben auf der Entwicklungs-VM. Bei Bedarf separat über Windows → Installierte Apps entfernen. Für die Konvertierung sind sie entbehrlich.
- Die MSI-Prüfungen im Benutzerkontext endeten jeweils mit der Deinstallation von MBOX2PST. Die portable Ausgabe bleibt direkt startbar. Kein gekauftes SDK, kein Lizenzschlüssel, kein eingerichtetes produktives Konto, kein Upload.

## Aufbau auf einer neuen Windows-11-x64-VM

1. Neues, lokales NTFS-Arbeitsverzeichnis und normales Testkonto verwenden. Für Installationen den freigegebenen Windows-Paketmanager [WinGet](https://learn.microsoft.com/windows/package-manager/winget/) bereitstellen. Testdaten unterhalb eines kurzen lokalen Pfads entpacken. Keine umgeleiteten Profilordner als Datenziel.
2. Quellarchiv vollständig entpacken. Alternativ das lokale Git-Repository mit langen Dateinamen und unveränderten Zeilenenden bereitstellen. Im Projektstamm in Windows PowerShell x64 oder PowerShell 7 das folgende Skript verwenden. Es installiert fehlende Werkzeuge über die exakten IDs Git.Git, Microsoft.PowerShell und Microsoft.DotNet.SDK.10, akzeptiert dabei die zugehörigen Paketbedingungen, prüft Windows-Werkzeuge, stellt Pakete wieder her und kompiliert beide Programme. Vorher betriebliche Installationsfreigabe prüfen. Auf dieser VM wurde der Pfad mit vorhandenen Werkzeugen ausgeführt. Eine Neuinstallation aller Werkzeuge auf einer leeren VM ist offen.

```powershell
./tools/Setup.ps1 -Independent
```

3. Für eine identische Version [SDK 10.0.405 x64](https://dotnet.microsoft.com/download/dotnet/10.0) und PowerShell 7.7.0 verwenden. Der [PowerShell-Bezug](https://github.com/PowerShell/PowerShell/releases) und [Git for Windows](https://gitforwindows.org/) erlauben auch die manuelle Bereitstellung. global.json gestattet neuere stabile 10er-Feature-Bänder. Der Rechner benötigt Zugriff auf [NuGet](https://api.nuget.org/v3/index.json) oder einen bereits vollständig gefüllten Paketcache einschließlich win-x64-Runtimepacks. Für die Zusatzprüfung benötigt die Option Independent beim ersten Mal die beiden in Install-Reader.ps1 benannten Dateien. Der Anwender benötigt keine dieser Downloads.
4. In PowerShell ab 7.4 die SDK-Auswahl prüfen und in ein neues Verzeichnis veröffentlichen. Die beiden Einstiegspunkte und die gemeinsame Bibliothek besitzen Paket-Lockdateien. Ein abweichender Abhängigkeitsgraph beendet den gesperrten Restore. Offline unterdrückt nur den Auditabruf. Bei fehlenden Cacheeinträgen kann NuGet weiterhin eine Paketquelle benötigen. Die Online-Prüfung vor einer neuen Freigabe gesondert ausführen.

```powershell
dotnet --version
./tools/Build.ps1 -Destination Release
dotnet list src/Cli package --include-transitive --vulnerable
dotnet list src/Desktop package --include-transitive --vulnerable
```

Bei vorhandenem Release ein neues Ziel wie `artifacts/Neuaufbau` wählen. Das Buildskript erstellt die lauffähige Verzeichnisstruktur, SBOM, Lizenztexte, ein portables ZIP, das MSI und die Paketprüfsummen. Der Schalter SkipInstaller lässt das MSI aus. Ein zusätzlicher vollständiger QS-Lieferumfang mit Beispielen erfordert die passenden Prüfungen dieses konkreten Builds. Keine Prüfprotokolle auf andere Binärstände übertragen.

### Dateigenauer Vergleich mit dem gelieferten Stand

Produktquellen und fünf im Programmverzeichnis enthaltene Anleitungen entsprechen Revision `e5079be56c62be886c0510cef5b32fafb0788f51`. Spätere Änderungen betreffen nur Testwerkzeuge, Auslieferung und Dokumentation außerhalb des Programmordners. Das mitgelieferte Quellarchiv bewahrt die tatsächlichen Zeilenenden der versionierten Dateien und enthält die Revision des Gesamtprojekts in REVISION.txt. Nur beim Nachbau dieses unveränderten Stands in einer neuen PowerShell-Sitzung folgende Befehle verwenden. Keiner bearbeiteten Variante die alte Produktrevision zuweisen.

```powershell
$env:SourceRevisionId = 'e5079be56c62be886c0510cef5b32fafb0788f51'
$env:PathMap = "$($PWD.Path)=C:\Development\MBOX2PST"
./tools/Build.ps1 -Destination artifacts/Vergleich -Offline
```

Der Vergleich der SHA-256-Werte je relativem Dateinamen ergab bei erneutem Build im anderen Pfad 280 von 280 gleichen Dateien. Die Pfadzuordnung stabilisiert den Typnamen des Regex-Generators. Der Ordnername darf in diesem Beispiel kein Komma oder Gleichheitszeichen enthalten. Die neu verpackten ZIP- und MSI-Container können durch Zeitstempel und neuen PackageCode andere Prüfsummen haben. Das protokollierte Beispiel steht in Rebuild-Pathmap.txt. Das Skript `tools/Source.ps1` erzeugt aus einem sauberen Git-Arbeitsstand ein weiteres Quellarchiv.

## Testeinstieg

Im Stamm nach dem Aufbau eines neuen Release ausführen. Für die Profilversuche im Quellprojekt und die komplette Oberflächenprüfung gelten die zusätzlichen Anweisungen in [Quellen](Quellen.md) und [Bedienkonzept](Bedienkonzept.md).

```powershell
dotnet run -c Release --project tests/Source -- --large --hardlink
dotnet run -c Release --project tests/Regression
./tests/Cli/Test-Cli.ps1 -Cli (Resolve-Path Release/Portable/MBOX2PST.Cli.exe).Path
$python = '.work/independent/pypff-20261030/python.exe'
& $python -I tests/Independent/verify.py
& $python -I tests/Independent/mixed.py
./tests/Independent/Test-Smime.ps1
```

Die Beispielordner stehen bereits unter samples. Weitere künstliche Quellen lassen sich über `./tests/Independent/New-Reference.ps1 -Destination .work/ReferenzNeu -LargeMiB 16` erzeugen. Den vollständigen Pfad der erzeugten Referenz-PST als Positionsargument und `--job` an verify.py übergeben, um auch Bericht und Manifest zu prüfen. Das ausführliche Lastverfahren beschreibt der [Messbericht](Testergebnisse.md). Die Installerprüfung nur in einer eigenen Sitzung ohne vorhandene Installation ausführen. Sie installiert und entfernt tatsächlich das Testprodukt.

```powershell
./tools/Package.ps1 -InputDir Release/Portable -OutputFile .work/Versuch-079.msi -Version 0.7.9
./tools/Test-Install.ps1 -Msi Release/MBOX2PST-0.8.0-win-x64.msi -PreviousMsi .work/Versuch-079.msi
```

## Aktualisierung

Vor Änderungen eine neue Revision anlegen, die Paketquellen und Hinweise kontrollieren und nur benötigte Abhängigkeiten aktualisieren. Änderungen der Lockdateien und des Writer-Verhaltens gesondert prüfen. Das [Supportfenster von .NET 10 LTS](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core) läuft laut Microsoft bis 14.11.2028. Der Herausgeber muss bei selbständig ausgelieferter Laufzeit die aktuellen Sicherheitskorrekturen aktiv neu paketieren und die betroffenen Prüfungen wiederholen. Die enthaltene Laufzeit wird durch die Aktualisierung eines separat installierten SDKs nicht ersetzt.
