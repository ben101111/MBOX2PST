# Engineering review and retests

[English documentation](README.md) · [Original review](../Review.md) · [Retest log](../../artifacts/Tests/Review-Nachtest.txt)

A separate review examined the conversion core, UI and installer scripts with synthetic mail. The reference message used a UTC send time of 13:17:26 and delivery time of 13:18:09 on 5 March 2013. Each test changed a specific property. This was an internal review with independent checks, without external certification.

| ID | Risk or original failure | Retest |
|---|---|---|
| R01 | Same-length source edits between planning and reading could introduce deleted content. | The hash on the actual read handle stopped publication, including for a body-only change. |
| R02 | A consistent-looking Content-Length enclosed a second envelope with status 0009. | The entire conflicting range was isolated. No ordinary target message appeared. |
| R03 | Mapping the name of Sent lost the sent flag. | The renamed folder contained a read message with FromMe and no Unsent. |
| R04 | Different case in the Inbox file and its .sbd partner created an extra parent. | Nested folders resolved under Inbox. Additional root mailboxes now prompt explicit selection. |
| R05 | Malformed addresses or trailing invalid text lacked warnings. | Three invalid input variants produced warnings. Valid recipients in a mixed list survived. |
| R06 | Invalid offsets and times could become an invented midnight. | Invalid Date values were rejected. A valid Received header supplied a marked fallback. |
| R07 | A sentence containing boundary text could resemble the end of a multipart. | Absent or malformed final boundaries produced an incomplete result. |
| R08 | Hashes after decoding could miss invalid Base64 or quoted-printable data. | Invalid parts were isolated, valid soft breaks decoded correctly and a subsequent intact message survived. |
| R09 | Very late cancellation could leave final-looking reports. | Controlled cancellation before publication left only the ticket and status file in the tested case. |
| R10 | Modified or reused tickets risked false recovery. | The modified ticket failed. The original rebuilt once. A second resume was refused. |
| R11 | Byte-identical mail, Unicode headers and different line endings could change counts or text. | Both instances survived with deduplication disabled. LF and CRLF worked. CR-only input remains unsupported. |
| R12 | Uncertain time zones could produce misleading historical dates. | Eight valid zone examples matched UTC. Missing, unknown and conflicting zones did not yield an apparently reliable date. |
| R13 | An extra PST and a changed report count initially escaped the follow-up check. | The checker rejected each of those changes and an appended ledger line separately. |

Outstanding risks include missing server data, ambiguous MBOX boundaries, incorrectly declared encodings, HTML rendering, unsupported proprietary properties and orphaned output after a crash. Technical verification cannot settle these cases on its own. Review the [release criteria](release.md) before considering customer data.
