# Entwicklungsumgebung und Wiederaufnahme

Phase 0, 22.12.2026 laut VM. Windows 11 Enterprise Evaluation 26H2, Build 26300.10251, x64, interaktive Sitzung 1, 8 Kerne / 16 logische CPUs (i5-14600KF), 48 GiB RAM (41,6 GiB frei), C: NTFS 254,84 GiB (190,73 GiB frei). Mitglied der Administratorgruppe mit gefiltertem Token, Arbeit ohne UAC-Erhöhung. NuGet per HTTPS außerhalb der Netzwerksandbox erreichbar. Keine Änderungen an Schutzmechanismen.

Vorinstalliert waren Git for Windows 2.56.1, PowerShell 7.7.0, Windows PowerShell, WinGet, curl, NuGet, MSBuild und VS Build Tools 2026 18.13.2, Windows Kits, .NET SDK 10.0.405 und 11.0.101, Core- und Desktop-Runtime 10.0.16 und 11.0.1. SDK per global.json auf 10 festgelegt. Kompilierung und Ausführung der Reflexionsprobe gegen die vier NuGet-Kandidaten erfolgreich. Kein zusätzlicher C++-, Rust- oder Java-Compiler für das Produkt erforderlich.

Neues Outlook Microsoft.OutlookForWindows 1.2026.1201.200, kein klassisches Office oder Thunderbird in der Erstinventur. Keine produktiven Profile erforderlich. Git-Repository lokal initialisiert, kein Remote. Paketquellen auf nuget.org beschränkt. Keine Lizenzschlüssel, kein Neustart.

Bei Wiederaufnahme zuerst README, Freigabebericht, Git-Status, letzte Commits und aktuelle Testprotokolle prüfen. Release und .work sind lokale Ablagen außerhalb der Versionsverwaltung.
