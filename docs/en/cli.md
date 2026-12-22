# Command-line reference

[English documentation](README.md) · [Deutsch](../CLI.md)

`MBOX2PST.Cli.exe` and the desktop app share the same conversion engine. Command names, flags and JSON property names are in English. The CLI starts in English for every invocation, independently of the desktop preference. Use `--language de` to emit German help, progress, errors, statuses, filenames and reports. The explicit English option is `--language en`. Use exit codes and structured counts in scripts. Conversion starts immediately.

## Upgrading scripts from 0.8.0

Add `--language de` to retain German names such as `Archiv_001.pst`, `Ergebnis` and `Bericht.json`. In English these become `Archive_001.pst`, `Result` and `Report.json`. The output contains `Directory`, `Files` and numeric counters in both languages. Read these fields instead of building paths from status text. Dates on the command line always use `YYYY-MM-DD`. Running `verify` and `resume` accepts existing German jobs in both modes.

```powershell
.\MBOX2PST.Cli.exe --help
.\MBOX2PST.Cli.exe --help --language de
```

## Analyze, plan and convert

Run the following PowerShell examples from the repository root after [building](build.md). The example uses only the synthetic profile.

```powershell
$cli = './artifacts/Local/Portable/MBOX2PST.Cli.exe'
$source = './samples/Profil'
$dest = (New-Item -ItemType Directory -Force -Path ".work/demo-$([guid]::NewGuid())").FullName
& $cli analyze $source
& $cli plan $source --output $dest --split account
```

Check the proposed paths and warnings before running the next block. The plan probes write access in the destination. Its file list is an estimate. Supply the same options to the conversion.

```powershell
$raw = & $cli convert $source --output $dest --split account --check full --json --quiet
$exit = $LASTEXITCODE
if ($exit -notin 0,3,4) { throw "Conversion failed with exit code $exit" }
$job = $raw | ConvertFrom-Json
$job | Format-List Status, Directory, Converted, WithWarnings, Excluded, Failed
if ($exit -ne 0) { Write-Warning 'Inspect all warnings and failed records before use.' }
if ($job.Directory) {
    & $cli verify $job.Directory
    if ($LASTEXITCODE -ne 0) { throw 'Integrity check failed' }
}
```

Expect two PSTs containing seven messages each. The `verify` command expects the entire result directory, including its manifest and reports. It checks consistency of that job. It cannot certify arbitrary third-party PST files or override earlier warnings.

## Commands and flags

| Invocation | Purpose |
|---|---|
| `analyze SOURCE [SOURCE …]` | Scan files, profiles or directories. Use the logical paths from this output for folder selection. |
| `plan SOURCE [SOURCE …] --output DIR` | Check source, space and destination. Preview grouping and expected parts. |
| `convert SOURCE [SOURCE …] --output DIR` | Create a separate job in an existing local NTFS directory outside all sources. |
| `verify RESULT_DIR` | Reopen the job's PSTs and compare structure, checksums and key counters. |
| `resume PATH_TO_JOB.JSON` | Revalidate sources and rebuild an interrupted job in a new directory under the same Windows account. |

Use `--help` for built-in help. `--json` writes UTF-8 JSON to standard output. Progress and diagnostics use standard error. `--quiet` suppresses progress.

| Planning and conversion option | Meaning |
|---|---|
| `--folder A/Projekte --folder B/Inbox` | Repeat to include each path and its descendants. Without this option all recognized folders are selected. The example converts eight sample messages and excludes six. |
| `--from 2014-01-01 --to 2016-12-31` | Inclusive UTC send dates. The example selects three messages from the full sample. |
| `--name Archive` | Output filename stem without extension. The default is `Archive`. |
| `--split together` | One logical set. Other modes are `account`, `archive`, `topfolder` and `year`. Every mode can create additional parts. |
| `--max-mib 1024` | Target size per part, 1–2,048 MiB. Check the actual sizes in the report. |
| `--check full` | Default check including bodies and attachments. `metadata` and `structure` reduce coverage and produce a warning. |
| `--map` | Rename standard folders in German. |
| `--deduplicate` | Exclude byte-identical MIME instances within the same mailbox. Off by default. |
| `--recover-deleted` | Recover internally deleted messages separately. Off by default. |
| `--save-errors` | Save affected byte ranges, potentially including deleted content. Off by default. |
| `--customer TEXT`, `--project TEXT`, `--technician TEXT` | Optional report fields. Arguments can appear in process lists and command history. |
| `--mailbox test@example.org` | Generate a local Purview CSV for one destination. Add `--archive` to target the enabled online archive. No upload takes place. |

Multiple source paths are processed in the given order. Preserve this order across runs because colliding account names receive numeric suffixes. Use only inputs, job tickets and result directories you trust.

## Exit codes

| Code | Action |
|---|---|
| 0 | Requested operation succeeded. Check the original migration report even after a successful later verification. |
| 1 | Processing failed. Check paths, permissions, source changes, ticket state and integrity. |
| 2 | Correct the invocation, unknown folder, invalid date or unsupported option. |
| 3 | Review warnings, differences or reduced verification coverage. |
| 4 | Incomplete conversion or analysis without usable mailboxes. Inspect the error list. |
| 130 | The process acknowledged cancellation. Wait for it to exit before resuming. |

Press Ctrl+C once for a controlled cancellation. Abrupt termination may leave an older status and partial files. See [recovery instructions](guide.md#recover-safely) and the [CLI regression script](../../tests/Cli/Test-Cli.ps1).
