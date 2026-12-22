# How the converter works

[English documentation](README.md) · [German design notes](../Technik.md) · [German scanner specification](../Quellen.md)

The [WPF app](../../src/Desktop) and [command line](../../src/Cli) share a [C# core](../../src/Core). WPF runs the synchronous engine in the background. Each PST has one sequential writer. The writer operates in the same process, so a fatal writer error can end the application. Independent jobs can run in separate CLI processes.

## 1. Discover the source

The scanner reads local Thunderbird registrations and recognized profile settings. It treats `prefs.js` as data. It never executes JavaScript. Mail directories outside the selected profile need explicit selection. Account paths, `Mail` and `ImapMail` supply the hierarchy. Unrecognized or duplicate account names may need fallback names and numeric suffixes.

The scanner considers context, partner files and up to 64 KiB of initial content. An extension alone cannot identify a mailbox. It avoids known indexes, caches, password stores, earlier job directories, reparse points, device paths and alternate data streams. On Windows, volume and file identifiers distinguish hardlinks. Network file systems can behave differently.

A mailbox and its corresponding `.sbd` directory supply the parent and children. Empty files can represent empty folders. Folder names known only to an `.msf` index may be unrecoverable. Maildir and partial IMAP warnings require independent inspection. [Thunderbird profile help](https://support.mozilla.org/en-US/kb/profiles-where-thunderbird-stores-user-data) and [IMAP synchronization](https://support.mozilla.org/en-US/kb/imap-synchronization) explain the source layout and offline availability.

## 2. Identify message boundaries

The [MBOX scanner](../../src/Core/Source/MboxScanner.cs) uses 64-bit offsets, a 128 KiB read window and bounded line prefixes. It checks envelope lines together with following headers and plausible body lengths. A body line starting with `From ` alone is insufficient to establish a new message.

- A valid Content-Length must end at a plausible boundary or file end, allowing padding. A contradictory embedded message with its own status headers can cause isolation of the whole range.
- For ordinary Thunderbird or mboxrd input, the reader removes one level of quoting from escaped From lines. With confirmed length information it preserves quoting. Older formats can be ambiguous.
- The offset normally points immediately after the envelope. Length can include an MBOX padding line. Optional raw recovery captures the recorded range. The full source file remains the authoritative archive.
- CRLF and LF passed the end-to-end checks. The scanner recognizes CR, but a CR-only conversion returned an incomplete result.

## 3. Plan the job

Preflight requires an existing local NTFS destination outside the sources. The space estimate uses three times the selected mailbox bytes, 8,192 bytes per record, 1 MiB per preview group and a 32 MiB reserve. A restricted job directory contains a Windows DPAPI CurrentUser ticket and temporary position indexes. The core compares source SHA-256 values before processing, on the handles used for conversion and before final publication.

Job ID, mailbox index and byte offset identify an instance. A Message-ID can be missing or shared. The named property `MboxPstSource` carries the instance reference in the PST. Optional duplicate removal compares extracted MIME bytes within one mailbox. Its memory requirements can grow with the number of unique records.

## 4. Map MIME to MAPI

[MimeKit.Core](https://www.nuget.org/packages/MimeKit.Core/5.2.0) parses the message. The table summarizes the [field-level design](../Technik.md) and Microsoft's [PST](https://learn.microsoft.com/en-us/openspecs/office_file_formats/ms-pst/) and [MIME conversion](https://learn.microsoft.com/en-us/openspecs/exchange_server_protocols/ms-oxcmail/77b8b4dc-546e-4cde-a2e0-c160c6772578) references. Property IDs are hexadecimal.

| Input | Target and fallback |
|---|---|
| Subject and original headers | Subject 0037, derived topic and transport headers 007D. Header text uses UTF-8 or Latin-1 fallback. A PST is not a byte-for-byte EML archive. |
| From and Sender | First usable From mailbox, falling back to Sender. Extra or conflicting sender data stays in headers with a warning. |
| To, Cc and Bcc | Recipient-table roles 1, 2 and 3. Groups are expanded. Missing Bcc data cannot be inferred. |
| Reply-To, Message-ID, In-Reply-To and References | 0050 display text, 1035, 1042 and 1039. Absent IDs stay absent. Binary reply-recipient entries are not reconstructed. |
| Sent and received times | Date maps to 0039. The first usable Received timestamp maps to 0E06. A missing value may use the other with a warning. If both are missing, a recognizable Thunderbird envelope may supply a flagged UTC estimate. Otherwise the record fails. |
| Zones and file times | Ambiguous or invalid zones are rejected. No assumed local zone or silent conversion-time fallback. 3007 and 3008 approximate unavailable creation and modification times using delivery time. |
| Thunderbird status | Read, FromMe and Unsent map to 0E07 flags. Recognized top-level Sent and Drafts folders influence status. Flagged uses 1090, reply and forward state use 1081. Ordinary mail uses IPM.Note. |
| Deletion and partial records | Exclude internally deleted records by default. Explicit recovery places them in a separate branch. Partial local objects can fail with E301. |
| Text, HTML and multipart | First suitable text body and HTML variant. HTML uses UTF-8. Conflicting HTML charset declarations may affect client display. |
| Binary and inline parts | Decoded bytes, name, MIME type and available content ID. TNEF, calendar and RTF parts are carried as binary files without specialized conversion. |
| Nested messages, S/MIME and PGP | Nested email is serialized as EML. Detected protected messages receive an additional Original.eml and a warning. The product does not decrypt mail or validate signatures. |
| Tags, importance and sensitivity | Preserve available header context. Full Outlook categories, spam state and application-specific message classes are outside the verified mapping. |

### Processing limits

One raw message can occupy up to 192 MiB, headers up to 1 MiB. The mapper limits recipients to 1,000, MIME parts to 1,000, MIME depth to 32 and ordinary attachments to 250. Several in-memory copies of an individual message are possible. The PST reader limits verification depth to 128.

## 5. Write and verify

[PstBuilder 1.3.0](https://www.nuget.org/packages/PstBuilder/1.3.0) creates new Unicode version 23 files. Its output passed independent tests with historical dates and binary attachments. A second writer configuration failed to open with libpff. The product uses [Meziantou.Framework.Email 1.0.4](https://www.nuget.org/packages/Meziantou.Framework.Email/1.0.4) for reading. For a completely empty store, the code accesses PstBuilder's private `_named` field to register the named property. This version-sensitive workaround requires retesting after every writer update.

The writer handles batches of at most 10,000 planned records. It measures each closed part and retries an oversized batch in halves, rolling back ledger, duplicate decisions and counters. The first part carries planned empty folders. A single record or folder overhead may exceed the size target. The output report lists actual sizes.

| Level | Comparison |
|---|---|
| Structure | Unicode format, IPM subtree, expected paths, instance references, counts and reader validation. |
| Metadata | Adds subject, sender, recipient roles, time values, flags and selected headers. |
| Full | Adds text and HTML hashes, attachment names, MIME types, CIDs, lengths and SHA-256 of decoded bytes. |

The full comparison starts after MIME decoding. An error shared by parsing and mapping might escape it. A separate [independent test](testing.md) compares known source values and libpff output.

## 6. Publish and resume

The engine renames `Incomplete` to `Result` (`Unvollständig` to `Ergebnis` in German) after verification and final input checks. A structurally valid partial output can still contain fewer messages because some records failed. Always read the job status. A structural or content mismatch blocks publication.

`Integrity.json` (`Integritaet.json` in German) binds PST files and the JSONL ledger with SHA-256. A follow-up check also compares file lists, report metadata and counters. Hashes only help if the reference is trustworthy. Store an independent copy. Resuming validates the original paths and data before rebuilding everything in a new job. It checks folder collisions using the original naming rules. Version 0.8.0 job files default to German rules. Power failure between publication and marking the previous ticket as consumed can leave multiple candidate results. See the [recovery procedure](guide.md#recover-safely).
