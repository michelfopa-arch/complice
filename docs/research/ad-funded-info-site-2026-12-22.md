# Ad-funded general-information site or app: is there an open market? (2026-12-22)

Mary (market research). The owner's question: a general-information website or app that earns **only** from
advertising and clicks (display ads, affiliate links). Is the market open, what would it take, and what should we do?
Owner context: solo developer in Québec with AI coding agents, Microsoft/Azure stack, bilingual FR/EN, a Québec company.

All sources were accessed on **2026-12-22**. Labels used below:
- **Official** = Google's own pages, a government page or a regulator.
- **Industry** = a study by a data company (Ahrefs, Similarweb, Pew) or trade press.
- **Vendor/blog** = an ad network's or a consultant's own figures; useful as ranges, not as facts.
- **Unverified** = not confirmed this run (from memory, masked data, or a single weak source). Verify before relying.
- **Our arithmetic** = calculations here, from the stated assumptions.

---

## 0. Verdict in one paragraph

**Ads-only is not a sound model for this owner.** The market is not closed, but it is now the hardest it has been in
ten years for a new small site: Google's AI answers cut clicks to informational pages by about a third to more than half,
Google demoted many small independent sites in 2023–2024, and mass AI-written pages are an explicit spam category. A
French-language Québec audience is small and pays lower ad rates than US English. Realistically a new site needs
**6 to 18 months** before ads pay CA$1,000/month, and most new sites never get there. What still works for a small
team is **interactive tools on data that changes every year** (calculators, official rates, dates), monetised by a
**mix**: ads where traffic is broad, affiliate links where there is a purchase, and above all a **small paid tool or
a funnel into a paid product** (Complice is the obvious one). Recommendation: do not build a general-information site;
run an 8-week, near-zero-cost test of **two bilingual Québec calculator clusters** (section 5).

---

## 1. Economics today

### 1.1 What ad networks pay and who they accept

| Item | Figure | Source (publisher, date) | Label |
|---|---|---|---|
| AdSense revenue share (display) | Publisher keeps **80%** after the buying platform's fee; with Google Ads as buyer, **about 68%** of advertiser spend overall. Paid per impression since early 2024. | Google AdSense blog "Evolving how publishers monetize with AdSense" (Nov 2023), [blog.google](https://blog.google/products/adsense/evolving-how-publishers-monetize-with-adsense/); AdSense Help [answer 180195](https://support.google.com/adsense/answer/180195) | Official |
| AdSense entry threshold | No traffic minimum; site review for policy and content (low-value content is a common rejection reason). | AdSense program policies | Official for "no minimum"; rejection reasons **unverified** this run |
| Mediavine **Journey** | **5,000 sessions/month** from the US, UK, Canada, Australia, Germany, France or the Netherlands; domain at least 4 months old. (Mediavine's own blog elsewhere says 1,000 "premium sessions"; the help page says 5,000; use 5,000.) | Mediavine Help, "What does it take to get approved" (undated), [help.mediavine.com](https://help.mediavine.com/what-does-it-take-to-get-approved-by-mediavine) | Official (network) |
| Mediavine main network | **US$5,000+ annual ad revenue** (no longer a session minimum). | same page | Official (network) |
| Raptive | **25,000 pageviews/month** (down from 100,000); for 25k–99k, at least **50% of traffic from US, UK, Canada, Australia, NZ**. | Search Engine Journal, 2025-10-20, [SEJ](https://www.searchenginejournal.com/raptive-drops-traffic-requirement-by-75-to-25000-views/558780/) | Industry |
| Ezoic | Reportedly raised its minimum to **250,000 users/month** in Feb 2026. | Newor Media blog (2026), [newormedia.com](https://newormedia.com/blog/?p=1451) | Vendor/blog, **unverified** |

Canada counts as a "premium" country for Mediavine and Raptive, so Québec traffic qualifies. French-language pages
are not excluded by these rules, but whether French Québec pages get the same rates is **unverified**.

### 1.2 Revenue per 1,000 pageviews (page RPM)

No official per-niche or per-country RPM table exists; Google does not publish one. Ranges below are from vendor blogs
and are **US-weighted**:

| Niche | Page RPM range (US$) | Source | Label |
|---|---|---|---|
| Personal finance, insurance, business | 15–40 | Publift "What is ad revenue" (2025); WeForAds "Ad revenue benchmarks 2026" | Vendor/blog |
| Lifestyle, food, travel | 4–18 | same | Vendor/blog |
| News, gaming, general | about 5–14 | same | Vendor/blog |
| Premium managed networks (all niches) | Ezoic 12–32, Mediavine 22–45, Raptive 28–52 | EarnifyHub (2026) | Vendor/blog, likely optimistic (self-reported) |
| UK/Canada/Australia vs US | **0.75–0.85×** the US rate | WeForAds (2026) | Vendor/blog, **unverified** for Canada |
| French-language Québec vs English Canada | **No source found.** Our working guess: 0.5–0.8× English Canada (smaller advertiser pool). | — | **Unverified (guess)** |

Ad blockers: about **33% of Canadian** internet users (16–64) use one, 32.5% in the US (Backlinko compilation of
GWI/DataReportal, date unclear, [backlinko.com](https://backlinko.com/ad-blockers-users)) — **unverified** primary.
Blocked pageviews earn nothing, so analytics pageviews overstate billable ones.

### 1.3 Visits needed per month (our arithmetic)

Assumptions: US$1 = CA$1.38 (**unverified**, check the day's rate); 1.5 pageviews per visit; RPM is per *billable*
pageview (add 20–40% more visits to cover ad blockers). Three scenarios:

- **A. AdSense alone, French Québec, general topics: page RPM US$3**
- **B. Premium network (Journey/Raptive), mixed FR/EN Canada, finance-adjacent tools: US$10**
- **C. Premium network, US English, personal finance: US$25**

| Target per month | Needed in US$ | A: visits/month | B: visits/month | C: visits/month |
|---|---|---|---|---|
| CA$1,000 | 725 | **~160,000** | **~48,000** | **~19,000** |
| CA$5,000 | 3,620 | **~800,000** | **~240,000** | **~97,000** |
| CA$10,000 | 7,250 | **~1,600,000** | **~480,000** | **~190,000** |

Reading it: scenario C looks easiest but US personal finance is the most contested search space on the web (NerdWallet,
SmartAsset, Bankrate, Investopedia) and the most YMYL-sensitive. Scenario A at CA$5,000 needs about 800,000 visits a
month from a French-speaking population of roughly 7–8 million (**unverified** count): unrealistic for a new site.
Scenario B is the only plausible one for us, and only for tools, not articles.

### 1.4 Affiliate and other monetisation

| Program | Figure | Source | Label |
|---|---|---|---|
| Amazon.ca Associates | Fixed bounties (e.g. **CA$3** per Prime Video trial); category percentages not retrieved; 24-hour cookie; commission on sale price. | Amazon.ca Associates help pages, policies updated 2026-04-14, [associates.amazon.ca](https://associates.amazon.ca/help/node/topic/GRXPHT8U84RAYDXZ) | Official (program); percentage table **unverified** |
| Newsletter sponsorships | General-interest **US$10–30 per 1,000** delivered or opened; niche **US$40+**; beehiiv Ad Network pays per unique open, rates per offer, Scale plan required. | beehiiv blog and help (undated), [beehiiv.com/blog/newsletter-sponsorship-cost](https://www.beehiiv.com/blog/newsletter-sponsorship-cost), [support](https://www.beehiiv.com/support/article/17525818225431-using-the-beehiiv-ad-network) | Vendor |
| Mobile apps (AdMob), Tier 1 incl. Canada | Banner **US$0.50–1.50** eCPM, interstitial **US$5–8**, rewarded video **US$15–30**. North America Q4 2024 (Appodeal): banner ~US$0.4–0.5, interstitial ~US$10, rewarded ~US$9–14. | Playwire (Sept 2025), [playwire.com](https://www.playwire.com/blog/admob-ecpm-benchmarks-what-publishers-should-expect); Playio citing Appodeal (2026), [blog.playio.co](https://blog.playio.co/mobile-game-ecpm-benchmarks-2026) | Vendor/blog |

Apps: banners in a utility app earn about **US$1 per 1,000 impressions**; rewarded video only fits games. An
information app funded by banners would need hundreds of thousands of daily sessions. App store discovery for us was
already judged weak in [small-saas-ideas-2026-12-22.md](small-saas-ideas-2026-12-22.md) (section "App stores and online
ads"). **Not recommended.**

Affiliate rates that would matter for Québec tools (payroll software, tenant insurance, banks, tax software) were **not
checked this run**; many Canadian programs run through networks (Impact, CJ, Rakuten) and accept only sites that
already have traffic (**unverified**).

---

## 2. Headwinds 2024–2026

### 2.1 AI answers take the click

- **Pew Research Center, 2025-07-22** ([pewresearch.org](https://www.pewresearch.org/internet/2025/07/22/google-users-are-less-likely-to-click-on-links-when-an-ai-summary-appears-in-the-results/)):
  900 US adults' real browsing, March 2025. With an AI summary, users clicked a regular result on **8%** of visits vs
  **15%** without; only **1%** clicked a link inside the summary; about 18% of searches showed a summary. Industry.
- **Ahrefs, 2025-04-17** ([ahrefs.com](https://ahrefs.com/blog/ai-overviews-reduce-clicks/)): AI Overviews correlated
  with **34.5% lower CTR** for position 1 (300,000 keywords, March 2024 vs March 2025).
- **Ahrefs update, 2026-02-04** ([ahrefs.com](https://ahrefs.com/blog/ai-overviews-reduce-clicks-update/)): now
  **58% lower CTR** for position 1 (December 2023 vs December 2025). Correlation, not proof of cause. Industry.
- **Similarweb via Yahoo News / Search Engine Roundtable, mid-2025** ([seroundtable.com](https://www.seroundtable.com/similarweb-google-zero-click-search-growth-39706.html)):
  news searches ending with no click rose from **56% (May 2024) to 69% (May 2025)**; organic visits to news sites fell
  from over 2.3 billion to under 1.7 billion a month. ChatGPT referrals grew but do not offset it (TechCrunch,
  2025-07-02). Industry.
- **Canada and French are covered.** Google launched AI Mode in Canada on **2025-08-21** (English) ([Google Canada blog](https://blog.google/intl/en-ca/products/explore-get-answers/google-search-introducing-ai-mode-in-canada/))
  and in **French on 2025-10-14** ([Google Canada blog FR](https://blog.google/intl/fr-ca/produits/explorez-obtenez-des-reponses/le-mode-ia-est-maintenant-disponible-en-francais/)).
  Official. French Québec is **not** a shelter from AI answers. Date AI Overviews reached Canada: **unverified**.

### 2.2 Google's quality and spam rules

- **March 2024 core update + three spam policies** (Google Search Central, 2024-03-05, [developers.google.com](https://developers.google.com/search/blog/2024/03/core-update-spam-policies)):
  **scaled content abuse** (many pages made mainly to rank, "whether automation, humans or a combination"), **site
  reputation abuse**, **expired domain abuse**. Google said it cut low-quality unoriginal results by 45%. Official.
  Consequence for us: AI agents mass-writing hundreds of articles is exactly what this policy targets.
- **Helpful content system** folded into core ranking in March 2024 (same source). Small independent sites reported
  losses: **HouseFresh** about 91–95% of Google traffic, **Retro Dodo** about 85% of organic traffic and revenue, while
  Reddit's US visibility rose over 190% (SISTRIX) (Search Engine Land, 2024, [searchengineland.com](https://searchengineland.com/review-site-google-traffic-affiliate-seo-content-440143)). Industry; figures self-reported.
- **YMYL** (Your Money or Your Life): Search Quality Rater Guidelines updated **2025-09-11** (Search Engine Land,
  [searchengineland.com](https://searchengineland.com/google-updates-search-quality-raters-guidelines-adding-ai-overview-examples-ymyl-definitions-461908));
  YMYL now explicitly includes "Government, Civics & Society", besides money, health and safety. Pay, taxes, rent and
  government benefits are YMYL: they need visible expertise, official sources and a named author. Industry report of
  an official document.
- **Time to rank** (Ahrefs, "How long does it take to rank", 2025 version, [ahrefs.com](https://ahrefs.com/blog/how-long-does-it-take-to-rank/)):
  only **1.74%** of new pages (1M random URLs, Sept 2023) reached the top 10 within a year; **6.11%** for a cleaner
  English sample; **72.9%** of top-10 pages are over 3 years old. Of pages that do rank, 40.8% did so within a month.
  Industry.

### 2.3 Consent and privacy rules

- **Québec Law 25**: tracking technologies that identify, locate or profile must be **off by default**; only strictly
  necessary cookies on by default; refusal as visible as acceptance (CAI consent guidelines 2023-1, final 2023-10-31,
  per Gowling WLG and newswire; [CAI guidelines consultation](https://consultation.quebec.ca/processes/CAI-lignes-directrices-criteres-consentement?locale=en)).
  The CAI published guidance on deceptive design (dark patterns) in **November 2026**, with attention on cookie consent
  (DLA Piper, 2026-11-18, [dlapiper.com](https://www.dlapiper.com/fr-ca/insights/publications/2026/11/the-commission-dacces-a-linformation-reaffirms-focus-on-deceptive-design-patterns)).
  The statutory article (s. 8.1 of the private-sector Act) is cited **from memory, unverified**. Effect on revenue:
  personalised ads only for visitors who opt in, so Québec RPM is lower than an English-Canada average
  (**size of the effect unverified**).
- **GDPR area (EEA, UK, Switzerland)**: a **Google-certified CMP integrated with IAB TCF** is required to serve
  personalised AdSense ads since **2024-01-16** (Switzerland 2024-07-31) (AdSense Help, [answer 13554116](https://support.google.com/adsense/answer/13554116)). Official.
  Relevant only if we target France; Google's own consent message tool in AdSense meets it (**unverified** that it is free).
- **AdSense program policies**: no clicking our own ads, no encouraging clicks, no ads on pages without real content,
  no misleading placement. **From memory, not re-read this run**; read the policies page before applying.

---

## 3. Where openings still exist

What still earns for a small team, by the evidence above:
1. **Tools, not articles.** AI answers summarise text well; they replace a calculator less well because the user must
   enter their own numbers and wants a dependable result. (Reasoned, **unverified** by a study.)
2. **Data that changes every year** (official rates, payment dates, thresholds). Old competitors go stale; a site that
   updates on the day of publication wins the "2027" queries (autocomplete below shows year-tagged queries).
3. **French-language Québec, bilingual.** Smaller and lower-paying, but less contested than US English; our bilingual
   build is a real edge. AI Mode covers French, so the edge is competition, not AI.
4. **A paid product behind the free tool.** The free tool's value is the audience; ads are a bonus. We have Complice.

### 3.1 Niche ideas

Search demand = Google autocomplete (client=firefox, hl=fr, gl=ca) fetched 2026-12-22. A suggestion proves people
type it; it gives **no volumes**. Competition = names seen in search results this run. RPM band uses section 1.2.

| # | Niche | Autocomplete evidence | Competition seen | Money | AI-answer risk | YMYL |
|---|---|---|---|---|---|---|
| 1 | **Québec pay calculators**: net pay, vacation pay (CNESST rules), statutory holiday pay, RRQ, notice/termination, FR/EN | "calcul salaire net quebec 2026/2027/avec taux horaire/semaine", "calcul paie de vacances cnesst/ccq/québec", "calcul indemnité vacances non prises", "calcul rrq 2026/travailleur autonome/sur paie" | calculconversion.com; banks (Desjardins); Revenu Québec WebRAS and federal PDOC (official tools) | Finance-band ads; affiliate to payroll software (**unverified** programs); **funnel to Complice** (employers) | Medium: AI gives rough figures, users still want an exact calculation | Yes (money + labour law): official source on every rule, "estimate only" |
| 2 | **Rent increase and housing tools**: TAL rent-adjustment calculator (Québec), Ontario guideline, lease notice dates, FR/EN | "calculateur augmentation loyer 2026/tal/quebec", "augmentation de loyer 2027 quebec/ontario", "tal augmentation de loyer 2027", "pourcentage augmentation de loyer 2027" | **TAL's own official calculator** ([TAL](https://www.tal.gouv.qc.ca/en/renewal-of-the-lease-and-fixing-of-rent/rent-increase)); calculconversion.com (updated 2026-02-20); media (Narcity, Protégez-vous) | Mid-band ads; affiliate: tenant insurance, moving (**unverified**) | High for "what is the %" (one number); medium for the calculation | Yes (housing law): method changed 2026-01-01 (quebec.ca); cite TAL |
| 3 | **Government payment dates** (allocation famille, GST/TPS credit, OAS, solidarity credit, allocation-logement) | "date versement allocation québec 2026", "date versement tps 2027", "date versement pension vieillesse 2026", "allocation famille quebec date de versement 2026" | Canada.ca, Retraite Québec, media, many blogs | Mid/finance-band ads; calendar reminders by email could feed a newsletter | **High**: a date is the perfect AI answer | Yes (government): dates from official pages only |
| 4 | **Weekly bilingual newsletter for Québec small employers/self-employed** ("what changes this week") | indirect: year-tagged queries on pay, RRQ, taxes above | Law firms' and accountants' bulletins (free), CFIB | Sponsors at US$10–40 per 1,000 opens; small list = small money | Low (email is not search) | Yes: same sourcing rule; we already run a law watch |
| 5 | **Hydro-Québec bill and rate estimator** (rates change each April 1; heat pump savings) | "calcul hydro quebec", "calcul hydro quebec adresse" | Hydro-Québec's own tools; media | Mid-band ads; affiliate: heat pumps/insulation leads (**unverified**) | Medium | Low–medium |
| 6 | **Sales tax and price tools** (TPS/TVQ, reverse calculation, HST other provinces) | "tps tvq calculator quebec/reverse/2026", "calcul taxe quebec 2026" | Saturated: calculconversion.com and many others | Low: one-second visits, low RPM | Medium-high | Low |
| 7 | **Gas prices by Québec city** | "prix essence montreal/quebec/laval/gatineau/rimouski/costco/autour de moi" | GasBuddy, CAA-Québec, Régie de l'énergie (**unverified** data access) | Local ads; app possible (AdMob banners ~US$1 eCPM) | Low for live prices, but needs a live data source we do not have | Low |
| 8 | **US English equivalents** (paycheck, rent, tax calculators by state) | not checked this run | SmartAsset, ADP, Gusto, NerdWallet, Omni Calculator | Highest RPM (US$15–40) | Medium | Yes; heaviest competition |

**Avoid:** 3 (AI answers it), 6 (saturated), 7 (no data source), 8 (giants own it). **Top 3:** **1, 2, 4.**
Idea 1 is also the best strategic fit: the people searching "calcul paie de vacances cnesst" are often small employers,
Complice's exact customers.

---

## 4. Recommended model

| Option | Verdict |
|---|---|
| General-information site, ads only, AI-written articles | **No.** Scaled-content risk, AI answers, 1.74–6% chance a new page ranks top 10 within a year. |
| Ad-funded mobile info app | **No.** Banner eCPM ~US$1; discovery weak. |
| **Bilingual Québec calculator clusters**, ads + affiliate, with a **paid upsell** (Complice for employers; a small paid "saved calculations / PDF letter" tool for landlords) | **Yes, as a cheap test.** |
| Newsletter | Later, as the retention layer once a calculator cluster has visitors. |

**Time to first meaningful revenue (our estimate, reasoned from the Ahrefs ranking data and the network thresholds):**
first organic visits in 1–3 months; Mediavine Journey's 5,000 premium sessions in **4–9 months** if a cluster ranks;
CA$1,000/month from ads in **9–18 months**, and only for the minority of sites that rank. **Unverified** as a forecast;
no study gives a time-to-revenue for French Québec sites.

**Where the money would really come from (expected mix, our guess):** ads 30–50%, affiliate 10–20%, paid upsell or
Complice sign-ups 40–60%. Ads alone will not justify the effort at Québec scale.

**Rules to respect:** information and tools, not advice (the Complice rule applies here too): every rule or rate cites
the official page, "estimate only, no guarantee" on each calculator; YMYL means a named author and an "about" page;
Law 25 consent banner with ads and analytics off until accepted, refusal as visible as acceptance; AdSense policies
(no click encouragement, no ads next to calculator buttons where accidental clicks happen); no mass AI pages: a small
number of excellent tools, each reviewed by a person. **Ads never go on Complice itself** (a paid compliance product
showing ads would hurt trust); if the test runs, the calculators live on Complice's free-guides section **without
ads** (funnel version) or on a separate brand **with ads** (ad version). Decision for the Director.

---

## 5. Cheap 8-week test (top 2 ideas)

**Timing is good:** the TAL publishes its rent percentages in January and landlords send increase notices in the
winter for July 1 leases (notice window 3 to 6 months before the end of a 12-month lease: **from memory, verify on
TAL**). A test from **2027-01-11 to 2027-03-07** catches the rent peak and the start of tax season.

**Build (weeks 1–2, AI agents, a person reviews each page):**
- Idea 1: 5 calculators, FR and EN (net pay, vacation pay, statutory holiday pay, RRQ contribution, notice period),
  each with the official source, rates for 2027, a short worked example and "estimate only".
- Idea 2: 4 tools, FR and EN (TAL rent adjustment 2027, Ontario rent guideline 2027 check, lease notice-date
  calculator, Hydro-Québec bill estimator).
- Hosting: static pages on Azure Static Web Apps free plan (**unverified** that the free plan still covers this) or a
  route in the existing app; one domain ~CA$20/year (asked of the owner) if a separate brand is chosen.
- Measurement: Google Search Console from day 1 (impressions, clicks, positions); cookieless server counts; AdSense
  applied in week 2 on the ad version (approval time **unverified**; may exceed the test).

**Cost:** under CA$50 in money; about 6–8 agent-days of building plus 1 day of human review.

**Keep / kill at week 8 (per idea, Search Console, last 7 days):**

| Signal | Kill | Watch (extend 8 weeks) | Keep |
|---|---|---|---|
| Impressions per week | < 1,000 | 1,000–5,000 | **> 5,000** |
| Clicks per week | < 50 | 50–300 | **> 300** |
| Pages in top 10 for a target query | 0 | 1 | **≥ 2** |
| Calculator completions / visits | < 20% | 20–40% | **> 40%** |
| Upsell signal (Complice trial or "save/PDF" click) | 0 | 1–4 | **≥ 5** |
| Page RPM, if AdSense is live and ≥ 2,000 pageviews | < CA$2 | CA$2–6 | **> CA$6** |

Why these numbers (our arithmetic): 300 clicks/week at week 8 is about 1,300 visits/month; ranking curves often grow
3–5× over the following months (**unverified** assumption), which would reach the 5,000-session Journey threshold
within the 4–9 month window above. Below 50 clicks/week after the rent and tax peak, the cluster is not ranking and
more content will not fix it.

---

## 6. What is unverified and how to check

- French-Québec RPM vs English Canada: only real AdSense data will tell (the test gives it).
- Real search volumes: Google Keyword Planner (needs an Ads account, owner) or Search Console after launch.
- Ezoic 250,000-user minimum; Amazon.ca category percentages; Canadian affiliate programs for payroll software,
  tenant insurance and heat pumps.
- AdSense program policy wording, consent tool cost; Azure Static Web Apps free plan limits.
- Law 25 article citation (s. 8.1) and the TAL notice window: read the official texts before publishing anything.
- US$/CA$ rate used (1.38).
