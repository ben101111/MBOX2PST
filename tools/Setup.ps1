# Windows PowerShell 5.1 or later. Run inside a fresh Windows 11 x64 VM.
[CmdletBinding()]
param([switch]$Independent)
$ErrorActionPreference='Stop'
if (![Environment]::Is64BitProcess) {throw '64-bit PowerShell required.'}
function Install-BuildTool([string]$Package) {
    if (!(Get-Command winget.exe -ErrorAction SilentlyContinue)) {throw 'Install Windows App Installer from Microsoft Store first.'}
    winget.exe install --exact --id $Package --source winget --silent --accept-source-agreements --accept-package-agreements
    if($LASTEXITCODE -ne 0){throw "Installation failed $Package ($LASTEXITCODE)"}
    $env:Path=[Environment]::GetEnvironmentVariable('Path','Machine')+';'+[Environment]::GetEnvironmentVariable('Path','User')+';'+$env:Path
}
if ($PSVersionTable.PSVersion -lt [version]'7.4') {
    if (!(Get-Command pwsh.exe -ErrorAction SilentlyContinue)) {Install-BuildTool 'Microsoft.PowerShell'}
    $parameters=@()
    if($Independent){$parameters+='-Independent'}
    & pwsh.exe -NoProfile -File $PSCommandPath @parameters
    exit $LASTEXITCODE
}
if (!(Get-Command git.exe -ErrorAction SilentlyContinue)) {Install-BuildTool 'Git.Git'}
if (!(Get-Command dotnet.exe -ErrorAction SilentlyContinue) -or
    !(dotnet.exe --list-sdks | Where-Object {$_ -match '^(10\.0\.\d+) ' -and [version]$Matches[1] -ge [version]'10.0.405'})) {
    Install-BuildTool 'Microsoft.DotNet.SDK.10'
}
Push-Location (Join-Path $PSScriptRoot '..')
try {
    Get-Command makecab.exe,msiexec.exe,git.exe,pwsh.exe,dotnet.exe | Format-Table Name,Version
    dotnet.exe --version
    if ($LASTEXITCODE) {throw 'Check .NET SDK 10 installation and global.json.'}
    foreach($project in 'src/Desktop','src/Cli') {
        dotnet.exe restore $project --locked-mode
        if ($LASTEXITCODE) {throw "Dependency restore failed for $project."}
        dotnet.exe build $project --no-restore -c Release
        if ($LASTEXITCODE) {throw "Build failed for $project."}
    }
    if ($Independent) {& ./tests/Independent/Install-Reader.ps1}
}
finally {Pop-Location}
