# complicequebec.ca in Google Search Console and Bing Webmaster Tools, before the launch

Owner: SEO specialist. Written 2026-12-14 after the Director's decision: open only the Québec site's public pages to
search engines before the public launch; everything else stays noindex. The launch-day steps for both sites stay in
docs/seo/search-console.md.

What needs a person is marked **(owner)**: signing in to Google and Microsoft, clicking in their tools, and copying
one value back to the Director. Everything on Azure (the app setting, the DNS record) is done by the Director with
the scripts. Nobody else types anything into the Azure portal.

## 1. What is open, what is not (for the record)

The app keeps `Seo__NoIndex=true`. A new setting names the page groups of one province's site that may be listed
while the site is private. It is empty by default (so nothing changes until it is set), and it is ignored once the
site is public (`Seo__NoIndex=false` lists every public page of both sites, as before).

**The value the Director sets on Azure** (app setting of the web app, nothing else changes):

| Name | Value |
|---|---|
| `Seo__IndexAllowList__QC` | `home,pilot,guides,tools,pricing,accountants,user-guide` |

```powershell
. ./scripts/azure/AzureNames.ps1
$n = Get-CompliceAzureNames
az webapp config appsettings set --name $n.WebApp --resource-group $n.ResourceGroup `
    --settings "Seo__IndexAllowList__QC=home,pilot,guides,tools,pricing,accountants,user-guide" --only-show-errors | Out-Null
```

`scripts/azure-provision.ps1` merges its settings with those already there, so a later run keeps this one. To close
the Québec pages again: `az webapp config appsettings delete --name $n.WebApp --resource-group $n.ResourceGroup
--setting-names Seo__IndexAllowList__QC`. A name that is not a group is said as a warning in the app log at start,
and opens nothing.

The groups (paths after `/fr` or `/en`; the code is `SeoRules.IndexGroups`):

| Group | Pages | In the Québec value |
|---|---|---|
| `home` | `/fr`, `/en` | yes |
| `pilot` | `/pilot` | yes |
| `guides` | `/guides` and every guide | yes |
| `tools` | `/tools`, every free calculator, the quiz `/tools/which-rules-apply` | yes |
| `pricing` | `/pricing` | yes |
| `accountants` | `/for-accountants` | yes |
| `user-guide` | `/user-guide`, `/guide-utilisation` and their pages | yes |
| `business-support` | `/for-business-support` | no |
| `obligations` | `/obligations` and each rule page | no |
| `help` | `/help`, `/help/where-to-get-a-person` | no |
| `news` | `/news` and each item | no |
| `legal` | `/terms`, `/privacy`, `/disclaimer` | no |

With that value:

| | complicequebec.ca, pages of the groups above | complicequebec.ca, every other page | compliceontario.ca | the azurewebsites.net name |
|---|---|---|---|---|
| `X-Robots-Tag` header | none | `noindex, nofollow` | `noindex, nofollow` | `noindex, nofollow` |
| `<meta name="robots">` | none | `noindex` | `noindex` | none (the header says it) |
| canonical and hreflang | on complicequebec.ca, both languages open | none | none | (not listed anyway) |
| sitemap.xml | lists them (and only them) | not listed | 404 | 404 |
| robots.txt | open, names `https://complicequebec.ca/sitemap.xml` | open (see below) | `Disallow: /` | `Disallow: /` |

Never listed, whatever the setting: the app, admin, sign-in and account pages, signing links, email and newsletter
links, the error page, calendar links (`SeoRules.PrivateAreas`). robots.txt keeps closing the signed-in and token
areas.

Decisions, and why:

- **robots.txt on Québec is the public one, not "Disallow: /" with Allow lines.** A page that says noindex must stay
  crawlable, or the crawler never reads the noindex: a page closed by robots.txt but linked from an open guide can be
  listed as a bare address ("Indexed, though blocked by robots.txt"). The pages left out are kept out by their
  noindex header and tag, which the crawler reads.
- **Legal pages stay noindex** (terms, privacy, disclaimer). Nobody searches for them, they have not yet been read by
  a lawyer (docs/legal-review.md) and we would rather not see pieces of them as search snippets. They stay
  crawlable and linked from every page's footer, so visitors and search engines still find them. Add `legal` to the
  value if a review tool asks for them.
- **Rule pages (`obligations`), help, news and the support-organization page stay noindex** because the decision
  named the pages above only. `obligations` is the next candidate: rule pages are good search pages. One word in the
  value adds them.
- **Ontario stays wholly private.** Québec content is never on the Ontario domain, and the Québec pages' canonical and
  hreflang name only complicequebec.ca addresses whose other-language page is also open (every group is open in both
  languages), so no open page points to a noindex page.
- **The pilot page** is left out of the sitemap once the site is public (the programme lasts a few weeks), but is in
  it now, because the `pilot` group is open: it is the page this opening is for (docs/marketing/first-3-pilots.md).

## 2. Google Search Console: domain property for complicequebec.ca

Do this once the value above is set and deployed. Verification only proves the domain is ours; it can be done at
any time.

1. **(owner)** Sign in to Google with the business's Google account (pending owner task: Google account), open
   https://search.google.com/search-console and click **Add property**.
2. **(owner)** Choose **Domain** (the left box, not "URL prefix"), type `complicequebec.ca` (no https, no www) and
   click **Continue**.
3. **(owner)** Google shows "Verify domain ownership via DNS record", record type **TXT**, and a value that looks like
   `google-site-verification=AbCdEf1234567890_xyz-AbCdEf1234567890`. Click **Copy** next to it.
   **Send the Director this one line, exactly as copied** (it is not a secret, but send it only to the Director):

   ```
   google-site-verification=…the whole value…
   ```

   Do not click **Verify** yet. Leave the window open, or close it: the same value is shown again later.
4. The Director adds it (keeps every other TXT value of the domain: Microsoft 365, Azure email, SPF):

   ```powershell
   ./scripts/azure-domain.ps1 -Domain complicequebec.ca -Jurisdiction QC -SkipWeb -SkipEmail `
       -GoogleSiteVerification "google-site-verification=…"
   ```

   Then checks it is public: `Resolve-DnsName complicequebec.ca -Type TXT -Server 8.8.8.8` lists the Google value
   beside the `MS=` and `v=spf1` values. The Director tells the owner "the record is in".
5. **(owner)** In Search Console, open the property (or **Add property** again with the same domain: it shows the same
   value) and click **Verify**. If it says the record was not found, wait 15 minutes and click again (DNS spreading).
6. **(owner)** Settings → **Users and permissions** → **Add user**: the team's address, permission **Full** (not
   Owner), so the team can read the reports without the owner.

Only complicequebec.ca now. compliceontario.ca is added at the public launch (docs/seo/search-console.md), with its
own value; there is nothing to list there before.

## 3. Submit the sitemap

1. **(owner, or the team with Full access)** In the complicequebec.ca property, **Sitemaps** (left menu) →
   "Add a new sitemap": type `sitemap.xml` after the address shown, so it reads
   `https://complicequebec.ca/sitemap.xml`, and click **Submit**.
2. Within a day the status reads **Success** and "Discovered pages" is about twice the number of open pages (one per
   language). The Director checks the count against `https://complicequebec.ca/sitemap.xml`.
3. **URL inspection** (search box at the top) → **Request indexing**, about 10 a day (Google's daily limit), in this
   order: `https://complicequebec.ca/fr`, `/fr/pilot`, `/fr/tools/which-rules-apply`, `/fr/guides`, `/fr/pricing`,
   then the guides with the most search demand (docs/research), then the English pages.

## 4. Bing Webmaster Tools

1. **(owner)** Open https://www.bing.com/webmasters and sign in with the Microsoft account (the Microsoft 365 account
   works).
2. **(owner)** Choose **Import your sites from Google Search Console**, sign in with the same Google account, and
   tick complicequebec.ca. Bing verifies through Google and imports the sitemap: no DNS change, nothing to send the
   Director. This needs step 2 done first.
3. Only if import is not offered: choose **Add your site manually**, type `https://complicequebec.ca/`, and in the
   verification methods pick **CNAME**. Bing shows a record name, a code of letters and digits such as
   `1a2b3c4d5e6f7a8b9c0d1e2f3a4b5c6d`, to point to `verify.bing.com`. **Send the Director only the code** (the record
   name, not `verify.bing.com`). The Director runs:

   ```powershell
   ./scripts/azure-domain.ps1 -Domain complicequebec.ca -Jurisdiction QC -SkipWeb -SkipEmail -BingCname 1a2b3c…
   ```

   then the owner clicks **Verify** (retry after 15 minutes if DNS has not spread).
4. **(owner, or the team)** **Sitemaps** → **Submit sitemap** → `https://complicequebec.ca/sitemap.xml` (already there
   if imported from Google). Bing also reads it from robots.txt.

## 5. Checks after the setting is deployed (the Director, before telling the owner to start)

In a private browser window or with `curl.exe -sI`:

- `https://complicequebec.ca/fr` and `/fr/guides/indemnite-de-vacances-quebec`: **no** `X-Robots-Tag` header, no
  `<meta name="robots" content="noindex">`, a canonical on complicequebec.ca.
- `https://complicequebec.ca/fr/obligations` and `/fr/terms`: `X-Robots-Tag: noindex, nofollow` and the noindex tag.
- `https://complicequebec.ca/fr/account/signin`: noindex.
- `https://complicequebec.ca/robots.txt`: no line `Disallow: /` alone; ends with
  `Sitemap: https://complicequebec.ca/sitemap.xml`.
- `https://complicequebec.ca/sitemap.xml`: 200, only `https://complicequebec.ca/…` addresses, no `/obligations`,
  `/terms`, `/help`.
- `https://compliceontario.ca/en` and the azurewebsites.net address: `X-Robots-Tag: noindex, nofollow`;
  `https://compliceontario.ca/robots.txt` is `Disallow: /`; `/sitemap.xml` answers 404.

The same checks run on every release check: `tools/browser/seo-preview.mjs`, started by `scripts/e2e-check.ps1`
with this exact value.

## 6. The weeks after

- Week 1: Search Console → **Pages**. "Indexed" grows with the open pages; "Excluded by 'noindex' tag" holds the
  rule pages, help, legal and account pages: expected.
- Weekly (until the launch): **Performance**, filter page `/fr/`: queries, impressions, clicks per guide. The content
  writer gets the queries with impressions but no page that answers them; the pilot plan reads the pilot page's
  clicks (docs/marketing/first-3-pilots.md, Jan 15 and Jan 29).
- New guides join the sitemap at the next deploy (it reads the guide files); no manual step.
- At the public launch: `./scripts/azure-provision.ps1 -Public` (sets `Seo__NoIndex=false`; the allow list is then
  ignored and can be deleted), then docs/seo/search-console.md for compliceontario.ca.
