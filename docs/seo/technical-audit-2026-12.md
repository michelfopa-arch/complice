# Technical SEO audit, December 2026

Owner: SEO specialist. Date: 2026-12-14. Scope: both province sites served by the one app
(complicequebec.ca for Québec, compliceontario.ca for Ontario; province chosen by host, `/en` and `/fr` paths).
Search is Complice's only acquisition channel (no ads), so this audit is about being ready on the day the Director
opens the site. Until then the site stays private: `Seo__NoIndex=true` on Azure (scripts/azure-provision.ps1).

Method: read every page template, the layout, `Seo/SeoEndpoints.cs`, `Program.cs`, the guide and news JSON, the
resource files and the Azure scripts; ran the app locally on both province hosts. Part 1 is the state found before
this work; part 2 is what was changed and why; part 3 is what is left for others.

## 1. Findings (state before the fixes)

Severity: **high** = would hurt indexing or leak a private page at launch; **medium** = lost ranking or click-through;
**low** = polish.

| # | Area | Finding | Severity |
|---|---|---|---|
| 1 | robots.txt | Served the same while the site was private: it named the sitemap and allowed almost everything, inviting crawlers onto a site meant to stay private (only the `X-Robots-Tag: noindex` header protected it). | high |
| 2 | robots.txt | Disallowed `/account`, `/news/subscribe` and `/suggest-a-question`. Those pages carry a noindex, but a disallowed page is never fetched, so the noindex is never seen; the sign-in page is linked from every page and could be listed as a bare address ("No information is available for this page"). | medium |
| 3 | sitemap.xml | Served while private. Built from the request host: on the `*.azurewebsites.net` name it would list azurewebsites addresses, on `www.` the www addresses. | high |
| 4 | sitemap.xml | No `lastmod` (guides and news know their dates); no `x-default`; the page list was hard-coded in the endpoint and not tested; the pricing page (#71) was missing. Province filtering of guides, tools and news was correct. | medium |
| 5 | Canonical | No `<link rel="canonical">` on any page. Query-string variants (`/en/help?topic=bug&from=…` from the footer of every page, `?jurisdiction=` in development) and the `www.` and azurewebsites hosts were duplicates of the real pages. Guide and rule slugs already redirect (301) to one address per language: good. | high |
| 6 | hreflang | Alternates were **relative** (`href="/fr/…"`): Google ignores hreflang without a full address. The self-alternate kept the query string. No `x-default`. Alternates were also printed on noindex pages (error, app). | high |
| 7 | noindex | Only some private pages set `ViewData["NoIndex"]`. The whole app (`/app/*`), sign-in, code, invitation and confirmation pages, and the **employee signing link** (`/sign/{token}`) had no noindex of their own: once the site-wide header is lifted at launch, only robots.txt and the sign-in redirect would have kept them out. | high |
| 8 | Other hosts | After launch, the `*.azurewebsites.net` name would serve a full copy of the Ontario site with nothing saying it is a duplicate. | medium |
| 9 | Titles | Home: "Complice Ontario · Complice" (brand twice, no words people search). 52 of 76 guide titles go over ~65 characters once " · Complice" is added, so the end of the question was cut in results. Guide titles are unique per site and language (checked). | medium |
| 10 | Descriptions | Home and sign-in had none. 62 of 76 guide descriptions and 13 of 16 news summaries are over 160 characters; rule pages were cut at 157 characters in the middle of a word. Most French tool descriptions are over 160. | medium |
| 11 | Open Graph | None: links shared on LinkedIn, Facebook or by email showed no title or description card. No image exists to use yet. | medium |
| 12 | Structured data | None (no Organization, BreadcrumbList, Article). | medium |
| 13 | html lang | Correct: `lang="en-CA"` or `lang="fr-CA"` on every page, and `lang` on the language switch link. | ok |
| 14 | Headings | One `<h1>` per public page, sections in `<h2>`. The newsletter and suggest-a-question pages have two `<h1>` in exclusive branches (only one renders). | ok |
| 15 | Language and province | Québec content never appears on the Ontario domain (guides, tools and news are filtered by province, and a guide of the other province answers 404). Québec home opens in French. | ok |

## 2. What was changed

All of it is in `src/Complice.Core/Seo/` (tested without a web server) and `src/Complice.Web/Pages/Shared/_SeoHead.cshtml`.

### Private until launch, with one setting

- `Seo:NoIndex=true` (today on Azure): every response carries `X-Robots-Tag: noindex, nofollow` (unchanged),
  **robots.txt is `Disallow: /` with no sitemap line**, and **/sitemap.xml answers 404**. Nothing invites crawling.
- `Seo:NoIndex=false` (launch, `azure-provision.ps1 -Public`): robots.txt opens and names `/sitemap.xml`, the sitemap
  is served, the header goes away on public pages. One setting flips all three: no second switch to forget.
- Any host that is not a province domain in `Jurisdictions:Hosts` (the azurewebsites.net name, an IP address) stays
  private even after launch: noindex header, closed robots.txt, no sitemap.

Trade-off, decided: while private, `Disallow: /` keeps crawlers from fetching pages, so they cannot read the noindex.
Google may then list a bare address if someone links to the private site. Nobody links to it and there is no domain
yet, so the risk is small, and the alternative (allowing crawl of a private site) is worse. At launch both open together.

### robots.txt once public

Closed to crawling: `/{en,fr}/app`, `/admin`, `/sign`, `/email-preferences`, `/news/confirm`, `/news/unsubscribe`,
`/calendar/`: pages behind sign-in, and links that carry a token (a crawler must never open a confirmation link).
Left open on purpose: sign-in, the newsletter form, suggest a question; they say noindex, and crawlers must fetch them
to see it.

### noindex, always, on private pages

`SeoRules.IsPrivatePath` names the private areas once: `app`, `admin`, `account`, `sign`, `email-preferences`,
`news/subscribe`, `news/confirm`, `news/unsubscribe`, `suggest-a-question`, `error`, and `/calendar/`. Those pages get
`<meta name="robots" content="noindex">` **and** `X-Robots-Tag: noindex, nofollow`, launch or not, and never a canonical
or alternates. Pages that set `ViewData["NoIndex"]` (calculator results with a query string) and every 4xx/5xx page do
the same. A test walks every Razor page under App, Account, Admin and the link pages and checks each one is private.

### Sitemap per domain

`/sitemap.xml` on each province's domain lists that province's public pages in English and French: home, rules index
and each public rule, tools index and each of that province's tools, guides index and each guide, news index and
items (when the province has news), pricing, help, where to get a person, the two partner pages, terms, privacy,
disclaimer. Each `<url>` has `en-CA`, `fr-CA` and `x-default` alternates. `lastmod`: guide `updated`, news
`published`, the rule version's effective date (when it is a real past date), the legal texts' date; left out where
the date is not known (home, tools). Addresses use `Jurisdictions:BaseUrls` for the province (the canonical domain),
never the host the request came on. Tests check: no address of the other province's domain, no other province's guide,
tool or news, no private address, every address matches a real `@page` route.

### Canonical and hreflang

Every public page: `<link rel="canonical">` = the province's own domain (`Jurisdictions:BaseUrls`) + the lowercase path,
without query string. Alternates: `fr-CA`, `en-CA` and `x-default`, absolute, on the same domain only; guides and news
use their per-language slugs. A Québec page never names an Ontario address and the other way around (tested).

**x-default** is the page for a visitor whose language is neither English nor French:

- Québec site: the **French** page. French is the official language of Québec (Charter of the French language,
  CQLR c. C-11, s. 1: https://www.legisquebec.gouv.qc.ca/en/document/cs/c-11), the Québec site already opens in French
  for a first visit whatever the browser says (roadmap #28, `Cultures.ForVisitor`).
- Ontario site: the **English** page. English is the language of most Ontario employers and of the province's
  primary publications; the Ontario site already follows the browser language and falls back to English.

The alternative, pointing x-default at `/` (which picks the language from a cookie and the browser), was not kept:
`/` is a redirect, and a redirect as x-default sends Google a page it cannot index.

### Titles and descriptions

- `<title>`: "Page · Complice" when that fits in about 65 characters, otherwise the page title alone, so the words
  that matter are not cut off. A title starting with "Complice" is kept as is.
- Home: new `HomeTitle` and `HomeDescription` texts per province and language (e.g. "Complice Québec : règles du travail
  pour petites entreprises").
- Guides use their JSON `title` and `description`; news their `title` and `summary`; rules their title, province and
  summary; tools their own resource texts. Descriptions longer than 160 characters are cut at a word with "…"
  (`SeoRules.MetaDescription`) until the content writer shortens them (part 3).

### Open Graph

On every public page: `og:type` (article for guides and news), `og:site_name` (Complice Québec / Complice Ontario),
`og:title`, `og:description`, `og:url` (= canonical), `og:locale` and `og:locale:alternate` (`fr_CA` / `en_CA`), and
`twitter:card=summary`. No `og:image` yet (part 3).

### Structured data (JSON-LD)

| Page | Types | Notes |
|---|---|---|
| Home | `Organization`, `WebSite` | Name "Complice Québec" or "Complice Ontario", `areaServed` the province. No logo yet. |
| Guide | `Article`, `BreadcrumbList` | `dateModified` = the guide's `updated` date; no `datePublished` (not recorded). Author and publisher: the province's Complice site. |
| News item | `NewsArticle`, `BreadcrumbList` | `datePublished` and `dateModified` = `published`. |
| Rule | `BreadcrumbList` | Home → rules → rule. |
| Help | `FAQPage` | The only page written as questions and answers; built from the page's own `<details><summary>` blocks, so the data says exactly what the page shows. |

Not used: `FAQPage` on guides (they are a direct answer plus steps, not a list of questions), `HowTo` (Google dropped
its rich result in 2023). Note: since August 2023 Google shows FAQ rich results only for well-known government and
health sites; the markup is still valid and read by Bing and by answer engines. The JSON is written by
System.Text.Json with the default encoder, which escapes `<`, `>` and `&`: a title can never close its script block.
The CSP allows it (a JSON-LD block is data, not script; SecurityHeaderTests already exempts it).

## 3. Left for others (not done here)

| Item | Who | Why |
|---|---|---|
| Shorten guide descriptions to 150–155 characters (62 of 76 are longer) and news summaries (13 of 16); keep French titles under ~60 characters where possible | Content writer, Québec French editor | The cut with "…" is a safety net; a written description converts better. |
| An `og:image` (1200 × 630) per province and a square logo (PNG, at least 112 px) for `Organization.logo` | Sally (brand kit) | Social cards and the Google knowledge panel need an image; none exists in wwwroot. |
| `SoftwareApplication` / `WebApplication` markup on the free calculators | SEO, after launch | Worth testing once the tools get impressions. |
| Redirect `www.` to the apex domain (301) | DevOps | Canonical tags already point to the apex; a redirect also consolidates links. Needs a check that health probes do not use www. |
| Search Console and Bing on launch day | Owner (accounts), SEO | docs/seo/search-console.md |

## 4. Tests

- `tests/Complice.Tests/SeoTests.cs`: sitemap per province (own domain only, no other province's guide/tool/news,
  no private page, every address is a real page, hreflang and x-default on every entry, lastmod on guides), robots
  private/public, public-host rule, private paths (sample list and every App/Account/Admin/link page), canonical and
  hreflang for sample pages in both provinces, layout uses the partial, guide titles/descriptions unique and within
  160 characters after the cut, JSON-LD parses and cannot break out of its script block, help questions extracted.
- `tools/browser/paths.mjs`, step "Search engine head tags on a guide, per province": a guide on each province's host
  has its canonical, the three alternates on its own domain, Article and BreadcrumbList JSON-LD that parses, robots.txt
  naming its own sitemap, a sitemap with no other-province or private address, and a sign-in page that says noindex.
