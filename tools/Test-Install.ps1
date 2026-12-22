#requires -Version 7.4
# Only run in an isolated test account without an existing MBOX2PST installation.
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string]$Msi,
    [string]$PreviousMsi
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$Msi = (Resolve-Path -LiteralPath $Msi).ProviderPath
if ($PreviousMsi) { $PreviousMsi = (Resolve-Path -LiteralPath $PreviousMsi).ProviderPath }
$program = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'Programs\MBOX2PST'
$exe = Join-Path $program 'MBOX2PST.exe'
$shortcut = Join-Path ([Environment]::GetFolderPath('Programs')) 'MBOX2PST.lnk'
$desktop = Join-Path ([Environment]::GetFolderPath('DesktopDirectory')) 'MBOX2PST.lnk'
$wi = New-Object -ComObject WindowsInstaller.Installer
$upgrade = '{237DFF75-F846-4374-BB7A-BAC590E1F7CF}'
if ((Test-Path -LiteralPath $program) -or (Test-Path -LiteralPath $shortcut) -or
    (Test-Path -LiteralPath $desktop) -or (Test-Path 'HKCU:\Software\MBOX2PST\Install') -or
    (@($wi.RelatedProducts($upgrade)).Count -gt 0) -or (Get-Process MBOX2PST -ErrorAction SilentlyContinue)) {
    throw 'Vorhandene Installation, Prozess oder Ziel gefunden. Test aus Sicherheitsgründen nicht gestartet.'
}
function Get-TestPackage([string]$Path) {
    $db = $wi.OpenDatabase($Path,0)
    $v = $db.OpenView('SELECT * FROM Property')
    [void]$v.Execute()
    $props = @{}
    while ($null -ne ($row = $v.Fetch())) { $props[$row.StringData(1)] = $row.StringData(2) }
    [void]$v.Close()
    if ($props['ProductName'] -cne 'MBOX2PST' -or $props['UpgradeCode'] -ne $upgrade) {
        throw 'Fremdes MSI-Paket. Abbruch.'
    }
    return $props
}
$current = Get-TestPackage $Msi
if ($PreviousMsi) {
    $prior = Get-TestPackage $PreviousMsi
    if ([version]$prior.ProductVersion -ge [version]$current.ProductVersion) { throw 'Ungültige Upgrade-Reihenfolge.' }
}
$run = [guid]::NewGuid().ToString('N')
$logDir = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot "../.work/independent/install-$run"))
[void][IO.Directory]::CreateDirectory($logDir)
Write-Output "Protokolle $logDir"
function Invoke-WindowsInstaller([string]$Name,[string]$Operation,[string]$Additional='',[int]$Expected=0) {
    $log = Join-Path $logDir "$Name.log"
    $argsMsi = "$Operation /qn /norestart /L*v ""$log"" $Additional"
    $p = Start-Process -FilePath "$env:WINDIR\System32\msiexec.exe" -WindowStyle Hidden -Wait -PassThru -ArgumentList $argsMsi
    Write-Output "$Name / Exit $($p.ExitCode)"
    if ($p.ExitCode -ne $Expected) {
        Get-Content -LiteralPath $log | Select-String 'Return value 3|Fehler |Error [0-9]' -Context 4,1 | Select-Object -First 4
        throw "MSI-Fehler, siehe $log."
    }
}
function Confirm-Installation($Package) {
    if (!(Test-Path -LiteralPath $exe) -or !(Test-Path -LiteralPath $shortcut) -or
        $wi.ProductState($Package.ProductCode) -ne 5 -or $wi.ProductInfo($Package.ProductCode,'VersionString') -ne $Package.ProductVersion) {
        throw "Installation $($Package.ProductVersion) nicht vollständig."
    }
    $link = (New-Object -ComObject WScript.Shell).CreateShortcut($shortcut)
    if ($link.TargetPath -ne $exe) { throw "Falsches Startmenüziel $($link.TargetPath)" }
}
function Confirm-Uninstalled {
    if ((Test-Path -LiteralPath $shortcut) -or (Test-Path -LiteralPath $desktop) -or
        (Test-Path -LiteralPath $exe) -or (@($wi.RelatedProducts($upgrade)).Count -gt 0)) {
        throw 'Unvollständige Deinstallation.'
    }
}
$marker = Join-Path $program "Referenz-$run.pst"
$cleanup = $true
try {
    if ($PreviousMsi) {
        Invoke-WindowsInstaller 'Vorversion' "/i ""$PreviousMsi"""
        Confirm-Installation $prior
    }
    Invoke-WindowsInstaller 'Installation' "/i ""$Msi""" 'ADD_DESKTOP=1'
    Confirm-Installation $current
    if (!(Test-Path -LiteralPath $desktop)) { throw 'Desktopsymbol fehlt.' }
    if ($PreviousMsi) {
        if ($wi.ProductState($prior.ProductCode) -eq 5) { throw 'Alte Version nicht entfernt.' }
        Invoke-WindowsInstaller 'Downgrade' "/i ""$PreviousMsi""" '' 1603
        Confirm-Installation $current
    }
    # Deliberately keep an unrelated, synthetic marker in the install directory.
    [IO.File]::WriteAllText($marker,$run)
    $hash = (Get-FileHash -LiteralPath $marker).Hash
    Invoke-WindowsInstaller 'Wiederholung' "/i ""$Msi""" 'REINSTALL=ALL REINSTALLMODE=amus ADD_DESKTOP=1'
    Confirm-Installation $current
    $app = Start-Process -FilePath $exe -WorkingDirectory $program -PassThru
    try {
        $limit = [DateTime]::UtcNow.AddSeconds(35)
        do {
            Start-Sleep -Milliseconds 250
            $app.Refresh()
        } while (!$app.HasExited -and ($app.MainWindowHandle -eq [IntPtr]::Zero -or !$app.MainWindowTitle) -and [DateTime]::UtcNow -lt $limit)
        if ($app.HasExited -or $app.MainWindowHandle -eq [IntPtr]::Zero -or !$app.Responding -or $app.MainWindowTitle -notlike 'MBOX2PST*') { throw 'Kein ansprechbares Hauptfenster.' }
        Write-Output "Start erfolgreich / $($app.MainWindowTitle) / HWND $($app.MainWindowHandle)"
    } finally {
        if (!$app.HasExited) {
            if (!$app.CloseMainWindow() -or !$app.WaitForExit(20000)) {
                $cleanup = $false
                throw 'Installierte Anwendung konnte nicht regulär beendet werden.'
            }
        }
        if ($app.ExitCode -ne 0) { throw "Programmende mit Exit $($app.ExitCode)." }
    }
    $cli = Join-Path $program 'MBOX2PST.Cli.exe'
    if(Test-Path -LiteralPath $cli) {
        $profileSource = (Resolve-Path (Join-Path $PSScriptRoot '../samples/Profil')).Path
        & $cli convert $profileSource --output $logDir --quiet
        if ($LASTEXITCODE) {throw 'Migration mit installierter CLI fehlgeschlagen.'}
        $testPst = Get-ChildItem -LiteralPath $logDir -Recurse -Filter Archiv_001.pst -File | Select-Object -First 1
        if (!$testPst) {throw 'Beispiel-PST fehlt.'}
        & $cli verify $testPst.DirectoryName --quiet
        if ($LASTEXITCODE) {throw 'Prüfung mit installierter CLI fehlgeschlagen.'}
        $testHash = (Get-FileHash -LiteralPath $testPst.FullName).Hash
    }
    Invoke-WindowsInstaller 'Deinstallation' "/x $($current.ProductCode)"
    Confirm-Uninstalled
    if ((Get-FileHash -LiteralPath $marker).Hash -ne $hash) { throw 'Fremde Datei im Installationsordner verändert.' }
    Invoke-WindowsInstaller 'Neuinstallation' "/i ""$Msi"""
    Confirm-Installation $current
    if (Test-Path -LiteralPath $desktop) { throw 'Ungefragtes Desktopsymbol.' }
    Invoke-WindowsInstaller 'Entfernen' "/x $($current.ProductCode)"
    Confirm-Uninstalled
    if($testPst) {
        if((Get-FileHash -LiteralPath $testPst.FullName).Hash -ne $testHash) {throw 'Ausgabe verändert.'}
        Write-Output "PST unverändert / SHA-256 $testHash"
    }
    if ((Get-FileHash -LiteralPath $marker).Hash -ne $hash) { throw 'Fremde Datei nach Wiederholung verändert.' }
    Write-Output 'Installation, Wiederholung, Startmenü, Desktopoption, Start, Deinstallation und Erhalt der Testdatei bestanden.'
} finally {
    if ($cleanup) {
        foreach ($code in $wi.RelatedProducts($upgrade)) {
            if ($code -eq $current.ProductCode -or ($PreviousMsi -and $code -eq $prior.ProductCode)) {
                Invoke-WindowsInstaller "TestBereinigung-$code" "/x $code"
            }
        }
        if ((Test-Path -LiteralPath $marker) -and [IO.File]::ReadAllText($marker) -ceq $run) { Remove-Item -LiteralPath $marker }
        if ((Test-Path -LiteralPath $program) -and !(Get-ChildItem -LiteralPath $program -Force)) { [IO.Directory]::Delete($program) }
    }
}
