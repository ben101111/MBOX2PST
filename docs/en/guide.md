# Convert a Thunderbird archive

[English documentation](README.md) · [Deutsches Handbuch](../Handbuch.md)

MBOX2PST 0.9.0 opens in English on first use, including on German Windows systems. Choose **Deutsch** or **English** at the top right. The app saves the choice in `%LOCALAPPDATA%\MBOX2PST\language.txt` for the current Windows user. The [CLI](cli.md) has its own `--language` option.

## Start with a known archive

[Build the app](build.md) or start `MBOX2PST.exe` from the complete portable directory. Use the repository's [sample profile](../../samples/Profil) for your first run. Create a separate, writable destination on a local NTFS volume. Keep the output outside every selected source directory, the program directory and any synchronized location.

| Step | On screen | What to do |
|---|---|---|
| 1 | **Sources** | Drop `samples/Profil` into the window. Select **Analyze**. |
| 2 | **Folders** | Select **All**. Checkboxes include subfolders. Click a folder name and choose **Show metadata** to preview headers. Select **Next**. |
| 3 | **Output** | Select **Browse…** beside **Destination folder** and choose the empty destination. Keep the name `Archive`, combined output, full verification and default filters. Select **Run preflight**. |
| 4 | **Preflight** | Check selected folders, space and filenames. Use **Back** to make changes or **Start migration** to write the files. |
| 5 | **Migration** | Keep both drives connected. You can pause, resume or cancel at safe points. Closing a large PST can delay a pause. |
| 6 | **Results** | Choose **View report**, **Open destination** or **Verify again** to check the saved result. |

![Folder selection with both sample accounts](../../artifacts/Screenshots/en/22-folders.png)

The language selector is unavailable while processing. Existing notes and reports retain their original language. Changing the display language keeps message contents, source folder names and your custom filename intact. In English, enter dates as `YYYY-MM-DD`. In German, use `DD.MM.YYYY`.

### What to expect

The sample contains two accounts, eight mailboxes, 14 messages and three attachments. The single combined PST should contain ten logical folders including the account roots. Look for an empty `A/Leer` and the path `A/Projekte/München/東京`. There should be seven read messages, seven unread and no drafts.

| Message | Check against [Soll.json](../../samples/Soll.json) |
|---|---|
| 2013 | Sent on 5 March at 13:17:26 UTC. Received at 13:18:09 UTC. Adjust for the display time zone. |
| 2014 | HTML and the 68-byte inline PNG. Check the content ID and hash because the image is only one pixel. |
| 2015 | Two files, 256 and 17 bytes. Both SHA-256 values should match. |
| 2019 and 2020 | Both messages survive even though they share a Message-ID. |
| 2021 | The missing Message-ID stays empty. |

A newly generated PST has its own internal identifiers. Compare its contents with the expected values and use the manifest from that specific run to check file integrity.

## Prepare a real source copy

1. Confirm which accounts, external storage paths, deleted messages and retention rules are in scope. Record expected message counts by folder independently.
2. Check local synchronization in Thunderbird. For IMAP, compare with the server and open messages and attachments from several years while offline. A local index can exist without the underlying messages.
3. Close Thunderbird. Back up the entire profile and any separately configured stores. Preserve the originals. Opening a profile in Thunderbird may update it, so use a separate copy for inspection.
4. Add only the intended copies. Review warnings about ignored locations, missing stores, orphaned indexes and partial downloads. Maildir is unsupported. Prefer a local snapshot for network sources.
5. Check the output drive. Allow for the PST data, the working files, recovered raw data, a verification copy and a possible full retry. The preflight estimate cannot guarantee space throughout the job.

## Output choices

The application can group messages into one set or split by account, input archive, top-level folder or year. The paths inside each part preserve the source hierarchy. Folders without dates can appear in **Undated**. The target range is 1–2,048 MiB per file, with 1,024 MiB as the default. Each batch holds at most 10,000 planned entries. An indivisible message or folder overhead may exceed the target and generate a warning.

- Folder mapping renames common folders in German. It does not assign Outlook system-folder roles.
- The date filter includes both UTC calendar dates, based on the resolved send time.
- Duplicate removal compares the SHA-256 of extracted MIME within the same mailbox. Matching Message-IDs alone never trigger it.
- Messages marked as internally deleted are excluded by default. Ordinary messages in a visible Trash folder remain eligible. Only enable recovery into **Recovered** when authorized.
- Raw error recovery may expose deleted content within an ambiguous byte range. Keep it off unless needed.
- Full verification checks the output against the prepared message model. Lower levels check structure only or add metadata. For an independent source comparison, use the [reference tests](testing.md).

## Understand the result

Look for **Completed**, **Completed with warnings** or **Incomplete**. A partial PST may be present even if some messages failed. For completed processing, recognized records equal converted plus excluded plus failed. Converted messages with warnings are already part of the converted count. Items skipped during discovery are outside this equation.

| File in `Result` | How to use it |
|---|---|
| `Report.html` | Review the printable summary and global warnings. Print to PDF locally if needed. |
| `Report.json` | Inspect settings, counters, software versions and verification time. |
| `Folders.csv` | Match source folders with selections and whole-mailbox hashes. |
| `Messages.csv` | Trace each record by reference, source offset, length, target, status and warnings. |
| `Messages.jsonl` | Check the per-message verification data. |
| `Integrity.json` | Verify each PST and the message ledger against their original hashes. Keep a separate trusted copy. |
| `Purview-001.csv` | Optional [Microsoft 365 mapping](purview.md) for a single target mailbox. |

The two report CSV files use UTF-8 and a semicolon separator. Select that separator when importing them into a spreadsheet. The Purview CSV uses commas.

German runs use the original names, including `Ergebnis`, `Bericht.html` and `Nachrichten.csv`. Use either language to open these results, including those from version 0.8.0.

### Recover safely

- **Interrupted run.** With the same Windows account and machine, choose **Resume job…** and open that job's `Job.json` or `Auftrag.json`. Keep the original paths unchanged. The application rechecks the input and starts a complete rebuild in a new directory. It never appends to a partial PST. Do not import data left in `Incomplete` or `Unvollständig`.
- **Source changed.** Establish which snapshot is authoritative and analyze it again. A new job can duplicate data if you also import an earlier result.
- **Error E301.** Inspect the reported source range on a copy. A single range can cover several inseparable records. The [damaged fixture](../../samples/Fehler/Defekt) should yield two converted messages and one recorded error.
- **Failed verification.** Quarantine the output, review the ledger and regenerate it from the unchanged source. For later checks use **Verify output…** on a trusted result directory.
- **Possible duplicate after power loss.** Check all result directories before resuming. Use just one verified set. Publication and marking the previous attempt as consumed are separate operations.

PSTs, ledgers, temporary indexes, HTML reports and recovered data may contain personal information in plaintext. Windows DPAPI protects the job ticket. Use access controls, protected backups and an encrypted destination. Check a copy in [classic Outlook](outlook.md) before considering any production migration.
