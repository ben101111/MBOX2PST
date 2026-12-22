#requires -Version 7.4
[CmdletBinding()]
param([string]$Destination="Release")
$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$out=(Resolve-Path -LiteralPath $Destination).Path
$docs=Join-Path $out 'Dokumentation'
$proof=Join-Path $out 'Pruefung'
if((Test-Path -LiteralPath $docs) -or (Test-Path -LiteralPath $proof) -or (Test-Path -LiteralPath (Join-Path $out Start.html))){throw 'Dokumentation, Prüfungen oder Startseite bereits vorhanden.'}
$example=@(Get-ChildItem -LiteralPath (Join-Path $out 'Beispiel/Ausgabe') -Recurse -Filter Bericht.html -File)
if($example.Count -ne 1){throw 'Genau ein geprüftes Beispiel erforderlich.'}
$report=[IO.Path]::GetRelativePath($out,$example[0].FullName).Replace('\','/')
Copy-Item -LiteralPath (Join-Path $root docs) -Destination $docs -Recurse
[IO.Directory]::CreateDirectory($proof)|Out-Null
Copy-Item -LiteralPath (Join-Path $root artifacts/Screenshots) -Destination $proof -Recurse
Copy-Item -LiteralPath (Join-Path $root artifacts/Tests) -Destination $proof -Recurse
$css=@'
*{box-sizing:border-box}body{margin:0;color:#172e42;background:#f2f5f9;font:17px/1.6 "Segoe UI",sans-serif}header{background:#122c42;color:white}header div,main{max-width:1220px;margin:auto;padding:20px 4vw}header div{display:flex;flex-wrap:wrap;gap:12px 26px;align-items:center}header a{color:#e2f1ff;text-decoration:none;font-size:15px}header b{margin-right:auto;letter-spacing:.03em}a{color:#005a91;text-underline-offset:3px}a:hover{text-decoration:underline}main{padding-top:36px;padding-bottom:80px}h1,h2,h3{line-height:1.2;letter-spacing:-.025em}h1{font-size:clamp(29px,4vw,47px);max-width:1000px}h2{font-size:25px;margin-top:1.8em}p,li{max-width:88ch}li{margin:8px 0}article,.card{background:white;border:1px solid #d5e0e9;border-radius:14px;padding:clamp(16px,3vw,42px);overflow-wrap:anywhere}article>:first-child{margin-top:0}table{border-collapse:collapse;font-size:14px;width:100%;margin:1em 0;display:block;overflow:auto}td,th{padding:10px 12px;text-align:left;border:1px solid #d7e1eb;vertical-align:top;min-width:88px}th{background:#e5edf6}tr:nth-child(even){background:#f5f9fc}code{font: .89em/1.6 Consolas,monospace;color:#244459}pre{padding:18px;background:#eff4f7;white-space:pre-wrap;overflow-wrap:anywhere}img{width:100%;height:auto;border-radius:9px;border:1px solid #d7e1eb}.cols{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(280px,100%),1fr));gap:16px;margin-top:20px}.card{padding:25px}.card h2{margin:0 0 17px;font-size:21px}.card a{display:block;margin:10px 0}.notice{border-left:4px solid #bf7515;background:#fff5e3;padding:16px 20px;margin:20px 0}.small{color:#436175;font-size:15px}.lead{color:#137267;font-weight:650;font-size:14px;letter-spacing:.07em;text-transform:uppercase}.hero{display:grid;grid-template-columns:1fr 1fr;gap:28px;align-items:center}@media(max-width:800px){.hero{grid-template-columns:1fr}td,th{min-width:130px}}@media print{header{display:none}body{background:white;font-size:10pt}main,article{padding:0;border:none}table{display:table;font-size:8pt;table-layout:fixed}td,th{padding:4px;min-width:0}tr{break-inside:avoid}h2,h3{break-after:avoid}.cols{display:block}a{color:inherit}}
'@
Set-Content -LiteralPath (Join-Path $docs 'Stil.css') -Value $css -Encoding utf8NoBOM
function Write-Guide([string]$Name,[string]$Title,[string]$Body,[bool]$HomePage=$false){
    $up=if($HomePage){''}else{'../'}
    $path=if($HomePage){$out}else{$docs}
    $nav=$up+'Dokumentation/'
    $page=@"
<!doctype html><html lang="de"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>$Title · MBOX2PST 0.8.0</title><link rel="stylesheet" href="${nav}Stil.css"></head>
<body><header><div><b>MBOX2PST &nbsp; / &nbsp; 0.8.0</b><a href="${up}Start.html">Start</a><a href="${nav}Handbuch.html">Handbuch</a><a href="${nav}Freigabe.html">Freigabe</a><a href="${nav}Testmatrix.html">Testmatrix</a></div></header>
<main>$Body</main></body></html>
"@
    Set-Content -LiteralPath (Join-Path $path "$Name.html") -Value $page -Encoding utf8NoBOM
}
foreach($guide in Get-ChildItem -LiteralPath $docs -Filter '*.md' -File){
    $body=(ConvertFrom-Markdown -Path $guide.FullName).Html -replace 'href="([A-Za-z0-9-]+)\.md"', 'href="$1.html"'
    Write-Guide $guide.BaseName $guide.BaseName "<article>$body</article>"
}
$start=@"
<section class="hero"><div><div class="lead">Windows 11 x64 &nbsp; · &nbsp; Lokal und offline</div>
<h1>Thunderbird-Archive in PST umwandeln</h1>
<p>Öffnen Sie <strong>Portable\MBOX2PST.exe</strong> und wählen Sie den mitgelieferten Ordner <strong>Beispiel\Profil</strong>. Verwenden Sie für die Ausgabe einen separaten lokalen NTFS-Ordner.</p>
<p class="small">Im Beispiel erwarten Sie zwei Konten, 14 Nachrichten aus 2013 bis 2026 und drei Anlagen.</p></div>
<a href="Pruefung/Screenshots/22-Programmfenster.png"><img alt="Das gestartete Windows-Programm" src="Pruefung/Screenshots/22-Programmfenster.png"></a></section>
<div class="notice"><strong>Funktionsfähige Entwicklungsversion.</strong> Ausschließlich mit Archivkopien testen. Die Freigabe für klassisches Outlook, ein sauberer Zweitrechner und ein Testimport in Microsoft 365 stehen aus. Die Programme und das MSI sind unsigniert.</div>
<div class="cols"><section class="card"><h2>Erste Schritte</h2>
<a href="Dokumentation/Handbuch.html">Administratorhandbuch</a><a href="Dokumentation/Installer.html">Installation und Entfernung</a>
<a href="Dokumentation/CLI.html">Kommandozeile</a><a href="$report">Echter Beispielbericht</a><a href="Beispiel/Soll.json">Sollwerte des Archivs</a></section>
<section class="card"><h2>Abnahme</h2><a href="Dokumentation/Freigabe.html">Freigabebericht und Grenzen</a><a href="Dokumentation/Outlook.html">Prüfung mit Outlook</a><a href="Dokumentation/Purview.html">Import in Exchange Online</a><a href="Dokumentation/Testmatrix.html">Alle 75 Szenarien</a><a href="Dokumentation/Testergebnisse.html">Messwerte und Fehlversuche</a></section>
<section class="card"><h2>Technik</h2><a href="Dokumentation/Technik.html">Architektur und MAPI-Felder</a><a href="Dokumentation/Quellen.html">Thunderbird und MBOX</a><a href="Dokumentation/Review.html">Technische Prüfung</a><a href="Dokumentation/Unabhaengig.html">Unabhängiger PST-Vergleich</a><a href="Dokumentation/Umgebung.html">Entwicklungsumgebung</a></section></div>
<h2>Vom Ordnerbaum zur geprüften Ausgabe</h2><div class="cols">
<a href="Pruefung/Screenshots/04-Ordner.png"><img loading="lazy" src="Pruefung/Screenshots/04-Ordner.png" alt="Ordnerauswahl"></a>
<a href="Pruefung/Screenshots/11-Ausgabe.png"><img loading="lazy" src="Pruefung/Screenshots/11-Ausgabe.png" alt="Ausgabeoptionen"></a>
<a href="Pruefung/Screenshots/13-Ergebnis.png"><img loading="lazy" src="Pruefung/Screenshots/13-Ergebnis.png" alt="Prüfergebnis"></a></div>
<h2>Lieferumfang prüfen</h2><p><a href="SHA256SUMS.txt">SHA-256-Dateiliste</a> &nbsp; · &nbsp; <a href="Dokumentation/Lizenzen.html">Lizenzen</a> &nbsp; · &nbsp; <a href="Dokumentation/Anforderungen.html">Anforderungen und Risiken</a> &nbsp; · &nbsp; <a href="Dokumentation/Bedienkonzept.html">Bedienkonzept</a></p>
<p class="small">Der Lieferordner enthält MSI, portables ZIP, Quellarchiv, Testdaten und Nachweise. Halten Sie das gesamte Programmverzeichnis zusammen. Öffnen Sie in Outlook nur eine Kopie der mitgelieferten PST.</p>
"@
Write-Guide 'Start' 'Start' $start $true
