#requires -Version 7.4
[CmdletBinding()]
param([string]$Destination="artifacts/Build-$(Get-Date -Format yyyyMMdd-HHmmss)",[switch]$Offline,[switch]$SkipInstaller)
$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..')).Path
Push-Location $root
try {
    $version=([xml](Get-Content -LiteralPath 'src/Directory.Build.props' -Raw)).Project.PropertyGroup.Version
    $out=[IO.Path]::GetFullPath($Destination,$root)
    if(Test-Path -LiteralPath $out){throw 'Choose a new build directory.'}
    $app=[IO.Directory]::CreateDirectory((Join-Path $out 'Portable')).FullName
    $licenses=[IO.Directory]::CreateDirectory((Join-Path $app 'Licenses')).FullName
    $parameters=@()
    if($Offline){$parameters+='-p:NuGetAudit=false'}
    foreach($project in 'src/Cli','src/Desktop'){
        dotnet restore $project --locked-mode @parameters
        if($LASTEXITCODE){throw "Dependency restore failed for $project."}
        dotnet publish $project -c Release -r win-x64 --self-contained true --no-restore -o $app -p:DebugType=None -p:DebugSymbols=false -p:UseSharedCompilation=false
        if($LASTEXITCODE){throw "Publish failed for $project."}
    }
    Copy-Item -LiteralPath src/Desktop/App.ico -Destination $app
    & ./tools/Documentation.ps1 -Destination $app -Portable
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
    $required+='docs/README.md','docs/guide.md','docs/de/Handbuch.md','docs/README.html','docs/guide.html','docs/de/Handbuch.html','docs/style.css'
    $required+='Licenses/PstBuilder.txt','Licenses/Meziantou.txt','Licenses/MimeKit.txt','SBOM.csv'
    foreach($file in $required){if(!(Test-Path -LiteralPath (Join-Path $app $file) -PathType Leaf)){throw "Missing file $file."}}
    $base="MBOX2PST-$version-win-x64"
    [IO.Compression.ZipFile]::CreateFromDirectory($app,(Join-Path $out "$base-portable.zip"))
    if(!$SkipInstaller){& ./tools/Package.ps1 -InputDir $app -OutputFile (Join-Path $out "$base.msi") -Version $version}
    Get-ChildItem -LiteralPath $out -File | Get-FileHash -Algorithm SHA256 | ForEach-Object {"$($_.Hash)  $([IO.Path]::GetFileName($_.Path))"} | Set-Content (Join-Path $out 'SHA256SUMS.txt') -Encoding ascii
    Write-Output $out
}
finally {Pop-Location}
