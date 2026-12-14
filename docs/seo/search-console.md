# Google Search Console and Bing Webmaster Tools: launch-day steps

Owner: SEO specialist. What needs a person is marked **(owner)**: a Google account and a Microsoft account, and pasting
one value. Everything else is a script or a check the team runs. Background: docs/seo/technical-audit-2026-12.md.

Two separate sites, two separate properties in each tool: **complicequebec.ca** and **compliceontario.ca**. Never one
property for both: each province's results, sitemaps and errors are read on their own.

## Before launch day (any time once the domains point to Azure)

Verification can be done while the site is still private: it only proves the domain is ours. Doing it early gives
Search Console a few days of data about the private state (all "Excluded by noindex", which is expected).

1. **(owner)** Have a Google account for the business (pending owner task: Google account for sign-in) and a Microsoft
   account (the Microsoft 365 account works).
2. **(owner)** Open https://search.google.com/search-console, *Add property*, choose **Domain** (not URL prefix), type
   `complicequebec.ca`. Google shows a TXT value `google-site-verification=…`. Copy it. Do not click Verify yet.
3. Run, with that value (the script keeps every TXT value already on the domain: Microsoft 365 `MS=…`, Azure email
   ownership, SPF; it only adds Google's):

   ```powershell
   ./scripts/azure-domain.ps1 -Domain complicequebec.ca -Jurisdiction QC -SkipWeb -SkipEmail `
       -GoogleSiteVerification "google-site-verification=PASTE_VALUE"
   ```

   Add `-Microsoft365` only if the domain uses Microsoft 365 mail (it is already part of the zone either way).
4. **(owner)** Back in Search Console, click **Verify**. If it fails, wait 15 minutes and retry (DNS spreading).
   Check from a terminal: `Resolve-DnsName complicequebec.ca -Type TXT -Server 8.8.8.8` lists the Google value next
   to the `MS=` and `v=spf1` values.
5. Repeat 2 to 4 for `compliceontario.ca` with `-Jurisdiction ON`. Google gives a different value per domain.
6. **(owner)** Bing: open https://www.bing.com/webmasters, sign in, choose **Import from Google Search Console** and
   pick both properties. Bing then verifies through Google, with no DNS change. If import is not offered, choose
   *Domain* verification by CNAME: Bing shows a code; run
   `./scripts/azure-domain.ps1 -Domain complicequebec.ca -Jurisdiction QC -SkipWeb -SkipEmail -BingCname CODE`
   and click Verify (same for Ontario).
7. In both tools add the team (the SEO specialist's account if separate) as **Full** user, not Owner.

## Launch day (the Director opens the site)

Order matters: open the site first, then tell the search engines.

1. Open the site: `./scripts/azure-provision.ps1 -Public` (sets `Seo__NoIndex=false`; nothing else changes).
2. Check each domain, in a private browser window or with `curl -sI`:
   - `https://complicequebec.ca/fr` has **no** `X-Robots-Tag` header and no `<meta name="robots" content="noindex">`.
   - `https://complicequebec.ca/robots.txt` no longer says `Disallow: /` alone and ends with
     `Sitemap: https://complicequebec.ca/sitemap.xml`.
   - `https://complicequebec.ca/sitemap.xml` answers 200 and lists only `https://complicequebec.ca/…` addresses.
   - View source of a guide (`/fr/guides/indemnite-de-vacances-quebec`): `<link rel="canonical"
     href="https://complicequebec.ca/fr/guides/indemnite-de-vacances-quebec">`, three `hreflang` links on the same
     domain, and the JSON-LD blocks.
   - `https://complicequebec.ca/fr/account/signin` still says noindex (header and meta).
   - The azurewebsites.net address still says noindex (it must never be listed).
   - Same for `compliceontario.ca` (`/en`, `/en/guides/vacation-pay`).
3. **(owner, or the team with Full access)** Search Console, property complicequebec.ca → *Sitemaps* → submit
   `https://complicequebec.ca/sitemap.xml`. Same for Ontario with its own sitemap. Status should read "Success" within
   a day; the count of discovered pages should match the sitemap (about 2 × the number of public pages).
4. *URL inspection* → *Request indexing* for the most important pages, French and English, about 10 per site per day
   (Google's daily limit): home, `/tools/which-rules-apply`, `/guides`, `/pricing`, then the guides with the most
   search demand (docs/research).
5. Bing Webmaster Tools → *Sitemaps* → submit both sitemaps. Bing also reads them from robots.txt.
   IndexNow is not needed (Bing reads the sitemap; IndexNow would need a key file and a ping on each change).
6. Rich results check: https://search.google.com/test/rich-results on one guide per site (Article, BreadcrumbList)
   and on the home page (Organization). Fix any error before the next deploy.

## The weeks after launch

- Week 1: Search Console → *Pages*: "Indexed" grows; "Excluded by noindex" holds only app, account and link pages.
  Any public guide in "Excluded" or "Crawled, currently not indexed" goes to the SEO backlog.
- Week 1: *International targeting* is gone from Search Console; check hreflang with the URL inspection of a guide
  ("Alternate page with proper canonical tag" is normal for the other-language page).
- Monthly: *Performance* per site and language (filter by page `/fr/` or `/en/`): queries, clicks, position.
  The content writer gets the queries with impressions but no page that answers them.
- Every new guide is in the sitemap at the next deploy (it reads the guide JSON); no manual step.
- If a domain changes (it should not): never move a property; add the new domain, use the *Change of address* tool.

## What the setting controls (for the record)

| `Seo__NoIndex` | robots.txt | sitemap.xml | `X-Robots-Tag` on public pages |
|---|---|---|---|
| `true` (private, today) | `Disallow: /`, no sitemap | 404 | `noindex, nofollow` |
| `false` (public) | private areas closed, names the sitemap | the province's public pages | none |

Private pages (app, account, signing links, email links, error) say noindex in both cases. Hosts that are not a
province domain (azurewebsites.net) stay private in both cases.

Before the launch, `Seo__IndexAllowList__QC` may open some page groups of the Québec site while `Seo__NoIndex` stays
`true`: those pages lose their noindex and fill the Québec sitemap, Ontario stays closed. Value, groups and the
owner's steps for complicequebec.ca: docs/seo/search-console-steps.md.
