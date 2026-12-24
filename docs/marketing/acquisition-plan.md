# Acquisition plan: customers find us (inbound only)

Owner of this plan: Clio (marketing). Written 2026-12-13, revised the same day to inbound only. Claude drives the
order and may change it (CLAUDE.md); changes go in the change log at the bottom, with the reason.

**Readjusted 2026-12-23 (owner: all our projects find customers through online ads; Director decision the same day):**
paid online ads are now the main way to find customers, for Complice and every other project. The free guides and
tools stay: they cost nothing more, ads land on them, and search keeps bringing free visitors over time. Rules for
every ad: a small test budget first with a stop rule written before it starts; French in Québec; measured without ad
cookies (a source label on each link, recorded by the app); never a promise of compliance; a channel grows only when
what it costs per paying customer comes back within about 3 months of that customer's subscription. Cold emails, walk-ins and
cold calls stay out.

**The direction before (owner, 2026-12-13):** customers find us; we do not chase them. No paid ads (owner's constraint from
the start, lifted 2026-12-23), no walk-ins, no cold emails, no cold calls. Everything below makes Complice easy to find, easy to try and
easy to recommend. The owner's person-only time is about 1 to 2 hours a week.

**Labels used in this file.** [ASSUMPTION] = our guess, to test. [TO VERIFY] = a fact to check before acting on it.
**Source labels (built 2026-12-24, roadmap #122, live 2027-01-03):** every link to the pilot page carries
`?src=<label>`, lower-case letters, digits and hyphens, at most 40 characters. The admin page and the notice to
support show it with each application. Labels in use: `gads-jan` (Google Ads, January, French search in Québec;
the ad's final URL is https://complicequebec.ca/fr/pilot?src=gads-jan), `newsletter-<network>` for a support
network's newsletter, `guide-<slug>` for a link from one of our guides, `video-<nn>` for a video description.
A link without a label is counted as "none".

[ESTIMATE] = a number made up to plan with, no source. "From memory" = a legal point not re-read on the official
source; each is also listed in section 10 for docs/legal-review.md.

**Facts from the repo this plan relies on.**
- Prices (scripts/stripe-setup.ps1, the same in Québec and Ontario, tax excluded): Essentials $29/month (fewer than 25
  employees), Plus $59/month (25 to 99), accountant plan $149/month (up to 25 client businesses, which pay nothing).
  Yearly = 10 months ($290, $590, $1,490). One policy bought once $49, every policy $99, new versions for 12 months.
- Trial: 14 days, no card (`TrialDays = 14`), with three emails: welcome, day 7, 2 days before the end (#50). The free
  plan keeps one policy (`Policy_Adopt.sql`). The operator can extend a trial from the admin page (#56, to do).
- The sites are private (noindex, #55) until R2 (week of 2027-02-01). Search Console is set up at R2 (L6). The
  newsletter sends from R2 (it needs the CASL mailing address).
- Québec site: 12 Québec obligations with sources, 3 Québec templates (harassment policy, action plan, prevention
  program), the personal information policy and incident register (Law 25), 3 Québec calculators (notice, vacation,
  holidays), 8 Québec guides, the "which rules apply to me" quiz, the poster pack (#36). Ontario: 20 guides, 5 tools,
  the news page. Three video scripts in docs/marketing/videos/.

---

## 1. The honest timing

- **Google cannot send anyone before R2.** The sites are noindex until the public launch (#55), on purpose: the legal
  pages are drafts until the lawyer review.
- **After R2, new pages usually take 3 to 6 months to rank for their queries, and a new domain takes longer**
  [ASSUMPTION, common SEO experience, no source]. Search Console will give our real numbers from R2.
- **So January and February run on the inbound sources that do not need Google:** support networks' resource pages
  and newsletters, useful answers in groups, the accountant partner page passed from one person to another, and the
  YouTube videos once public.
- **Consequence for the pilot:** pilots apply through the pilot programme page instead of being recruited. They will
  arrive later and fewer than by chasing. The release plan's R1 (2027-01-04 to 01-29) becomes **rolling pilot starts
  from mid-January** [proposal for John (PM) and the Director: R1 exit can be met with 2 pilots, the Québec one
  included; R2 does not wait for a third].
- **Consequence for the targets:** 10 paying customers by end of March is unlikely without chasing. Revised below.

## 2. Revised targets [ESTIMATE, to replace by real numbers from R2]

| Target | Date | Main source |
|---|---|---|
| Pilot page live, banner on both sites | 2027-01-11 | build item B1 |
| 2 to 3 pilots accepted (at least 1 in Québec) | 2027-01-31 | pilot page, support networks, group answers |
| First paying customer | February 2027 | a pilot converting at R2 |
| 10 paying customers | end of May 2027 (was end of March) | pilots, accountants, first search traffic |
| 100 paying customers | end of 2027 as a stretch; 40 to 100 is the honest range | search from mid-2027 |

**New paying customers per month after R2 [ESTIMATE]:**

| Month | New paying | Cumulative | Why |
|---|---|---|---|
| Feb 2027 | 1 to 2 | 1 to 2 | pilot conversions |
| Mar | 1 to 3 | 2 to 5 | first trials from networks, groups, videos |
| Apr | 2 to 3 | 4 to 8 | first guides start to rank |
| May | 2 to 4 | 6 to 12 | accountant partner page, more videos |
| Jun to Aug | 4 to 6 a month | 18 to 30 | search grows; summer is quiet for owners [ASSUMPTION] |
| Sep to Dec | 8 to 15 a month | 50 to 90 | search and referrals compound; January law changes bring searches [ASSUMPTION] |

Reaching 100 needs about 10 new paying customers a month from mid-2027. With a 20% trial-to-paid rate
[ASSUMPTION], that is about 50 trials a month, and with 3% of visitors starting a trial [ASSUMPTION], about 1,700
visits a month to the Québec and Ontario sites. The funnel numbers from R2 tell us whether this holds; the team
readjusts in the monthly review.

A "paying customer" is one paying Stripe account: a business on Essentials or Plus, a one-time purchase, or one
accountant practice (its client businesses are counted separately as "businesses served").

## 3. What the team builds first (in this order)

Proposed items, roadmap style. Claude numbers them when adding them to docs/roadmap.html (phase E, before launch,
unless marked).

| Order | Item | What it is | Size | Who | Needed by |
|---|---|---|---|---|---|
| B1 | **Pilot programme page, application form and banner** | Public page on each site (Québec in French first, then English; Ontario page from Ontario facts only): who can apply (5 to 49 employees, no HR department, independent), what pilots get and give (section 5). Form: business name, province, number of employees (band), sector, first name, work email, one free-text question "what worries you most as an employer?", the pilot terms to accept, and an unchecked box for the newsletter. Stored like contact messages, listed on the admin page with "accept" (which extends the trial with #56) and "decline" (a polite email). A dismissible banner on public pages: "Programme pilote : 3 places, gratuit 4 semaines" until the places are filled (an admin switch). The page is reachable by link while the site is noindex. | M | Sally (page), Clio (text), Claude (build, browser path step), Winston (review) | 2027-01-11 |
| B2 | **Quiz as the front door** | The "which rules apply to me" quiz becomes the first action on the home page and at the end of every guide and tool. Its result page offers "save this list: start the 14-day trial, no card" and the pilot page while places remain. | S | Sally, Claude | 2027-01-11 |
| B3 | **The 8 new Québec guides** | Section 4.1, FR and EN, each with its official sources, a next step (tool, template or quiz) and its place in the sitemap. Anything from memory goes to the lawyer list. | L | Clio (drafts), Claude (sources, build) | before R2, so they are indexed at launch |
| B4 | **Internal linking pass** | Each guide links to its tool or template, to two related guides and to the quiz; each tool links back to its guides; each obligation page links to its guide and the reverse; the news items link to the guides they change. A test that fails when a Québec page links to an Ontario page. | S | Claude | before R2 |
| B5 | **Partner page for accountants and advisors** | "Pour les cabinets et conseillers" / "For accountants and advisors": what Complice does for their clients, the accountant plan ($149, 25 clients), the limits (information, not legal advice), a printable one-page sheet, and a "recommend Complice" link they can send to a client. No reward until #49 and the ethics check (section 4.5). | S | Clio, Sally, Claude | R2 |
| B6 | **"How did you hear about us?" and a funnel box** | One optional question at sign-up and on the pilot form (search, YouTube, accountant or advisor, support network or chamber, group or forum, someone I know, other); an admin box per month: trials started, activated (a policy adopted in the trial), converted, by answer. No cookies. | S | Claude, John | R2 |
| B7 | **Page for support networks** | "Pour les organismes d'accompagnement" / "For business support organizations": a 3-line description in FR and EN they can copy, the free tools and guides to link to, the logo. Makes each listing request (section 4.8) a 5-minute email. | S | Clio, Claude | 2027-01-11 (with B1) |
| B8 | **Videos on their pages** | Each video linked from its guide or tool page with a thumbnail and a link to YouTube, not an embedded player (the strict content security policy from #21 and Law 25 tracking concerns; Winston decides). | S | Claude, Winston | R2 (when the videos go public) |
| B9 | **Québec news items** | The news page and the newsletter carry Québec changes on the Québec site (the news today is "What changed in Ontario law"). One item a month, from the weekly source check (#44 later). | S, then content | Clio, Claude | R2 |
| B10 | **Second wave of guides** | Section 4.2, 8 more Québec pages, one a week after R2. | L | Clio, Claude | Feb to Apr 2027 |
| — | Move **#47 Was this guide useful?** to just after R2 | Shows which guides to improve; helps search. | S | Claude | March 2027 |
| — | Move **#49 Referral by accountants** earlier if 2 or more practices use the accountant plan by April | | M | Claude | readjust then |

## 4. Channels: what makes customers come to us

Ranked by expected customers per hour of effort for a tiny team [ESTIMATE]. Search is slow to start and largest later.

| Rank | Channel | Starts working | Customers per hour by end of 2027 | Cash cost |
|---|---|---|---|---|
| 1 | Search: free tools, guides, the quiz | R2 + 3 to 6 months | highest | $0 |
| 2 | Accountant and advisor partner page (#24 built, #49 later) | R2 | high | $0 (reward later) |
| 3 | Pilot programme page (and pilots' testimonials) | January | high, one-off | $0 |
| 4 | Listings on support networks' resource pages and newsletters | January (applied once) | medium | $0 [TO VERIFY] |
| 5 | YouTube, each video linking to a free tool | R2 | medium | $0 |
| 6 | Newsletter fed by the news page (CASL) | R2 | converts, does not find | $0 |
| 7 | Useful answers in Québec entrepreneur groups and forums | January | low to medium | $0 |
| 8 | Directories and software listings | R2 | low | $0 to membership [TO VERIFY] |
| 9 | Google Business Profile | only if eligible | low | $0 |

### 4.1 Search: the 8 new Québec guides (B3)

Each targets a question owners type. Demand is a relative [ESTIMATE]: no search-volume data yet; Search Console at R2
and the free keyword tools then give real numbers.

| # | French title (target query) | English title (target query) | Leads to | Demand [ESTIMATE] |
|---|---|---|---|---|
| Q1 | Embaucher une première personne au Québec : la liste (« embaucher premier employé Québec obligations ») | Hiring your first employee in Québec: the checklist ("hiring first employee quebec") | quiz, trial | high |
| Q2 | Inscription à la CNESST : qui doit s'inscrire et quand (« inscription CNESST employeur ») | Registering with the CNESST as an employer ("cnesst employer registration") | quiz | high |
| Q3 | Premiers secours au travail : trousses et secouristes (« secouriste obligatoire au travail Québec ») | First aid at work in Québec: kits and first aiders ("first aid requirements workplace quebec") | poster pack, training records | medium |
| Q4 | Agent de liaison ou comité en santé et sécurité : lequel? (« agent de liaison santé sécurité ») | Health and safety liaison officer or committee in Québec | quiz | medium, rising since the 2025-10-01 regulation |
| Q5 | Plainte pour harcèlement psychologique : les étapes pour l'employeur (« plainte harcèlement psychologique employeur ») | A harassment complaint in Québec: what the employer does next | harassment policy | medium; Québec sources only (the complaint kit #25 cites Ontario guidance) |
| Q6 | Registre des incidents de confidentialité : modèle pour PME (« registre incidents de confidentialité modèle ») | Confidentiality incident register for a small business | free incident register | medium |
| Q7 | Inscription à l'OQLF à 25 personnes (« OQLF 25 employés ») | OQLF registration at 25 employees | quiz | low to medium |
| Q8 | La loi du 1 % : la formation à 2 M$ de masse salariale (« loi 1 % formation masse salariale ») | Québec's 1% training rule | quiz | low to medium |

Sources for the facts these pages build on are those of src/Complice.Database/Seed/ObligationsQuebec.sql (CNESST,
LégisQuébec, OQLF); each new page re-reads its official source and records the date checked.

### 4.1b Director decision 2026-12-16: one guide a week, from what people type

Most of the second wave below already exists (harassment policy, prevention program, posters, holidays, Law 25, pay
equity). The Québec site is open to search since #86, and the market scan (docs/research/market-scan-quebec-2026-12-16.md,
section 4) shows people type **« exemple », « modèle », « obligatoire »** and new laws (loi 27, loi 42), not software names.

- **Cadence:** the content writer publishes one Québec guide a week (FR and EN), starting the week the pause ends.
  Each goes through the legal checker and the Québec French editor before it ships. Ontario waits for its own demand.
- **Next four, in order:** (1) « Attestation de Revenu Québec : qui doit la demander » (official page already copied,
  leads to subcontractor documents); (2) « Prouver que le personnel a lu et signé vos politiques » (the #111 message,
  leads to the trial); (3) « Formation sur le harcèlement : est-elle obligatoire? » (answer from the official text
  only); (4) « Risques psychosociaux : ce que la loi 27 demande à l'employeur », once the legal checker settles the
  20-person threshold.
- **One pass on existing pages first (S):** the harassment and prevention guides get titles and first lines that answer
  « exemple / modèle / obligatoire » as typed, and a link to the matching template.
- **Measure:** Search Console on the Québec domain (registered 2026-12-14 with the sitemap; Bing too): Claude reads it
  through the owner when needed. After 8 weeks, keep writing on the themes that get impressions and stop the rest.

### 4.2 Search: the second wave (B10), more pages for what owners type

[ESTIMATE for demand; Québec sources only; each new legal fact checked on its source or put on the lawyer list.]

| # | French query it targets | English query | Leads to |
|---|---|---|---|
| Q9 | « modèle politique harcèlement psychologique » | "quebec harassment policy template" | the harassment policy template (free plan keeps one policy) |
| Q10 | « plan d'action santé sécurité modèle » | "health and safety action plan quebec template" | action plan template |
| Q11 | « programme de prévention modèle PME » | "prevention program template quebec" | prevention program template |
| Q12 | « affichage obligatoire employeur Québec » | "mandatory workplace postings quebec" | poster pack |
| Q13 | « jours fériés 2027 Québec employeur » (seasonal, refreshed each year) | "quebec statutory holidays 2027" | holiday pay calculator |
| Q14 | « responsable protection renseignements personnels PME » | "privacy officer quebec small business" | Law 25 policy, quiz |
| Q15 | « équité salariale 10 employés » | "pay equity quebec 10 employees" | quiz |
| Q16 | « accueil nouvel employé obligations Québec » | "onboarding new employee quebec obligations" | new-hire pack, trial |

**On every page (B2, B4):** the answer in two lines at the top, who it applies to, steps, official source with the
date checked, then the next step (tool, template or quiz) and "Essai gratuit de 14 jours, sans carte de crédit".
Titles start with the question as typed. Questions from the "Suggest a question" inbox (admin page) become new pages.

**Ontario:** the 20 guides and 5 tools are indexed at R2 too; new Ontario pages come from Ontario rules only, after
the Québec waves, unless Search Console shows Ontario demand first.

- Who: Clio drafts, Claude builds and checks sources. Cost: $0.
- Metrics: impressions, clicks and positions per page (Search Console, from R2); tool uses (`tool.used`, exists);
  trials by "how did you hear" (B6).

### 4.3 The pilot programme page (B1)

The pilots apply themselves. Traffic to the page in January comes from the support networks (4.8), group answers
(4.7) and the partner page; from R2, from the banner on every public page.

**Banner, Québec French:** « Programme pilote : 3 PME du Québec, gratuit pendant 4 semaines. Proposer votre
entreprise → »
**Banner, English:** "Pilot programme: 3 small businesses, free for 4 weeks. Apply →"

**Page text, Québec French (Clio; Sally lays it out):**

> **Programme pilote Complice**
>
> Vous avez de 5 à 49 personnes à votre emploi au Québec et pas de service RH? Essayez Complice gratuitement pendant
> 4 semaines, avec notre aide pour l'installer.
>
> **Vous recevez :** toutes les fonctions payantes pendant 4 semaines; une séance de 30 minutes pour importer votre
> personnel et adopter votre première politique; ensuite, 50 % de rabais pendant 3 mois si vous continuez [proposition,
> décision de John]; vos suggestions passent en premier.
>
> **Nous vous demandons :** de répondre chaque semaine à 3 questions courtes par courriel; un appel de 15 minutes à la
> fin; d'utiliser le lien « Signaler un problème ». Si l'expérience vous plaît, nous vous demanderons, sans
> obligation, un court témoignage.
>
> Complice donne de l'information et des outils, et non des avis juridiques. Les textes juridiques du site sont en
> cours de révision pendant le programme pilote.

**Page text, English:**

> **Complice pilot programme**
>
> You have 5 to 49 people working for you and no HR department? Try Complice free for 4 weeks, with our help to set
> it up.
>
> **You get:** every paid feature for 4 weeks; a 30-minute session to import your staff and adopt your first policy;
> then 50% off for 3 months if you continue [proposal, John decides]; your suggestions go first.
>
> **We ask:** three short questions by email each week; one 15-minute call at the end; use the "Report a problem"
> link. If you like it, we may ask for a short testimonial; it is never required.
>
> Complice gives information and tools, not legal advice. The site's legal texts are under review during the pilot.

Selection (owner reads each application, about 5 minutes): Québec first (at least 1 of the 3), 5 to 49 employees,
independent, no HR department. Accepted pilots sign the plain-words pilot terms in the form (release plan R1 entry).
Weekly 3-question emails are written by John and sent by Claude; only the setup session and the final call are the
owner's.

- Metric: applications, accepted, R1 exit steps reached (questions answered, a policy adopted, employees added, a
  signature collected), converted at R2.

### 4.4 YouTube: each video links to a free tool

The 3 scripted videos (docs/marketing/videos/) are recorded in R1 on demo businesses and go public at R2, French and
English the same day. Each description and end screen points to one free tool or the quiz, not only the home page:

| Video | Points to |
|---|---|
| 01 What a Québec employer must have in place | the "which rules apply to me" quiz |
| 02 The harassment policy in 5 minutes | the harassment policy guide, then the trial |
| 03 Team signatures | the trial, and the pilot page while places remain |

**Next 6 (Québec, one FR/EN pair every 2 weeks after R2; Clio writes from Québec sources only):**

| # | Title (FR) | Points to |
|---|---|---|
| 04 | Programme de prévention ou plan d'action : lequel pour vous? | quiz, guide |
| 05 | Loi 25 pour une PME : les 3 premiers gestes | incident register (free on every plan) |
| 06 | Calculer l'indemnité de vacances au Québec | vacation calculator |
| 07 | Quel préavis pour mettre fin à un emploi? | notice calculator |
| 08 | Indemnité pour jour férié : le calcul | holiday calculator |
| 09 | Accueillir une nouvelle personne salariée : ce qu'il faut remettre | guide Q1 / Q16, trial |

Ontario videos come after these, from Ontario rules only.

**Option for the Director:** make video 01 public in mid-January instead of at R2. It is information with sources
and films demo data only; its link would bring pilots. The catch: the site it points to shows draft legal pages.
[Decision for the Director; the release plan says public at R2.]

- Who: Clio (scripts, recording, subtitles, descriptions with sources). Owner: creates the channel (Google sign-in)
  and uploads, about 20 minutes a week.
- Metrics: views, clicks to the site (YouTube Studio), "how did you hear: YouTube" (B6).

### 4.5 Accountants and advisors find us (B5, #24, #49)

Accountants, bookkeepers, payroll bureaus and independent HR consultants are asked by their clients about the CNESST,
harassment policies and Law 25 [ASSUMPTION]. The partner page gives them something to send. The accountant plan
already exists; that is the offer today.
- The partner page ranks for « logiciel conformité employeur pour comptables » and similar [ESTIMATE, low volume,
  high value].
- Listings in the support-network pages (4.8) also reach advisors.
- Referral rewards (#49) wait for the ethics check: CPA codes of ethics may limit commissions or referral fees
  (Ordre des CPA du Québec, *Code de déontologie des comptables professionnels agréés*; CPA Ontario code)
  [TO VERIFY before #49 is designed]. A discount on their own subscription may avoid the issue [ASSUMPTION, lawyer to
  check]. No referral fees to or from lawyers.
- Metrics: practices on the accountant plan; client businesses per practice; "how did you hear: accountant" (B6).

### 4.6 Newsletter fed by the news page (CASL)

Built (#9, #11): double opt-in by email, one-click unsubscribe, consent records, unchecked box on tool emails; each
news item is emailed once. From R2: one Québec item a month (B9) and each law change, FR first, then EN; Ontario items
on the Ontario site.
- Rules: send only to confirmed subscribers; sender name, mailing address and unsubscribe in every email (from memory,
  *Canada's Anti-Spam Legislation*, S.C. 2010, c. 23, s. 6(2) and the CRTC regulations,
  https://laws-lois.justice.gc.ca/eng/acts/E-1.6/ [TO VERIFY]). Never add pilot applicants or partners unless they
  ticked the box and confirmed.
- Metrics: subscribers (admin overview), unsubscribes, trials from news pages.

### 4.7 Useful answers in Québec entrepreneur groups and forums

Answer questions; never pitch. When someone asks "do I need a harassment policy?", the answer gives the rule, the
official source (for example LNT art. 81.19, https://www.legisquebec.gouv.qc.ca/fr/document/lc/N-1.1) and, where it
helps, the link to our guide, which shows the same source. Never assess anyone's own situation: information, not legal
advice. Read each group's rules first [TO VERIFY per group]; post under the owner's own name, saying they run
Complice. Never send private messages to people who did not write first.
- Clio keeps a bank of 20 sourced short answers (FR and EN) to the common questions, so the owner pastes and adapts.
- Who: owner, about 30 minutes a week. Cost: $0. Metric: "how did you hear: group or forum" (B6).

### 4.8 Listings with new-business support networks (applied for once, inbound after)

Organisations that coach new and small businesses often keep resource pages and newsletters for entrepreneurs who are
hiring [ASSUMPTION]. One email each, with the B7 page, asking to be listed among free resources (the free tools and
guides, not the paid product). To approach, Québec first [all TO VERIFY: exact program names, whether they list
private tools, conditions and any fee]: PME MTL, SAJE Accompagnateur d'entrepreneurs, the local economic development
offices of cities and MRC, SADC and CAE in the regions, Futurpreneur Canada, chambers of commerce and SDC (sociétés de
développement commercial), sector associations (restaurants, retail, construction). No partnership is claimed until
the organisation agrees in writing.
- Who: Clio drafts each email; the owner sends them from the Complice address in one sitting (about 1 hour, once).
  This is a one-time request to the organisation's published contact about its resource page, not a sales message to
  businesses [CASL status TO VERIFY with the lawyer: from memory, the business-address exemption of s. 10(9)(b)].
- Metric: listings obtained; "how did you hear: support network" (B6).

### 4.9 Directories and Google Business Profile

- **Directories:** free listings on Québec and Canadian business software and review sites, and chamber member
  directories if a membership is ever worth it [TO VERIFY which, their terms and cost]. One afternoon after R2 (Clio).
- **Google Business Profile:** as we recall Google's guidelines, a business needs in-person contact with customers to
  be eligible, and online-only businesses are not (https://support.google.com/business/answer/3038177) [TO VERIFY].
  Complice is online only and has no public address. Check eligibility once; create a profile only if allowed.

### 4.10 The pilots as proof: case studies and testimonials

- With written consent only, naming what will be used (name, business name, logo, quote, photo), where, and how to
  withdraw it. In Québec, using a person's name or image needs their consent (from memory, *Civil Code of Québec*,
  art. 36, https://www.legisquebec.gouv.qc.ca/fr/document/lc/CCQ-1991 [TO VERIFY]).
- Quotes are their own words; never write one for them; say next to the quote that the pilot was free and discounted
  (from memory, misleading testimonials fall under the *Competition Act*, R.S.C. 1985, c. C-34,
  https://laws-lois.justice.gc.ca/eng/acts/C-34/ [TO VERIFY]).
- Case study (Clio): the business, the starting point, what they did in Complice, the time it took, what they say.
  Never "they are compliant". Used on the home page, the partner page and the support-network page.

## 5. Ideal first customers (who the pages and videos speak to)

**Québec first** (Québec content only from the Québec domain).

| Who | Size | Why the pain is now |
|---|---|---|
| Independent restaurants, cafés, bakeries | 10 to 49 | Constant hiring: each new person needs health and safety information from the start (LSST s. 51; "by the first day" is Complice's reading, legal-review.md) |
| Clinics (dental, physio, optometry, vet) | 5 to 30 | Office manager does HR; handles personal information, so Law 25 (person in charge, incident register) feels close (*Act respecting the protection of personal information in the private sector*, P-39.1, https://www.legisquebec.gouv.qc.ca/fr/document/lc/P-39.1) |
| Construction subcontractors, garages, small manufacturing | 5 to 49 | Physical risks; prevention mechanisms in force from 2025-10-01 (action plan under 20 workers, prevention program from 20), per the CNESST sources in ObligationsQuebec.sql; CNESST visits in these sectors are frequent [ASSUMPTION, TO VERIFY] |
| Independent retail | 5 to 30 | Part-time staff, frequent hires; the harassment policy is required of every employer (LNT art. 81.19) |
| Offices (agencies, small professional firms) | 10 to 49 | Growing past 25: OQLF registration after 6 months at 25 or more (ObligationsQuebec.sql, lawyer to check); pay equity from 10 on average |

**What makes them search today:** a new hire; a complaint or conflict between staff; a CNESST visit or letter; an
accountant mentioning Law 25 or pay equity; crossing 10, 20 or 25 employees; a client or insurer asking for a
harassment policy [ASSUMPTION]. Each trigger has, or gets, a guide (sections 4.1, 4.2).

**Ontario second** (from R2, Ontario rules only): the same sectors with 5 to 99 employees; triggers from the content
plan (job-posting rules from 2026-01-01 at 25 or more, right to disconnect and electronic monitoring at 25 or more,
harassment and violence policies; thresholds to verify on e-Laws, as the guides say).

**Not first:** franchises, businesses with an HR department, over 99 employees, sole proprietors with no staff.

## 6. Positioning and the one-sentence promise

**Positioning.** For the owner of a small business with staff and no HR department, Complice turns employer
obligations into a short list of things done, with the proof kept and each template dated. Unlike a free template, it
is checked against the official sources every week and collects signatures; unlike an HR consultant, it costs about the price of a phone plan
($29/month); unlike full HR software, it does only this [ASSUMPTION: the competitor scan is still open in the brief;
no public comparison until Mary's scan is done].

**Promise, Québec French:** « Voyez ce qui peut s'appliquer à vous comme employeur, adoptez vos politiques, faites-les
signer par votre personnel et gardez la preuve. Chaque semaine, nous consultons les sources officielles et publions
une nouvelle version datée quand un modèle change. »

**Promise, English:** "See what may apply to you as an employer, adopt your policies, get your team's signatures and
keep the proof. Each week we check the official sources and publish a new dated version when a template changes."

**Short line (profiles, end screens, banner):** FR « Vos obligations d'employeur, en ordre, avec la preuve. » EN "Your
employer obligations, in order, with the proof."

**How we follow the law (roadmap #94: never "updated when the law changes").** Say what we actually do, not "AI": FR « Chaque semaine,
nous vérifions les sources officielles (CNESST, Gazette officielle, ministères). Une personne examine chaque
changement avant qu'il touche vos documents, et nous vous avisons. » EN "Every week we check the official sources
(CNESST, the Gazette officielle, the ministries). A person reviews every change before it touches your documents,
and we tell you." Backed by the weekly law watch (#79) and the policy update emails (#72).

**AI in marketing: no (Director decision 2026-12-14, owner proposal).** We do not say "we use AI to always be up to
date". 1) It is not how it works: the weekly watch compares official pages, and a person decides every change.
2) "Always up to date" is a promise we cannot keep for every change on the day it happens, and misleading claims are
a risk under the Competition Act and the Québec Consumer Protection Act [from memory; for docs/legal-review.md].
3) Owners trust a person and an official source more than AI for legal matters. AI may be named where it is used
and helps the customer (drafting a support reply that a person sends), never as a guarantee about the law.

**Never:** "conforme à 100 %", "compliant", "toujours à jour" / "always up to date", "à jour quand la loi change" /
"updated when the law changes", "compliance binder" / « cahier de conformité » (say "proof binder" / « cahier de
preuves »), "compliance sidekick" / « complice en conformité », "grâce à l'IA" / "powered by AI" as a promise about the law, "approuvé par la CNESST", "valid", any government look (brief). Always:
« Information et outils, et non avis juridiques » / "Information and tools, not legal advice".

## 7. 12-week calendar (from 2026-12-14)

| Week | Dates | Team | Owner (person-only) |
|---|---|---|---|
| 1 | Dec 14 | Claude: R0, #56; Sally, Clio: B1 page design and text, B7 text; Clio: Q1, Q2 drafts | — |
| 2 | Dec 21 | Claude: B1, B2, B7 built; Clio: videos 01 to 03 recorded on demo businesses; Q3, Q4 drafts; 10 support-network emails drafted | — |
| 3 | Dec 28 | Holidays: no deploy (release plan). Clio: Q5, Q6; the bank of 20 group answers | — |
| 4 | Jan 4 | R1 opens: domains; B1, B2, B7 deployed (noindex, reachable by link) | Send the support-network emails (1 h, once); create the YouTube channel (20 min) |
| 5 | Jan 11 | Pilot page live, banner on; Claude: B4; Clio: Q7, Q8 | Read applications, accept or decline (30 min); 2 group answers (30 min) |
| 6 | Jan 18 | John: weekly pilot questions; Claude: B3 built; videos EN done, unlisted | Pilot setup sessions as they come (30 min each); group answers (30 min) |
| 7 | Jan 25 | Claude: B5, B6; Clio: case study drafts for consent | Applications; group answers (1 h) |
| 8 | Feb 1 | R2: indexing on, sitemaps, 8 new guides live; videos public; launch news; pilot conversion offer (Claude drafts) | Search Console and Stripe live sign-ins (release plan); upload videos (20 min) |
| 9 | Feb 8 | Clio: first Québec newsletter (B9), video 04; Q9 | Final 15-minute pilot calls; group answers (1.5 h) |
| 10 | Feb 15 | Claude: B8; Clio: Q10; directories (4.9) | Upload video 04; group answers (1 h) |
| 11 | Feb 22 | John: first funnel review from B6; Clio: Q11, video 05 | Upload; group answers (1 h) |
| 12 | Mar 1 | R3 (#47 moved here, #48); Clio: Q12; this plan reviewed with real numbers | Upload; group answers (1 h) |

Owner time: 0 in December, then about 1 to 2 hours a week [ESTIMATE]; pilot setup sessions are the only peak (30
minutes per accepted pilot).

## 8. What we do not do, and why

- **No paid ads: lifted 2026-12-23.** Online ads are now the main channel (see the top of this file); search and
  recommendations still build an asset that ads do not, so the guides continue.
- **No walk-ins, cold emails or cold calls (dropped 2026-12-13).** The owner wants customers to come to us, and the
  owner's time is better spent on the 1 to 2 hours above. Cold email also carries CASL risk (consent rules and large
  penalties; from memory, CASL ss. 6 and 20 [TO VERIFY]), which matters more for a compliance brand. The cost: slower
  pilots and fewer early customers (section 2).
- **No bought lists, scraped emails, or private messages to group members who did not write first.**
- **No pitching in groups.** Answers with sources only; a link to our guide when it helps.
- **No individual legal advice** anywhere (brief; Québec's rules on acts reserved to lawyers are an open question).
- **No "100% compliant", "approved by the CNESST", government colours or logos.**
- **No Ontario content on the Québec site, or translated across** (CLAUDE.md).
- **No Ontario push before Québec is proven.** Ontario pages are indexed at R2 and grow on their own.
- **No fake reviews, team members posing as customers, or testimonials without consent.**
- **No referral fees to lawyers; no reward to accountants before their ethics rules are checked.**
- **No indexing before R2** (#55): the legal pages are drafts.
- **No promising features not built** (training #39, printed posters #37).
- **No tech launch platforms** (for example Product Hunt): our buyer runs a restaurant [ASSUMPTION].
- **No discounts beyond the pilot offer and the yearly plan.**

## 9. Measures

| Measure | Definition | In the app today? |
|---|---|---|
| Free tool use | `tool.used` per day | Yes, admin usage (#19) |
| Trial sign-ups | `account.created`; admin "new this week", "trial" | Yes |
| Pilot applications | applications received, accepted | No: B1 |
| Activation | a business with a `policy.adopted` during its trial | Event yes; rate no: B6 |
| Team engaged | at least one `ack.signed` | Event yes; rate no |
| Trial → paid | trials ended in the month that reached `subscription.started` | Counts yes (paid, trial, free); rate no: B6 |
| Churn | `subscription.canceled` | Yes |
| Where they came from | "how did you hear" answer | No: B6 (no cookies by design); Search Console from R2 |
| Newsletter subscribers | confirmed subscribers | Yes, admin overview |
| Search | impressions, clicks, position per page | Search Console, from R2 |
| Cost per customer | (cash spent + owner hours × an hourly value the owner picks) ÷ new paying customers, per month | No; Clio keeps it in the monthly review |

Starting assumptions to replace with real numbers [ASSUMPTION]: activation 50% of trials, trial → paid 20%, 3% of
visitors to a tool or guide start a trial.

## 10. For the lawyer list (Claude adds these to docs/legal-review.md)

From memory, not re-read on the source: CASL s. 6(2) (content of a commercial message), s. 10(9)(b) (published
business address), s. 20 (penalties); whether the one-time listing request to a support network is a commercial
electronic message; Civil Code of Québec art. 36 (names and images in testimonials); the Competition Act on
testimonials; CPA ethics rules on referral rewards (#49); the pilot terms on the application form (release plan R1);
Google Business Profile eligibility (not legal, to check). Sources used from the repo: ObligationsQuebec.sql (CNESST,
LNT art. 81.19, prevention mechanisms from 2025-10-01, OQLF at 25 employees), docs/marketing/videos/, legal-review.md
(LSST s. 51 reading).

## Change log

- 2026-12-13: plan written by Clio; section on finding the pilots added first at the owner's request, then rewritten
  for a cold start (walk-ins, cold emails to accounting firms, support networks).
- 2026-12-13: **revised to inbound only** at the owner's direction ("we want customers to find us instead of us
  chasing"). Walk-ins, cold emails and cold calls dropped (section 8). The plan is now built on search (8 new Québec
  guides, a second wave of 8, internal linking, the quiz as the front door), a pilot programme page that pilots apply
  through, YouTube videos that each point to a free tool, a partner page for accountants and advisors, listings with
  support networks, useful group answers, the newsletter from the news page, directories and Google Business Profile
  if eligible. Build items B1 to B10 proposed for the roadmap. Targets revised: pilots by end of January through the
  pilot page, 10 paying by end of May instead of end of March, 100 by end of 2027 kept as a stretch (40 to 100 honest
  range). Owner time down to about 1 to 2 hours a week. Proposed to John: rolling pilot starts from mid-January.
- 2026-12-14: Director decision on the owner's proposal to market "we use AI to always be up to date": no; say the
  weekly check of official sources reviewed by a person instead (section 6).
