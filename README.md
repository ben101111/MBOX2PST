# MBOX2PST · Thunderbird to Outlook

**English** · [Deutsch](README.de.md) &nbsp; | &nbsp; Windows 11 x64 · .NET 10 · v0.9.0

Convert local Thunderbird mail archives into Unicode PST files for Outlook. Choose a whole profile, individual MBOX files or specific folders. After writing each PST, MBOX2PST opens it with a separate reader and reports which messages were converted, skipped or need attention.

[Download the Windows preview](https://github.com/ben101111/MBOX2PST/releases) · [Getting started](docs/en/guide.md) · [Command line](docs/en/cli.md) · [Build from source](docs/en/build.md) · [Test results](docs/en/testing.md) · [All documentation](docs/en/README.md)

![MBOX2PST folder selection showing two accounts, eight mail folders and 14 messages in the sample archive](artifacts/Screenshots/en/22-folders.png)

*The [sample profile](samples/Profil) has two inboxes, an empty folder and nested folders with international names. Folder names reflect the source archive.*

**New in 0.9.0** · The app, CLI and reports now default to English. Choose **Deutsch** in the top-right menu to switch languages. The desktop app remembers your choice. Scripts can use `--language de` to keep German reports, filenames and status labels. You can [resume or verify earlier jobs](docs/en/guide.md#recover-safely) in either language.

> [!IMPORTANT]
> **Development build. Use copies of your archives and keep the originals.** Two PST readers have checked the test output. Opening it in classic Outlook, importing it into Microsoft 365 and installing it on a clean Windows machine still need testing.

## What it does

- **Find local mail.** Scan Thunderbird profiles, `Mail` and `ImapMail` directories, exported folders and MBOX files with or without a filename extension. The folder tree follows the `.sbd` hierarchy.
- **Choose what to move.** Search folders, preview headers and filter by UTC date. The preview does not load external images. Duplicate messages are kept by default.
- **Plan the output.** Create one archive or group files by account, source, top-level folder or year. The default split target is 1,024 MiB. Large jobs can produce multiple files even in combined mode.
- **Preserve message details.** Transfer sender and recipient roles, subject, available sent and received times, read status, plain text, HTML, inline images and attachments. See the [field mapping and limits](docs/en/architecture.md).
- **Check the result.** Full verification compares folder paths, message references, metadata, bodies and decoded attachment hashes. HTML, CSV, JSON and JSONL reports let you investigate individual source records.

[Output settings](artifacts/Screenshots/en/11-output.png) · [Completed migration](artifacts/Screenshots/en/13-results.png) · [Dark theme](artifacts/Screenshots/en/23-dark.png)

## Try the included sample

On Windows 11 x64, use PowerShell 7.4 or later and the .NET 10 SDK. Run these commands from the repository root with a **new** build destination. The initial build may need to download packages from NuGet. See [setup and installation](docs/en/build.md) for prerequisites and offline builds.

```powershell
./tools/Build.ps1 -Destination artifacts/Local
./artifacts/Local/Portable/MBOX2PST.Cli.exe analyze ./samples/Profil
```

The analysis should find **two accounts, eight mailboxes and 14 messages** from 2013 through 2026. To use the desktop app, run `./artifacts/Local/Portable/MBOX2PST.exe` and follow the [six steps in the guide](docs/en/guide.md). The portable build includes the runtime. Neither Outlook nor Thunderbird needs to be installed to convert local files.

To run the same sample from PowerShell, choose a working directory on a local NTFS volume. This example creates a fresh destination below the ignored `.work` directory.

```powershell
$cli = './artifacts/Local/Portable/MBOX2PST.Cli.exe'
$target = New-Item -ItemType Directory -Force -Path ".work/sample-$([guid]::NewGuid())"
$job = & $cli convert ./samples/Profil --output $target.FullName --json --quiet | ConvertFrom-Json
if ($LASTEXITCODE -ne 0) { throw "Review migration output and exit code $LASTEXITCODE" }
$job | Select-Object Converted, WithWarnings, Excluded, Failed, Directory
& $cli verify $job.Directory
if ($LASTEXITCODE -ne 0) { throw 'Verification failed' }
```

Expect 14 converted messages, no exclusions or errors, ten logical folders including the account roots, one inline image and two other attachments. Compare the output with the [expected values](samples/Soll.json). To see how a damaged archive is handled, run a separate job on [the damaged sample](samples/Fehler/Defekt).

## What has been tested?

[Version 0.9.0](artifacts/Tests/0.9.0.md) passed the English and German workflow tests, including switching languages, reopening earlier results and resuming jobs across languages. The larger benchmarks below were measured on version 0.8.0.

| Synthetic workload | Observed result on the test VM |
|---|---|
| Mixed archive | 14,000 messages and 3,000 attachments checked individually with libpff. No differences in the fields compared. |
| Many small messages | 1,000,100 messages across 101 PSTs in 89.65 seconds, including internal verification. |
| One large MBOX | 10.91 GB and 125,000 messages across 24 PSTs in 489.36 seconds. Peak working set of 180.2 MiB. |

These measurements describe different workloads. See the [test report](docs/en/testing.md), [75 test cases](docs/en/test-matrix.md) and [release assessment](docs/en/release.md) for the methods, failures and remaining checks.

## Before using your own archive

- **Check IMAP synchronization.** A local cache may contain only part of a mailbox. Compare it with the original inventory. Maildir is not supported.
- **Protect the output.** The converter runs locally without a mail server login. PSTs, reports and raw recovery files can contain private data. Use a protected destination and keep real messages out of issues, commits and screenshots.
- **Review every exception.** The raw message limit is 192 MiB. Incomplete MIME parts, ambiguous timestamps and unsupported formats may require manual recovery. A successful integrity check alone cannot establish that the source was complete.
- **Test a copy in the target application.** See the [Outlook acceptance checklist](docs/en/outlook.md) and [Microsoft 365 import guide](docs/en/purview.md). Generating a mapping CSV does not upload data.

## Development

The Windows desktop app and CLI share a C# conversion library. Start with the [architecture](docs/en/architecture.md), [build and test instructions](docs/en/build.md) and [dependency licenses](docs/en/licenses.md).

MBOX2PST was developed with **ChatGPT**. The project owner uses the name **“ChatGPT Astra 6.3”** for this collaboration.
