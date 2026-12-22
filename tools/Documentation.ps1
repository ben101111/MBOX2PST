#requires -Version 7.4
[CmdletBinding()]
param([string]$Destination="Release",[switch]$Portable)
$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$out=(Resolve-Path -LiteralPath $Destination).Path
$version=([xml](Get-Content -LiteralPath (Join-Path $root 'src/Directory.Build.props') -Raw)).Project.PropertyGroup.Version
$docs=Join-Path $out ($Portable ? 'docs' : 'Documentation')
$de=Join-Path $docs 'de'
$licenses=Join-Path ($Portable ? $out : $docs) 'Licenses'
$evidence=Join-Path $out 'Evidence'
if(Test-Path -LiteralPath $docs){throw 'Documentation already exists in this location.'}

function Get-RelativeLink([string]$From,[string]$To) {
    [IO.Path]::GetRelativePath($From,$To).Replace('\','/')
}

# The desktop build ships the guides alone. A full handoff adds the example and test evidence.
if(!$Portable){
    foreach($path in $evidence,(Join-Path $out 'Start.html'),(Join-Path $out 'Start.de.html')){
        if(Test-Path -LiteralPath $path){throw "Destination already exists. Choose a new location for $path."}
    }
    $example=Join-Path $out 'Example'
    $reports=@(Get-ChildItem -LiteralPath (Join-Path $example 'Output') -Recurse -Filter 'Report.html' -File)
    if($reports.Count -ne 1){throw 'Expected one verified English sample report in Example/Output.'}
    $report=Get-RelativeLink $out $reports[0].FullName
    $sample=(Test-Path -LiteralPath (Join-Path $example 'Profile')) ? 'Profile' : 'Profil'
    $expected=(Test-Path -LiteralPath (Join-Path $example 'Expected.json')) ? 'Expected.json' : 'Soll.json'
    foreach($part in $sample,$expected){
        if(!(Test-Path -LiteralPath (Join-Path $example $part))){throw "Missing sample data in Example/$part."}
    }
    [IO.Directory]::CreateDirectory($evidence)|Out-Null
    foreach($folder in 'Screenshots','Tests'){
        Copy-Item -LiteralPath (Join-Path $root "artifacts/$folder") -Destination $evidence -Recurse
    }
}
[IO.Directory]::CreateDirectory($de)|Out-Null
[IO.Directory]::CreateDirectory($licenses)|Out-Null
Copy-Item -Path (Join-Path $root 'docs/Lizenzen/*.txt') -Destination $licenses
Copy-Item -LiteralPath (Join-Path $root 'docs/Quellen'),(Join-Path $root 'docs/PoC-Pruefung.json') -Destination $de -Recurse

# Resolve original repository links once for both the Markdown and HTML editions.
# Leave source-only references as text instead of pointing inside a nonexistent checkout.
function Get-GuideLink([string]$Uri,[string]$SourceDir,[string]$TargetDir){
    $path,$anchor=$Uri.Split('#',2)
    if(!$path -or $path -match '^\w+:'){return $Uri}
    $original=Get-RelativeLink $root ([IO.Path]::GetFullPath($path,$SourceDir))
    $target=switch -Regex ($original) {
        '^docs/en/(.+)$'               {Join-Path $docs $Matches[1];break}
        '^docs/Lizenzen/(.+)$'         {Join-Path $licenses $Matches[1];break}
        '^docs/(.+)$'                  {Join-Path $de $Matches[1];break}
        '^README\.md$'                 {Join-Path $docs 'guide.md';break}
        '^README\.de\.md$'             {Join-Path $de 'Handbuch.md';break}
        '^artifacts/(Tests|Screenshots)(/.*)?$' {
            if(!$Portable){Join-Path $evidence ($Matches[1]+$Matches[2])}
            break
        }
        '^samples(/.*)?$' {
            if(!$Portable){
                $suffix=$Matches[1] -replace '^/Profil(?=/|$)',"/$sample" -replace '^/Soll\.json$',"/$expected"
                $example+$suffix
            }
            break
        }
    }
    if(!$target -or !(Test-Path -LiteralPath $target)){return}
    $relative=Get-RelativeLink $TargetDir $target
    if($anchor){$relative+='#'+$anchor}
    return $relative
}
$guides=@(Get-ChildItem -LiteralPath (Join-Path $root 'docs/en') -File -Filter '*.md') +
        @(Get-ChildItem -LiteralPath (Join-Path $root 'docs') -File -Filter '*.md')
foreach($guide in $guides){
    $folder=$guide.Directory.Name -eq 'en' ? $docs : $de
    Copy-Item -LiteralPath $guide.FullName -Destination $folder
}
$css=@'
*{box-sizing:border-box}body{margin:0;color:#172e42;background:#f2f5f9;font:17px/1.6 "Segoe UI",sans-serif}header{background:#122c42;color:white}header div,main{max-width:1220px;margin:auto;padding:20px 4vw}header div{display:flex;flex-wrap:wrap;gap:12px 26px;align-items:center}header a{color:#e2f1ff;text-decoration:none;font-size:15px}header b{margin-right:auto;letter-spacing:.03em}a{color:#005a91;text-underline-offset:3px}a:hover{text-decoration:underline}main{padding-top:36px;padding-bottom:80px}h1,h2,h3{line-height:1.2;letter-spacing:-.025em}h1{font-size:clamp(29px,4vw,47px);max-width:1000px}h2{font-size:25px;margin-top:1.8em}p,li{max-width:88ch}li{margin:8px 0}article,.card{background:white;border:1px solid #d5e0e9;border-radius:14px;padding:clamp(16px,3vw,42px);overflow-wrap:anywhere}article>:first-child{margin-top:0}table{border-collapse:collapse;font-size:14px;width:100%;margin:1em 0;display:block;overflow:auto}td,th{padding:10px 12px;text-align:left;border:1px solid #d7e1eb;vertical-align:top;min-width:88px}th{background:#e5edf6}tr:nth-child(even){background:#f5f9fc}code{font: .89em/1.6 Consolas,monospace;color:#244459}pre{padding:18px;background:#eff4f7;white-space:pre-wrap;overflow-wrap:anywhere}img{width:100%;height:auto;border-radius:9px;border:1px solid #d7e1eb}.cols{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(280px,100%),1fr));gap:16px;margin-top:20px}.card{padding:25px}.card h2{margin:0 0 17px;font-size:21px}.card a{display:block;margin:10px 0}.notice{border-left:4px solid #bf7515;background:#fff5e3;padding:16px 20px;margin:20px 0}.small{color:#436175;font-size:15px}.lead{color:#137267;font-weight:650;font-size:14px;letter-spacing:.07em;text-transform:uppercase}.hero{display:grid;grid-template-columns:1fr 1fr;gap:28px;align-items:center}@media(max-width:800px){.hero{grid-template-columns:1fr}td,th{min-width:130px}}@media print{header{display:none}body{background:white;font-size:10pt}main,article{padding:0;border:none}table{display:table;font-size:8pt;table-layout:fixed}td,th{padding:4px;min-width:0}tr{break-inside:avoid}h2,h3{break-after:avoid}.cols{display:block}a{color:inherit}}
'@
Set-Content -LiteralPath (Join-Path $docs 'style.css') -Value $css -Encoding utf8NoBOM
function Write-Guide([string]$Path,[string]$Title,[string]$Body,[bool]$German){
    $folder=Split-Path -LiteralPath $Path
    $nav=(Get-RelativeLink $folder $docs)+'/'
    $lang=$German ? 'de' : 'en'
    $startFile=$German ? 'Start.de.html' : 'Start.html'
    $links=''
    if(!$Portable){
        $start=Get-RelativeLink $folder (Join-Path $out $startFile)
        $label=$German ? 'Start' : 'Home'
        $links="<a href='$start'>$label</a>"
    }
    $links+=if($German){
        "<a href='$($nav)de/Handbuch.html'>Handbuch</a><a href='$($nav)de/Freigabe.html'>Freigabe</a><a href='$($nav)de/Testmatrix.html'>Testmatrix</a><a lang='en' href='$($nav)README.html'>English</a>"
    }else{
        "<a href='$($nav)README.html'>Documentation</a><a href='$($nav)guide.html'>User guide</a><a href='$($nav)release.html'>Release notes</a><a lang='de' href='$($nav)de/Handbuch.html'>Deutsch</a>"
    }
    $page=@"
<!doctype html><html lang="$lang"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>$([Net.WebUtility]::HtmlEncode($Title)) · MBOX2PST $version</title><link rel="stylesheet" href="$($nav)style.css"></head>
<body><header><div><b>MBOX2PST &nbsp; / &nbsp; $version</b>$links</div></header>
<main>$Body</main></body></html>
"@
    Set-Content -LiteralPath $Path -Value $page -Encoding utf8NoBOM
}
foreach($guide in $guides){
    $german=$guide.Directory.Name -ne 'en'
    $folder=$german ? $de : $docs
    $source=Get-Content -LiteralPath $guide.FullName -Raw
    $md=$source -replace '(!?)\[([^\]\r\n]*)\]\(([^)\r\n]+)\)',{
        $link=Get-GuideLink $_.Groups[3].Value $guide.DirectoryName $folder
        $label=$_.Groups[2].Value
        if($link){"$($_.Groups[1].Value)[$label]($link)"}
        elseif(!$_.Groups[1].Value){$label}
    }
    Set-Content -LiteralPath (Join-Path $folder $guide.Name) -Value $md -NoNewline -Encoding utf8NoBOM
    $body=(ConvertFrom-Markdown -InputObject $md).Html -replace 'href="([^":?#]+)\.md(#[^"]*)?"','href="$1.html$2"'
    $title=($md -split '\r?\n',2)[0].TrimStart('#',' ')
    Write-Guide (Join-Path $folder ($guide.BaseName+'.html')) $title "<article>$body</article>" $german
}
if($Portable){return}

function Get-Screenshot([string]$Number,[bool]$German){
    $folder=Join-Path $evidence 'Screenshots'
    if(!$German){$folder=Join-Path $folder 'en'}
    if(!(Test-Path -LiteralPath $folder)){return}
    $file=Get-ChildItem -LiteralPath $folder -Filter "$Number-*.png" -File | Sort-Object Name | Select-Object -First 1
    if($file){Get-RelativeLink $out $file.FullName}
}
function Get-Preview([string]$Number,[string]$Caption,[bool]$German){
    $url=Get-Screenshot $Number $German
    if(!$url){return}
    return "<a href='$url'><img alt='$Caption' src='$url'></a>"
}
$start=@"
<section class="hero"><div><div class="lead">Windows 11 x64 &nbsp; · &nbsp; Local and offline</div>
<h1>Convert Thunderbird archives to PST</h1>
<p>Start <strong>Portable\MBOX2PST.exe</strong> and select <strong>Example\$sample</strong>. Choose a separate folder on a local NTFS drive for the output.</p>
<p class="small">The sample contains two accounts, 14 messages from 2013 to 2026 and three attachments.</p></div>
$(Get-Preview '22' 'MBOX2PST desktop application' $false)</section>
<div class="notice"><strong>Development build.</strong> Work on copies and keep the original archives. Compatibility checks in classic Outlook, a clean Windows installation and Microsoft 365 are still pending. The application and MSI are unsigned.</div>
<div class="cols"><section class="card"><h2>Get started</h2>
<a href="Documentation/guide.html">User guide</a><a href="Documentation/build.html">Installation and updates</a><a href="Documentation/cli.html">Command line</a>
<a href="$report">Sample report</a><a href="Example/$expected">Expected sample results</a></section>
<section class="card"><h2>Check the results</h2><a href="Documentation/release.html">Release notes and limitations</a><a href="Documentation/outlook.html">Test with classic Outlook</a><a href="Documentation/purview.html">Import into Exchange Online</a><a href="Documentation/test-matrix.html">Test matrix</a><a href="Documentation/testing.html">Results and measurements</a></section>
<section class="card"><h2>Technical information</h2><a href="Documentation/architecture.html">Architecture and MAPI fields</a><a href="Documentation/review.html">Engineering review</a><a href="Documentation/licenses.html">Third-party licenses</a><a href="Documentation/README.html">All documentation</a><a href="Start.de.html" lang="de">Deutsche Startseite</a></section></div>
<div class="cols">$(Get-Preview '04' 'Select folders' $false)$(Get-Preview '11' 'Configure output' $false)$(Get-Preview '13' 'Review the result' $false)</div>
<h2>Check the delivery</h2><p><a href="SHA256SUMS.txt">SHA-256 checksums</a></p>
<p class="small">Keep the portable program folder intact. Use a copy of the sample PST when testing Outlook.</p>
"@
Write-Guide (Join-Path $out 'Start.html') 'Start' $start $false
$startDe=@"
<section class="hero"><div><div class="lead">Windows 11 x64 &nbsp; · &nbsp; Lokal und offline</div>
<h1>Thunderbird-Archive in PST umwandeln</h1>
<p>Öffnen Sie <strong>Portable\MBOX2PST.exe</strong> und wählen Sie den mitgelieferten Ordner <strong>Example\$sample</strong>. Verwenden Sie für die Ausgabe einen separaten lokalen NTFS-Ordner.</p>
<p class="small">Das Beispiel enthält zwei Konten, 14 Nachrichten aus 2013 bis 2026 und drei Anlagen.</p></div>
$(Get-Preview '22' 'Das gestartete Windows-Programm' $true)</section>
<div class="notice"><strong>Entwicklungsversion.</strong> Arbeiten Sie mit Archivkopien und bewahren Sie die Originale auf. Die Freigabe für klassisches Outlook, ein sauberer Zweitrechner und ein Testimport in Microsoft 365 stehen aus. Die Programme und das MSI sind unsigniert.</div>
<div class="cols"><section class="card"><h2>Erste Schritte</h2>
<a href="Documentation/de/Handbuch.html">Administratorhandbuch</a><a href="Documentation/de/Installer.html">Installation und Entfernung</a>
<a href="Documentation/de/CLI.html">Kommandozeile</a><a href="$report">Beispielbericht</a><a href="Example/$expected">Sollwerte des Archivs</a></section>
<section class="card"><h2>Abnahme</h2><a href="Documentation/de/Freigabe.html">Freigabebericht und Grenzen</a><a href="Documentation/de/Outlook.html">Prüfung mit Outlook</a><a href="Documentation/de/Purview.html">Import in Exchange Online</a><a href="Documentation/de/Testmatrix.html">Testmatrix</a><a href="Documentation/de/Testergebnisse.html">Messwerte und Fehlversuche</a></section>
<section class="card"><h2>Technik</h2><a href="Documentation/de/Technik.html">Architektur und MAPI-Felder</a><a href="Documentation/de/Quellen.html">Thunderbird und MBOX</a><a href="Documentation/de/Review.html">Technische Prüfung</a><a href="Documentation/de/Unabhaengig.html">Unabhängiger PST-Vergleich</a><a href="Documentation/de/Umgebung.html">Entwicklungsumgebung</a><a href="Start.html" lang="en">English start page</a></section></div>
<div class="cols">$(Get-Preview '04' 'Ordnerauswahl' $true)$(Get-Preview '11' 'Ausgabeoptionen' $true)$(Get-Preview '13' 'Prüfergebnis' $true)</div>
<h2>Lieferumfang prüfen</h2><p><a href="SHA256SUMS.txt">SHA-256-Dateiliste</a> &nbsp; · &nbsp; <a href="Documentation/de/Lizenzen.html">Lizenzen</a> &nbsp; · &nbsp; <a href="Documentation/de/Anforderungen.html">Anforderungen und Risiken</a> &nbsp; · &nbsp; <a href="Documentation/de/Bedienkonzept.html">Bedienkonzept</a></p>
<p class="small">Halten Sie das gesamte Programmverzeichnis zusammen. Öffnen Sie in Outlook nur eine Kopie der mitgelieferten PST.</p>
"@
Write-Guide (Join-Path $out 'Start.de.html') 'Start' $startDe $true
