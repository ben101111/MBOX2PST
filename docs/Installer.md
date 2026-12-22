# Windows-Installation und Paketprüfung

**MBOX2PST 0.8.0 für Windows 11 x64** · Pro Benutzer. Die Laufzeit muss im Publish-Ordner enthalten sein. Der MSI-Generator verwendet das in Windows enthaltene Windows-Installer-COM-Objekt und MakeCab. Es kommen keine zusätzlichen, zu lizenzierenden Installer-Werkzeuge zum Einsatz. Das Paket ist ohne ein bereitgestelltes Zertifikat unsigniert. Vor dem Ausführen Herkunft und SHA-256 anhand einer vertrauenswürdigen Kopie der Auslieferungsliste prüfen.

## Installation und Wartung

Die MSI-Datei im Explorer öffnen oder in einer normalen Konsole installieren. Den Beispielnamen durch den tatsächlichen MSI-Pfad ersetzen. Für die automatisierte Installation gelten diese Aufrufe.

```powershell
msiexec.exe /i "MBOX2PST.msi" /qn /norestart
msiexec.exe /i "MBOX2PST.msi" ADD_DESKTOP=1 /qn /norestart
msiexec.exe /x "MBOX2PST.msi" /qn /norestart
```

Die zweite Zeile ist eine Alternative mit zusätzlicher Desktop-Verknüpfung. Startmenüeintrag `MBOX2PST`, Ziel `%LOCALAPPDATA%\Programs\MBOX2PST`. Das Benutzerkonto muss in diesen Verzeichnissen schreiben dürfen. Keine systemweite Verteilung unter SYSTEM. Vor einem Update laufende Aufträge beenden und die Anwendung schließen. Zum Aktualisieren das MSI mit höherer Versionsnummer unter demselben Benutzer installieren. Für einen Austausch bei unveränderter Versionsnummer die vorige Fassung zuerst deinstallieren. Ordentliche Deinstallation über Windows-Einstellungen → Apps → Installierte Apps. Die Anwendung verwaltet keine Kundendaten im Programmverzeichnis. MSI entfernt nur Paketdateien, Verknüpfungen und die eigenen Registrierungswerte. Migrationen getrennt vom Installationsverzeichnis aufbewahren.

Windows Installer übernimmt die Installation ohne selbst gestalteten Assistenten. Es gibt keine eigene interaktive Pfadwahl. Die interne Architekturprüfung verlangt 64-Bit-Windows, der konkrete Windows-Build bleibt eine vom Administrator zu prüfende Voraussetzung. Für eine Diagnose den Kommandozeilenaufruf um `/L*v "C:\geschuetzter-Ordner\setup.log"` ergänzen. Bei Fehler 1603 das Protokoll auf eine neuere Installation, Richtlinien, gesperrte Dateien und Zugriff prüfen. Detaillierte Protokolle enthalten lokale Pfade und sind intern zu schützen.

## Reproduzieren und signieren

Aus dem Projektstamm in PowerShell 7.4 oder neuer, x64, verwenden. Der Eingabeordner enthält nur die zu verteilenden Dateien einschließlich `MBOX2PST.exe`, `App.ico` und Lizenzhinweisen. Es werden auch Unterordner übernommen. Die Zieldatei muss neu sein und außerhalb des Eingabeordners liegen.

```powershell
./tools/Package.ps1 -InputDir $publish -OutputFile $msi -Version 0.8.0
./tools/Test-Install.ps1 -Msi $msi
```

Für einen Upgrade-Test zusätzlich `-PreviousMsi $vorgaenger` angeben. Der Test ist nur für die eigenen, zuvor geprüften Pakete in einem isolierten, interaktiven Windows-Konto bestimmt. Das Skript bricht bei einer erkannten bestehenden Installation ab. Es öffnet das echte Hauptfenster, prüft die Reaktion und schließt es regulär. Die Windows-Installer-Protokolle entstehen in `.work\independent\install-<ID>`. Der Generator begrenzt das einzelne Cabinet auf 1.900 MiB Quelldateien, 30.000 Dateien und ASCII-Dateinamen im Publish-Baum. Der PackageCode ist je Build neu, ProductCode und Komponentenkennungen werden aus Produktversion bzw. relativen Namen abgeleitet. Damit ist das Verfahren wiederholbar, die MSI-Bytes einschließlich Cabinet-Zeitstempeln können abweichen.

Vor einer signierten Auslieferung zunächst eigene EXE-Dateien mit einem autorisierten SHA-256-Codesignaturzertifikat und genehmigtem RFC-3161-Zeitstempel über das Windows-SDK-Werkzeug [SignTool](https://learn.microsoft.com/en-us/windows/win32/seccrypto/signtool) signieren. Dann MSI neu erstellen, anschließend dieses signieren, beide Signaturen mit `signtool verify /pa /v` prüfen, Installation erneut testen und erst danach endgültige Prüfsummen erstellen. Kein privater Schlüssel im Projekt.

## Protokoll des isolierten Pakettests, 22.12.2026

Nachweis B für die Paketmechanik. Ein separates kleines WPF-Prüfprogramm mit Unterordner, Versionswechsel und dem Anwendungssymbol wurde ausschließlich im Arbeitsbereich gebaut. Das folgende Protokoll betrifft diese Testprogramme. Für den eigentlichen Produktbuild gilt der separate abschließende Release-Test.

| Aktion | Beobachtung |
|---|---|
| Paket 0.7.9 und Aktualisierung auf 0.8.0 | Je Exit 0, Registrierung der Vorversion entfernt |
| Versuch, erneut 0.7.9 zu installieren | Exit 1603 wie erwartet, Meldung über neuere Version in LaunchConditions kontrolliert |
| Wiederinstallation mit REINSTALL=ALL und REINSTALLMODE=amus | Exit 0, Startmenüziel und zusätzliches Desktopsymbol vorhanden |
| WPF-Prüfprogramm | Reagierendes Hauptfenster mit Handle 918084, reguläres Beenden |
| Entfernen, erneutes Installieren ohne Desktopoption, erneutes Entfernen | Je Exit 0, Verknüpfungen und Registrierung entfernt, fremde synthetische Markerdatei unverändert |

Lokale Rohprotokolle der Trockenprobe liegen unter `.work\independent\install-f29c89cfd35d4e8aa0f4e543aa3835cf`. Keine Prüfung einer frischen zweiten Windows-Installation.

Microsoft-Quellen, abgerufen am 22.12.2026, zum Generator für Windows Installer 5.0. [Kompression und eingeschränkte Rechte](https://learn.microsoft.com/en-us/windows/win32/msi/word-count-summary), [Upgrade-Tabelle](https://learn.microsoft.com/en-us/windows/win32/msi/upgrade-table), [Ablauf der Standardaktionen](https://learn.microsoft.com/en-us/windows/win32/msi/suggested-installexecutesequence), [Entfernen der Vorversion im Update](https://learn.microsoft.com/en-us/windows/win32/msi/removeexistingproducts-action).

