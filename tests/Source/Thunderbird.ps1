#requires -Version 7.0
[CmdletBinding()]
param(
    [switch]$InstallMissing,
    [switch]$Open,
    [ValidateSet('en', 'de')][string]$Language = 'en'
)
$ErrorActionPreference = 'Stop'
function Get-TestText([string]$English, [string]$German) {
    if ($Language -eq 'de') { return $German }
    return $English
}
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$sample = Join-Path $root 'samples\Profil'
$area = Join-Path $root '.work\source'
New-Item $area -ItemType Directory -Force | Out-Null
if (Get-Process -Name thunderbird -ErrorAction SilentlyContinue) {
    throw (Get-TestText 'Close Thunderbird before running the isolated test.' 'Bitte Thunderbird vor dem isolierten Test schließen.')
}

function Find-ThunderbirdTestProgram {
    foreach ($base in @($env:ProgramFiles, [Environment]::GetEnvironmentVariable('ProgramFiles(x86)'), "$env:LOCALAPPDATA\Programs")) {
        if (!$base) { continue }
        $target = Join-Path $base 'Mozilla Thunderbird\thunderbird.exe'
        if (Test-Path -LiteralPath $target -PathType Leaf) { return $target }
    }
}

$tb = Find-ThunderbirdTestProgram
if (!$tb -and $InstallMissing) {
    $package = Join-Path $area 'Thunderbird-162.0-x64-de.exe'
    $url = 'https://download-installer.cdn.mozilla.net/pub/thunderbird/releases/162.0/win64/de/Thunderbird%20Setup%20162.0.exe'
    $expected = '41D6FC799622E1B8A2FE307C1B14EE5CEAD0010A41974D9E4EF8E685FE5EE16072082F46BEBC6BE00585E3E1EB325ED999F839F9FF7F293720F8CBB11B09E627'
    if (!(Test-Path -LiteralPath $package)) {
        Invoke-WebRequest -Uri $url -OutFile $package
    }
    $signature = Get-AuthenticodeSignature -LiteralPath $package
    if ($signature.Status -ne 'Valid' -or $signature.SignerCertificate.Subject -notmatch 'CN=Mozilla Corporation,' -or
        (Get-FileHash -LiteralPath $package -Algorithm SHA512).Hash -ne $expected) {
        throw (Get-TestText 'The package signature, publisher or checksum does not match Mozilla.' 'Signatur, Herausgeber oder Paketprüfsumme weicht von Mozilla ab.')
    }
    $install = Start-Process -FilePath $package -ArgumentList '-ms' -PassThru -Wait -WindowStyle Hidden
    if ($install.ExitCode -ne 0) { throw (Get-TestText "Thunderbird installation failed ($($install.ExitCode))" "Fehler bei der Thunderbird-Installation ($($install.ExitCode))") }
    $tb = Find-ThunderbirdTestProgram
}
if (!$tb) { throw (Get-TestText 'Thunderbird was not found in a standard location. To install it for testing, use -InstallMissing.' 'Thunderbird fehlt im Standardpfad. Testinstallation optional über -InstallMissing.') }
$program = Get-Item -LiteralPath $tb
Write-Output "$($program.FullName) | $($program.VersionInfo.ProductVersion)"
if ((Get-FileHash -LiteralPath "$sample\prefs.js").Hash -ne 'B398FF9D4F1D627372F82B93489BD72ADE55E04BCC5CF1B24E7528E1FFC87CD4') {
    throw (Get-TestText 'Profile settings differ from the synthetic test data.' 'Die Profilkonfiguration weicht vom synthetischen Testbestand ab.')
}
$dir = Join-Path $area "Thunderbird-$([Guid]::NewGuid().ToString('N'))"
New-Item -Path $dir -ItemType Directory | Out-Null
$allowed = 'prefs.js','Mail\A\Inbox','Mail\A\Leer','Mail\A\Projekte','Mail\A\Projekte.sbd\München',
    'Mail\A\Projekte.sbd\München.sbd\東京','Mail\B\Inbox','Mail\B\Sent','Mail\B\Archiv'
foreach ($name in $allowed) {
    $target = Join-Path $dir $name
    New-Item -Path (Split-Path -Parent $target) -ItemType Directory -Force | Out-Null
    Copy-Item -LiteralPath (Join-Path $sample $name) -Destination $target
}
@'
user_pref("mail.shell.checkDefaultClient", false);
user_pref("mailnews.start_page.enabled", false);
user_pref("mailnews.start_page.override_url", "");
user_pref("mail.server.server1.userName", "nobody");
user_pref("mail.server.server2.userName", "synthetic");
user_pref("mail.server.server2.login_at_startup", false);
user_pref("mail.server.server2.check_new_mail", false);
user_pref("mail.server.server2.download_on_biff", false);
user_pref("mail.account.account2.identities", "id1");
user_pref("mail.accountmanager.defaultaccount", "account2");
user_pref("mail.identity.id1.fullName", "Test");
user_pref("mail.identity.id1.useremail", "test@example.org");
user_pref("mail.provider.enabled", false);
user_pref("datareporting.healthreport.uploadEnabled", false);
user_pref("mail.startup.enabledMailCheck", false);
user_pref("network.manage-offline-status", false);
user_pref("offline.startup_state", 3);
'@ | Set-Content -LiteralPath "$dir\user.js" -Encoding utf8NoBOM
Write-Output (Get-TestText "Test copy $dir" "Testkopie $dir")
if ($Open) {
    Start-Process -FilePath $tb -ArgumentList '-no-remote','-offline','-profile',('"' + $dir + '"')
}
