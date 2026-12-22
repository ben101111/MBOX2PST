# MBOX2PST 0.9.0 · Release assessment

[English documentation](README.md) · [Original release report](../Freigabe.md) · [German requirements and risk register](../Anforderungen.md)

**This is a functional development build for controlled trials with archive copies.** Do not remove or replace a customer's source archives based on these results. The test evidence establishes a local conversion path for known inputs. Acceptance on the actual target systems remains open.

## What this version delivers

- An English-first WPF desktop client and CLI for Windows 11 x64. The desktop language menu remembers your selection. Use `--language de` for German CLI output. Both use a shared C# engine. The self-contained portable and MSI builds include .NET 10.
- Read-only discovery of local Thunderbird MBOX data, including accounts, empty folders, `.sbd` nesting, international names and multiple independent sources.
- Folder selection, preview, UTC filters, job planning, size and logical grouping, optional deduplication, separate recovery of internally deleted messages and optional raw error export.
- New Unicode PST files, a second reader for verification, per-message accounting, checksums, a protected restart ticket and local import mapping for one Microsoft 365 target.
- [Build scripts](../../tools), [synthetic data](../../samples), [test programs](../../tests), [test evidence](../../artifacts/Tests) and [screenshots](../../artifacts/Screenshots). The repository excludes local release packages, temporary build directories and generated PSTs.

## Upgrading from 0.8.0

- English is the default even on German Windows systems. Choose **Deutsch** before analyzing a source for German output and the original naming scheme.
- English results use `Result`, `Report.html`, `Report.json`, `Messages.csv`, `Folders.csv`, `Messages.jsonl` and `Integrity.json`. Exit codes and JSON property names are unchanged for scripts. Filter dates on the CLI remain ISO dates.
- Both languages support German result folders and protected `Auftrag.json` tickets. English jobs create `Job.json`. Resume on the original machine as the same Windows user.
- The [0.8.0 test matrix](test-matrix.md) is historical. See [0.9.0 checks](testing.md) for the current test scope.

## Release criteria

| Priority | Requirement | Evidence and remaining work |
|---|---|---|
| P0 · Source protection | Preserve original bytes, handle ambiguous ranges, avoid implicit links and detect changed sources. | Tests checked hashes, hardlinks, junctions, malformed records and edits. Offline IMAP gaps and undetectable missing inputs require an independent source inventory. |
| P0 · Message fidelity | Keep account separation, message instances, timestamps, roles, HTML and attachments. | Reference and mixed-archive comparisons passed for the supported fields. The [mapping](architecture.md) describes fallbacks and unsupported metadata. |
| P0 · Target integrity | Produce a readable Unicode store and validate the contents in each intended client. | Two readers checked the references. Classic Outlook acceptance is still blocked. |
| P0 · Recovery | Prevent premature publication and avoid appending to partial stores. | An interrupted child process was rebuilt and a second resume refused. A power loss between separate filesystem operations may leave multiple candidate results. |
| P0 · Scale and privacy | Process large local archives with bounded working sets and no service login. | Tests covered a single 10.91 GB file and a separate million-message run. The optional duplicate index grows with the number of unique records. |
| P1 · Deployment | Install, upgrade, repair and remove the app without losing output. | The 0.8.0 tests used a simulated 0.7.9 predecessor. Clean Windows and non-100% native scaling remain open. |
| P1 · Operations | Provide clear reports, account for exclusions and prepare import mapping. | HTML, CSV, JSON, JSONL and local Purview CSV output exist. A real Microsoft 365 import remains blocked. |
| P2 · Additional tools | Support automation, offline analysis and independent checking. | CLI commands, sample tests, replay checks and documented benchmarks are included. 50 and 100 GiB workloads are untested. |
| P3 · Separate projects | Central user management, account provisioning, licensing servers or direct cloud migration. | Outside the scope of this build. |

## Next acceptance steps

1. Open a verified copy in [classic Outlook](outlook.md) under a licensed isolated profile. Reject a repair prompt, incorrect flags, lost attachments, display errors or unexplained count differences.
2. Repeat setup, offline execution, restart and removal on a clean Windows 11 machine without a development SDK. Verify native scaling, keyboard access and operation as a standard user.
3. Interrupt a controlled SMB test source and check safe failure and recovery. Exercise longer mixed workloads, large attachments and low-space conditions separately.
4. For Microsoft 365, use an authorized test tenant and compare the final mailbox with the [independent sample](testing.md). Keep this decision separate from local PST validation.
5. Review the [distribution terms](licenses.md), signing process and update model before wider deployment. The supplied development packages are unsigned.

For the measured outcomes, see the [75 scenarios and six supplementary tests](test-matrix.md) and [review findings](review.md).
