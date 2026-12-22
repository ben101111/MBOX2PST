#Requires -Version 7.4
param([string]$Cli = 'src/Cli/bin/Release/net10.0/MBOX2PST.Cli.exe')
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
$Cli = (Resolve-Path -LiteralPath $Cli).Path
$work = Join-Path (Get-Location) ('.work/desktop/cli/test-' + [guid]::NewGuid().ToString('N').Substring(0,8))
New-Item -ItemType Directory -Path $work -Force | Out-Null
Write-Host "Prüfbereich $work"

function Invoke-MigrationCase([int]$Exit, [string[]]$Arguments) {
    $out = & $Cli @Arguments --quiet --json 2> (Join-Path $work 'stderr.txt')
    if ($LASTEXITCODE -ne $Exit) {
        Get-Content -LiteralPath (Join-Path $work 'stderr.txt') | Write-Host
        throw "Exit $LASTEXITCODE statt $Exit bei $Arguments"
    }
    Write-Host "OK Exit $Exit $Arguments"
    if ($out) { $out | ConvertFrom-Json }
}

$profile = "samples/Profil"
$analysis = Invoke-MigrationCase 0 @('analyze', $profile)
if ($analysis.Mailboxes.Length -ne 8 -or ($analysis.Mailboxes | Measure-Object Count -Sum).Sum -ne 14) { throw 'Falsche Analyse' }
$multi = Invoke-MigrationCase 0 @('analyze', "$profile/Mail/A/Inbox", "$profile/Mail/B/Inbox")
if (($multi.Mailboxes | Measure-Object Count -Sum).Sum -ne 5) { throw 'Falsche Mehrfachanalyse' }
$plan = Invoke-MigrationCase 0 @('plan', $profile, '--output', $work, '--split', 'account')
if ($plan.Plan.Files.Length -ne 2) { throw 'Falsche Planung' }
$full = Invoke-MigrationCase 0 @('convert', $profile, '--output', $work, '--split', 'account', '--mailbox', 'test@example.org', '--archive')
if ($full.Converted -ne 14 -or $full.Files.Length -ne 2 -or !(Test-Path -LiteralPath (Join-Path $full.Directory 'Purview-001.csv'))) { throw 'Fehlerhafte Ausgabe' }
$checked = Invoke-MigrationCase 0 @('verify', $full.Directory)
if (!$checked.ManifestChecked) { throw 'Nachprüfung fehlt' }
$part = Invoke-MigrationCase 0 @('convert', $profile, '--output', $work, '--folder', 'A/Projekte', '--folder', 'B/Inbox')
if ($part.Converted -ne 8 -or $part.Excluded -ne 6) { throw 'Fehlerhafte Ordnerauswahl' }
$range = Invoke-MigrationCase 0 @('convert', $profile, '--output', $work, '--from', '2014-01-01', '--to', '2016-12-31')
if ($range.Converted -ne 3 -or $range.Excluded -ne 11) { throw 'Fehlerhafter Zeitraum' }

$warn = Invoke-MigrationCase 3 @('convert', $profile, '--output', $work, '--check', 'structure')
if (!$warn.Warnings) { throw 'Fehlende Warnung' }
$bad = Invoke-MigrationCase 4 @('convert', 'samples/Fehler/Defekt', '--output', $work, '--save-errors')
if ($bad.Failed -ne 1 -or $bad.Converted -ne 2) { throw 'Falsche Fehlerbilanz' }
Invoke-MigrationCase 2 @('convert', $profile, '--output', $work, '--folder', 'Unbekannt')
Invoke-MigrationCase 2 @('convert', $profile, '--output', $work, '--max-mib', '0')
Invoke-MigrationCase 2 @('convert', $profile, '--output', $work, '--unknown')
Invoke-MigrationCase 2 @('convert', $profile, '--output', $work, '--from', '2022-02-31')
Invoke-MigrationCase 2 @('convert', $profile, '--output', $work, '--output', $work)
Invoke-MigrationCase 1 @('convert', $profile, '--output', $profile)
Invoke-MigrationCase 1 @('verify', $work)
Invoke-MigrationCase 1 @('resume', (Join-Path (Split-Path $full.Directory) 'Auftrag.json'))

# Tamper only with a fresh file in the unique test directory.
$pst = Get-ChildItem -LiteralPath $work -Recurse -File -Filter '*.pst' | Where-Object { $_.DirectoryName -eq $full.Directory } | Select-Object -First 1
if (!$pst) { throw 'Testdatei nicht gefunden' }
[IO.File]::AppendAllText($pst.FullName, 'X')
Invoke-MigrationCase 1 @('verify', $full.Directory)
Write-Host 'CLI-Funktionstests bestanden.'
