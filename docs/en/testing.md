# Test results and reproduction

[English documentation](README.md) · [Test matrix](test-matrix.md) · [German measurements](../Testergebnisse.md) · [Original independent checks](../Unabhaengig.md)

These are observations from synthetic data on one Windows 11 Enterprise Evaluation x64 VM. The guest reported an i5-14600KF, eight cores, 16 logical processors and 48 GiB of RAM. Storage was a local NTFS volume. Other development work ran on the same machine. The tests do not establish throughput guarantees.

## Version 0.9.0

The language tests cover a clean English start, remembered German settings, date conversion and switching languages with selections intact. Command-line tests cover both help texts, incorrect arguments, output languages, status values, CSV headers, result names and verification in the other language. Regression tests include interruption, resuming in either direction and duplicate resume protection.

The published logs and load measurements below are from version 0.8.0. The commands use current filenames.

## Independent comparison

The application uses a different library to read each completed PST. A separate Python test uses the standard email parser for the sample source and native libpff for the PST. Expected fields were set before serialization. The comparison covers folder paths, multiplicity, subject, sender, recipient roles, read and draft flags, IPM.Note, Message-ID, sent and received times, selected headers, bodies, filenames, content IDs, sizes and attachment hashes. For the independent text comparison, CRLF and LF are equivalent and trailing line endings and nulls are ignored.

The [portable result](../../artifacts/Tests/Endpruefung.json) and [installed result](../../artifacts/Tests/MSI-Migration.json) both matched ten logical folders, 14 messages, three attachments and 14 ledger records, including after reopening. [Repeating the profile 1,000 times](../../artifacts/Tests/Mischprofil.txt) yielded two PSTs, 14,000 distinct references and 3,000 matching attachments. A separate [S/MIME test](../../artifacts/Tests/Smime.txt) recovered two exact MIME originals and their CMS parts, checked the test signature and decrypted with a temporary test key. Certificate trust, Outlook display and actual PGP decryption remain untested.

### Repeat the tests

After [building](build.md), run these from the repository root in PowerShell. The first command downloads the pinned test dependencies if missing. The last two tests perform new synthetic migrations.

```powershell
./tests/Independent/Install-Reader.ps1
$python = './.work/independent/pypff-20261030/python.exe'
$cli = (Resolve-Path ./artifacts/Local/Portable/MBOX2PST.Cli.exe).Path
& $python -I tests/Independent/verify.py
& $python -I tests/Independent/mixed.py $cli 1000
./tests/Independent/Test-Smime.ps1 -Cli $cli
```

For the combined output from the [README sample](../../README.md), use the same session and its `$job` variable. The `--job` option compares the single-file reference run against its reports and ledger.

```powershell
& $python -I tests/Independent/verify.py (Join-Path $job.Directory 'Archive_001.pst') --job
```

## Load measurements

The timer starts before analysis and stops when the job returns. It includes internal verification and writing the reports. Input generation and subsequent libpff checks are outside the timed interval. The verification column is a subset of total time. Throughput uses raw MBOX bytes. Peak working set includes the operating system's peak measurement.

| Log | Messages | Input bytes | Total s | Verify s | Msg/s | MiB/s | Peak MiB | PSTs |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| [Basis](../../artifacts/Tests/Basis.txt) | 1,000 | 786,000 | 0.55 | 0.14 | 1,814 | 1.36 | 62.2 | 1 |
| [Last10000](../../artifacts/Tests/Last10000.txt) | 10,000 | 7,860,000 | 3.16 | 1.15 | 3,169 | 2.38 | 114.3 | 1 |
| [Last100k](../../artifacts/Tests/Last100k.txt) | 100,000 | 78,600,000 | 12.75 | 5.39 | 7,846 | 5.88 | 118.7 | 10 |
| [Last100k-2](../../artifacts/Tests/Last100k-2.txt) | 100,000 | 78,600,000 | 13.06 | 5.35 | 7,656 | 5.74 | 116.7 | 10 |
| [Last500000](../../artifacts/Tests/Last500000.txt) | 500,000 | 393,000,000 | 48.12 | 23.93 | 10,391 | 7.79 | 136.1 | 50 |
| [Million](../../artifacts/Tests/Million.txt) | 1,000,100 | 574,057,400 | 89.65 | 43.43 | 11,155 | 6.11 | 131.0 | 101 |
| [Last4GiB](../../artifacts/Tests/Last4GiB.txt) | 100,000 | 4,427,400,000 | 159.65 | 87.57 | 626 | 26.45 | 178.7 | 10 |
| [Last10GiB](../../artifacts/Tests/Last10GiB.txt) | 125,000 | 10,909,250,000 | 491.90 | 252.47 | 254 | 21.15 | 188.2 | 21 |
| [Last10GiB-2](../../artifacts/Tests/Last10GiB-2.txt) | 125,000 | 10,909,250,000 | 489.36 | 243.06 | 255 | 21.26 | 180.2 | 24 |

The first 10 GiB run produced 20 parts above the 1,024 MiB target. The revised writer measures closed parts and retries oversized batches. The second run's largest part was 959,194,112 bytes. Total PST size was 22,614,081,536 bytes. The earlier baseline, 100,000-message runs, million-message test and 4 GiB run predate this change. The 10,000 and 500,000 tests, second 10 GiB run and mixed test used the revised build.

The internal verifier checked all messages. The extra libpff checks counted all records and sampled [303 bodies across 101 parts](../../artifacts/Tests/LibpffMillion.txt) and [72 across 24 parts](../../artifacts/Tests/Libpff10GiB.txt). They used an expected sequence number in each sampled body. The larger text workload spent roughly half its time on verification.

Two independent 50,000-message CLI jobs took an average of 16.65 seconds in series and 8.38 seconds concurrently in the [four-run comparison](../../artifacts/Tests/Parallel.txt). Recorded mean activity on the entire C volume ranged from 4.0% to 9.9%. Each process wrote its own files. These results do not imply that concurrent writes to the same PST are safe.

### Generate a benchmark

```powershell
dotnet build tests/Regression -c Release
$run = './tests/Regression/bin/Release/net10.0/Regression.exe'
& $run bench 100000 512
```

The two arguments are record count and extra text bytes per message. Other measured pairs include `10000 512`, `500000 512`, `1000100 300`, `100000 44000` and `125000 87000`. Reserve ample free space for both input and output and test one size at a time. Use the resulting `Ergebnis` path followed by the same two arguments with [scale.py](../../tests/Independent/scale.py). Large temporary archives were removed after the reports were saved. Some logged development paths are historical.

## Interpreting failures

A malformed test fixture, an unreadable empty name table, a transient status-file lock, an invalid window-handle check and the original size overshoot all required corrections and retests. The alternative PST writer configuration failed independent reopening. The [technical review](review.md) documents other failures, including concurrent edits to sources and missing checks on extra output files. No test certifies classic Outlook, long-term stability, the 50 or 100 GiB workload classes or a clean system without an SDK.
