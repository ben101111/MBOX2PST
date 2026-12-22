#requires -Version 5.1
# Synthetic reference data only. Do not start Outlook or mount any store here.
[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)] [string]$MountedCopy,
    [string]$Expected = (Join-Path $PSScriptRoot '../../samples/Soll.json'),
    [string]$Prefix = ''
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
if ($PSVersionTable.PSEdition -ne 'Desktop') {
    throw 'Windows PowerShell 5.1 erforderlich.'
}
if (!(Get-Process OUTLOOK -ErrorAction SilentlyContinue)) {
    throw 'Klassisches Outlook ist nicht mit dem isolierten Testprofil gestartet.'
}
$path = (Resolve-Path -LiteralPath $MountedCopy).ProviderPath
if ([IO.Path]::GetExtension($path) -ne '.pst') { throw 'PST-Kopie erwartet.' }
$expectedData = Get-Content -Raw -Encoding UTF8 -LiteralPath $Expected | ConvertFrom-Json
$outlook = [Runtime.InteropServices.Marshal]::GetActiveObject("Outlook.Application")
$session = $outlook.Session
if ($session.CurrentProfileName -cne 'MBOX2PST-QS' -or $session.Accounts.Count -ne 0) {
    throw 'Nur das isolierte Profil MBOX2PST-QS ohne E-Mail-Konten ist zulaessig.'
}
$mounted = @($session.Stores | Where-Object { $_.FilePath -and $_.FilePath -eq $path })
if ($mounted.Count -ne 1) { throw 'Testkopie muss bereits in Outlook geoeffnet sein.' }
$top = $mounted[0].GetRootFolder()
if ($Prefix) {
    foreach ($segment in $Prefix.Split('/')) {
        $top = $top.Folders.Item($segment)
    }
}
$messages = @{}
$folderNames = [Collections.Generic.List[string]]::new()
function Read-TestFolder($folder, [string]$name) {
    if ($name.Split('/').Count -gt 8) { throw 'Unbekannte Ordnertiefe.' }
    $folderNames.Add($name)
    foreach ($item in $folder.Items) {
        if ($messages.ContainsKey($item.Subject)) { throw "Unerwartetes Duplikat $($item.Subject)" }
        $messages[$item.Subject] = @{Folder = $name; Item = $item}
    }
    foreach ($sub in $folder.Folders) {
        Read-TestFolder $sub "$name/$($sub.Name)"
    }
}
foreach ($sub in $top.Folders) {
    if ($expectedData.folders -ccontains $sub.Name) {
        Read-TestFolder $sub $sub.Name
    } elseif ($sub.Items.Count -ne 0 -or $sub.Folders.Count -ne 0) {
        throw 'Unerwarteter weiterer Ordner mit Nachrichten oder Unterordnern.'
    }
}
if ($top.Items.Count -ne 0 -or $messages.Count -ne 14 -or $folderNames.Count -ne 10) {
    throw 'Anzahl der Nachrichten oder Ordner weicht ab.'
}
foreach ($name in $expectedData.folders) {
    if ($folderNames -cnotcontains $name) { throw "Ordner fehlt: $name" }
}
$errorsFound = [Collections.Generic.List[string]]::new()
function Confirm-Value($actual, $required, $caption) {
    if ($actual -cne $required) {
        $errorsFound.Add("$caption | Ist $actual | Soll $required")
    }
}
$tag = 'http://schemas.microsoft.com/mapi/proptag/'
foreach ($entry in $expectedData.messages) {
    $id = $entry.subject
    $row = $messages[$id]
    if (!$row) { throw "Betreff fehlt: $id" }
    $item = $row.Item
    $pa = $item.PropertyAccessor
    Confirm-Value $item.Subject $id "$id / Betreff"
    Confirm-Value $row.Folder $entry.folder "$id / Ordner"
    Confirm-Value $item.MessageClass 'IPM.Note' "$id / Klasse"
    Confirm-Value $item.Sent $true "$id / Gesendet"
    Confirm-Value $item.UnRead (!$entry.read) "$id / Ungelesen"
    Confirm-Value $item.SenderEmailAddress $entry.sender "$id / Absender"
    Confirm-Value $item.Recipients.Count 4 "$id / Empfaenger"
    foreach ($type in 1,2,3) {
        $field = @('to','cc','bcc')[$type-1]
        $actual = @($item.Recipients | Where-Object { $_.Type -eq $type } | ForEach-Object { $_.Address })
        Confirm-Value ($actual -join ',') ($entry.$field -join ',') "$id / $field"
    }
    # PR_CLIENT_SUBMIT_TIME and PR_MESSAGE_DELIVERY_TIME are UTC via PropertyAccessor.
    Confirm-Value ($pa.GetProperty($tag+'0x00390040').ToString('s')+'Z') $entry.sent "$id / Versand"
    Confirm-Value ($pa.GetProperty($tag+'0x0E060040').ToString('s')+'Z') $entry.received "$id / Empfang"
    Confirm-Value $item.Attachments.Count $entry.attachments.Count "$id / Anhaenge"
    for ($i=0; $i -lt $entry.attachments.Count; $i++) {
        $attachment = $item.Attachments.Item($i+1)
        $ref = $entry.attachments[$i]
        $binary = [byte[]]$attachment.PropertyAccessor.GetProperty($tag+'0x37010102')
        $sha = [Security.Cryptography.SHA256]::Create()
        try {
            $checksum = [BitConverter]::ToString($sha.ComputeHash($binary)).Replace('-','')
        } finally { $sha.Dispose() }
        Confirm-Value $attachment.FileName $ref.name "$id / Dateiname"
        Confirm-Value $binary.Length $ref.size "$id / Laenge"
        Confirm-Value $checksum $ref.sha256 "$id / SHA256"
    }
}
if ($errorsFound.Count) {
    $errorsFound
    throw "Abweichungen: $($errorsFound.Count)"
}
"COM-Pruefung bestanden. Outlook $($outlook.Version), $($messages.Count) Nachrichten, $($folderNames.Count) Ordner. Sichtpruefung separat erforderlich."
