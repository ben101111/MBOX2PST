# Acceptance test in classic Outlook

[English documentation](README.md) · [Deutsch](../Outlook.md)

**T047–T050 are blocked.** The test VM had new Outlook and no licensed classic client with an isolated profile. No Outlook version has been approved for this build. Record the Windows version, Outlook edition, version, architecture and time zone for each target environment. Test x86 and x64 separately when both are needed.

1. Prepare an isolated test account without production mail. On supported versions, follow [Microsoft's instructions for a profile without email](https://support.microsoft.com/en-us/outlook/use-outlook-without-an-email-account). Keep production synchronization disabled in the test environment.
2. Run the [sample conversion](../../README.md). Verify the original against its manifest. Create an identical local copy away from synchronized directories. Outlook can modify a PST simply by opening it.
3. In classic Outlook select **File → Open & Export → Open Outlook Data File** and select the copy. A repair prompt, unexpected empty store or read error fails the check. Do not repair the reference file.
4. Before reading messages, compare the tree and flags with [the expected data](../../samples/Soll.json). Expect two accounts, ten logical folders, seven read and seven unread messages and no drafts. Record any additional Outlook system folders separately.
5. Check every message, including recipient roles, sent mail, Unicode names and text. On 5 March 2013 the reference times are 13:17:26 UTC sent and 13:18:09 UTC received. Compare local display times after conversion. For 2014 verify HTML, CID and the one-pixel image. Save the two 2015 attachments without opening them and compare their SHA-256 values.
6. Close the store, fully exit Outlook, restart it and open the copy again. Check counts, sample contents and whether any repair was required. Record changes to read flags caused by your inspection.

The optional [COM test](../../tests/Independent/Test-Outlook.ps1) expects an active, empty `MBOX2PST-QS` profile with the test copy already mounted. It has passed syntax checks only. Run it in an approved Windows PowerShell 5.1 environment. Do not relax security policy to run it. Save results, hashes, screenshots and discrepancies separately for each tested client.

See [Microsoft's PST opening instructions](https://support.microsoft.com/en-us/outlook/open-and-close-outlook-data-files-pst) for the applicable client requirements. [Microsoft 365 ingestion](purview.md) is a separate acceptance test.
