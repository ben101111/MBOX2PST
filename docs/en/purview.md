# Prepare a Microsoft 365 test import

[English documentation](README.md) · [Deutsch](../Purview.md)

**T051 is blocked.** The converter generates a local mapping file. No Microsoft 365 tenant was connected and no online import has been verified. This guide describes a separate, authorized pilot with synthetic data. Review [Microsoft's import overview](https://learn.microsoft.com/en-us/purview/pst-import-overview) and [network upload procedure](https://learn.microsoft.com/en-us/purview/pst-import-network-upload) before each job.

## Before staging files

- Use an approved test tenant and a previously empty destination. Check the operator's **Mailbox Import Export** and **Mail Recipients** roles, target licenses, quotas, archive activation and [folder limits](https://learn.microsoft.com/en-us/exchange/recipients-in-exchange-online/message-and-recipient-limits#mailbox-folder-limits).
- Verify each part, its hash and message count. Avoid mixing data for different targets. `--mailbox test@example.org` creates a mapping for one destination. Add `--archive` only for an active online archive. Use separate jobs for separate mailboxes.
- Check current service limits. The recorded planning guidance recommends files up to 20 GB each, excludes items over 150 MB and disallows 300 or more levels. The original source size can differ from the final item size. Review large items separately.
- Document retention settings, `RetentionHoldEnabled` and `MaxReceiveSize`. The service can change the receive limit and pause retention processing. Restoring processing can cause older messages to expire. Coordinate with the retention owner.

## Pilot workflow

1. In [Microsoft Purview](https://purview.microsoft.com/), create a network-upload import job. Protect the tenant-specific SAS URL as a secret. Keep it out of tickets, logs, screenshots and this repository.
2. Stage only approved PST copies in an isolated directory. Exclude reports, job tickets, raw files and data from any other tenant. Use the AzCopy version offered by the import wizard. After upload, verify the filenames, relative paths and counts.
3. Review the mapping as plain text. Preserve the full header and the four trailing empty fields for these Unicode files. Use the exact casing of uploaded paths and unique filenames. Keep the local batches to 499 mappings plus one header.

```csv
Workload,FilePath,Name,Mailbox,IsArchive,TargetRootFolder,ContentCodePage,SPFileContainer,SPManifestContainer,SPSiteUrl
Exchange,,Archive_001.pst,test@example.org,FALSE,/Thunderbird,,,,
Exchange,Older,Archive_002.pst,test@example.org,TRUE,/Thunderbird,,,,
```

An empty FilePath means the container root. Otherwise specify the relative folder without `ingestiondata`. FALSE routes to the primary mailbox and TRUE to the online archive. `/Thunderbird` keeps a separate destination root. A bare slash can merge matching folders. Replace the sample values with authorized test targets before use.

4. Validate the CSV and investigate every error before starting the import. For the reference pilot, include the complete fixture. Record any deliberate [filters](https://learn.microsoft.com/en-us/purview/pst-import-filter-data).
5. Preserve the job ID, per-file results, skipped items and errors. Compare all 14 messages and three attachments with [the reference values](../../samples/Soll.json). Check folder destinations, dates, status and recipient roles.
6. Investigate discrepancies before retrying. Microsoft's [import FAQ](https://learn.microsoft.com/en-us/purview/pst-import-faq) describes duplicate handling. A different target or newly generated PST may introduce duplicates. Check the final mailbox settings and resolve any retention changes with the responsible administrator. Remove temporary access when appropriate.
