#requires -Version 7.4
[CmdletBinding()]
param([string]$Destination="artifacts/Quellcode-$(Get-Date -Format yyyyMMdd-HHmmss).zip")
$ErrorActionPreference='Stop'
Push-Location (Join-Path $PSScriptRoot '..')
try {
    $out=[IO.Path]::GetFullPath($Destination,$PWD.Path)
    if(Test-Path -LiteralPath $out){throw 'Neue Zieldatei angeben.'}
    git diff --quiet HEAD --
    if($LASTEXITCODE){throw 'Erst die Änderungen an versionierten Dateien einchecken.'}
    $list=git -c core.quotepath=false ls-files
    if($LASTEXITCODE -or !$list){throw 'Keine Git-Dateiliste verfügbar.'}
    $revision=git rev-parse HEAD
    if($LASTEXITCODE){throw 'Git-Revision nicht verfügbar.'}
    [IO.Directory]::CreateDirectory((Split-Path $out))|Out-Null
    $archive=[IO.Compression.ZipFile]::Open($out,[IO.Compression.ZipArchiveMode]::Create)
    try {
        foreach($file in $list){
            $src=Get-Item -LiteralPath $file -Force
            if($src.LinkType -or $src.PSIsContainer){throw "Ungültige Quelle $file"}
            [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive,$src.FullName,$file)|Out-Null
        }
        $writer=[IO.StreamWriter]::new($archive.CreateEntry('REVISION.txt').Open())
        try {$writer.WriteLine($revision)} finally {$writer.Dispose()}
    } finally {$archive.Dispose()}
    Get-FileHash -LiteralPath $out -Algorithm SHA256
} finally {Pop-Location}
