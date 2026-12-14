# The first 3 pilots: how a newcomer gets them without chasing, a marketing firm or not, and the gap we fill

Authors: Clio (marketing) with Mary (market research). Written 2026-12-14. Web sources accessed 2026-12-14 unless a
date says otherwise. Read first: CLAUDE.md, docs/marketing/acquisition-plan.md, docs/research/competitors-2026-12.md,
docs/releases/release-plan.md, docs/releases/pilot-playbook.md.

**Labels.** [VERIFIED] = read on the organisation's own page today. [THIRD-PARTY] = directory, article or search
summary. [ESTIMATE] = our judgment, no source. [TO VERIFY] = check before acting. "From memory" = a legal point not
re-read on the official text (also listed in section 6 for docs/legal-review.md).

**The situation.** R1 starts 2027-01-04 and no pilot has applied. The pilot page exists (`/pilot` on
complicequebec.ca, reachable by link, `Pilot:Open`), so do the partner pages (`/for-accountants`,
`/for-business-support`), and video 01 is public on YouTube (docs/marketing/videos/publishing.md). The whole site is
noindex (`Seo:NoIndex`, Program.cs) until R2 on 2027-02-01. The owner's direction stands: customers find us; no cold
calls, no walk-ins, no cold emails. The owner has 1 to 2 hours a week, **and knows nobody in the target market**
(Director, 2026-12-14): no personal network, no introductions. Every channel below works for a newcomer with no
contacts.

**The honest answer [ESTIMATE].** With no network, no search before R2, and the holidays in between, the chances are:

| Outcome | Likelihood |
|---|---|
| 3 Québec pilots started by 2027-01-15 | **about 5%** |
| At least 1 Québec pilot application by 2027-01-15 | about 30% |
| 2 activated Québec pilots by 2027-01-29 (the R1 exit in the playbook) | about 20% |
| 3 Québec pilots by the end of February (pilot banner on an indexed site after R2) | about 40 to 50% |

Why so low: strangers trust a new brand from what they find themselves (search, a video, an answer in a group), and
almost all of that needs either Google (closed until R2) or weeks of presence in groups. December 22 to January 2 is
lost to the holidays [ESTIMATE]. **So the plan does two things: it opens every inbound door now, and it asks the
Director to stop making R2 wait for pilots (decision 1 in section 4).**

---

## 1. The plan

### 1.1 The channels, ranked by expected pilots per hour of the owner's time

Estimates for the window 2026-12-15 to 2027-01-15 [ESTIMATE, no data yet; the "how did you hear" answer on the pilot
form replaces them]. "Owner's time" is person-only work (accounts, sign-ins, posting under their name).

| Rank | Channel | Owner's time | Team's time | Québec pilot applications by Jan 15 | Pilots per owner-hour | Why |
|---|---|---|---|---|---|---|
| 1 | **Open the Québec public pages to search now** (pilot page, guides, tools, quiz, partner pages), with Search Console and Bing Webmaster Tools | 20 min once (two sign-ins) | Developer: allowlist (S), Winston review, QA pass | 0 to 1 | about 1 to 2 | The only search door that can open before R2; Google says indexing a new site "can take a week or so" (1.2). Low volume in January, but every week indexed counts at R2 |
| 2 | **YouTube** (01 public; 02 and 03 ready; descriptions point to `/pilot`) | 20 min uploads, already planned | Clio: descriptions, pinned comment, playlists | 0 to 1 | about 1, small numbers | YouTube search works today, unlike our site; a new channel gets few views in 4 weeks [ESTIMATE] |
| 3 | **Useful answers in groups and forums** (Facebook groups of Québec entrepreneurs, Alignable Québec, Reddit Québec subreddits) | 30 min a week + 30 min once to join | Clio: bank of 20 sourced answers (1.4) | 0 to 1 | about 0.5 | Answers are seen by people with the exact problem; needs weeks of presence; many groups forbid links [TO VERIFY per group] |
| 4 | **Free software directory listings** (Capterra free profile; G2 and others) | 20 min once (vendor account) | Clio: profile text FR and EN, screenshots | 0 | low in January, steady later | Capterra says a basic profile is free (1.5); useful only once there are reviews [ESTIMATE] |
| 5 | **Accountants as partners, inbound** (`/for-accountants` indexed; a LinkedIn post for accountants; accountant groups) | in rows 3 and 6 | Clio: the post and a group answer for accountants | 0 | low now, high later | One accountant reaches many employers [ASSUMPTION], but accountants find us only through search or groups, i.e. after rows 1 and 3 work |
| 6 | **LinkedIn**: a Complice page and 2 posts from the owner's profile, plus 2 short articles that summarize a guide | 15 min a week | Clio: posts and articles | 0 | about 0.2 | With no network, reach comes only from LinkedIn search and hashtags [ESTIMATE]; LinkedIn articles can be found on Google while our site is closed [ESTIMATE] |
| 7 | **Support-network listing requests** (Réseau accès PME offices, PME MTL) | 30 min once, Jan 5 | Clio: 8 emails to published addresses | 0 by Jan 15 | low in January, medium later | No network found has a listing form; each is a request to an adviser (1.3) |
| — | Chambers of commerce, CFIB partner programmes, Futurpreneur | — | — | — | — | Not now: members only, a competitor, or the wrong audience (1.3) |
| — | Google Business Profile | — | — | — | — | Online-only businesses are probably not eligible (acquisition plan §4.9, TO VERIFY) |

**Top 3 for January: open the Québec site to search now, YouTube, and group answers.** About 1.5 hours of the
owner's time in the first week (one-time sign-ups), then about 1 hour a week.

### 1.2 Opening the pilot page and guides to search early: what it takes, and the risk

- **What it requires.** Today `Seo:NoIndex` closes the whole site (robots.txt `Disallow: /` and an `X-Robots-Tag`
  header on every response; Program.cs, SeoEndpoints.cs). Two ways:
  - **(a) Québec allowlist (recommended):** only the Québec public pages open (home, `/pilot`, guides, tools, quiz,
    obligations, pricing, legal pages, `/for-accountants`, `/for-business-support`); Ontario and every private path
    stay closed; a Québec sitemap; a test that a closed path still sends `noindex`. Size S for the developer,
    Winston's review, a QA pass on those pages.
  - **(b) Turn indexing on for complicequebec.ca only, now,** with the R2 settings. Simpler, but it is the launch
    itself for Québec, before the security review and the QA fixes.
  - Either way the owner verifies complicequebec.ca in Google Search Console and Bing Webmaster Tools (two sign-ins,
    about 20 minutes; the release plan had Search Console at R2).
- **What it brings.** Google's help says crawling and indexing a new page or site "can take a week or so" and to wait
  at least a week after a sitemap (Search Console Help, *Page indexing report* and *Why is my page missing from
  Google Search?*, https://support.google.com/webmasters/answer/7440203 ,
  https://support.google.com/webmasters/answer/7474347 [THIRD-PARTY search summary of official pages]). Indexed is not
  ranked: a new domain rarely reaches page 1 in its first weeks [ESTIMATE]. Long, specific French queries where
  government pages are thin (« programme de prévention modèle PME », the CNESST form not yet available) are the best
  chance. Expect 0 to 1 pilot by Jan 15, and a six-week head start for R2.
- **The risks.** Strangers see the site before the QA blockers and Winston's security review are done; the rule "the
  site is private until launch" (CLAUDE.md) changes and needs the Director's decision; a half-finished first
  impression for Google. The lawyer reason for noindex is gone (no lawyer for now, owner decision 2026-12-14).
- **Recommendation: yes, option (a), as soon as the developer and Winston can (target 2026-12-17), only if QA has no
  open blocker on those pages.** It is the one door that keeps working after January.

### 1.3 Support networks and resource pages: what their official pages say (checked 2026-12-14)

| Organisation | Lists a private tool? | What to ask instead | Source |
|---|---|---|---|
| **Réseau accès PME** (formerly Accès entreprise Québec, renamed 2025-04-22 per a regional report) | No listing process. Advisers in each MRC "vous accompagner et vous diriger vers les organismes, les programmes ou les outils appropriés" | One email per office, to its published address: may our free Québec tools and guides be among the resources they point employers to | [VERIFIED via search summary of quebec.ca] https://www.quebec.ca/entreprises-et-travailleurs-autonomes/accompagnement-services/points-service ; rename [THIRD-PARTY] https://www.mrcvr.ca/wp-content/uploads/2025/08/RAP_Annuel_AEQ_20240401_au_20250331.pdf |
| **PME MTL** | No: the partners page lists funders and public bodies; a "Tips & Guides" section; no way to propose a resource except the contact page | One message through "Get in touch" about Tips & Guides | [VERIFIED] https://www.pmemtl.com/en/about/partners |
| **Futurpreneur** | No: the resource centre has two in-house tools; no perks or third-party listings | Skip: it serves young founders at start-up [from memory], mostly before they hire | [VERIFIED] https://www.futurpreneur.ca/en/resources/ |
| **CFIB / FCEI** | A "Devenez partenaire" link and a member-savings page; the process is not described | Not now: CFIB is also a competitor (HR advice, $34 + $3 per employee a month) | [VERIFIED] https://www.cfib-fcei.ca/fr/member-savings , https://www.cfib-fcei.ca/en/become-a-cfib-member |
| **Chambers of commerce** (CCMM, local chambers, FCCQ network of 120 chambers) | Member benefits only (CCMM Chambre+, national partner discounts); no public process for a supplier | Only if Complice joins one later (cost not found, TO VERIFY per chamber) | [THIRD-PARTY search summary] https://ccmm.ca/en/become-a-member ; https://www.fccq.ca/app/uploads/2024/11/rapport-dactivites-2023-2024.pdf |
| **Québec government pages** (quebec.ca business pages) | No list of private tools found; they point to government services and the Réseau accès PME | None | [VERIFIED via search summary] https://www.quebec.ca/entreprises-et-travailleurs-autonomes/accompagnement-services |
| **SAJE, SADC, sector associations** | Not checked today (no official page found in this run) | Check each official page before writing | [NOT VERIFIED] |

**Reading:** no Québec support network or government page found has a form to list a private tool. Each listing is a
request to an adviser and pays off slowly. Send them (one sitting, Jan 5, after the holidays), count nothing in
January. The `/for-business-support` page already gives advisers the text to copy. The one-time request to an
organisation's published address about its resource page is not a sales message to a business (acquisition plan §4.8;
CASL status from memory, s. 10(9)(b), for the lawyer list).

**Email to an adviser, French (Clio adapts per office):**

> Objet : Ressource gratuite pour les PME employeuses de votre territoire
>
> Bonjour,
>
> Complice publie des outils gratuits pour les PME du Québec qui ont du personnel : un questionnaire « Quelles règles
> s'appliquent à mon entreprise? », des guides avec leurs sources officielles (CNESST, normes du travail, Loi 25) et
> des calculateurs (préavis, vacances, jours fériés). Si ces ressources peuvent servir aux entreprises que vous
> accompagnez, une page résume ce que vous pouvez partager : https://complicequebec.ca/for-business-support .
> Information et outils, et non avis juridiques.
>
> Merci de votre temps,
> L'équipe Complice

**English:**

> Subject: A free resource for employers in your area
>
> Hello,
>
> Complice publishes free tools for small Québec businesses with staff: a "Which rules apply to my business?" quiz,
> guides with their official sources (CNESST, labour standards, Law 25) and calculators (notice, vacation, statutory
> holidays). If they can help the businesses you support, this page sums up what you can share:
> https://complicequebec.ca/for-business-support . Information and tools, not legal advice.
>
> Thank you for your time,
> The Complice team

### 1.4 Groups and forums: how a newcomer answers without pitching

- **Where [all TO VERIFY: the group exists, is active, and its rules allow a business owner to answer and link]:**
  Facebook groups of Québec entrepreneurs and of sectors (restaurants, clinics, construction), found by searching
  Facebook for « entrepreneurs Québec », « PME Québec » and region names (a 2026-12-14 web search found no reliable
  list); **Alignable, Québec community**: 4,413 members shown and an "Ask & Learn" forum, page in English
  ([VERIFIED] https://www.alignable.com/quebec-qc); Reddit Québec and Montréal subreddits (self-promotion rules vary).
- **How:** the owner joins under their own name and says they run Complice. Answer only questions asked; give the
  rule and its official source; link to our guide only when it adds something the source does not. Never assess
  someone's own situation. Never a private message to someone who did not write first. Never a post that is an ad.
- **Clio's bank of answers** (20, FR and EN, each with the official source) lets the owner paste and adapt in 30
  minutes a week. One example:

> **Question :** « Est-ce que j'ai vraiment besoin d'une politique contre le harcèlement? J'ai 6 personnes à mon emploi. »
>
> **Réponse :** Oui, au Québec tout employeur doit adopter et rendre disponible une politique de prévention du
> harcèlement psychologique, peu importe sa taille (Loi sur les normes du travail, art. 81.19 :
> https://www.legisquebec.gouv.qc.ca/fr/document/lc/N-1.1). Depuis 2024, elle doit contenir certains éléments
> précis, et la CNESST offre un modèle et un guide. Je travaille sur Complice, un outil qui aide à la faire signer
> par le personnel; mon guide résume les éléments avec les sources : [lien vers le guide]. Information, et non avis
> juridique.

> **Answer (English group):** Yes. In Québec every employer must adopt and make available a policy to prevent
> psychological harassment, whatever its size (Act respecting labour standards, s. 81.19,
> https://www.legisquebec.gouv.qc.ca/en/document/cs/N-1.1). Since 2024 it must include specific elements, and the
> CNESST offers a model and a guide. I work on Complice, a tool that helps get it signed by staff; my guide sums up
> the elements with sources: [link]. Information, not legal advice.

The "since 2024" and "specific elements" points follow the CNESST harassment policy page
(https://www.cnesst.gouv.qc.ca/en/policy-prevention-management-psychological, from a search summary, 2026-12-14
[TO VERIFY on the page before the bank is used]).

### 1.5 Free directories and other inbound doors

| Door | What it takes | Cost | Source |
|---|---|---|---|
| **Capterra** (also GetApp and Software Advice) | Vendor account, a product profile, categories (HR, compliance); reviews later from customers who agree | Basic profile free; paid placement optional (we do not buy it) | [VERIFIED via search summary of Capterra's own pages] https://www.capterra.com/resources/how-we-ensure-transparency/ , https://digital-markets.gartner.com/capterra-vendor-signup |
| **G2** | Free seller profile [TO VERIFY] | [TO VERIFY] | — |
| **YouTube channel** | Playlists by topic (Québec obligations, policies); each description: the official source, the guide link, the pilot link while places remain | $0 | docs/marketing/videos/publishing.md |
| **LinkedIn articles** | 2 short articles (« Programme de prévention : le formulaire de la CNESST n'est pas encore disponible, que faire? »; « Politique contre le harcèlement : les éléments obligatoires depuis 2024 »), each a summary with the official sources and a link to the full guide | $0 | — |

Each listing and article says « Information et outils, et non avis juridiques ». No reviews from the team or friends;
no reviews bought (acquisition plan §8).

### 1.6 LinkedIn post (Complice page and the owner's profile)

**French (week of Dec 15):**

> Le modèle de politique contre le harcèlement de la CNESST est gratuit. Ce qui manque souvent aux PME du Québec,
> c'est de savoir quelles règles s'appliquent à leur taille, de faire signer chaque personne et de garder la preuve.
> Et le formulaire du programme de prévention de la CNESST n'est pas encore disponible.
>
> C'est pour ça que nous avons fait Complice. En janvier, 3 PME du Québec de 5 à 25 personnes peuvent l'essayer
> gratuitement pendant 4 semaines, avec notre aide pour l'installer.
>
> https://complicequebec.ca/pilot
>
> Information et outils, et non avis juridiques.
> #PME #Québec #CNESST #RH #entrepreneuriat

The CNESST sentence is true on 2026-12-14 (« Le formulaire du programme de prévention n'est pas encore disponible »,
https://www.cnesst.gouv.qc.ca/fr/prevention-securite/organiser-prevention/faire-un-programme-prevention/programme-prevention
[VERIFIED]). Clio re-reads the page the day it is posted and removes the sentence if the form appears.

**For accountants (week of Jan 5):** « Vos clientèles vous posent des questions sur la CNESST, le harcèlement ou la
Loi 25? Complice a un forfait pour les cabinets : jusqu'à 25 entreprises clientes, qui ne paient rien. »
+ https://complicequebec.ca/for-accountants + the disclaimer.

### 1.7 Calendar, 2026-12-15 to 2027-01-15

| Week | Team (Clio, Mary, Claude, developer, Winston, QA) | Owner (person-only) | Owner minutes |
|---|---|---|---|
| **Dec 15 to 21** | Director decides 1 and 2 (section 4). Developer: Québec allowlist (1.2 a), Winston reviews, QA passes the open pages; Claude deploys by Dec 18 (before the holiday freeze). Claude: checks the pilot form asks "how did you hear" with YouTube, group, directory, LinkedIn, search (B6; add if missing). Clio: YouTube descriptions of 02 and 03 point to `/pilot`; LinkedIn post; Capterra profile text; first 10 group answers | Verifies complicequebec.ca in Search Console and Bing Webmaster Tools (20 min); creates the Complice LinkedIn page and posts (15 min); joins 3 to 5 groups and reads their rules (30 min); uploads video 02 FR and EN (10 min); creates the Capterra vendor account and pastes the profile (20 min) | **95** |
| **Dec 22 to 28** | Holidays: no deploys (release plan). Claude: sends the Québec sitemap in Search Console once the owner has verified (or the owner clicks, 5 min). Clio: 10 more answers; first LinkedIn article; drafts the 8 adviser emails to published addresses | 2 group answers if there are questions (15 min) | 0 to 15 |
| **Dec 29 to Jan 4** | Mary: first Search Console look (indexed pages, impressions). Clio: second article. John: acceptance emails ready (playbook §3). Claude: support@ ready for the first acceptance (playbook §8) | Uploads video 03 FR and EN (10 min); publishes the first article (5 min) | 15 |
| **Jan 5 to 11** | Claude: reads applications each morning, ranks them (playbook §2), drafts replies. Clio: one group answer a day ready to paste | Sends the 8 adviser emails in one sitting (30 min); group answers (30 min); accountant post (5 min); acceptance emails (10 min); start calls, 20 min each | **75 + 20 per pilot** |
| **Jan 12 to 15** | **Director checkpoint, Jan 15**: applications by channel, Search Console impressions; decisions 3 and 4 | Group answers (30 min); start calls; replies from support@ (about 10 min a day while pilots run, playbook) | 30 + 20 per pilot |

Week 1 is above the 2 hours only by one-time sign-ups; the following weeks stay at 1 hour or less, plus pilot calls if
pilots come.

---

## 2. Should we hire a marketing firm?

**Recommendation: no, not now. Revisit at R3 (2027-03-01) or at 10 paying customers, whichever comes first, and then
only for a fixed-price, one-off job.** Candidly:

**What it costs (published figures, Québec, accessed 2026-12-14).**

| Source | What it shows |
|---|---|
| Clutch, inbound marketing agencies in Québec, first 10 listed (all in Montréal or the region) | Hourly rates $50 to $99 (1 agency), $100 to $149 (4), $150 to $199 (5). Minimum project $1,000+ (5 agencies), $5,000+ (2), $10,000+ (2), $25,000+ (1). https://clutch.co/ca/agencies/inbound-marketing/quebec-province [THIRD-PARTY directory, figures entered by the agencies] |
| Digitad (Montréal), SEO and paid social price pages | Packages described (SEO: 2 or 4 content pieces a month; paid social by ad budget up to $2,500 or $2,500 to $5,000 a month), **no price published**; 6 or 12-month or no-commitment terms; $300 off setup for 6 months. https://digitad.ca/prix-referencement-web/ , https://digitad.ca/prix-publicite-medias-sociaux/ [VERIFIED] |
| helloDarwin directory of Québec agencies | No prices on the listing pages fetched today [VERIFIED]; a search summary showed profiles at about $95 to $150 an hour [THIRD-PARTY] https://hellodarwin.com/fr/agences/agence-marketing/quebec |
| Monthly retainers for a Québec SME | **Unknown**: no Québec agency page found today publishes a monthly price. A 2026 French (Europe) guide gives €1,000 to €3,500 a month for social media management (Hostinger, https://www.hostinger.com/fr/tutoriels/?p=28540 [THIRD-PARTY, not Québec]) |

**Why not now.**
1. **The math.** At $29 a month, the smallest Québec agency project ($1,000) equals about 34 customer-months of
   Essentials, and a modest retainer (say $1,500 a month [ESTIMATE]) needs about 52 paying customers just to pay for
   itself. We have none yet.
2. **A firm has no shortcut we accept.** An agency does not know small Québec employers who want a pilot any more
   than we do. What agencies sell that works fast is paid ads or outreach (cold email, calls, bought lists), and the
   owner has ruled out both. Candidly: if pilots in January mattered more than the no-ads rule, the fast lever would
   be a small capped ad test run by a freelancer (below), not a firm on retainer. We do not recommend breaking the
   rule for 3 pilots.
3. **What a firm sells slowly, we already do.** SEO content, guides, videos, brand voice and French editing are in
   the team (Clio, the content writer, the SEO specialist, the Québec French editor). A firm would rewrite our sourced
   guides into marketing copy and add review risk ("never promise compliance").
4. **We do not know yet what converts.** Paying a firm before the pilots answer "would you pay $29?" is paying to
   amplify a message we have not tested.

**When it would make sense.**
- After R2, when Search Console and the "how did you hear" answers show which channel works, and monthly revenue
  covers the cost several times over.
- For a **fixed-price, one-off job** the team cannot do: for example a Québec-French radio or podcast sponsorship
  bought through a media buyer, a professional voice for the videos (the narration is synthetic today), or a
  technical SEO audit by a second pair of eyes before or right after R2.
- If the owner ever lifts the no-ads rule: a small, capped Google Ads test (for example on « politique harcèlement
  modèle Québec ») run by a freelancer with a written cap, measured against trials started.
- Never a multi-month retainer without a written exit; never a firm that does cold email or buys lists in our name.

---

## 3. The gap in the market: does it still hold? (Mary, 2026-12-14)

### 3.1 Re-checked today

| Fact in competitors-2026-12.md (2026-12-13) | Today | Source (accessed 2026-12-14) |
|---|---|---|
| Peninsula does not serve Québec; $279 to $519 a month; 1, 3 or 5-year contracts | **Still true**: "eight provinces", Québec not listed; same prices and terms | [VERIFIED] https://www.peninsulacanada.ca/faq/ |
| BrightHR: $25.00 to $55.20 per employee a month; 24 to 60-month terms; no Québec or French | **Still true**; 36 months is the term sold online; FAQ still says "from $5.70" (inconsistent) | [VERIFIED] https://brighthr.com/ca/pricing |
| CFIB: $34 plus $3 per employee a month | **Still true** | [VERIFIED] https://www.cfib-fcei.ca/en/become-a-cfib-member |
| CNESST prevention program form not available | **Still true**: « Le formulaire du programme de prévention n'est pas encore disponible », « sera disponible à une date ultérieure »; 20 workers or more | [VERIFIED] https://www.cnesst.gouv.qc.ca/fr/prevention-securite/organiser-prevention/faire-un-programme-prevention/programme-prevention |
| No Québec SaaS found built around CNESST, LNT and Law 25 for 1 to 50 employees with signatures and proof | **Still true** after 7 searches today (FR and EN: "logiciel conformité CNESST programme de prévention PME", "plateforme conformité Loi 25 PME", "Québec HR compliance software small business French harassment policy e-signature", and others). Searches are not proof of absence; Capterra.ca and the Québec software directories are still not checked | Search results listed in 3.2 |

### 3.2 New names found today (not in competitors-2026-12.md)

| Name | What it is | Overlap with Complice | Source |
|---|---|---|---|
| **Info Employeur** ("propulsé par Exact RH inc.") | Québec HR and OHS **consulting** for SMEs and non-profits: Law 25, Law 27 (LMRSST), psychosocial risks, CNESST, Law 42 (harassment), policies, handbooks, pay equity. Free 40-point compliance self-assessment, free guides, free AI-at-work policy, free consultation by phone. No prices, no software, no employee e-signature found | **Same topics, same audience, opposite model**: people and quotes, not a $29 tool. Their free 40-point assessment competes with our quiz for the owner's first click. A possible partner later (they do what we do not: advice) [ESTIMATE] | [VERIFIED] https://info-employeur.ca/ , https://info-employeur.ca/en/ |
| **KollabHR** | HR platform described as "built out of Quebec" for teams of 10 to 100; **free for 1 to 10 members**, then $4.95 per employee a month, cancel any time | Price and "no contract" overlap; **no** harassment policy, CNESST, Law 25, prevention program or policy signatures found on its pricing page | [VERIFIED pricing] https://www.kollabhr.com/pricing ; Québec origin [THIRD-PARTY, its own blog] https://www.kollabhr.com/blogs/best-canadian-made-hr-software/ |
| **YOUNIQC** | Bilingual "Check-Up Conformité" for Québec self-employed and micro-businesses: 16 questions, $39 once, a prioritized list with official sources and a deadline calendar; an AI "operator" for one-person businesses | Overlaps our free quiz, but aimed at businesses without staff; no policies, signatures or binder. Operator not named on the page | [VERIFIED] https://youniqc.com/en/resources/cnesst-self-employed-micro-business/ |

None of the three, nor the 2026-12-13 list, combines: French first, Québec obligations (CNESST prevention program or
action plan, LNT harassment policy, Law 25 register), employee signatures by link with the proof kept, at about
$29 a month with no contract.

### 3.3 The gap, in 3 lines

1. Small Québec employers (1 to 50 staff) still have free models (CNESST, CFIB) or expensive advice on contracts
   (Peninsula does not serve Québec; BrightHR asks 2 to 5 years), and Québec consultants who quote by project.
2. Nobody found turns the Québec obligations into a list, French-first policies, employee signatures and a binder of
   proof at a phone-plan price, month to month.
3. The CNESST prevention program form is still "not yet available", and new consulting entrants (Info Employeur)
   show the demand is real; our risk is trust (no advice line, unknown brand), not a crowded market.

### 3.4 The 3 sharpest messages that follow

Each ends with « Information et outils, et non avis juridiques. » / "Information and tools, not legal advice." None
promises compliance; no competitor is named.

**A. Proof, not a template (the main one).**
- FR : « Le modèle de politique, vous pouvez le trouver gratuitement. Ce qui manque, c'est la preuve que chaque
  personne de votre équipe l'a lu et signé. Complice la garde pour vous. »
- EN: "You can find the policy template for free. What's missing is proof that each person on your team read and
  signed it. Complice keeps it for you."

**B. Québec rules, French first.**
- FR : « Pensé pour les règles du Québec, en français d'abord : CNESST, Loi sur les normes du travail, Loi 25. Vous
  voyez ce qui s'applique à votre taille, avec la source officielle. »
- EN: "Built for Québec's rules, French first: the CNESST, the Act respecting labour standards, Law 25. See what
  applies at your size, with the official source."

**C. A phone-plan price, no contract.**
- FR : « 29 $ par mois pour moins de 25 personnes, sans contrat, annulable en tout temps. Essai de 14 jours sans
  carte de crédit. »
- EN: "$29 a month for fewer than 25 people, no contract, cancel any time. 14-day trial, no credit card."

**Where to use them:** A on the pilot page and in the LinkedIn post; B on the Québec home page and YouTube
descriptions; C on pricing (the honest comparison block P3 in competitors-2026-12.md). The Québec French editor
re-reads each before it ships.

---

## 4. What the Director must decide

| # | Decision | Recommendation |
|---|---|---|
| 1 | The R2 gate says "2 activated pilots including Québec". With no network, that may not happen by 2027-02-01. Keep it? | **Change it: R2 goes ahead on QA, security review and the alert test; the pilots stop being a launch condition.** Keep the pilot banner open after R2 (3 Québec places, until filled), and treat the first R2 trials as the learning the pilot was for (the same 3 weekly questions to trials who agree). Otherwise the launch, which is what brings search traffic, waits on pilots that need search traffic |
| 2 | Open the Québec public pages to search before R2 (1.2)? | **Yes, option (a), a Québec allowlist, target 2026-12-17**, if Winston's review and QA find no blocker on those pages. Ontario stays closed. CLAUDE.md's "private until launch" line is updated with the reason |
| 3 | If fewer than 2 Québec applications by 2027-01-15: widen the pilot gate? | **Yes: accept 3 and 4-employee Québec businesses from Jan 15** (they need the harassment policy too, LNT art. 81.19 per ObligationsQuebec.sql), and keep rolling starts to the end of February. Keep "independent, no HR department" |
| 4 | Hire a marketing firm? | **No now.** Revisit at R3 or 10 paying customers, for a fixed-price one-off job only (section 2) |
| 5 | Which message leads? | **A (proof, not a template)** on the pilot page and the first post; B and C as in 3.4 |
| 6 | Owner's first week at about 95 minutes (one-time sign-ups: Search Console, Bing, LinkedIn page, groups, Capterra)? | **Yes**, then about 1 hour a week. If the owner has less time, drop Capterra and LinkedIn first; keep Search Console and the group answers |
| 7 | Send the 8 adviser emails on Jan 5 even though they will not bring January pilots? | **Yes.** 30 minutes once; a slow inbound channel for February onward |

---

## 5. Measures for this plan

- Applications by "how did you hear" (pilot form): search, YouTube, group or forum, directory, LinkedIn, support
  network, accountant. Read on Jan 15 and Jan 29.
- Search Console for complicequebec.ca (if decision 2 is yes): indexed pages, impressions, clicks per guide.
- YouTube Studio: views and clicks to the site per video.
- Owner minutes per week (the owner tells Claude a number; no tracking).
- Pilots started and activated (playbook §6).

## 6. For docs/legal-review.md (Claude copies; this file does not edit it)

From memory or a search summary, not re-read on the official text:
- CASL: whether the one-time request to a support organisation's published address is a commercial electronic
  message, and the business-address exemption (s. 10(9)(b)). Justice Laws returned HTTP 403 to the fetch tool today.
- The group answer in 1.4: LNT art. 81.19 and the minimum content of the policy since 2024 (CNESST page from a search
  summary).
- The LinkedIn sentence on the CNESST prevention program form: true on 2026-12-14, re-read the day it is posted.
- Message C states a price; it must match scripts/stripe-setup.ps1 on the day it is published.

## Change log

- 2026-12-14: written by Clio with Mary, at the Director's request (zero pilots three weeks before R1). Revised the
  same day: the owner knows nobody in the target market (Director), so the owner's-network channel was removed and
  the plan rebuilt on channels that work for a newcomer (early indexing of the Québec pages, YouTube, groups,
  directories, LinkedIn, support networks, accountants inbound); likelihoods stated; decision 1 proposes that R2
  stops waiting for pilots.
