# Small SaaS ideas: evidence check (2026-12-22)

Mary (market research). For the owner's plan to test several small products, built by AI agents on the same stack
(ASP.NET Core, Azure SQL), sold through search, no ads, no legal advice, nothing regulated or licensed.
Scope widened mid-run: any market in the world. All sources were accessed on 2026-12-22.

## How to read this

- **Official** = a government or legislature page. **Vendor** = a competitor's own claim or a review site
  (Capterra, comparisons); prices change and were not checked on each vendor's own price page unless said.
- **Search demand** = Google autocomplete suggestions (FR/EN, by country) fetched on 2026-12-22. A suggestion shows
  that people type the query; it gives **no volume**. No Keyword Planner or Search Console data was used. Volumes are
  **unverified** for every idea.
- **Score** (out of 25): demand, willingness to pay, gap versus competitors, fit with our stack and cost, risk (5 =
  low risk). It is a judgement, not a measurement.
- Candidate 6 (Ontario pay transparency in job postings) is **dropped from scoring: it is now being built inside
  Complice** (coordinator decision 2026-12-22).

---

## 1. Québec condo syndicates: carnet d'entretien and fonds de prévoyance tracker

**Rule (official).** The *Règlement établissant diverses règles en matière de copropriété divise* is in force since
**2025-08-14** ([quebec.ca, mesures copropriétés](https://www.quebec.ca/habitation-territoire/achat-vente/condos-coproprietes/mesures-coproprietes)):
- Carnet d'entretien (C.c.Q. art. 1070.2): to be established within **three years and one day**; updated by the board
  at least once a year; revised at least every 5 years, every **10 years** for small buildings (8 private portions or
  fewer, or at most 3 storeys above ground, among other cases); a site visit at each establishment or revision.
- Étude du fonds de prévoyance (C.c.Q. art. 1071): first study within three years and one day, renewed every 5 years;
  board sets contributions within 30 days after the annual meeting; up to 10 years to make up a shortfall.
- Attestation sur l'état de la copropriété (art. 1068.1): within 15 days of a selling owner's request.
- Documents made available to owners within 60 days of being produced.
- Our arithmetic (verify): three years and one day from 2025-08-14 is about **2028-08-15**.
- The carnet and the study are prepared by members of professional orders (engineers, évaluateurs agréés, CPA,
  per [Protégez-vous](https://www.protegez-vous.ca/nouvelles/habitation/copropriete-quebec-precise-les-obligations-des-syndicats)).
  **We would only track dates, store documents and remind; we never produce the carnet or the study.**
- Pending: Bill 20 (2026) may add a carnet exemption; the RGCQ criticised it ([RGCQ brief, 2026-03-26](https://rgcq.org/media/aifhqe0k/memoire-rgcq-pl20-2026-03-26-final.pdf)).
  Whether it passed is **unverified**.
- The "registre de la copropriété" was not covered by the page read; its content is **unverified** here.

**Audience.** No official count of syndicates was found. The RGCQ says over 90% of condo buildings have fewer than
21 units ([RGCQ Condoliaison, small condos](https://rgcq.org/media/4wbnetfd/condovol24-no3_dossier-petites-copro.pdf)) and
that its members represent more than 100,000 units ([RGCQ brief 2026](https://rgcq.org/media/aifhqe0k/memoire-rgcq-pl20-2026-03-26-final.pdf)).
Households in condos: 11.7% of Québec households in 2016 (SHQ, cited in search results; old data). Total syndicates:
**unverified** (Registraire des entreprises could give it).

**Competitors.**
- Condoaide: Loi 16 dashboard (attestation, maintenance log, fund tracking); freemium, free tier for one building and
  two admins ([Capterra](https://www.capterra.com/p/10045584/Condoaide/)); paid prices not found.
- CondoFix: Québec maintenance management with a Loi 16 module ([Capterra](https://www.capterra.ca/software/1019443/condofix)); price not found.
- Condo Control, Proprio Expert and similar: broader property tools; prices not found.
- Free: the SHQ publishes a model carnet (per search results; not opened).

**Search demand (FR, Canada).** "carnet d entretien copropriété" suggests *loi 16, obligatoire, date limite, prix,
exemple, pdf, syndic bénévole, québec*; "loi 16 copropriété" suggests *résumé, entrée en vigueur, date limite,
soumission*; "fonds de prévoyance condo" suggests *québec, nouvelle loi, montant*. Strong, deadline-driven signals.

**Who pays.** The syndicate (board volunteers in small self-managed buildings). Price: **unverified**; a guess to test
would be a flat yearly fee per building.

**Cost to test.** A domain (~$20/year, unverified) and one landing page on existing Azure; no Stripe for a waiting list.

**Risks.** Software alone does not satisfy the rule (the professional does). Bill 20 may change the carnet rule.
Small volunteer boards spend little. Free templates exist.

**Score: 20/25** (demand 5, pay 3, gap 4, fit 5, risk 3).

---

## 2. Québec short-term rental hosts: registration, display and municipal rules

**Rule (official).** *Loi sur l'hébergement touristique* and its regulation ([quebec.ca, affichage](https://www.quebec.ca/tourisme-et-loisirs/hebergement-touristique/affichage), updated 2026-12-15):
the registration number in every ad and listing (6 digits, formats "Numéro d'enregistrement", "No d'enregistrement"
or "Enr."); the certificate expiry date on transactional platforms; certificate displayed at the main entrance;
digital certificate sent to each platform; platforms must verify number and expiry date.
- Two proofs of principal residence required for registration or renewal from 2026-09-01 (Québec release of
  2026-03-25, via search results; not opened).
- Tax on lodging: 3.5% of the nightly price when rented through a registered platform ([Revenu Québec](https://www.revenuquebec.ca/fr/entreprises/taxes/taxe-sur-lhebergement/calcul-et-perception-de-la-taxe-sur-lhebergement/));
  Airbnb has collected it for hosts since 2017 (Airbnb help, via search).
- Montréal (adopted 2025-03-18): principal residence only, **June 10 to September 10 only**, yearly city permit,
  banned in Lachine, Saint-Laurent, Saint-Léonard ([montreal.ca](https://montreal.ca/louer-sa-residence-principale-des-touristes)).
- A draft change (cabinet brief 2025-11-11) found the on-site certificate display "not necessary in its current form"
  ([brief 2025-0186](https://cdn-contenu.quebec.ca/cdn-contenu/gouvernement/MCE/dossiers-soumis-conseil-ministres/25-26/2025-0186_memoire.pdf)); adoption **unverified**.

**Audience.** ISQ: 628 *résidences de tourisme* and 1,764 hotel establishments in 2025, **excluding principal
residences** ([ISQ panorama 2026](https://statistique.quebec.ca/en/fichier/panorama-des-regions-du-quebec-2026-hebergement-touristique.pdf)).
Principal-residence registrations: **unverified** (the ministry's Airbnb/VRBO compliance report 2026 has them).

**Competitors.** Property managers (Lodgify, Hostfully) publish Québec guides but no compliance tool was found; the
platforms themselves now verify numbers and collect the tax, which is the main "competitor".

**Search demand.** EN: "airbnb registration number quebec", "airbnb license quebec", "quebec airbnb registration number
lookup". FR: "citq enregistrement", "numero d'enregistrement citq", "vérifier enregistrement citq". "résidence principale
airbnb quebec" returned no suggestion.

**Risks.** Platforms do most of the checking; Montréal shrank the market to a summer window; rules change often.
Note: the CITQ's current role in registration (versus the Ministère du Tourisme) is **unverified**.

**Score: 13/25** (demand 3, pay 2, gap 2, fit 4, risk 2).

---

## 3. French-language check for small online shops and websites (Québec)

**Rule.** Charter of the French language, s. 52: commercial publications, including on a website, must be in French
(Québec government notices of OQLF prosecutions, e.g. [Fournitures Hermès](https://www.quebec.ca/nouvelles/actualites/details/infraction-a-la-charte-de-la-langue-francaise-le-site-web-de-lentreprise-fournitures-hermes-inc-55217)).
Since **2025-06-01**, product inscriptions and the trademark exception are narrowed (only registered trademarks keep
it); non-compliant products made before that date may be sold until 2027-06-01 (law firm summaries:
[DLA Piper](https://www.dlapiper.com/en/insights/publications/2025/06/quebecs-language-laws-changed-this-week),
[Norton Rose](https://www.nortonrosefulbright.com/en/insights/publications/2025/06/reforme-de-la-charte-de-la-langue-francaise)).
**The official regulation and OQLF guidance were not read this run** (from law firms only).

**Audience.** Any business selling to Québec consumers online, including outside Québec; count **unverified**.
Enforcement signal: a steady series of government notices naming companies whose websites broke s. 52, fines such as
$3,000 in 2026 (search results).

**Competitors.** No Québec French-language scanner found. Adjacent: Weglot translation, €15/month Starter, €29
Business (vendor listings, [Capterra](https://www.capterra.com/p/200736/Weglot/pricing/)); generic compliance scanners
(iubenda, accessibility tools at about $45–49/month) do not cover Bill 96.

**Search demand.** Weak: "oqlf site web" (one suggestion), "bill 96 website requirements", "quebec bill 96 websites",
"bill 96 trademarks". "loi 96 site web" returned none.

**Risks.** Saying a page is "compliant" is close to a legal opinion; exceptions (trademarks, recognized
bodies, cultural products) need judgement. Must stay "we found English-only text; s. 52 says …; this is not a
compliance verdict". Low search volume.

**Score: 15/25** (demand 2, pay 3, gap 5, fit 4, risk 1: close to the advice line).

---

## 4. Bilingual quotes and invoices for Québec tradespeople

**Rule (official).** The RBQ licence number is required on estimates, quotes, contracts, statements and invoices, as
"Licence RBQ : XXXX-XXXX-XX"; also in all advertising and on vehicles; members of the CMEQ/CMMTQ are exempt
([RBQ, afficher votre licence](https://www.rbq.gouv.qc.ca/vous-etes/entrepreneur/vos-obligations/la-licence/afficher-votre-licence/)).
French requirement for commercial documents: Charter s. 57 (**not read this run**). GST/QST lines on an invoice are
arithmetic, not filing.

**Audience (official).** **53,662** active licences in 2024-2025 (47,131 by the RBQ + 6,531 by professional
corporations) ([RBQ en bref](https://www.rbq.gouv.qc.ca/la-rbq/la-rbq-en-bref/); column alignment read from a table, verify).

**Competitors.** Elper (Québec): SOUMISSION plan $59/month + $10 per active employee, MAX $99 + $12 (partner blog,
[Soumission Rénovation](https://soumissionrenovation.ca/fr/blogue/engagement-continu-pour-nos-entrepreneurs-nouveau-partenariat-avec-elper));
C-Cube from $80 CAD ([Capterra](https://www.capterra.fr/software/1031585/c-cube)); Jobber (via CFIB); QuickBooks
construction offers.

**Search demand.** "facture rbq" (but suggestions are about paying the RBQ), "modele facture tps tvq excel",
"modèle de facture au québec avec tps tvq", "soumission renovation exemple". Demand is for free templates.

**Risks.** Crowded, low price, buyers want free templates. Little differentiation beyond the RBQ format.

**Score: 13/25** (demand 3, pay 2, gap 1, fit 4, risk 3).

---

## 5. Food-safety logs for small restaurants (Québec)

**Rule (official).** Hygiene and sanitation must be under a person holding the MAPAQ manager certificate (in force
since 2008-11-21); since 2025-07-08 the manager number is no longer asked at permit application, but the obligation
stays ([quebec.ca, gestionnaire](https://www.quebec.ca/sante/alimentation/salubrite-aliments-prevention-risques/etablissements-alimentaires/hygiene-nettoyage/formation-obligatoire-hygiene-salubrite-alimentaires/gestionnaire-etablissement-alimentaire)).
The training is given by authorized trainers (licensed activity: we would not do it). **A legal duty to keep
temperature logs in restaurants was not found** (unverified; may be good practice only).

**Audience.** Number of restaurant permits: **unverified** (in MAPAQ annual report tables; not extracted).

**Competitors.** traqfood USD 29.99/month (App Store); EazyHaccp Pro €49/month; HACCP AI Pro from €19/month
(Capterra listings); sensor products (GastroPilot).

**Search demand.** "registre température réfrigérateur mapaq", "registre température mapaq"; "mapaq formation
gestionnaire en ligne" (training, which we cannot sell).

**Risks.** No proven log obligation; busy owners do not search for software; cheap app competitors.

**Score: 10/25** (demand 2, pay 2, gap 2, fit 3, risk 1: no log rule found to anchor the message).

---

## 6. Ontario pay transparency in job postings

Dropped from scoring: being built inside Complice. For the record: Ontario ESA Part III.1, in force 2026-01-01,
employers with 25+ employees, publicly advertised postings ([ontario.ca/ESAjobpostings](https://www.ontario.ca/ESAjobpostings),
page refused automated reading; details from law firm summaries). Autocomplete is strong ("ontario job posting
requirements 2026", "ontario pay transparency january 2026").

---

## 7. (Added) Québec small landlords: rent-increase notice calendar

**Rule (official).** New method for rent fixing for notices given from **2026-01-01** (five criteria instead of
twelve) ([quebec.ca, calcul 2026](https://www.quebec.ca/nouvelles/actualites/details/le-calcul-de-lajustement-des-loyers-en-2026-68053));
TAL's suggested 2026 rate 3.1% for unheated units (via Protégez-vous; verify on tal.gouv.qc.ca). Tenant has one month
to answer; silence = acceptance; on refusal the landlord applies to the TAL within one month
([TAL, l'augmentation de loyer](https://www.tal.gouv.qc.ca:443/sites/default/files/Laugmentation%20de%20loyer.pdf)).
Notice window for a 12-month lease: 3 to 6 months before the end (tenant guide, FRANCO; **verify C.c.Q. art. 1942**).
The APQ warns a notice on the old TAL form could be void (APQ journal, Dec 2025).

**Product.** Per unit: lease end date, the notice window, a reminder, the TAL's own form and the TAL's own percentages
with the source. **Not** our own rent calculation and no opinion on a dispute.

**Audience.** 40.1% of Québec households were tenants in 2021 (59.9% owners, [ISQ](https://statistique.quebec.ca/fr/document/proprietaires-locataires/publication/propriete-hypotheque-occupation-logements-subventionnes-2001-2021));
number of landlords **unverified**.

**Competitors.** TAL's free calculation tool and model notice (official, free); RentEasy (Québec: TAL lease form,
TAL-method increases, building-wide renewal notices; price not found); TrueRent from $19/month (vendor, not Québec
specific); APQ/CORPIQ membership services.

**Search demand (FR, Canada).** Very strong and seasonal: "augmentation de loyer 2026" suggests *québec, calcul,
pourcentage, tal, formulaire, date limite, montreal*; "avis augmentation loyer" suggests *2026, 2027, date limite,
délai, formulaire, pdf*.

**Risks.** The TAL tool is free; peak is short (January–March); any number we show must be the TAL's own.

**Score: 17/25** (demand 5, pay 3, gap 2, fit 4, risk 3).

---

## Other markets (scope widened)

### 8. Florida condo associations: required document website (25+ units)

**Rule (official).** Since **2026-01-01**, condo associations with **25 or more units** (was 150) must post the
documents listed in s. 718.111(12)(g) on a website or app, updated within 30 days of a change
([Florida Senate, HB 1021 (2024) summary](https://flsenate.gov/Committees/BillSummaries/2024/html/1021);
[HB 913 (2025) analysis](https://www.flsenate.gov/Session/Bill/2025/913/Analyses/h0913z.HAT.PDF)). Associations must
also create an online account with the state division (date differs by source: 2025-07-01 or 2025-10-01).

**Audience.** Number of Florida condo associations with 25+ units: **unverified** (Division of Florida
Condominiums, Timeshares and Mobile Homes).

**Competitors.** SetMySite: hosting $20/month, support from $249/month; CeJay Websites ~$200/year (≤250 units);
BuildingLink, UpperBee, HOA Express (prices not found) (vendor pages via search).

**Search demand (EN, US).** "florida condo website requirements", "florida condo website law", "florida condo
association website requirements", "condo website requirements". Clear.

**Market notes.** English; USD; Stripe works for a Canadian company selling to US customers. US sales tax on SaaS
varies by state; Florida's treatment is **unverified** (ask the accountant). No GDPR; US privacy is state by state.
A Canadian company can sell there; contracts and support in English.

**Risks.** Deadline already passed (late adopters and switchers only); several vendors; boards often go through
their management company; documents may hold personal data (redaction is the board's job, must be stated).

**Score: 17/25** (demand 4, pay 4, gap 2, fit 4, risk 3).

### 9. France: small self-managed copropriétés (syndic bénévole): PPPT and registre dates

**Rule (official).** The projet de plan pluriannuel de travaux applies to copropriétés of **50 lots or fewer since
2025-01-01** (over 200 lots since 2023, 51–200 since 2024) ([service-public.fr F36760](https://service-public.fr/particuliers/vosdroits/F36760?lang=en)).
Every syndic, including volunteer, must register the copropriété in the national register and keep it current; new
fields from 2027-02-21 (SeLoger, via search).
**Audience.** About 887,855 copropriétés, ~60% registered (Anah via [Sénat report](https://www.senat.fr/rap/r23-736-1/r23-736-1_mono.html));
volunteer-managed: ~34,000 up to date in the register, 52,000 registered at least once (SYNBIOSE study, May 2025, a
DREAL slide deck; to verify).
**Competitors.** Coprolib €4/lot/month; Copromatic €39/month + €4 per co-owner; Matera ~€170/year for 2–20 lots;
SimpleSyndic €3/lot/month; Coprily from €39/month (comparison sites).
**Search demand (FR, France).** "plan pluriannuel de travaux petite copropriété", "… obligatoire", "… en cas de vente";
"syndic bénévole en ligne", "syndic bénévole compte bancaire obligatoire".
**Market notes.** French (France French, not Québec French); EUR; Stripe works; GDPR applies (EU data, processor
terms, possibly EU hosting expected); selling from Canada is possible (EU adequacy decision for Canada's PIPEDA).
French VAT on digital services to consumers: **unverified** for B2B syndicates.
**Risks.** Crowded and cheap. Interesting only as a second market for idea 1 (same data model).
**Score: 13/25** (demand 4, pay 2, gap 1, fit 3, risk 3).

### 10. EU: AI literacy record for small businesses (AI Act art. 4)

**Rule.** Art. 4 applies since 2025-02-02; the Digital Omnibus (Council final approval 2026-06-29) keeps the
obligation but drops the "sufficient level" wording (law firm and EU sources via search:
[KI-Campus](https://ki-campus.org/en/blog/eu-ai-act-ai-omnibus-recalibrates-article-4-ai-literacy-remains-mandatory),
[Commission AI literacy page](https://digital-strategy.ec.europa.eu/en/policies/ai-talent-skills-and-literacy)).
No record-keeping duty found (unverified).
**Competitors.** Many training vendors and free courses (not priced this run).
**Search demand (EN, IE/DE).** "eu ai act ai literacy training", "… requirements", "ai literacy training for employees".
**Market notes.** Many languages; EUR; GDPR; overlaps Complice's training engine (#39), so it could be a later Complice
spin-off rather than a new product.
**Score: 11/25** (demand 3, pay 2, gap 1, fit 4, risk 1: softened rule, many free courses).

### 11. UK: small landlord certificate tracker (gas, EICR, EPC, Renters' Rights Act)

**Rule (official).** Renters' Rights Act 2025: phase 1 in force 2026-05-01; landlord database and ombudsman from late
2026, regional rollout ([GOV.UK roadmap](https://www.gov.uk/government/publications/renters-rights-act-2025-implementation-roadmap/implementing-the-renters-rights-act-2025-our-roadmap-for-reforming-the-private-rented-sector)).
**Competitors.** Tenancy Vault £8.99–39.99/month with free tier; LLCR £19/month (5 properties); Proplio £19–29/month;
August free up to 2 tenancies, £8.99/month; PaTMa free–£25 (Capterra and comparisons).
**Search demand (EN, UK).** "renters rights act landlord database / registration / portal", "landlord compliance
checklist 2026".
**Market notes.** English; GBP; Stripe works; UK GDPR; easy to sell from Canada.
**Risks.** Very crowded at low prices.
**Score: 10/25** (demand 4, pay 1, gap 1, fit 3, risk 1).

### Considered and dropped

- **EU GPSR for small Etsy/eBay sellers**: the real need is an EU-based "responsible person", a role we cannot fill
  from Canada; marketplaces already partner with providers (Etsy help).
- **Ontario job postings**: inside Complice (see 6).

---

## Ranked table

| Rank | Idea | Market | Score /25 | Main evidence | Main risk |
|---|---|---|---|---|---|
| 1 | Condo syndicate carnet and fonds tracker | Québec | 20 | Regulation in force 2025-08-14, ~2028-08 deadline; strong FR autocomplete ("date limite", "prix", "syndic bénévole") | Professionals make the documents; small boards pay little; Bill 20 |
| 2 | Rent-increase notice calendar for small landlords | Québec | 17 | New TAL method 2026-01-01; very strong seasonal autocomplete | Free TAL tool; short season |
| 3 | Florida condo document website (25+ units) | US (FL) | 17 | Statute threshold 25 units since 2026-01-01; vendors charge $20–249/month | Deadline passed; several vendors |
| 4 | French-language website check | Québec | 15 | s. 52 prosecutions published; no direct competitor | Close to legal opinion; weak search |
| 5 | STR host registration tracker | Québec | 13 | Display rules, Montréal summer window | Platforms already check; shrinking market |
| 6 | Tradespeople quotes and invoices | Québec | 13 | 53,662 RBQ licences; RBQ format rule | Crowded, free templates |
| 7 | Syndic bénévole PPPT and register | France | 13 | PPPT ≤50 lots since 2025-01-01 | Crowded, €2–4 per lot |
| 8 | AI literacy record | EU | 11 | Art. 4 kept by Omnibus | Softened rule; free courses |
| 9 | Food-safety logs | Québec | 10 | Manager certificate rule | No log duty found; cheap apps |
| 10 | UK landlord certificate tracker | UK | 10 | Renters' Rights Act roadmap | Very crowded |
| – | Ontario job postings | Ontario | – | In force 2026-01-01 | Built inside Complice |

## Top 3: one-week tests

Honest limit: a brand-new domain gets almost no Google traffic in one week. The week builds and submits the page;
the keep-or-kill number is read **4 weeks** after it is indexed (Search Console). Each test: its own domain, one
landing page plus one free tool page in the language of the market, a waiting-list form, privacy note, no payment.
Cost: a domain (about $20/year, unverified) and existing Azure; no Stripe.

1. **Québec condo syndicates.**
   Message: « Carnet d'entretien et étude du fonds de prévoyance : toutes les dates de votre copropriété au même
   endroit. Rappels, documents, sources officielles. » Free tool: enter the number of private portions and storeys,
   get the deadlines and revision interval with the regulation's article cited.
   Search targets: "carnet d'entretien copropriété date limite", "loi 16 copropriété date limite", "carnet d'entretien
   copropriété syndic bénévole", "fonds de prévoyance condo nouvelle loi".
   Keep: ≥ 25 waiting-list sign-ups and ≥ 3 replies to "what would you pay?" within 4 weeks of indexing. Kill: < 8.
2. **Québec rent-increase notices.** Run now: the season peaks January–March 2027.
   Message: « Avis d'augmentation de loyer 2027 : la date limite de chaque logement, le formulaire du TAL et les
   pourcentages du TAL, avec la source. » Free tool: lease end date → notice window (rule cited).
   Search targets: "avis augmentation loyer 2027", "avis augmentation loyer date limite", "augmentation de loyer 2026
   formulaire".
   Keep: ≥ 50 sign-ups by 2027-02-28 and ≥ 10 landlords with 3+ units. Kill: < 15.
3. **Florida condo websites.**
   Message: "Florida's condo website law now covers 25+ unit associations. Post the required documents, see what is
   missing, get reminded within 30 days of a change." Free tool: checklist of s. 718.111(12)(g) documents, with the
   statute linked.
   Search targets: "florida condo website requirements", "florida condo association website requirements",
   "florida condo website law".
   Keep: ≥ 20 sign-ups and ≥ 5 who accept a stated price (e.g. $29/month, to test) within 4 weeks. Kill: < 6.

## What is unverified (to check before building)

Search volumes for every query; count of Québec syndicates, STR principal residences, MAPAQ permits, Québec
landlords, Florida 25+ unit associations; Condoaide, CondoFix, RentEasy, Florida vendor and Weglot prices on their own
pages; Bill 20 status; OQLF regulation text; C.c.Q. art. 1942 notice windows; Florida SaaS sales tax; whether
restaurants must keep temperature logs.

---

## App stores and online ads (2026-12-22)

Mary, second pass the same day. The owner now wants ideas that find customers **without heavy marketing**. Online ads
(Google, Meta, LinkedIn) are allowed; nothing offline. All sources accessed **2026-12-22**. Ratings and review counts
were read on the store page that day unless marked *(search snippet)* or *(third-party tracker)*. Exchange rate used:
**1 CAD = 0.6961 USD**, the rate shown on the Shopify App Store pages that day (so US$1 ≈ CA$1.44).

### A. What the stores charge and require

| Store | Commission | Listing rules that matter for us | Source |
|---|---|---|---|
| Shopify App Store | 0% on the first US$1M **lifetime** app revenue (counted from 2025-01-01; lifetime model since 2025-06-16), then 15%; 2.9% processing fee; US$19 one-time registration | Charges must go through Shopify's Billing API (no Stripe); mandatory privacy webhooks (customers/data_request, customers/redact, shop/redact); human review, 4 days to 4–5 weeks (developer reports, unverified) | [revenue share](https://shopify.dev/docs/apps/launch/distribution/revenue-share), [changelog 2025-04-24](https://shopify.dev/changelog/update-to-shopifys-app-developer-revenue-share), [requirements](https://shopify.dev/docs/apps/launch/shopify-app-store/app-store-requirements), [privacy webhooks](https://shopify.dev/apps/build/privacy-law-compliance), [developer thread](https://community.shopify.com/t/shipped-my-first-shopify-app-after-3-months-what-app-store-review-actually-checks-for-and-5-things-id-do-differently/623050) |
| QuickBooks (Intuit) App Store | No revenue share found this run (**unverified**). API fees: Builder tier free (Core API uncapped, 500,000 CorePlus credits/month, blocked above); Silver US$300/month (Apideck, third-party) | Self-assessment questionnaire for any production app; listing = technical, security and marketing review; one app card per country; annual security review once listed or above 500 connections | [partner FAQ](https://developer.intuit.com/app/developer/qbo/docs/get-started/partner-faq), [Apideck](https://www.apideck.com/blog/quickbooks-api-pricing-and-the-intuit-app-partner-program), [review process](https://developer.intuit.com/app/developer/qbo/docs/go-live/list-on-the-app-store/what-to-expect-during-the-review), [compliance](https://developer.intuit.com/app/developer/qbo/docs/go-live/list-on-the-app-store/maintaining-compliance) |
| Xero App Store | 15% revenue share **retired 2026-03-02**; tiers by connections: free (5), AUD 35 (50), AUD 245 (1,000), AUD 1,445 (10,000); App Store billing wound down, we bill ourselves | Certification by checkpoints; minimum active connections 10 (Xero page) or 5 (other source), **conflict**; granular scopes only for apps created after 2026-03-02 | [Xero pricing](https://developer.xero.com/pricing), [The Register 2025-12-04](https://www.theregister.com/2025/12/04/xero_api_fees_change/), [grow with Xero](https://developer.xero.com/grow-with-xero), [Codat checkpoints](https://docs.codat.io/integrations/accounting/xero/partner-certification/checkpoints-app-store) |
| Microsoft AppSource / Marketplace | 3% on transactable offers; free to list | Partner Center account; a Teams app needs Microsoft 365 certification for trust (not checked) | [Marketplace FAQ](https://learn.microsoft.com/en-us/partner-center/marketplace-offers/marketplace-faq-publisher-guide) |
| Chrome Web Store | US$5 one-time (2010 source, current amount **unverified**); no built-in payments since 2021 (we bill ourselves) | Standard review | [register](https://developer.chrome.com/docs/webstore/register), [payments deprecation](https://developer.chrome.com/webstore/cws-payments-deprecation) |

All of these fit our stack: Shopify apps are plain OAuth + webhooks + GraphQL Admin API and can be hosted on
ASP.NET Core in Azure (the embedded admin page needs App Bridge, a JavaScript library); QuickBooks and Xero are
OAuth 2.0 REST APIs. Nothing here needs Node or a store-specific host.

### B. App store needs checked

**A1. Shopify: Québec French (Bill 96) storefront check.** *Store need:* a merchant selling to Québec wants to know
what is still English-only and fix it in Québec French.
- Lexibond: French Compliance (TerraLuz Collections): **0.0, 0 reviews**, launched 2026-09-08; Free scan, Core
  CA$70.39/month (≈US$49), Pro CA$142.21/month (≈US$99) ([listing](https://apps.shopify.com/localeguard-1)). A
  tracker says no new installs in 12 weeks *(third-party tracker, [StoreCensus](https://www.storecensus.com/shopify-apps/localeguard-1))*.
- FrancoCheck: launched 2026-06-18 *(third-party listing)*, now "not currently available on the Shopify App Store"
  ([listing](https://apps.shopify.com/francocheck)).
- Generic translators: Shopify Translate & Adapt, free, **4.4 (1,349)**, no regional French mentioned, a reviewer
  complains the 2-language limit is unclear ([listing](https://apps.shopify.com/translate-and-adapt)); Weglot **4.5
  (818)**, CA$24.42–124.97/month, no fr-CA mentioned ([listing](https://apps.shopify.com/weglot)).
- *Reading:* the gap is real (no Québec French specialist with reviews) but **the two specialists that tried got no
  visible traction**, which argues weak in-store demand. Same advice-line risk as idea 3. Fit: good (Admin API reads
  products, pages, policies; writes translations).

**A2. Shopify: legal displays for durable goods (Québec warranty of good working order, France repairability and
durability indices, EU guarantee notice).**
- Rule (official): Québec *garantie de bon fonctionnement* for goods bought from **2026-10-05**: stoves, fridges,
  freezers, air conditioners, heat pumps 6 years; washers, dryers, dishwashers 5; TVs 4; computers, consoles, phones,
  tablets 3; the merchant must show the duration "de manière évidente … à proximité de son prix annoncé", online too
  ([OPC, updated 2026-11-10](https://www.opc.gouv.qc.ca/en/consumer/new-protections); [Québec release 2026-09-15](https://www.quebec.ca/nouvelles/actualites/details/nouvelle-garantie-de-bon-fonctionnement-en-vigueur-bientot-72462)).
  LPC s. 38.8 and the "$3,000 minimum fine" come from law-firm summaries (**not read**).
- Apps: PREPA: Quebec Warranty (WEB PREPA), free, **0 reviews** *(search snippet)*; PREPA: EU Guarantee Notice, 0
  reviews, free / CA$1.42 per month, launched 2026-10-07, cites Reg. (EU) 2025/1960 from 2026-09-27 (**not checked on
  EUR-Lex**) ([listing](https://apps.shopify.com/eu-guarantee-label-notice)); Fiche Conforme FR, 0 reviews, free /
  CA$11.48 / CA$21.53 per month, launched **2026-12-09** ([listing](https://apps.shopify.com/fiche-conforme-fr));
  Indice de réparabilité (Quadracode), 0 reviews, from US$5/month *(search snippet, [AppNavigator](https://appnavigator.io/app/repair-score-manager/))*;
  RepairIndexKit US$6.99/month *(search snippet; listing now returns 404)*.
- *Reading:* every new rule already has 1–3 tiny apps priced US$0–15/month within weeks. **No gap worth a product.**

**A3. Shopify, for comparison: EU-wide rules (Omnibus 30-day lowest price, withdrawal button).** Omnibus: Omnibus
Price On Autopilot 4.9 (547), Omnibus Price History 4.9 (170) from US$9.99, Complimus 4.8 (53) US$14.99, plus several
at 0 reviews *(search snippets)*. Withdrawal button (EU deadline 2026-06-19 per listings): 15+ apps; "EW: EU
Withdrawal Button & Form" **4.9 (2,335)** with a free plan (shown on the PREPA page), most others 0–50 reviews.
*Lesson:* a rule that hits every EU shop produces real installs, but the first app with a free plan takes the
reviews and the rest get nothing. A Québec-only rule is a far smaller pool. We would need to be first, not cheaper.

**A4. Shopify: GST/HST/QST bilingual invoices.** Order Printer Pro **4.9 (2,271)** already adds GST/HST/QST numbers
and French receipts (reviews); complaints on other apps about QST/HST on shipping versus GST on goods
([reviews](https://apps.shopify.com/reviews/1889663)); "Facture Québec Loi 96" is no longer available
([listing](https://apps.shopify.com/facture-loi-96-quebec)). **No gap.**

**A5. QuickBooks Online and Xero: invoices in Québec French with TPS/TVQ labels.**
- Intuit says QBO generates French invoices for Québec clients "helping you stay compliant with Bill 96"
  ([Intuit](https://quickbooks.intuit.com/ca/quickbooks-vs-alternatives/)), but its own community has users whose
  invoices will not show TPS/TVQ in French; a reply says tax-name language follows the language chosen when the
  account was created ([thread 1](https://quickbooks.intuit.com/learn-support/en-ca/taxes/how-do-you-display-sales-taxes-with-french-acronyms/00/717620),
  [thread 2](https://quickbooks.intuit.com/learn-support/en-ca/taxes/is-there-a-french-version-of-the-gst-qst-sales-tax-that-will/00/1499005)).
- Xero: no French invoice option or app found; **unverified** (not ruled out: custom templates may work).
- No dedicated app found in either store. Charter s. 57 on invoices **not read** this run.
- Build: read invoices through the QBO/Xero API, produce a French PDF with the right labels, send it. Fees: Intuit
  Builder tier free; Xero free up to 5 connections, then AUD 35/month.
- *Reading:* a real, small gap with written complaints; volume unknown; Intuit may fix it itself.

**A6. QuickBooks/Xero/Shopify: GST/HST and QST small-supplier threshold watch.** Rule (official): CA$30,000 of
worldwide taxable supplies over four consecutive quarters or in one quarter
([CRA](https://www.canada.ca/en/revenue-agency/services/tax/businesses/topics/gst-hst-businesses/when-register-charge),
[Revenu Québec](https://www.revenuquebec.ca/en/businesses/consumption-taxes/gsthst-and-qst/registering-for-the-gst-and-qst/small-suppliers/)).
No dedicated app found in any store. *Reading:* easy to build, but low price, accountants already watch this, and the
exact date of loss of status is contested (a [Mondaq](https://www.mondaq.com/canada/sales-taxes-vat-gst/1794824/beware-the-tax-trap-when-exactly-does-a-business-cease-to-qualify-as-a-small-supplier-and-lose-gsthst-exemption)
article), so close to tax advice.

**Checked and dropped (app stores).**
- Xero Canada payroll: few apps (Wagepoint; PaymentEvolution **3.2 (29)** per [Xero listing](https://apps.xero.com/ca/app/payment-evolution/); Payworks), but
  payroll (RL-1, CNESST, source deductions) is too heavy and too risky for a small test.
- Microsoft AppSource, Law 25 incident register in Teams: closest is AccessPoint, which needs its own subscription
  ([listing](https://marketplace.microsoft.com/fr-ch/product/wa200010591)); none names Law 25. Belongs in Complice (Law 25 records), not a new product.
- Browser extension for pay-transparency in job postings: JobPostGuard on Firefox, free core and US$99 one-time,
  covers EU Directive 2023/970 ([listing](https://addons.mozilla.org/firefox/addon/jobpostguard/)); no Chrome
  equivalent found. Could become a free Complice lead tool for the Ontario rule, not a separate product.

### C. Online ads to test ideas

**What a click costs (published benchmarks, no keyword-level data).** Google Keyword Planner was not available and no
public tool gave keyword-level CPC this run. Figures below are **industry averages, mostly US, in USD**, and Québec
French niche keywords may well be cheaper (**unverified**).
- Google/Microsoft search, LocaliQ 2026 benchmarks (updated 2026-06-01) ([LocaliQ](https://localiq.com/blog/search-advertising-benchmarks/)):
  Real Estate US$3.22 CPC, 3.70% conversion; Business Services US$5.87, 4.85%; Attorneys & Legal US$9.87; Shopping
  US$4.14; all industries US$5.42. WordStream 2025: all industries US$5.26 ([Search Engine Land](https://searchengineland.com/google-ads-costs-rising-but-conversion-rates-improved-in-2025-477927)).
- Meta traffic campaigns: US$0.70 average CPC in 2025, US$0.60 in 2026 ([WordStream 2025](https://www.wordstream.com/blog/facebook-ads-benchmarks-2025),
  [WordStream 2026](https://www.wordstream.com/blog/facebook-ads-benchmarks-2026)). Cheap clicks, low intent.
- LinkedIn: US$9.39 (Metadata, B2B, 2025) to US$11.12–13.94 (Search Engine Land), minimum US$10/day
  ([Search Engine Land](https://searchengineland.com/linkedin-ads-cpc-benchmarks-how-costs-compare-with-google-ads-481010),
  [LinkedIn](https://business.linkedin.com/advertise/ads/best-practices/maximize-your-budget)). Too dear for CA$150–300 tests.
- Shopify App Store search ads: pay per click; Shopify suggests US$1 when no other app bids on a keyword; minimum
  budget US$5/day; needs a listed app ([Shopify](https://shopify.dev/docs/apps/store/advertising/creating-ads)).

**Honest limit.** At CA$4.60 a click (Real Estate benchmark), CA$300 buys about 65 clicks; at a 5–10% sign-up rate
that is 3–7 sign-ups. A CA$150–300 test reads **click-through and rough interest**, not willingness to pay. Each
landing page shows a price and a "reserve" button (no card taken) to get a stronger signal.

| Idea | Platform | Keywords / audience | CPC assumed (CA$) | Test (2 weeks) | Keep / kill |
|---|---|---|---|---|---|
| 1. Québec condo syndicates | Google Search, Québec, FR | "carnet d'entretien copropriété", "loi 16 copropriété date limite", "fonds de prévoyance condo" | 3–5 (Real Estate) | CA$200 Google + CA$100 Meta (Québec, FR, interests such as condo/copropriété) | Keep ≥ 8 sign-ups; kill ≤ 2 |
| 2. Québec rent-increase notices | Google Search, Québec, FR; run **2027-01-05 → 01-19** (peak) | "avis augmentation loyer 2027", "augmentation de loyer 2026 formulaire" | 3–5 | CA$250 Google; Meta only as Housing category (see rules) | Keep ≥ 10 sign-ups; kill ≤ 3 |
| 3. Florida condo websites | Google Search, Florida, EN | "florida condo website requirements", "condo association website florida" | 4.6–8.5 (Real Estate to Business Services) | CA$300 Google only (board members hard to target on Meta; LinkedIn too dear) | Keep ≥ 5 sign-ups incl. 2 "reserve at US$29/month"; kill ≤ 1 |
| A1. Shopify French check | Google Search, Canada, EN+FR, before building; then Shopify App Store ads once listed | "shopify bill 96", "shopify french quebec", "site web loi 96" | 4–8 (Google); ~1.45 (Shopify store) | CA$150 Google to a landing page with a free one-page scan | Keep ≥ 5 sign-ups → build and list, then US$5/day store ads; kill ≤ 1 |
| A5. French invoices for QBO/Xero | Google Search, Québec + Canada, FR+EN | "facture quickbooks en français", "quickbooks tps tvq français", "xero french invoice" | 6–8.5 (Business Services) | CA$150 Google; plus free answers in the Intuit community threads above | Keep ≥ 4 sign-ups; kill ≤ 1 |

**Ad rules that matter.**
- **Google, housing/employment/credit:** for ads serving in the US and Canada, no targeting by age, gender, marital
  or parental status, and no postal-code targeting; Google judges by target location
  ([restricted targeting](https://support.google.com/adspolicy/answer/143465?hl=en), [FAQ](https://support.google.com/adspolicy/answer/9997418?hl=en)).
  Our condo and landlord tools do not sell or rent housing, so they may fall outside it, but **that classification
  is unverified**: plan search ads by keyword and province only, which the rule allows anyway.
- **Google, financial services verification:** a Search Engine Roundtable headline (2026-10-20) says it now extends to
  the US and Canada; details **unverified** ([Google list](https://support.google.com/adspolicy/answer/12390454?hl=en)).
  None of our ideas is a financial product; wording on the fonds de prévoyance page must not sound like investment
  advice.
- **Meta, Special Ad Category "Housing":** required for housing ads aimed at the US, Canada or Europe; no gender,
  postal-code or lookalike targeting, age fixed 18+ ([Meta developers](https://developers.facebook.com/docs/marketing-api/audiences/special-ad-category),
  [Meta ad standards](https://transparency.meta.com/policies/ad-standards/unacceptable-content/discriminatory-practices/)).
  Rent-increase ads to landlords risk being flagged; declare Housing up front and target all of Québec.
- No restriction found this run for "legal information" ads; our usual rule stays: never "conforme" or "compliant"
  in ad text, cite the official source on the page.

### D. Updated ranked table (all candidates)

| Rank | Idea | Market / channel | Score /25 | What changed today | Cheapest fast test |
|---|---|---|---|---|---|
| 1 | Condo syndicate carnet and fonds tracker | Québec, web | 20 | Unchanged; Google + Meta test priced | CA$300 Google+Meta, 2 weeks |
| 2 | Rent-increase notice calendar | Québec, web | 17 | Ads must run in January peak; Meta Housing category | CA$250 Google, 2027-01-05 → 01-19 |
| 3 | Florida condo document website | US (FL), web | 17 | Clicks dearer (US Business Services) | CA$300 Google, price shown |
| 4 | French-language check (website + Shopify app A1) | Québec, web + Shopify | 15 | Store gap confirmed (0-review specialist, one delisted) but that also signals weak demand | CA$150 Google before building |
| 5 | French invoices with TPS/TVQ for QBO/Xero (A5) | Québec/Canada, QuickBooks + Xero stores | 14 (demand 2, pay 2, gap 3, fit 4, risk 3) | New; written user complaints, no app found | CA$150 Google + community answers |
| 6 | STR host registration tracker | Québec | 13 | – | – |
| 7 | Tradespeople quotes and invoices | Québec | 13 | – | – |
| 8 | Syndic bénévole PPPT and register | France | 13 | – | – |
| 9 | Small-supplier threshold watch (A6) | Canada, QBO/Xero/Shopify | 13 (2, 2, 3, 4, 2) | New; close to tax advice | – |
| 10 | Durable-goods legal displays (A2) | Québec/France/EU, Shopify | 11 (2, 1, 1, 5, 2) | New; already 5 tiny apps at US$0–15 | – |
| 11 | AI literacy record | EU | 11 | – | – |
| 12 | Food-safety logs | Québec | 10 | – | – |
| 13 | UK landlord certificate tracker | UK | 10 | – | – |
| – | GST/HST/QST invoices on Shopify (A4) | Shopify | – | Dropped: Order Printer Pro 4.9 (2,271) | – |
| – | Xero Canada payroll | Xero | – | Dropped: too heavy, risky | – |
| – | Law 25 register (AppSource), job-posting extension | Microsoft / Chrome | – | Fold into Complice | – |
| – | Ontario job postings | Ontario | – | Built inside Complice | – |

**Main lesson for "customers without heavy marketing":** app stores bring merchants who search, but a rule-based app
only wins when the rule hits many stores and we are first with a free plan (the EU withdrawal-button leader has 2,335
reviews; Québec-only apps launched in 2026 have zero). Search ads are the fastest test; the store is a second
channel for an idea that has already shown demand.

**Unverified after this pass:** keyword-level CPC and volume for every query; Intuit revenue share; Shopify review
time; Xero minimum connections for certification; Chrome fee today; LPC s. 38.8 text and fine; Reg. (EU) 2025/1960;
Charter s. 57; whether Xero can produce French invoices; whether Google or Meta classify condo/landlord tools as
housing ads; Google financial-services verification in Canada.
