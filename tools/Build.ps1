#requires -Version 7.4
[CmdletBinding()]
param([string]$Destination="artifacts/Build-$(Get-Date -Format yyyyMMdd-HHmmss)",[switch]$Offline,[switch]$SkipInstaller)
$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..')).Path
Push-Location $root
try {
    $out=[IO.Path]::GetFullPath($Destination,$root)
    if(Test-Path -LiteralPath $out){throw 'Neues Ausgabeverzeichnis angeben.'}
    $app=[IO.Directory]::CreateDirectory((Join-Path $out 'Portable')).FullName
    $licenses=[IO.Directory]::CreateDirectory((Join-Path $app 'Lizenzen')).FullName
    $parameters=@()
    if($Offline){$parameters+='-p:NuGetAudit=false'}
    foreach($project in 'src/Cli','src/Desktop'){
        dotnet restore $project --locked-mode @parameters
        if($LASTEXITCODE){throw "Restore $project"}
        dotnet publish $project -c Release -r win-x64 --self-contained true --no-restore -o $app -p:DebugType=None -p:DebugSymbols=false -p:UseSharedCompilation=false
        if($LASTEXITCODE){throw "Publish $project"}
    }
    Copy-Item -LiteralPath src/Desktop/App.ico -Destination $app
    foreach($guide in 'Handbuch.md','CLI.md','Outlook.md','Purview.md','Installer.md'){
        Copy-Item -LiteralPath (Join-Path 'docs' $guide) -Destination $app
    }
    Copy-Item docs/Lizenzen/*.txt -Destination $licenses
    $nuget=(Get-Content src/Desktop/obj/project.assets.json -Raw | ConvertFrom-Json -AsHashtable).packageFolders.Keys | Select-Object -First 1
    $inventory=foreach($name in 'MBOX2PST','MBOX2PST.Cli'){
        $deps=Get-Content -LiteralPath (Join-Path $app "$name.deps.json") -Raw | ConvertFrom-Json -AsHashtable
        foreach($key in $deps.libraries.Keys){
            $entry=$deps.libraries[$key]
            [pscustomobject]@{Component=$key;Type=$entry.type;Hash=$entry.sha512;Application=$name}
            if($entry.type -ne 'package' -and $key -notmatch '^runtimepack\.') {continue}
            $package=$key.ToLowerInvariant() -replace '^runtimepack\.',''
            $base=Join-Path $nuget $package
            foreach($file in 'LICENSE','LICENSE.TXT','THIRD-PARTY-NOTICES.TXT') {
                $source=Join-Path $base $file
                if(Test-Path -LiteralPath $source -PathType Leaf){
                    $target=($package -replace '/','-')+'-'+$file
                    if($file -eq 'LICENSE'){$target+='.txt'}
                    Copy-Item -LiteralPath $source -Destination (Join-Path $licenses $target)
                }
            }
        }
    }
    $inventory | Export-Csv (Join-Path $app 'SBOM.csv') -Encoding utf8
    $required='MBOX2PST.exe','MBOX2PST.Cli.exe','coreclr.dll','PresentationFramework.dll','Core.dll','PstBuilder.dll','Meziantou.Framework.Email.dll','MimeKit.Core.dll','System.Security.Cryptography.ProtectedData.dll'
    foreach($file in $required){if(!(Test-Path (Join-Path $app $file))){throw "Datei fehlt $file"}}
    $base='MBOX2PST-0.8.0-win-x64'
    [IO.Compression.ZipFile]::CreateFromDirectory($app,(Join-Path $out "$base-portable.zip"))
    if(!$SkipInstaller){& ./tools/Package.ps1 -InputDir $app -OutputFile (Join-Path $out "$base.msi")}
    Get-ChildItem -LiteralPath $out -File | Get-FileHash -Algorithm SHA256 | ForEach-Object {"$($_.Hash)  $([IO.Path]::GetFileName($_.Path))"} | Set-Content (Join-Path $out 'SHA256SUMS.txt') -Encoding ascii
    Write-Output $out
}
finally {Pop-Location}
