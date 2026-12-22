# Test matrix for 0.8.0

[English documentation](README.md) · [Detailed German test records](../Testmatrix.md)

On the test VM, **64 of the 75 scenarios passed within the scope below**. Eight were blocked, two were not run in full and one was inapplicable. A controlled refusal or an explicitly incomplete job is the expected outcome for several negative tests. The six supplementary tests below are counted separately.

## Evidence

| Reference | Input and record |
|---|---|
| Sample | [Synthetic profile](../../samples/Profil), [expected fields](../../samples/Soll.json), [portable run](../../artifacts/Tests/Endpruefung.json) and [installed run](../../artifacts/Tests/MSI-Migration.json) |
| Scanner | [Source cases](../../tests/Source), [65 assertions](../Quellen/Quelltests.txt) and [junction test](../Quellen/Junction.json) |
| Core | [Regression program](../../tests/Regression/Program.cs) and [51 assertions](../../artifacts/Tests/Regression.txt) |
| Review | [Review results](review.md) and [retests](../../artifacts/Tests/Review-Nachtest.txt) |
| Proof and S/MIME | [Writer comparison](../PoC-Pruefung.json) and [test certificate results](../../artifacts/Tests/Smime.txt) |
| Load and CLI | [Benchmarks and methodology](testing.md), [CLI cases](../../artifacts/Tests/CLI-Release.txt), [resume](../../artifacts/Tests/Resume.json) |
| Desktop | [WPF workflow](../../artifacts/Tests/Workflow.txt), [native launch](../../artifacts/Tests/Portable-Desktop.txt), [images](../../artifacts/Screenshots) |
| Installer, Runtime and Build | [Installer test](../../artifacts/Tests/Installer-Final.txt), [runtime isolation](../../artifacts/Tests/Runtime.txt), [rebuild](../../artifacts/Tests/Rebuild-Pathmap.txt) |
| Outlook, Purview and SMB | [Outlook checks](outlook.md), [import checks](purview.md) and a controlled SMB disconnect test, pending |

## Results

| ID | Scenario | Evidence | Status | Outcome and limits |
|---|---|---|---|---|
| T001 | Extensionless MBOX | Scanner | Passed | The source record boundaries and contents matched. |
| T002 | Full Thunderbird profile | Sample | Passed | Discovery found eight mailboxes and 14 messages. |
| T003 | Multiple accounts | Sample | Passed | A and B stayed separate. |
| T004 | Nested folders | Sample | Passed | A/Projekte/München/東京 survived the round trip. |
| T005 | Empty folders and stores | Core | Passed | A/Leer and a separate empty store opened successfully. |
| T006 | Historical records | Sample | Passed | Every year from 2013 through 2026 was present. |
| T007 | German characters | Sample | Passed | Köln, München and Grüße matched. |
| T008 | International Unicode | Sample | Passed | Japanese subject and folder names matched. |
| T009 | Character sets | Sample | Passed | UTF-8, Windows-1252 and ISO-8859-1/-15 decoded as expected. |
| T010 | HTML | Sample | Passed | The 2014 HTML matched. Outlook rendering remains open. |
| T011 | Plain text | Sample | Passed | All messages matched under the documented normalization. |
| T012 | Multipart MIME | Sample | Passed | Related, alternative and mixed content was readable. |
| T013 | Inline image | Sample | Passed | CID and SHA-256 matched for the 68-byte PNG. |
| T014 | Multiple attachments | Sample | Passed | The 256-byte and 17-byte files matched. |
| T015 | Large attachment | Proof | Passed | Both reads returned the expected SHA-256 for 16 MiB. Larger files were not proven. |
| T016 | Identical filenames | Core | Passed | All 100 attachments remained distinct and matched their hashes. |
| T017 | Embedded email | Core | Passed | The converter preserved message/rfc822 as an EML attachment with a warning. |
| T018 | Signed and encrypted mail | S/MIME | Passed | Two original EML and CMS pairs matched. The test signature verified and test decryption succeeded. No trust-chain or PGP decryption test. |
| T019 | Missing Message-ID | Sample | Passed | The 2021 message kept its empty identifier. |
| T020 | Repeated Message-ID | Sample | Passed | Both the 2019 and 2020 messages remained present. |
| T021 | Identical records | Core | Passed | Both survived by default. Explicit deduplication excluded one with a reference. |
| T022 | Historical offsets | Review | Passed | Sent and received times matched distinct UTC expectations. |
| T023 | Invalid dates | Core | Passed | The fallback was marked. Invalid times were rejected. |
| T024 | Sent mail | Core | Passed | FromMe without Unsent, including after folder renaming. |
| T025 | Drafts | Core | Passed | Read and Unsent were set for the top-level Drafts case. |
| T026 | Read status | Sample | Passed | Flags matched all fourteen records. |
| T027 | Internal deletion | Core | Passed | Default exclusion and separate recovery worked. Conflicting length records were isolated. |
| T028 | Damaged MBOX | Core | Passed | Two valid messages and one recorded error. |
| T029 | Truncated last message | Core | Passed | The raw range starting at offset 1901 matched. The result was incomplete. |
| T030 | False From separator | Scanner | Passed | The body line stayed with its message. |
| T031 | Missing indexes | Scanner | Passed | The sample yielded all 14 records without .msf files. |
| T032 | Partial IMAP store | Scanner | Passed | Warnings appeared for partial content and orphaned indexes. No server comparison. |
| T033 | MBOX above 4 GiB | Load | Passed | 100,000 records in a 4,427,400,000-byte file were read back in ten parts. |
| T034 | At least 100,000 messages | Load | Passed | The 100,000 and 1,000,100 totals matched. Additional libpff sampling on the latter. |
| T035 | Automatic splitting | Core | Passed | Size, account, folder and year grouping worked. Forced re-splitting handled 1,800 attachments and a separate error. |
| T036 | Existing destination file | Core | Passed | The existing marker in Archiv_001.pst stayed intact. |
| T037 | Insufficient space | Core | Passed | Preflight refused a simulated oversized job. The volume was never filled physically. |
| T038 | Denied write access | Core | Passed | A normal Windows user received a controlled failure when the destination denied writes. |
| T039 | Cancel during conversion | Desktop | Passed | No final result directory appeared. |
| T040 | Process crash and recovery | Core | Passed | The child process exited with 76 during verification. A fresh run recovered all 14 messages. |
| T041 | Network share interrupted | SMB | Blocked | No isolated test share with controlled disconnect was available. |
| T042 | Source changes | Review | Passed | Same-length edits after analysis and before writing prevented publication. |
| T043 | Long paths | Scanner | Passed | Discovery handled paths over 260 characters. No end-to-end destination claim. |
| T044 | Folder name collisions | Scanner | Passed | Accounts and corresponding .sbd parents remained distinct. |
| T045 | Deliberate corruption | Review | Passed | Altered PST, ledger and report values were detected. |
| T046 | Reopen the PST | Sample | Passed | The independent reader found no differences on either pass. |
| T047 | Open in classic Outlook | Outlook | Blocked | A licensed classic client and isolated profile were unavailable. |
| T048 | Outlook rendering | Outlook | Blocked | Inspect HTML, inline resources and flags in the target client. |
| T049 | Outlook timestamps | Outlook | Blocked | Compare local displays with the expected UTC values. |
| T050 | Outlook attachment export | Outlook | Blocked | Save the attachments in Outlook and compare hashes. |
| T051 | Microsoft 365 import | Purview | Blocked | Mapping CSV generated. No authorized test tenant. |
| T052 | Clean Windows install | Installer | Blocked | The development VM passed. A separate clean machine is still required. |
| T053 | Uninstall preserves data | Installer | Passed | Generated PST and separate marker hashes remained unchanged. |
| T054 | Offline migration | CLI | Passed | The portable app processed the sample in a network-restricted sandbox. No physical network disconnection. |
| T055 | Native Windows scaling | Desktop | Not run | Native 100% only. Additional WPF renderings covered up to 200%. |
| T056 | Extended soak test | Load | Not run | The recorded runs lasted minutes. A multi-hour mixed workload remains open. |
| T057 | Repeated resume | Core | Passed | A consumed ticket was rejected. A separate 28,000-message restart succeeded. |
| T058 | Unchanged sources | Core | Passed | Source hashes matched before and after successful and cancelled runs. |
| T059 | Memory behavior | Load | Passed | Measured working sets stayed bounded on the tested default workloads. Optional deduplication was off. |
| T060 | Report vs PST | Sample | Passed | All 14 references, counts and checksums agreed. |
| T061 | No development tools | Runtime | Blocked | The bundled runtime worked with an isolated DOTNET_ROOT. The host still had an SDK. |
| T062 | Normal user rights | Installer | Passed | Launch and conversion worked without elevation. |
| T063 | Missing runtime | Runtime | Passed | An isolated host reported the missing runtime. The complete package returned zero. |
| T064 | Outlook architecture mismatch | Outlook | N/A | The writer has no installed Outlook COM or MAPI dependency. |
| T065 | No classic Outlook installed | Installer | Passed | Conversion succeeded. |
| T066 | Concurrent independent sources | Core | Passed | Two simultaneous jobs produced distinct results of two and three messages. |
| T067 | Cancel during verification | Core | Passed | No publication during validation or immediately before directory release. |
| T068 | Previously interrupted files | Core | Passed | A new attempt never appended to partial PSTs or reused old results as input. |
| T069 | Many small attachments | Core | Passed | 100 attachments on one record and 1,800 across a batch passed binary checks. |
| T070 | Deep MIME nesting | Core | Passed | A 48-level input caused a controlled limit error. |
| T071 | External image request | Core | Passed | HTML pointing to a local test port triggered no connection. |
| T072 | Temporary data cleanup | Core | Passed | Controlled late cancellation left no finished PST, plan index or final HTML report. Hard crashes can leave files. |
| T073 | Upgrade | Installer | Passed | A simulated 0.7.9 package upgraded to 0.8.0. Downgrade failed as expected with 1603. |
| T074 | Repeated installation | Installer | Passed | Install, repair and both removal cycles returned zero. Shortcuts and registration checked. |
| T075 | Reproducible build | Build | Passed | MSI and ZIP regenerated. With the original bytes, revision and path mapping, all 280 program files matched. |

## Additional risks

| ID | Expected result and observed outcome | Status |
|---|---|---|
| Z01 | A size retry with a duplicate and a damaged message accounted for each record once. | Passed |
| Z02 | The independent reader opened an empty store after registration of a named property. | Passed |
| Z03 | The [mixed archive](../../artifacts/Tests/Mischprofil.txt) contained 14,000 unique references and 3,000 matching attachments. | Passed |
| Z04 | [Concurrent CLI jobs](../../artifacts/Tests/Parallel.txt) produced 50,000 records in five parts each. | Passed |
| Z05 | Adding an unexpected PST to a completed result made the follow-up check fail. | Passed |
| Z06 | Changing one character of the protected job ticket prevented resume. | Passed |
