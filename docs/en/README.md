# MBOX2PST documentation

[Project home](../../README.md) · [Deutsche Projektseite](../../README.de.md)

These guides cover version 0.9.0 for Windows 11 x64. Start with a synthetic profile and review the [release assessment](release.md) before trying your own archive. The desktop app, CLI and reports use English by default. Choose **Deutsch** in the top-right menu or pass `--language de` to the CLI. Historical test logs retain their original language.

## Use the converter

| Guide | What you will learn |
|---|---|
| [Build and install](build.md) | Set up the SDK, build the portable app and MSI, install per user and rerun checks. |
| [Desktop walkthrough](guide.md) | Follow the six screens, compare the sample with its expected values, read the reports and recover an interrupted job. |
| [Command line](cli.md) | Analyze, plan, convert, verify and resume jobs using PowerShell. Includes all flags and exit codes. |
| [Classic Outlook](outlook.md) | Validate a disposable copy against the original dates, attachments, flags and folder tree. |
| [Microsoft 365](purview.md) | Review a Purview CSV, prepare an authorized test import and reconcile the target mailbox. |

## Understand the evidence

| Document | Scope |
|---|---|
| [Architecture and field mapping](architecture.md) | Source discovery, MBOX boundaries, MIME and MAPI, splitting, verification and recovery. |
| [Independent checks and benchmarks](testing.md) | Test data, measurements, limitations and reproduction steps. |
| [Test matrix](test-matrix.md) | All 75 requested cases, six supplemental tests and links to the original results. |
| [Engineering review](review.md) | Thirteen findings, corrective actions and remaining risks. |
| [Release assessment](release.md) | Supported scope, requirements and pending acceptance tests. |
| [Third-party licenses](licenses.md) | Runtime packages, independent test tools and distribution considerations. |
| [Project website](website.md) | Preview the English download page and prepare a GitHub Pages deployment. |

## Explore the source

The [desktop project](../../src/Desktop) and [CLI](../../src/Cli) both use the [conversion core](../../src/Core). The [test projects](../../tests) include independent validation and fixture generators. The [sample archive](../../samples/Profil) contains artificial messages only. The [screenshots](../../artifacts/Screenshots) and [logs](../../artifacts/Tests) capture the original test runs. Never attach real mailbox data, job tickets, recipient lists or access URLs to a bug report.
