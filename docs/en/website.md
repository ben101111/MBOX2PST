# Project website

Open [website/index.html](../../website/index.html) in a browser to preview the English page locally. The HTML, CSS, icons, illustration and font work without a server or a package install. The examples describe the included 14-message test archive. The screenshot links show the original desktop UI.

## Check a release update

Update the version, platform, package names, sizes, checksum link and documentation references together. Use the tagged release URLs because a GitHub pre-release may be absent from the latest stable release endpoint.

Run `node tools/PreparePages.mjs` with Node.js 22 or newer from the repository root. The script checks internal links and local dependencies, then prepares the page in `.work/pages`. Use a clean build directory for distribution.

## Publish with GitHub Pages

The [Pages workflow](../../.github/workflows/pages.yml) runs manually on the main branch. Pushing changes does not deploy this website.

1. Review the public content and applicable provider and privacy disclosures, including [GitHub Pages IP logging](https://docs.github.com/en/pages/getting-started-with-github-pages/what-is-github-pages#data-collection). To link a separate public notice covering this site, set the Actions variable `SITE_LEGAL_URL` to its HTTPS URL. The workflow adds one **Legal notice & privacy** footer link when the variable is present. The link and its destination are public.
2. Select **GitHub Actions** as the publishing source in the repository's Pages settings. Run **Publish MBOX2PST website** from the Actions tab on `main`.
3. For a custom domain, [verify ownership](https://docs.github.com/en/pages/configuring-a-custom-domain-for-your-github-pages-site/verifying-your-custom-domain-for-github-pages) and [configure it in Pages before changing the DNS records](https://docs.github.com/en/pages/configuring-a-custom-domain-for-your-github-pages-site/managing-a-custom-domain-for-your-github-pages-site). Enforce HTTPS once the certificate is ready.

Only the generated site is uploaded. The converter, archives, reports and test data stay outside the Pages artifact.
