# Components and licensing

[English documentation](README.md) · [Deutsch](../Lizenzen.md)

The repository does not include a project-wide open-source license for MBOX2PST. The following licenses apply to the individual third-party components. Publishing the source does not assign those licenses to the project as a whole. See [GitHub's guide to licensing a repository](https://docs.github.com/en/repositories/managing-your-repositorys-settings-and-features/customizing-your-repository/licensing-a-repository).

## Runtime dependencies in the tested build

| Component | Purpose | Notices |
|---|---|---|
| [PstBuilder 1.3.0](https://www.nuget.org/packages/PstBuilder/1.3.0) | Writes new Unicode PSTs | [MIT](../Lizenzen/PstBuilder.txt) |
| [MimeKit.Core 5.2.0](https://www.nuget.org/packages/MimeKit.Core/5.2.0) | Decodes and parses MIME | [MIT](../Lizenzen/MimeKit.txt) |
| [Meziantou.Framework.Email 1.0.4](https://www.nuget.org/packages/Meziantou.Framework.Email/1.0.4) | Reopens and checks the written files | [MIT](../Lizenzen/Meziantou.txt) |
| .NET and Windows Desktop runtimes 10.0.16 | Self-contained x64 runtime and WPF | MIT and the notices supplied with the runtime packs |
| System.Security.Cryptography.ProtectedData 10.0.16, System.Security.Cryptography.Pkcs 11.0.1 and System.Formats.Asn1 11.0.1 | Windows data protection and supporting libraries | MIT package metadata and package notices |

The [build](build.md) creates `Portable/SBOM.csv` and a `Portable/Licenses` directory. Preserve all copyright, license and third-party notices when distributing covered components. Entries without an upstream package hash correspond to missing hash fields in the generated dependency manifest. The package checksums are listed separately in `SHA256SUMS.txt`.

## Test tools

The test VM used Mozilla Thunderbird 162.0, [CPython 3.14.11](https://www.python.org/downloads/release/python-31411/) and [libpff-python 20261030](https://pypi.org/project/libpff-python/20261030/). The latter two are optional independent test tools with their own licenses, the Python Software Foundation license and LGPL-3.0-or-later respectively. The [test setup](../../tests/Independent/Install-Reader.ps1) verifies pinned hashes. These tools are absent from the portable directory and MSI.

The converter does not require a paid PST writer subscription. Windows, Outlook, Microsoft 365 and any signing certificate have separate terms. Check the actual target environment and the intended distribution before deployment.
