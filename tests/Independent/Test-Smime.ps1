#requires -Version 7.4
using namespace System.Security.Cryptography
using namespace System.Security.Cryptography.Pkcs
using namespace System.Security.Cryptography.X509Certificates
[CmdletBinding()]
param([string]$Cli="Release/Portable/MBOX2PST.Cli.exe",[string]$Python=".work/independent/pypff-20261030/python.exe")
$ErrorActionPreference='Stop'
$root=[IO.Directory]::CreateDirectory((Join-Path $PWD ".work/smime-$([guid]::NewGuid().ToString('N'))")).FullName
# Self-signed test identity, no key export or certificate store installation.
$key=[RSA]::Create(2048)
$req=[CertificateRequest]::new("CN=Test MBOX2PST",$key,[HashAlgorithmName]::SHA256,[RSASignaturePadding]::Pkcs1)
$cert=$req.CreateSelfSigned([DateTimeOffset]::UtcNow.AddMinutes(-1),[DateTimeOffset]::UtcNow.AddHours(1))
try {
    $clear=[Text.Encoding]::ASCII.GetBytes("Content-Type: text/plain`r`n`r`nTest 2026`r`n")
    $data=[ContentInfo]::new($clear)
    $signature=[SignedCms]::new($data,$false)
    $signature.ComputeSignature([CmsSigner]::new($cert))
    $envelope=[EnvelopedCms]::new($data)
    $envelope.Encrypt([CmsRecipient]::new($cert))
    $mailbox=''
    foreach ($kind in 'signed-data','enveloped-data'){
        $payload=if($kind -eq 'signed-data'){$signature.Encode()}else{$envelope.Encode()}
        $b64=[Convert]::ToBase64String($payload,[Base64FormattingOptions]::InsertLineBreaks)
        $mime=(@("X-Mozilla-Status: 0001","Date: Tue, 05 Mar 2013 14:17:26 +0100","Received: from a by b; Tue, 05 Mar 2013 13:18:09 +0000","From: test@example.org","To: team@example.org","Subject: $kind","MIME-Version: 1.0","Content-Type: application/pkcs7-mime; smime-type=$kind; name=smime.p7m","Content-Transfer-Encoding: base64","Content-Disposition: attachment; filename=smime.p7m","",$b64,"") -join "`r`n")
        [IO.File]::WriteAllText("$root\$kind.eml",$mime,[Text.Encoding]::ASCII)
        $mailbox+="From - Tue Mar 05 13:18:09 2013`r`n$mime`r`n"
    }
    [IO.File]::WriteAllText("$root\Inbox",$mailbox,[Text.Encoding]::ASCII)
    $json=& $Cli convert "$root\Inbox" --output $root --json --quiet
    if($LASTEXITCODE -ne 3){throw "Erwartet wurde eine Warnung ($LASTEXITCODE). $json"}
    $report=$json|ConvertFrom-Json
    if($report.Converted -ne 2 -or $report.WithWarnings -ne 2 -or $report.Failed){throw $json}
    & $Python -I "$PSScriptRoot/smime.py" $root $report.Directory
    if($LASTEXITCODE){throw 'PST-Rückleseprüfung fehlgeschlagen.'}
    $back=[SignedCms]::new()
    $back.Decode([IO.File]::ReadAllBytes("$root\signed-data.p7m"))
    $back.CheckSignature($true)
    $encrypted=[EnvelopedCms]::new()
    $encrypted.Decode([IO.File]::ReadAllBytes("$root\enveloped-data.p7m"))
    $encrypted.Decrypt($encrypted.RecipientInfos[0],$key)
    foreach($result in $back,$encrypted){
        if([Convert]::ToBase64String($result.ContentInfo.Content) -cne [Convert]::ToBase64String($clear)){throw 'Inhalt verändert'}
    }
    'PASS T018 S/MIME, Signatur mathematisch gültig, Entschlüsselung mit Testschlüssel, beide Testinhalte gleich. Keine Vertrauenskette oder Outlook-Prüfung.'
} finally {$cert.Dispose();$key.Dispose()}
