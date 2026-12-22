#requires -Version 7.4
[CmdletBinding()]
param(
    [string]$Destination = (Join-Path $PSScriptRoot '../../samples'),
    [ValidateRange(0,128)] [int]$LargeMiB = 0
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$Destination = [IO.Path]::GetFullPath($Destination)
$utf = [Text.UTF8Encoding]::new($false)
$inv = [Globalization.CultureInfo]::InvariantCulture
$nl = [Environment]::NewLine
if ($nl -ne [string]::Concat([char]13,[char]10)) { $nl = [string]::Concat([char]13,[char]10) }
function Save-Sample([string]$name, [string]$value) {
    $path = Join-Path $Destination $name
    [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($path))
    $bytes = $utf.GetBytes($value)
    if (Test-Path -LiteralPath $path) {
        if ((Get-FileHash -LiteralPath $path).Hash -ne [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes))) {
            throw "Vorhandene Datei weicht ab. Bitte ein neues Ziel wählen. $path"
        }
    } else {
        $fs = [IO.File]::Open($path, 'CreateNew', 'Write', 'None')
        try { $fs.Write($bytes) } finally { $fs.Dispose() }
    }
}
function ConvertTo-Encoded([string]$value) {
    return '=?UTF-8?B?' + [Convert]::ToBase64String($utf.GetBytes($value)) + '?='
}
function New-TestPart([string]$name, [string]$type, [byte[]]$bytes, [string]$cid = '') {
    $attachments.Add([ordered]@{
        name=$name; size=$bytes.Length
        sha256=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes))
        cid=$cid
    })
    $d = if ($cid) { 'inline' } else { 'attachment' }
    @(
        "--$boundary"
        "Content-Type: $type"
        "Content-Disposition: $d; filename=""$name"""
        if ($cid) { "Content-ID: <$cid>" }
        'Content-Transfer-Encoding: base64'
        ''
        [Convert]::ToBase64String($bytes, 'InsertLineBreaks')
    ) -join $nl
}
Save-Sample 'Profil/prefs.js' ((@(
    'user_pref("mail.accountmanager.accounts", "account1,account2");'
    'user_pref("mail.accountmanager.localfoldersserver", "server1");'
    'user_pref("mail.account.account1.server", "server1");'
    'user_pref("mail.account.account2.server", "server2");'
    'user_pref("mail.server.server1.type", "none");'
    'user_pref("mail.server.server2.type", "pop3");'
    'user_pref("mail.server.server1.hostname", "local.example.org");'
    'user_pref("mail.server.server2.hostname", "pop.example.org");'
    'user_pref("mail.server.server1.name", "A");'
    'user_pref("mail.server.server2.name", "B");'
    'user_pref("mail.server.server1.directory-rel", "[ProfD]Mail/A");'
    'user_pref("mail.server.server2.directory-rel", "[ProfD]Mail/B");'
) -join $nl) + $nl)
$files = [ordered]@{
    'A/Inbox'=''
    'A/Projekte'=''
    'A/Projekte.sbd/München'=''
    'A/Projekte.sbd/München.sbd/東京'=''
    'A/Leer'=''
    'B/Inbox'=''
    'B/Sent'=''
    'B/Archiv'=''
}
$expected = [Collections.Generic.List[object]]::new()
foreach ($year in 2013..2026) {
    $folder = switch ($year) {
        {$_ -le 2014} {'A/Inbox'; break}
        2015 {'A/Projekte.sbd/München'; break}
        {$_ -le 2019} {'A/Projekte.sbd/München.sbd/東京'; break}
        {$_ -le 2022} {'B/Inbox'; break}
        {$_ -le 2024} {'B/Sent'; break}
        default {'B/Archiv'}
    }
    $offset = @(60,-300,330,120)[($year-2013)%4]
    $date = [DateTimeOffset]::new($year, 3, 5, 14, 17, 26, [TimeSpan]::FromMinutes($offset))
    $delivered = $date.ToUniversalTime().AddSeconds(43)
    $id = if ($year -ne 2021) { '<mail-' + $(if($year -eq 2020){2019}else{$year}) + '@example.org>' }
    $subject = "Jahresbericht $year – Köln 東京"
    $body = "Prüfung $year – fünf Grüße"
    $html = ''
    $status = if ($year % 2 -eq 1) {'0001'} else {'0000'}
    $sender = if ($folder -eq 'B/Sent') {'team@example.org'} else {'alex@example.org'}
    $to = if ($folder -eq 'B/Sent') {'alex@example.org'} else {'team@example.org'}
    $head = @(
        ('From - ' + $delivered.ToString('ddd MMM dd HH:mm:ss yyyy', $inv))
        "X-Mozilla-Status: $status"
        'X-Mozilla-Status2: 00000000'
        ('Received: from sender.example.org by mx.example.org; ' + $delivered.ToString('ddd, dd MMM yyyy HH:mm:ss', $inv) + ' +0000')
        'Date: ' + ($date.ToString('ddd, dd MMM yyyy HH:mm:ss zzz', $inv) -replace ':(\d{2})$', '$1')
        "From: $(ConvertTo-Encoded 'Alex Weiß') <$sender>"
        "To: <$to>, Kim <kim@example.org>"
        'Cc: Jo <jo@example.org>'
        'Bcc: Marie <marie@example.org>'
        "Subject: $(ConvertTo-Encoded $subject)"
        if ($id) { "Message-ID: $id" }
        'MIME-Version: 1.0'
    )
    $attachments = [Collections.Generic.List[object]]::new()
    $boundary = "mixed-$year"
    $parts = switch ($year) {
        2013 {
            $body = 'Grüße aus Köln'
            'Content-Type: text/plain; charset=iso-8859-1'
            'Content-Transfer-Encoding: quoted-printable'
            ''
            'Gr=FC=DFe aus K=F6ln'
        }
        2014 {
            $html = '<html><body><p>Prüfung 2014 – fünf Grüße</p><img src="cid:bild@example.org"></body></html>'
            "Content-Type: multipart/related; boundary=""$boundary"""
            ''
            "--$boundary"
            'Content-Type: multipart/alternative; boundary="alternative-2014"'
            ''
            '--alternative-2014'
            'Content-Type: text/plain; charset=utf-8'
            'Content-Transfer-Encoding: 8bit'
            ''
            $body
            '--alternative-2014'
            'Content-Type: text/html; charset=utf-8'
            'Content-Transfer-Encoding: 8bit'
            ''
            $html
            '--alternative-2014--'
            New-TestPart 'pixel.png' 'image/png' ([Convert]::FromBase64String('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=')) 'bild@example.org'
            "--$boundary--"
        }
        2015 {
            "Content-Type: multipart/mixed; boundary=""$boundary"""
            ''
            "--$boundary"
            'Content-Type: text/plain; charset=utf-8'
            'Content-Transfer-Encoding: 8bit'
            ''
            $body
            New-TestPart 'daten.bin' 'application/octet-stream' ([byte[]](0..255))
            New-TestPart 'notiz.txt' 'text/plain' ($utf.GetBytes('Archiv Köln 2015'))
            "--$boundary--"
        }
        2016 {
            $body = 'Sonderpreis 10 €'
            'Content-Type: text/plain; charset=windows-1252'
            'Content-Transfer-Encoding: quoted-printable'
            ''
            'Sonderpreis 10 =80'
        }
        2017 {
            $body = 'Angebot über 25 €'
            'Content-Type: text/plain; charset=iso-8859-15'
            'Content-Transfer-Encoding: quoted-printable'
            ''
            'Angebot =FCber 25 =A4'
        }
        default {
            'Content-Type: text/plain; charset=utf-8'
            'Content-Transfer-Encoding: base64'
            ''
            [Convert]::ToBase64String($utf.GetBytes($body))
        }
    }
    $files[$folder] += ($head + $parts + '','') -join $nl
    $expected.Add([ordered]@{
        folder=$folder.Replace('.sbd/','/'); subject=$subject; id=$id; sender=$sender
        to=@($to,'kim@example.org'); cc=@('jo@example.org'); bcc=@('marie@example.org')
        sent=$date.UtcDateTime.ToString('s')+'Z'; received=$delivered.UtcDateTime.ToString('s')+'Z'
        read=($status -eq '0001'); body=$body; html=$html; attachments=$attachments
    })
}
foreach ($key in $files.Keys) { Save-Sample "Profil/Mail/$key" $files[$key] }
Save-Sample 'Soll.json' (([ordered]@{
    folders = @('A','B') + @($files.Keys | ForEach-Object {$_.Replace('.sbd/','/')})
    messages = $expected
} | ConvertTo-Json -Depth 7) + $nl)
Save-Sample 'Fehler/Defekt' ($files['A/Inbox'] + (@(
    'From - Sat Mar 05 13:18:09 2022'
    'Date: unbekannt'
    'From: defekt@example.org'
    'Subject: Abgeschnitten'
    'Content-Type: multipart/mixed; boundary="cut"'
    ''
    '--cut'
    'Content-Type: application/octet-stream'
    'Content-Transfer-Encoding: base64'
    ''
    'AQI'
) -join $nl))
if ($LargeMiB) {
    $boundary = 'gross'
    $attachments = [Collections.Generic.List[object]]::new()
    $bytes = [byte[]]::new($LargeMiB * 1MB)
    [Random]::new(428).NextBytes($bytes)
    Save-Sample 'Gross/Archiv' ((@(
        'From - Sat Mar 05 13:18:09 2022'
        'Date: Sat, 05 Mar 2022 14:17:26 +0100'
        'Received: from sender.example.org by mx.example.org; Sat, 05 Mar 2022 13:18:09 +0000'
        'From: test@example.org'
        'To: team@example.org'
        'Subject: Grossmail'
        'MIME-Version: 1.0'
        'Content-Type: multipart/mixed; boundary="gross"'
        ''
        '--gross'
        'Content-Type: text/plain; charset=us-ascii'
        ''
        'Grossmail'
        New-TestPart 'gross.bin' 'application/octet-stream' $bytes
        '--gross--'
        ''
    ) -join $nl))
    Save-Sample 'Gross-Soll.json' (($attachments[0] | ConvertTo-Json) + $nl)
}
