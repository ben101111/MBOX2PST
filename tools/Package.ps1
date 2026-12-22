#requires -Version 7.4
# Per-user x64 MSI built only with Windows Installer Automation and MakeCab.
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string]$InputDir,
    [Parameter(Mandatory)] [string]$OutputFile,
    [ValidatePattern('^\d{1,3}\.\d{1,3}\.\d{1,5}$')] [string]$Version =
        ([xml](Get-Content -LiteralPath (Join-Path $PSScriptRoot '../src/Directory.Build.props') -Raw)).Project.PropertyGroup.Version
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
if (!$IsWindows -or ![Environment]::Is64BitProcess) { throw 'Windows x64 and PowerShell 7 x64 are required.' }
$source = (Resolve-Path -LiteralPath $InputDir).ProviderPath.TrimEnd('\')
$target = [IO.Path]::GetFullPath($OutputFile)
if ((Test-Path -LiteralPath $target) -or [IO.Path]::GetExtension($target) -ne '.msi' -or
    $target.StartsWith("$source\", [StringComparison]::OrdinalIgnoreCase)) {
    throw 'Choose a new MSI path outside the publish directory.'
}
foreach ($name in 'MBOX2PST.exe','App.ico') {
    if (!(Test-Path -LiteralPath (Join-Path $source $name) -PathType Leaf)) { throw "Missing file $name." }
}
$parts = [Version]$Version
if ($parts.Major -gt 255 -or $parts.Minor -gt 255 -or $parts.Build -gt 65535) { throw 'The version exceeds Windows Installer limits.' }
$upgradeCode = '{237DFF75-F846-4374-BB7A-BAC590E1F7CF}'
function Get-SetupGuid([string]$Name) {
    $hash = [Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes("$upgradeCode/$Name"))
    [guid]::new([byte[]]$hash[0..15]).ToString('B').ToUpperInvariant()
}
$files = @(Get-ChildItem -LiteralPath $source -Force -File -Recurse | Sort-Object FullName)
if ($files.Count -gt 30000 -or ($files | Measure-Object -Property Length -Sum).Sum -gt 1900MB) {
    throw 'A single compressed MSI supports up to 30,000 files and 1,900 MiB in this build.'
}
[void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($target))
$work = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../.work/independent'))
$stage = Join-Path $work ([guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($stage)
$wi = New-Object -ComObject WindowsInstaller.Installer
$db = $null
function Invoke-SetupQuery([string]$Sql, $Record=$null) {
    $view = $db.OpenView($Sql)
    try {
        if ($null -eq $Record) { $view.Execute() } else { $view.Execute($Record) }
    } catch { throw "MSI-SQL $Sql | $($_.Exception.Message)" }
    finally { $view.Close() }
}
function New-SetupTable([string]$Table, [string]$Columns, [string]$Keys) {
    # Use brackets in the schema below for readability. MSI quotes identifiers with backticks.
    $sql = "CREATE TABLE [$Table] ($Columns PRIMARY KEY $Keys)"
    Invoke-SetupQuery ($sql.Replace('[',[char]96).Replace(']',[char]96))
}
function Add-SetupRow([string]$Table, [string]$Names, [object[]]$Values, [int]$Stream=0) {
    $namesList = $Names.Split(',')
    if ($namesList.Count -ne $Values.Count) { throw "Column count mismatch in $Table." }
    $columns = ($namesList | ForEach-Object { [char]96 + $_ + [char]96 }) -join ','
    $sql = 'INSERT INTO ' + [char]96 + $Table + [char]96 + ' (' + $columns + ') VALUES (' + (('?' * $Values.Count).ToCharArray() -join ',') + ')'
    $row = $wi.CreateRecord($Values.Count)
    for ($i=1; $i -le $Values.Count; $i++) {
        $value = $Values[$i-1]
        if ($null -eq $value) { continue }
        if ($i -eq $Stream) { $row.SetStream($i,[string]$value) }
        elseif ($value -is [int]) { $row.IntegerData($i) = $value }
        else { $row.StringData($i) = [string]$value }
    }
    Invoke-SetupQuery $sql $row
}
function Add-SetupComponent([string]$Id,[string]$Dir,[string]$Path,[string]$Condition='') {
    $key = "Key$Id"
    Add-SetupRow Component 'Component,ComponentId,Directory_,Attributes,Condition,KeyPath' @($Id,(Get-SetupGuid $Path),$Dir,260,$Condition,$key)
    Add-SetupRow FeatureComponents 'Feature_,Component_' @('Application',$Id)
    Add-SetupRow Registry 'Registry,Root,Key,Name,Value,Component_' @($key,1,'Software\MBOX2PST\Install',$Id,$Version,$Id)
}

try {
    $package = Join-Path $stage 'package.msi'
    $db = $wi.OpenDatabase($package,3)
    $info = $db.SummaryInformation(20)
    $info.Property(1) = 1252
    $info.Property(2) = 'Installation package'
    $info.Property(3) = 'MBOX2PST'
    $info.Property(4) = 'MBOX2PST'
    $info.Property(7) = 'x64;1033'
    $info.Property(9) = [guid]::NewGuid().ToString('B').ToUpperInvariant()
    $info.Property(14) = 500
    $info.Property(15) = 10
    $info.Property(18) = 'MBOX2PST Package'
    $info.Persist()
    $info = $null

    New-SetupTable Property '[Property] CHAR(72) NOT NULL, [Value] CHAR(0) NOT NULL LOCALIZABLE' '[Property]'
    New-SetupTable Directory '[Directory] CHAR(72) NOT NULL, [Directory_Parent] CHAR(72), [DefaultDir] CHAR(255) NOT NULL LOCALIZABLE' '[Directory]'
    New-SetupTable Component '[Component] CHAR(72) NOT NULL, [ComponentId] CHAR(38), [Directory_] CHAR(72) NOT NULL, [Attributes] SHORT NOT NULL, [Condition] CHAR(255), [KeyPath] CHAR(72)' '[Component]'
    New-SetupTable Feature '[Feature] CHAR(38) NOT NULL, [Feature_Parent] CHAR(38), [Title] CHAR(64) LOCALIZABLE, [Description] CHAR(255) LOCALIZABLE, [Display] SHORT, [Level] SHORT NOT NULL, [Directory_] CHAR(72), [Attributes] SHORT NOT NULL' '[Feature]'
    New-SetupTable FeatureComponents '[Feature_] CHAR(38) NOT NULL, [Component_] CHAR(72) NOT NULL' '[Feature_],[Component_]'
    New-SetupTable File '[File] CHAR(72) NOT NULL, [Component_] CHAR(72) NOT NULL, [FileName] CHAR(255) NOT NULL LOCALIZABLE, [FileSize] LONG NOT NULL, [Version] CHAR(72), [Language] CHAR(20), [Attributes] SHORT, [Sequence] SHORT NOT NULL' '[File]'
    New-SetupTable Media '[DiskId] SHORT NOT NULL, [LastSequence] SHORT NOT NULL, [DiskPrompt] CHAR(64) LOCALIZABLE, [Cabinet] CHAR(255), [VolumeLabel] CHAR(32), [Source] CHAR(72)' '[DiskId]'
    New-SetupTable Registry '[Registry] CHAR(72) NOT NULL, [Root] SHORT NOT NULL, [Key] CHAR(255) NOT NULL LOCALIZABLE, [Name] CHAR(255) LOCALIZABLE, [Value] CHAR(0) LOCALIZABLE, [Component_] CHAR(72) NOT NULL' '[Registry]'
    New-SetupTable Shortcut '[Shortcut] CHAR(72) NOT NULL, [Directory_] CHAR(72) NOT NULL, [Name] CHAR(128) NOT NULL LOCALIZABLE, [Component_] CHAR(72) NOT NULL, [Target] CHAR(72) NOT NULL, [Arguments] CHAR(255), [Description] CHAR(255) LOCALIZABLE, [Hotkey] SHORT, [Icon_] CHAR(72), [IconIndex] SHORT, [ShowCmd] SHORT, [WkDir] CHAR(72)' '[Shortcut]'
    New-SetupTable Icon '[Name] CHAR(72) NOT NULL, [Data] OBJECT NOT NULL' '[Name]'
    New-SetupTable Upgrade '[UpgradeCode] CHAR(38) NOT NULL, [VersionMin] CHAR(20), [VersionMax] CHAR(20), [Language] CHAR(255), [Attributes] LONG NOT NULL, [Remove] CHAR(255), [ActionProperty] CHAR(72) NOT NULL' '[UpgradeCode],[VersionMin],[VersionMax],[Language],[Attributes]'
    New-SetupTable LaunchCondition '[Condition] CHAR(255) NOT NULL, [Description] CHAR(255) NOT NULL LOCALIZABLE' '[Condition]'
    foreach ($table in 'InstallExecuteSequence','InstallUISequence') {
        New-SetupTable $table '[Action] CHAR(72) NOT NULL, [Condition] CHAR(255), [Sequence] SHORT' '[Action]'
    }

    $properties = [ordered]@{
        ProductCode=Get-SetupGuid "product/$Version"
        UpgradeCode=$upgradeCode
        ProductVersion=$Version
        ProductLanguage='1033'
        Manufacturer='MBOX2PST'
        ProductName='MBOX2PST'
        INSTALLLEVEL='1'
        ARPPRODUCTICON='MBOX2PST.ico'
        ARPNOMODIFY='1'
        SecureCustomProperties='EARLIER;NEWER;ADD_DESKTOP'
    }
    foreach ($p in $properties.GetEnumerator()) { Add-SetupRow Property 'Property,Value' @($p.Key,$p.Value) }
    # Leave Language unrestricted so previous German MSI releases are also detected.
    Add-SetupRow Upgrade 'UpgradeCode,VersionMax,Attributes,ActionProperty' @($upgradeCode,$Version,0,'EARLIER')
    Add-SetupRow Upgrade 'UpgradeCode,VersionMin,Attributes,ActionProperty' @($upgradeCode,$Version,2,'NEWER')
    Add-SetupRow LaunchCondition 'Condition,Description' @('Installed OR NOT NEWER','A newer version of MBOX2PST is already installed.')
    Add-SetupRow LaunchCondition 'Condition,Description' @('Installed OR (VersionNT64 AND NOT ALLUSERS)','Install MBOX2PST for the current user on 64-bit Windows.')
    Add-SetupRow Feature 'Feature,Title,Display,Level,Attributes' @('Application','MBOX2PST',1,1,0)
    Add-SetupRow Directory 'Directory,DefaultDir' @('TARGETDIR','SourceDir')
    foreach ($folder in 'LocalAppDataFolder','ProgramMenuFolder','DesktopFolder') {
        Add-SetupRow Directory 'Directory,Directory_Parent,DefaultDir' @($folder,'TARGETDIR','.')
    }
    Add-SetupRow Directory 'Directory,Directory_Parent,DefaultDir' @('LocalPrograms','LocalAppDataFolder','Programs')
    Add-SetupRow Directory 'Directory,Directory_Parent,DefaultDir' @('ApplicationFolder','LocalPrograms','MBOX2PST')
    Add-SetupRow Icon 'Name,Data' @('MBOX2PST.ico',(Join-Path $source 'App.ico')) 2

    $stream = [Collections.Generic.List[string]]::new()
    foreach ($line in '.OPTION EXPLICIT','.Set CabinetNameTemplate=data.cab','.Set DiskDirectoryTemplate=.','.Set CompressionType=MSZIP','.Set Cabinet=on','.Set Compress=on','.Set MaxDiskSize=0','.Set MaxCabinetSize=0','.Set FolderSizeThreshold=0') { $stream.Add($line) }
    $directories = @{''='ApplicationFolder'}
    $seq = 0
    $exeId = $null
    foreach ($file in $files) {
        $seq++
        $fileId = "F$seq"
        $comp = "C$seq"
        $relative = [IO.Path]::GetRelativePath($source,$file.FullName)
        if ($relative -cmatch '[^\x20-\x7e]') { throw "The MSI generator requires ASCII file names. Rename $relative." }
        if ($relative -eq 'MBOX2PST.exe') { $exeId = $fileId }
        $dir = ''
        foreach ($segment in [IO.Path]::GetDirectoryName($relative).Split('\',[StringSplitOptions]::RemoveEmptyEntries)) {
            $parent = $directories[$dir]
            $dir = [IO.Path]::Combine($dir,$segment)
            if (!$directories.ContainsKey($dir)) {
                $id = 'D' + $directories.Count
                Add-SetupRow Directory 'Directory,Directory_Parent,DefaultDir' @($id,$parent,"$id|$segment")
                $directories[$dir] = $id
            }
        }
        Add-SetupComponent $comp $directories[$dir] "file/$relative"
        Add-SetupRow File 'File,Component_,FileName,FileSize,Attributes,Sequence' @($fileId,$comp,"$fileId.bin|$($file.Name)",[int]$file.Length,512,$seq)
        [IO.File]::Copy($file.FullName,(Join-Path $stage $fileId))
        $stream.Add($fileId)
    }
    if (!$exeId) { throw 'The package is missing MBOX2PST.exe.' }
    foreach ($link in 'ProgramMenuFolder','DesktopFolder') {
        $condition = if ($link -eq 'DesktopFolder') { 'ADD_DESKTOP = "1"' } else { '' }
        Add-SetupComponent "Link$link" 'ApplicationFolder' "link/$link" $condition
        Add-SetupRow Shortcut 'Shortcut,Directory_,Name,Component_,Target,Description,Icon_,IconIndex,ShowCmd,WkDir' @("Start$link",$link,'MBOX2PST',"Link$link","[#$exeId]",'MBOX2PST','MBOX2PST.ico',0,1,'ApplicationFolder')
    }
    [IO.File]::WriteAllLines((Join-Path $stage 'files.ddf'),$stream,[Text.Encoding]::ASCII)
    Push-Location -LiteralPath $stage
    try {
        $log = & "$env:WINDIR\System32\makecab.exe" /F files.ddf
        if ($LASTEXITCODE -ne 0) { throw ($log -join ' ') }
    } finally { Pop-Location }
    Add-SetupRow Media 'DiskId,LastSequence,Cabinet' @(1,$seq,'#data.cab')
    Add-SetupRow _Streams 'Name,Data' @('data.cab',(Join-Path $stage 'data.cab')) 2

    $sequence = [ordered]@{
        FindRelatedProducts=50; LaunchConditions=100; ValidateProductID=700; CostInitialize=800
        FileCost=900; CostFinalize=1000; InstallValidate=1400; InstallInitialize=1500
        RemoveExistingProducts=1550; ProcessComponents=1600; UnpublishFeatures=1800
        RemoveRegistryValues=2600; RemoveShortcuts=3200; RemoveFiles=3500; RemoveFolders=3600
        CreateFolders=3700; InstallFiles=4000; CreateShortcuts=4500; WriteRegistryValues=5000
        RegisterUser=6000; RegisterProduct=6100; PublishFeatures=6300; PublishProduct=6400
        InstallFinalize=6600
    }
    foreach ($action in $sequence.GetEnumerator()) {
        Add-SetupRow InstallExecuteSequence 'Action,Sequence' @($action.Key,$action.Value)
        if ($action.Value -le 1000) { Add-SetupRow InstallUISequence 'Action,Sequence' @($action.Key,$action.Value) }
    }
    Add-SetupRow InstallUISequence 'Action,Sequence' @('ExecuteAction',1300)
    $db.Commit()
    [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($db)
    $db = $null
    [GC]::Collect()
    [GC]::WaitForPendingFinalizers()
    [IO.File]::Move($package,$target)
    Get-FileHash -LiteralPath $target -Algorithm SHA256
} finally {
    if ($null -ne $db) { [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($db) }
    [GC]::Collect()
    [GC]::WaitForPendingFinalizers()
    $resolved = (Resolve-Path -LiteralPath $stage).ProviderPath
    if ([IO.Path]::GetDirectoryName($resolved) -eq $work -and [IO.Path]::GetFileName($resolved) -match '^[0-9a-f]{32}$') {
        Remove-Item -LiteralPath $resolved -Force -Recurse
    }
}
