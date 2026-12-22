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
