#requires -Version 7.4
[CmdletBinding()]
param([string]$Destination="artifacts/Source-$(Get-Date -Format yyyyMMdd-HHmmss).zip")
$ErrorActionPreference='Stop'
Push-Location (Join-Path $PSScriptRoot '..')
try {
    $out=[IO.Path]::GetFullPath($Destination,$PWD.Path)
    if(Test-Path -LiteralPath $out){throw 'Choose a new output file.'}
    git diff --quiet HEAD --
    if($LASTEXITCODE){throw 'Commit changes to tracked files before creating the source archive.'}
    $list=git -c core.quotepath=false ls-files
    if($LASTEXITCODE -or !$list){throw 'Git did not return a list of files.'}
    $revision=git rev-parse HEAD
    if($LASTEXITCODE){throw 'Could not identify the Git revision.'}
    [IO.Directory]::CreateDirectory((Split-Path $out))|Out-Null
    $archive=[IO.Compression.ZipFile]::Open($out,[IO.Compression.ZipArchiveMode]::Create)
    try {
        foreach($file in $list){
            $src=Get-Item -LiteralPath $file -Force
            if($src.LinkType -or $src.PSIsContainer){throw "Invalid source file $file."}
            [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive,$src.FullName,$file)|Out-Null
        }
        $writer=[IO.StreamWriter]::new($archive.CreateEntry('REVISION.txt').Open())
        try {$writer.WriteLine($revision)} finally {$writer.Dispose()}
    } finally {$archive.Dispose()}
    Get-FileHash -LiteralPath $out -Algorithm SHA256
} finally {Pop-Location}
