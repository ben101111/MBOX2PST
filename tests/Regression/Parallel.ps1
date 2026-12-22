#requires -Version 7.4
[CmdletBinding()]
param([string]$Cli="Release/Portable/MBOX2PST.Cli.exe")
$ErrorActionPreference='Stop'
$root=[IO.Directory]::CreateDirectory((Join-Path $PWD ".work/parallel-$([guid]::NewGuid().ToString('N'))")).FullName
if((Get-PSDrive C).Free -lt 7GB){throw 'Mindestens 7 GiB für den Vergleich freihalten.'}
$exe=(Resolve-Path -LiteralPath $Cli).Path
$body='a'*512
$drives=Get-CimInstance -ClassName Win32_PerfFormattedData_PerfDisk_LogicalDisk -Filter "Name='C:'"
if(!$drives){throw 'Leistungsdaten fehlen.'}
foreach($box in 'ArchivA','ArchivB'){
    $stream=[IO.StreamWriter]::new((Join-Path $root $box))
    try {
        foreach($i in 1..50000){
            $stream.WriteLine("From - Tue Mar 05 13:18:09 2013`r`nX-Mozilla-Status: 0001`r`nDate: Tue, 05 Mar 2013 14:17:26 +0100`r`nReceived: from a by b; Tue, 05 Mar 2013 13:18:09 +0000`r`nFrom: test@example.org`r`nTo: team@example.org`r`nSubject: $box $i`r`nContent-Type: text/plain; charset=utf-8`r`n`r`n$body`r`n")
        }
    } finally {$stream.Dispose()}
}
function Start-ConversionProbe([string]$Box,[int]$Round){
    $p=[Diagnostics.ProcessStartInfo]::new($exe)
    $p.UseShellExecute=$false
    $p.CreateNoWindow=$true
    $p.RedirectStandardOutput=$true
    foreach($arg in 'convert',(Join-Path $root $Box),'--output',$root,'--name',"$Box-$Round",'--quiet','--json'){
        $p.ArgumentList.Add($arg)
    }
    $process=[Diagnostics.Process]::Start($p)
    [pscustomobject]@{Process=$process;Output=$process.StandardOutput.ReadToEndAsync()}
}
"Testverzeichnis $root"
$round=0
foreach($mode in 'Serie','Parallel','Parallel','Serie'){
    $round++
    $probes=@()
    $busy=@()
    $timer=[Diagnostics.Stopwatch]::StartNew()
    $probes+=Start-ConversionProbe ArchivA $round
    if($mode -eq 'Parallel'){$probes+=Start-ConversionProbe ArchivB $round}
    while($true){
        if($probes.Count -eq 1 -and $probes[0].Process.HasExited){$probes+=Start-ConversionProbe ArchivB $round}
        if($probes.Count -eq 2 -and $probes[0].Process.HasExited -and $probes[1].Process.HasExited){break}
        if($timer.Elapsed.TotalSeconds -ge ($busy.Count+1)){
            $sample=Get-CimInstance -ClassName Win32_PerfFormattedData_PerfDisk_LogicalDisk -Filter "Name='C:'"
            $busy+=[math]::Max(0,100-[int]$sample.PercentIdleTime)
        }
        Start-Sleep -Milliseconds 40
    }
    $timer.Stop()
    foreach($probe in $probes){
        $result=$probe.Output.GetAwaiter().GetResult()|ConvertFrom-Json
        if($probe.Process.ExitCode -ne 0 -or $result.Converted -ne 50000 -or $result.Failed -or $result.Files.Count -ne 5){throw 'Testbilanz fehlerhaft'}
        $probe.Process.Dispose()
    }
    [pscustomobject]@{round=$round;mode=$mode;count=100000;seconds=$timer.Elapsed.TotalSeconds;meanBusyC=($busy|Measure-Object -Average).Average;busySamples=$busy}|ConvertTo-Json -Compress
}
