#requires -Version 7.4
# Optional, nur Entwicklung und QS. Download aus offiziellen Paketquellen.
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../.work/independent'))
[void][IO.Directory]::CreateDirectory($root)
$bin = Join-Path $root 'pypff-20261030'
function Expand-Checked([string]$url, [string]$sha256) {
    $package = Join-Path $root ([IO.Path]::GetFileName($url))
    if (!(Test-Path -LiteralPath $package)) {
        Invoke-WebRequest -Uri $url -OutFile $package
    }
    if ((Get-FileHash -LiteralPath $package -Algorithm SHA256).Hash -ne $sha256) {
        throw "SHA-256 stimmt nicht mit Herstellerangabe überein. $package"
    }
    [IO.Compression.ZipFile]::ExtractToDirectory($package, $bin, $true)
}
Expand-Checked 'https://www.python.org/ftp/python/3.14.11/python-3.14.11-embed-amd64.zip' '52b9775fe08eb7344068fb2ea161482cd78fdccbbe921603271cd60aaaec5964'
Expand-Checked 'https://files.pythonhosted.org/packages/58/9b/48e6072fdf7376f806a7e07beac43647d4058e99fda20accac7926e9d332/libpff_python-20261030-cp314-cp314-win_amd64.whl' 'baed9dff6496a740514374dea727f14174e30d2605b4e6c7a2fbdf43332ef4d1'
& (Join-Path $bin 'python.exe') -I -c 'import pypff,sys; print(sys.version); print(pypff.get_version()); assert pypff.get_version() == "20261030"'
if ($LASTEXITCODE) { throw "PST-Leser konnte nicht geladen werden." }
