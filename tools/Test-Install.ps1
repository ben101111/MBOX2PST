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
    throw 'Existing installation, process or target found. The test did not start.'
}
function Get-TestPackage([string]$Path) {
    $db = $wi.OpenDatabase($Path,0)
    $v = $db.OpenView('SELECT * FROM Property')
    [void]$v.Execute()
    $props = @{}
    while ($null -ne ($row = $v.Fetch())) { $props[$row.StringData(1)] = $row.StringData(2) }
    [void]$v.Close()
    if ($props['ProductName'] -cne 'MBOX2PST' -or $props['UpgradeCode'] -ne $upgrade) {
        throw 'Unexpected MSI package. Test stopped.'
    }
    return $props
}
$current = Get-TestPackage $Msi
if ($current.ProductLanguage -ne '1033') { throw 'Expected an English Windows Installer package.' }
if ($PreviousMsi) {
    $prior = Get-TestPackage $PreviousMsi
    if ([version]$prior.ProductVersion -ge [version]$current.ProductVersion) { throw 'The previous MSI must have a lower version.' }
}
$run = [guid]::NewGuid().ToString('N')
$logDir = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot "../.work/independent/install-$run"))
[void][IO.Directory]::CreateDirectory($logDir)
Write-Output "Log directory $logDir"
function Invoke-WindowsInstaller([string]$Name,[string]$Operation,[string]$Additional='',[int]$Expected=0) {
    $log = Join-Path $logDir "$Name.log"
    $argsMsi = "$Operation /qn /norestart /L*v ""$log"" $Additional"
    $p = Start-Process -FilePath "$env:WINDIR\System32\msiexec.exe" -WindowStyle Hidden -Wait -PassThru -ArgumentList $argsMsi
    Write-Output "$Name / Exit $($p.ExitCode)"
    if ($p.ExitCode -ne $Expected) {
        Get-Content -LiteralPath $log | Select-String 'Return value 3|Fehler |Error [0-9]' -Context 4,1 | Select-Object -First 4
        throw "Windows Installer failed. See $log."
    }
}
function Confirm-Installation($Package) {
    if (!(Test-Path -LiteralPath $exe) -or !(Test-Path -LiteralPath $shortcut) -or
        $wi.ProductState($Package.ProductCode) -ne 5 -or $wi.ProductInfo($Package.ProductCode,'VersionString') -ne $Package.ProductVersion) {
        throw "Version $($Package.ProductVersion) was not installed completely."
    }
    $link = (New-Object -ComObject WScript.Shell).CreateShortcut($shortcut)
    if ($link.TargetPath -ne $exe) { throw "Unexpected Start menu shortcut target $($link.TargetPath)" }
}
function Confirm-Uninstalled {
    if ((Test-Path -LiteralPath $shortcut) -or (Test-Path -LiteralPath $desktop) -or
        (Test-Path -LiteralPath $exe) -or (@($wi.RelatedProducts($upgrade)).Count -gt 0)) {
        throw 'Uninstall was incomplete.'
    }
}
$marker = Join-Path $program "Reference-$run.pst"
$cleanup = $true
try {
    if ($PreviousMsi) {
        Invoke-WindowsInstaller 'PreviousVersion' "/i ""$PreviousMsi"""
        Confirm-Installation $prior
    }
    Invoke-WindowsInstaller 'Installation' "/i ""$Msi""" 'ADD_DESKTOP=1'
    Confirm-Installation $current
    foreach($item in 'docs/README.md','docs/guide.md','docs/de/Handbuch.md','docs/README.html','docs/guide.html','docs/de/Handbuch.html','docs/style.css','Licenses/PstBuilder.txt','SBOM.csv','MBOX2PST.Cli.exe') {
        if (!(Test-Path -LiteralPath (Join-Path $program $item) -PathType Leaf)) { throw "Missing installed file $item." }
    }
    if (!(Test-Path -LiteralPath $desktop)) { throw 'Missing desktop shortcut.' }
    if ($PreviousMsi) {
        if ($wi.ProductState($prior.ProductCode) -eq 5) { throw 'The previous version is still installed.' }
        Invoke-WindowsInstaller 'Downgrade' "/i ""$PreviousMsi""" '' 1603
        Confirm-Installation $current
    }
    # Deliberately keep an unrelated, synthetic marker in the install directory.
    [IO.File]::WriteAllText($marker,$run)
    $hash = (Get-FileHash -LiteralPath $marker).Hash
    Invoke-WindowsInstaller 'Reinstall' "/i ""$Msi""" 'REINSTALL=ALL REINSTALLMODE=amus ADD_DESKTOP=1'
    Confirm-Installation $current
    $app = Start-Process -FilePath $exe -WorkingDirectory $program -PassThru
    try {
        $limit = [DateTime]::UtcNow.AddSeconds(35)
        do {
            Start-Sleep -Milliseconds 250
            $app.Refresh()
        } while (!$app.HasExited -and ($app.MainWindowHandle -eq [IntPtr]::Zero -or !$app.MainWindowTitle) -and [DateTime]::UtcNow -lt $limit)
        if ($app.HasExited -or $app.MainWindowHandle -eq [IntPtr]::Zero -or !$app.Responding -or $app.MainWindowTitle -notlike 'MBOX2PST*') { throw 'The application did not show a responsive main window.' }
        Write-Output "Application started / $($app.MainWindowTitle) / HWND $($app.MainWindowHandle)"
    } finally {
        if (!$app.HasExited) {
            if (!$app.CloseMainWindow() -or !$app.WaitForExit(20000)) {
                $cleanup = $false
                throw 'The installed application did not close normally.'
            }
        }
        if ($app.ExitCode -ne 0) { throw "Application exited with code $($app.ExitCode)." }
    }
    $cli = Join-Path $program 'MBOX2PST.Cli.exe'
    $profileSource = (Resolve-Path (Join-Path $PSScriptRoot '../samples/Profil')).Path
    $sample = & $cli convert $profileSource --output $logDir --json --quiet | ConvertFrom-Json
    if ($LASTEXITCODE -or $sample.Converted -ne 14 -or $sample.Excluded -ne 0 -or $sample.Failed -ne 0) {
        throw 'Conversion with the installed CLI failed or returned unexpected counts.'
    }
    $testPsts = @(Get-ChildItem -LiteralPath $logDir -Recurse -Filter '*.pst' -File)
    if ($testPsts.Count -ne 1) {throw 'Expected one sample PST.'}
    $testPst = $testPsts[0]
    if (!(Test-Path -LiteralPath (Join-Path $testPst.DirectoryName 'Report.html') -PathType Leaf)) { throw 'Expected an English report by default.' }
    & $cli verify $testPst.DirectoryName --quiet
    if ($LASTEXITCODE) {throw 'Verification with the installed CLI failed.'}
    $testHash = (Get-FileHash -LiteralPath $testPst.FullName).Hash
    Invoke-WindowsInstaller 'Uninstall' "/x $($current.ProductCode)"
    Confirm-Uninstalled
    if ((Get-FileHash -LiteralPath $marker).Hash -ne $hash) { throw 'Uninstall changed an unrelated file in the installation directory.' }
    Invoke-WindowsInstaller 'FreshInstall' "/i ""$Msi"""
    Confirm-Installation $current
    if (Test-Path -LiteralPath $desktop) { throw 'Unexpected desktop shortcut.' }
    Invoke-WindowsInstaller 'Remove' "/x $($current.ProductCode)"
    Confirm-Uninstalled
    if((Get-FileHash -LiteralPath $testPst.FullName).Hash -ne $testHash) {throw 'Uninstall changed the sample conversion output.'}
    Write-Output "PST unchanged / SHA-256 $testHash"
    if ((Get-FileHash -LiteralPath $marker).Hash -ne $hash) { throw 'The second uninstall changed an unrelated file.' }
    Write-Output 'Installation, reinstallation, Start menu, desktop shortcut, launch, uninstall and test file preservation checks passed.'
} finally {
    if ($cleanup) {
        foreach ($code in $wi.RelatedProducts($upgrade)) {
            if ($code -eq $current.ProductCode -or ($PreviousMsi -and $code -eq $prior.ProductCode)) {
                Invoke-WindowsInstaller "TestCleanup-$code" "/x $code"
            }
        }
        if ((Test-Path -LiteralPath $marker) -and [IO.File]::ReadAllText($marker) -ceq $run) { Remove-Item -LiteralPath $marker }
        if ((Test-Path -LiteralPath $program) -and !(Get-ChildItem -LiteralPath $program -Force)) { [IO.Directory]::Delete($program) }
    }
}
