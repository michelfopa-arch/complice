# Legal texts: review before launch

Owner decision 2026-12-15: no lawyer in either province. This list is kept by the legal checker (not a lawyer); each
item is closed by reading the official text, choosing the government model, or removing the wording.

## 2026-12-26 Québec list of requests about personal information (#92): to be read

Developer; **to be read by the legal checker and the Québec French editor.** Page `/app/privacyrequests`, Québec businesses only.
Sources: the guide `quebec-personal-information-access-request` and the CAI page it cites,
https://www.cai.gouv.qc.ca/protection-renseignements-personnels/information-entreprises-privees/responsable-protection-renseignements-personnels-entreprise
("y répondre dans les 30 jours. L'absence de réponse dans ce délai équivaut à un refus"). Nothing else is stated about the law.
- The due date is the 30th calendar day after the date received. How a last day on a weekend or holiday counts is **not** stated
  anywhere, and was not checked. "Due soon" (the last 7 days) is our choice, not a rule.
- "Granted in part" / « Acceptée en partie » is our label for what the guide describes (information removed before sending).
- Exact wording (EN / FR; {0}, {1} are numbers, references or dates):
  - `PrivacyRequestsIntro`: List the requests from people who want to see, copy or correct the personal information you hold about them. The Commission d'accès à l'information says to answer a written request within {0} days of receiving it; no answer within that time counts as a refusal. / Notez les demandes des personnes qui veulent voir, copier ou faire corriger les renseignements personnels que vous détenez à leur sujet. Selon la Commission d'accès à l'information, il faut répondre à une demande écrite dans les {0} jours suivant sa réception; l'absence de réponse dans ce délai équivaut à un refus.
  - `PrivacyRequestsListHint`: The date shown is the {0}th day after the date received. / La date affichée est le {0}e jour après la date de réception.
  - `PrivacyRequestReferenceHint`: For example: “File request, March”. No names: it appears in your reminder emails. / Par exemple : « Demande de dossier, mars ». Aucun nom : elle figure dans vos courriels de rappel.
  - `PrivacyRequestOpen`: Open: answer by {0} / Ouverte : répondre au plus tard le {0}
  - `PrivacyRequestDueSoon`: Due soon: answer by {0} / Échéance proche : répondre au plus tard le {0}
  - `PrivacyRequestLate`: Late: no answer recorded by {0} / En retard : aucune réponse notée au {0}
  - `PrivacyRequestNotesHint`: For example, your reasons for a refusal. Do not copy the personal information itself. / Par exemple, les raisons d'un refus. Ne recopiez pas les renseignements personnels eux-mêmes.
  - `PrivacyRequestsNotice`: This list helps you follow the dates. It does not say whether an answer is the right one. Information, not legal advice. / Cette liste vous aide à suivre les dates. Elle ne dit pas si une réponse est la bonne. Information, pas un avis juridique.
  - `DashPrivacyRequestsHint`: List each request to see, copy or correct personal information, and follow the date to answer. / Notez chaque demande pour voir, copier ou faire corriger des renseignements personnels, et suivez la date de réponse.
  - `DashPrivacyRequestsOpen`: {0} open {0:plural:request|requests}. Next answer by {1}. / Demandes ouvertes : {0}. Prochaine réponse au plus tard le {1}.
  - `DashPrivacyRequestsLate`: {0} late {0:plural:request|requests}: no answer recorded. / Demandes en retard, sans réponse notée : {0}.
  - `ReminderPrivacyRequestItem`: {0}: answer by {1} / {0} : répondre au plus tard le {1}
  - `ReminderPrivacyRequestLate`: {0}: late, no answer recorded by {1} / {0} : en retard, aucune réponse notée au {1}
  - `PrivacyRequestKind`: What for? / Objet de la demande
  - `PrivacyRequestDueToday`: The answer is due today, {0} / Réponse à donner aujourd'hui, le {0}
  - `PrivacyRequestAnsweredLate`: late, the 30th day was {0} / en retard, le 30e jour était le {0}
- **Corrected after the legal checker and the French editor:** the reference help text, « Échéance proche », « Objet de la demande ». **New, to be
  read:** `PrivacyRequestDueToday` and `PrivacyRequestAnsweredLate` above; the request sentence in the privacy policy (EN and FR,
  after the incident one); and the guide's note, EN "Complice has one for Québec businesses." / FR « Complice en comprend une
  pour les entreprises du Québec. »

## 2026-12-26 Law 25 guides: confidentiality incidents, privacy impact assessment

Written by the Director from three CAI pages read the same day (incidents, person in charge, use and communication); read again
by the legal checker, six corrections applied. LégisQuébec refused (403): **not checked against the Act.**
- **Open:** outside Québec, how the consent duty the CAI lists combines with its exception for written service contracts
  (P-39.1, ss. 17 and 18.3, numbers from memory). The guide mentions both and does not conclude.

## 2026-12-26 Québec incident register: the CAI's list, item by item

**Read by the legal checker the same day; seven corrections applied.** The page showed Québec's rules (the Commission, 5 years) to Ontario
businesses too: they now see the federal rule, 2 years for organizations subject to PIPEDA (Privacy Commissioner's guide, read:
https://www.priv.gc.ca/en/privacy-topics/privacy-for-businesses/privacy-breaches-at-your-business/gd_pb_201810/). The privacy policy now
names incidents. **Open:** PIPEDA itself refused (403).

Developer; to be read by the legal checker. Source read today, nothing from memory: the CAI page "Incidents de
confidentialité et mesures de sécurité", section "Tenir un registre des incidents de confidentialité",
https://www.cai.gouv.qc.ca/protection-renseignements-personnels/information-entreprises-privees/incidents-confidentialite-mesures-securite-entreprises
- **Added:** a field for the reasons behind the answer on the risk (before, the page asked to write them under "Measures
  taken"; older entries may have them there), and a field for public notices and their reason.
- **Help text only:** a date that is approximate or a period, an approximate number of people, why the information is
  not known.
- **To check:** the wording `IncidentRiskReasonsHint` and `IncidentPublicNoticeHint`, EN and FR. The page does not say
  that the register is complete or compliant, and the owner alone answers whether the risk is serious.

## 2026-12-26 Two Québec guides on Law 25: requests from people, keeping and destroying

**Read again the same day by the legal checker** (EN and FR, against the CAI and CNESST pages): four corrections applied. **Open, needs
the Act:** whether keeping the information covered by a refused request is a duty rather than our suggestion.

Content writer (not a lawyer). Guides `quebec-personal-information-access-request` (42) and
`quebec-personal-information-retention-destruction` (43). Nothing stated from memory.
- **Read on cai.gouv.qc.ca (HTML comments removed):** the business pages on responsibilities, collection, and keeping and destroying;
  the citizen pages on rights and recourses; the fact sheet CAI_FIC_ENTR_Reperage_RP.pdf (March 2025) and the annex on the
  examen de mésentente (2020).
- **Read on cnesst.gouv.qc.ca:** "Conservez ces documents pour une période de 6 ans" (documents used for the Statement of Wages).
  It is the only period from another law named in the guides.
- **Open:** LégisQuébec refused the automated reading (403), so the Act and the anonymization regulation were not read: the
  guides rest on the CAI's summaries, cite no section numbers and do not list every ground for refusal. Compare them with
  the Act. Revenu Québec also refused (403): no tax record period is named.
- **Open:** no independent reading of the two languages yet.


## 2026-12-26 law watch of December 21 triaged: Ontario Bill 105 compared line by line

Director. Read on e-Laws (its API): ESA and OHSA before and after 2026-12-10, and S.O. 2026, c. 13 (Bill 105), English; ESA
s. 96.1 also in French. Nothing stated from memory.
- **ESA:** the only change in force is s. 96.1: a complaint about ss. 8.2 to 8.6, 21.1.2, 41.1.1 (3) to (5) or the listed
  s. 74.1 provisions may be assigned to an officer for an inspection. Changes to s. 128 (sharing collected money) wait for
  an order. No rule on uniforms: our guide is right. Several law-firm pages still announce that rule for 2027-01-01.
- **OHSA:** wording ("occupational illnesses"), recognition of outside standards (ss. 32.2 and 32.5), an exposure registry kept by
  the Ministry; headwear reimbursement for construction (s. 21.1) waits for an order. No change to our policies or rules.
- **Added:** one note on s. 96.1, EN and FR, in the guides on job postings, disconnecting and electronic monitoring.
- **OQLF:** its page (readable again) asks to register through the Portail OQLF (the Word form is only in the page's hidden comments). Québec guide on 25 employees updated.
**Checked the same day** by an independent reading of both languages: wording corrected in the three notes and the OQLF step.
- **News item** ontario-complaint-inspections-2026: read the same way the same day, two sentences corrected.

## 2026-12-24 Pilot ads (January) read

Google Ads campaign `CP-JAN27-QC-FR` (docs/marketing/ads/complice-pilot/), read by the legal checker (not a lawyer)
then the Québec French editor. Rule: an ad says only what the pilot page or the Québec public pages say, or names a
feature the app has.

**Sources read today (2026-12-24):**
- Assemblée nationale, https://www.assnat.qc.ca/fr/travaux-parlementaires/projets-loi/projet-loi-42-43-1.html:
  "Projet de loi n° 42, Loi visant à prévenir et à combattre le harcèlement psychologique et la violence à caractère
  sexuel en milieu de travail", presented 2023-11-23, adopted 2024-03-21, sanctioned 2024-03-27, L.Q. 2024, c. 4.
- Québec.ca news release of 2024-03-21,
  https://www.quebec.ca/nouvelles/actualites/details/adoption-de-la-loi-visant-a-prevenir-et-a-combattre-le-harcelement-psychologique-et-la-violence-a-caractere-sexuel-en-milieu-de-travail-54541:
  "le projet de loi no 42, Loi visant à prévenir et à combattre le harcèlement psychologique et la violence à
  caractère sexuel en milieu de travail". So the keyword "loi 42 harcèlement employeur" names the real bill number:
  kept (keyword only, never in the ad text).
- Our own pages (SharedResource.fr.resx): `PilotSelection` "Il y a 3 places.", `PilotEnd1`, `PilotGet1`, `PilotGet2`,
  `PilotLimits`, `HomeTitle__QC`, `HomeDescription__QC`, `HomeLead`, `HomeGetSign`, `HomeGetPack`, `HomeGetDates`,
  `HomeNotLawFirm`, the sample PDFs (`Sample_*`); TemplatesQuebec.sql (harassment policy, plan d'action en SST,
  programme de prévention). campaign.md now has a table of where each feature headline is shown.

**Changed:**
- "3 places seulement" → "3 places au programme pilote"; description 2 → "… Il y a 3 places. Aucune carte." (the page
  says "Il y a 3 places", not "seulement": no added urgency).
- "Voyez un exemple en PDF" → "Voyez un exemple de politique" (the sample is the harassment policy).
- Description 4 ("… Pas un avis juridique.") is now to be **pinned to position 2** in every ad (campaign.md step 10):
  Google shows at most 2 of the 4 descriptions, so unpinned the disclaimer could be left out.
- Language: harassment description 1 split in two sentences; "Signature sur cellulaire"; SST description 3 says
  "certificats de formation à renouveler" as the home page does; Obligations description 3 and Logiciel description 1
  smoothed. Keywords: "régime intérimaire cnesst" (regime ended when the prevention regulation came into force on
  2025-10-01) → "règlement sur les mécanismes de prévention"; "santé sécurité travail pme obligations" →
  "obligations santé sécurité travail" (word order people type).
- Kept, each shown on the site: Sources officielles citées, Rappels avant l'échéance, Formations à renouveler, Trousse
  d'accueil du personnel, Modèles à remplir, Le fil de vos obligations RH. No ad promises compliance; check-ads.js passes.

**Open:**
- The pin of description 4 is a manual click in Google Ads Editor (not in the CSV): check it on the owner's
  screenshot after posting.
- "Formations à renouveler" alone could be read as Complice selling training; it means reminders of training
  certificates (home page). Watch the Search terms report; the "formation gratuite", "formation en ligne", "cours"
  negatives stay.
- Keyword "signature politiques employés" is not gender-neutral; kept because it is what people type (never in ad
  text).
- "Pas un avis juridique" vs the site's "pas des conseils juridiques": same meaning; left as is.

## 2026-12-24 Does ESA s. 15 (7.1) bind employers under 25? Not settled by the texts; guide states both

**Texts read today (2026-12-24)**, e-Laws data service behind ontario.ca/laws
(`/laws/api/v2/legislation/{en|fr}/doc-search/{statute/00e41|regulation/r24476}`; the pages themselves are script-rendered):
- ESA 2000, current version from 2026-12-10 (e-Laws updated 2026-12-18), EN and FR. s. 15 (7.1): "An employer shall
  retain or arrange for some other person to retain copies of every publicly advertised job posting within the meaning
  of Part III.1 and any associated application form for three years after access to the posting by the general public
  is removed." (FR « chaque annonce publique de poste au sens de la partie III.1 et des formulaires de candidature
  afférents »). s. 15 (7.1.1): "copies of all prescribed information provided under section 8.6 for three years"
  (FR « fournis en application de l'article 8.6 »). s. 8.1 defines the Part III.1 terms "In this Part, and for the
  purposes of Part XXI ... Part XXVII"; "publicly advertised job posting" "has the meaning set out in the regulations".
- O. Reg. 476/24 (source version, filed 2024-11-29, no amendment shown), EN and FR. s. 1: "Part III.1 of the Act does
  not apply to an employer that employs fewer than 25 employees on the day the publicly advertised job posting is
  posted." (FR « La partie III.1 de la Loi ne s'applique pas aux employeurs qui emploient moins de 25 employés »). s. 2
  (1) defines "publicly advertised job posting" "For the purposes of section 8.1 of the Act". No mention of s. 15.
- ontario.ca guide, chapter "Requirements related to publicly advertised job postings" (updated 2026-02-24),
  https://www.ontario.ca/document/your-guide-employment-standards-act-0/requirements-related-publicly-advertised-job:
  under "When the requirements do not apply": "The requirements for publicly advertised job postings do not apply to an
  employer that employs fewer than 25 employees on the day the publicly advertised job posting is posted." The same
  chapter has a "Record-keeping requirements" section ("Employers must retain ... a copy of every publicly advertised
  job posting ... for 3 years") that names no size threshold. The "Record keeping" chapter (updated 2026-02-05) lists
  the same retention, also without a threshold. The French guide was not read.

**Finding:** neither the Act, the regulation nor the guide says in words whether s. 15 (7.1) or (7.1.1) applies to an
employer under 25. The guide places record keeping in the chapter whose exemption covers "the requirements for
publicly advertised job postings", but does not say the exemption covers it. Not settled; we do not answer it.

**What changed** (ontario-job-posting-rules, EN and FR, updated 2026-12-24): the retention note now quotes "within the
meaning of Part III.1" (« au sens de la partie III.1 ») and "provided under section 8.6" (« en application de
l'article 8.6 »), says O. Reg. 476/24 s. 1 exempts employers under 25 from Part III.1 and does not name s. 15, and
points the reader to s. 15 and the record-keeping part of the ontario.ca job postings guide. It does not say whether
s. 15 binds them. New test `Retention_note_quotes_section_15_and_does_not_say_whether_it_binds_employers_under_25`.
pay-ranges-in-job-postings has no retention text: unchanged. **From memory:** nothing. **Open (low):** re-read if the
ministry's guide or a regulation states the answer (law watch covers both); the French ontario.ca guide chapter.

## 2026-12-24 Pilot source label in the privacy policy (roadmap #122)

The pilot application now keeps the label of the link followed (for example `gads-jan`), never about the person,
no cookie. Privacy policy, "Pilot program application" item, EN and FR: added "when the link you followed carries
one, the label of the channel it came from (for example the name of an ad campaign; it says nothing about you)" and
its purpose "only to count which channels bring applications". Nothing from memory. For the checker: confirm the
wording is enough under Law 25 s. 8 (information at collection) and PIPEDA principle 4.2; no source re-read today.

## 2026-12-23 Ontario job posting guides corrected (the four items of the #121 entry below)

**Texts read today (2026-12-23)** through the e-Laws data service behind ontario.ca/laws (doc-search, EN and FR):
- ESA 2000, current version from 2026-12-10, https://www.ontario.ca/laws/statute/00e41 (FR
  https://www.ontario.ca/fr/lois/loi/00e41): s. 8.2 (1) to (3) and its note "On a day to be named by proclamation of
  the Lieutenant Governor, section 8.2 of the Act is repealed. (See: 2024, c. 3, Sched. 2, s. 2 (2))", amendment table
  "2024, c. 3, Sched. 2, s. 2 (2) - not in force" (FR: « Le jour que le lieutenant-gouverneur fixe par proclamation,
  l'article 8.2 de la Loi est abrogé »); s. 15 (7.1) (copies of every publicly advertised job posting "within the
  meaning of Part III.1" and any associated application form, three years after public access is removed) and
  (7.1.1) (information provided under s. 8.6, three years); s. 141 (2.0.3.8), which ties the "Working for Workers
  Four Act, 2024" to 2024, c. 3.
- O. Reg. 476/24, https://www.ontario.ca/laws/regulation/r24476 (EN and FR): s. 1 "Part III.1 of the Act does not
  apply to an employer that employs fewer than 25 employees on the day the publicly advertised job posting is posted";
  s. 6 (2) and (3) name the "Working for Workers Four Act, 2024" and the "Working for Workers Five Act, 2024" (FR
  « Loi de 2024 visant à œuvrer pour les travailleurs, quatre » and « cinq »).

**What changed** (guides ontario-job-posting-rules and pay-ranges-in-job-postings, EN and FR, updated 2026-12-23):
1. pay-ranges: the step "Use the same pay information wherever the same posting appears" (FR « Donnez la même
   information salariale partout où la même offre paraît. ») is removed: no source in the Act, the regulation or the
   ontario.ca guide.
2. ontario-job-posting-rules: "Under 25, these rules do not apply" now reads "Under 25, the job posting rules of Part
   III.1 of the Employment Standards Act do not apply (O. Reg. 476/24, s. 1)". The retention sentence is a separate
   note saying it is in s. 15 (7.1) and (7.1.1), not Part III.1, and to read s. 15 for whom it covers. **The guide does
   not say whether s. 15 (7.1) binds an employer under 25: still open for the checker** (reg. s. 1 names Part III.1;
   s. 15 (7.1) refers to a posting "within the meaning of Part III.1").
3. pay-ranges: new note that the pay rule is in s. 8.2 and that its repeal on a day to be named by proclamation has
   been passed but is not in force (S.O. 2024, c. 3, Sched. 2, s. 2 (2)). The other three guides did not cite s. 8.2.
4. No guide named an amending Act ("Working for Workers Act, 2024" appeared only in the #121 brief); nothing to change.
   A test now refuses that name and any "Loi de 2024 visant à œuvrer pour les travailleurs" without "quatre" or "cinq".
The ESA is added as a source on both guides. Tests: tests/Complice.Tests/JobPostingGuideLawTests.cs.

**From memory:** nothing. Not verified from the official text: that c. 19 is the Five Act (the ESA notes cite
"2024, c. 19, Sched. 2, s. 1" for s. 8.5 and 8.6, and reg. s. 6 (3) ties s. 8.6's start to Sched. 2, s. 1 of the Five
Act; the Five Act's own title page was not opened); the guides do not cite chapter 19. Not changed: the builder's
"JobPostApplies_No" text ("these rules do not apply to your postings (O. Reg. 476/24, s. 1)") in
src/Complice.Web/Resources/SharedResource.resx, outside the guides. Status: items 1, 3, 4 closed; item 2 reworded,
the question whether s. 15 (7.1) applies under 25 stays open, low.

## 2026-12-22 Done: part 1 (A1 to A5, B) and part 2 item 2 applied; Law 25 backup retention shortened

Developer, same day. Nothing below came from memory except where said; the checker re-reads the items marked **Re-read**.

- **A1 limits notice**: new key `QuizResultLimits` (the checker's EN and FR text, word for word) right under the count in
  _WhichRulesResult.cshtml, so it shows on the page (both sites, both languages), before the trial offer, and in the
  emailed result. Sector and union: the smaller fix, the questions' "Why we ask" now says what the list leaves out
  (ReferenceData.sql): QC sector "Complice does not list them yet: check the rules of your sector with the CNESST";
  ON sector "Complice lists only a few of them, such as working at heights training in construction: check the rules of
  your sector with the Ministry of Labour"; union (both) "Complice does not take collective agreements into account:
  check yours". **Re-read** the three texts (FR in the same file).
- **A2 summaries in the third person**: every summary that ordered the reader (12 QC rows checked, 8 rewritten; 23 ON
  rows, 22 rewritten, EN and FR) now states the rule: "The Act requires…", "The regulation requires…" (first aid in
  both provinces, ON awareness training), "The accessibility rules require…" (AODA), « La loi exige… ». Changed in place
  (the seed MERGE), no new row: the checker said the meaning does not change, and a new version would mark every
  business's rule as changed. **Re-read** all summaries in ObligationsQuebec.sql and ObligationsOntario.sql, especially
  the subject chosen ("the Act" vs "the regulation"): taken from each row's first source, not re-read today.
- **A3 threshold**: the "why" line adds "the rule's threshold: {0}" / « seuil de la règle : {0} » for every rule counted by
  headcount (resx `ObligationThreshold_{code}`, `__QC` for Québec), else "check the exact threshold in the source".
  Thresholds copied from the existing summaries (QC per establishment for the prevention program, action plan,
  committee and liaison officer; ON "regularly employed", "on January 1", "on the day the job is posted"). **Re-read**
  the 17 texts; the ON AODA one says "in the province" (the test bans "Ontario" in a text the Québec site could show).
- **A4, A5**: `QuizTitle` "Which workplace rules may apply to my business?" / « Quelles règles du travail peuvent
  s'appliquer à mon entreprise? » (URL unchanged); also "may apply" in `PublicRulesCta`, `ToolsDescription(__QC)`,
  `SnBlurb(__QC)`, `AccWhat1(__QC)`, `AccShareText`. Offer: the checker's text.
- **B**: `HomeLead` "policy templates you complete with your own answers … Keep track of the HR rules that may apply to
  your business"; `PrBetterComplice`; "obligations list" → "list of rules that may apply" in `PrFree`, `UgBillingNote2`,
  `BillingTrialHint`, `BillingFreeHint`; `UgDashboardStep4`, `UgDashboardShot2`; `GuideGroup_policies`. Not changed:
  `HomeTitle`/`HomeDescription` (search titles, still "keep track of your HR obligations") and the accountant invitations
  (`…HR obligations`): **decide** whether they need it too.
- **Privacy policy, 2026-12-22**: §3 now "show the rules that **may** apply to your business" (EN and FR). `LegalInfo.Updated`
  was not moved (wording only, as for the 2026-12-20 and 12-21 privacy changes), so no one is asked to accept again.
- **Part 2 item 2, Charter s. 57**: Stripe customers of the Québec site get French invoices and receipts
  (`preferred_locales` fr-CA) whatever the page language; an existing Québec customer is switched to French before it
  pays again (Core/Billing `InvoiceLanguage`, StripeBilling.cs). The Checkout page itself still follows the page
  language. Not tried against Stripe (no test mode run): **check** one Québec test invoice at the first test payment.
- **Law 25 backups (Director decision 2026-12-22, part 2 item 3)**: long-term database copies weekly for 5 weeks and
  monthly for 3 months, no yearly copy (azure-provision.ps1 `--monthly-retention P3M --yearly-retention PT0S`;
  point-in-time 7 days unchanged). Privacy §retention "up to 3 months", retention and security policies changed to
  match (EN and FR). The live Azure setting is applied by the Director (not run here). `PT0S` as "no yearly copy" is
  from memory of the Azure CLI: **check** with `az sql db ltr-policy show` after it is applied.

## 2026-12-22 Does Complice practise law? Part 1: the reserved acts, the public tool first

Legal checker (not a lawyer, no legal opinion). Builds on "Question 1" of 2026-12-15 (section "For the reviewing
professional") and the standing rule of #94; does not repeat them. All texts below were read on **2026-12-22**.

**Texts read today**
- Québec, *Loi sur le Barreau* (B-1), LégisQuébec, version "à jour au 15 octobre 2026": s. 128(1) reserves, "exécutés
  pour le compte d'autrui", "a) donner des consultations et avis d'ordre juridique" and (b) court documents, (c) documents
  on a legal person's constitution; s. 133: illegal practice includes a non-member who "c) agit de manière à donner lieu
  de croire qu'elle est autorisée à remplir les fonctions d'avocat"; s. 134: presumed illegal practice when sharing a
  lawyer's fees. https://www.legisquebec.gouv.qc.ca/fr/document/lc/B-1
- Québec, *Loi sur le notariat* (N-3), same version date: s. 15 "nul autre qu'un notaire ne peut, pour le compte
  d'autrui: [...] 5° donner des avis ou des consultations d'ordre juridique". https://www.legisquebec.gouv.qc.ca/fr/document/lc/N-3
- Ontario, *Law Society Act* (R.S.O. 1990, c. L.8), e-Laws version from 2024-12-04 (read through the e-Laws data
  service behind https://www.ontario.ca/laws/statute/90l08): s. 1(5) "application of legal principles and legal judgment
  with regard to the circumstances or objectives of a person"; s. 1(6) para. 1 "Gives a person advice with respect to the
  legal interests, rights or responsibilities of the person", para. 2 vi "Selects, drafts, completes or revises, on behalf
  of a person, [...] a document that affects the legal interests, rights or responsibilities of a person"; s. 1(8) para. 3
  (a person acting on their own behalf is deemed not to provide legal services); s. 26.1(1) and (2) (no practice and no
  holding out); s. 26.2(1) fines up to $25,000, then $50,000.
- Guidance: no Barreau du Québec or Law Society of Ontario page on legal information vs. advice was read. The only
  official text found and read is Justice Canada's research appendix "Canadian Regulatory Frameworks: Jurisdiction by
  Jurisdiction" (modified 2022-08-15; a research report, not guidance): "it is generally accepted, in Ontario and across
  Canada, that the provision of only legal information does not constitute an activity falling into the categories of the
  practice of law or the provision of legal services." https://justice.gc.ca/eng/rp-pr/jr/ecjh-eamjc/appendix-annexe.html

**What the texts point to.** The line is "pour le compte d'autrui" and "with regard to the circumstances of a person":
general rules with their source, which the owner applies to their own business, stay information; telling one business
what applies *to it* or what it should do, or completing its document for it, is the side to stay off. The live tool
already says "may" everywhere; the gaps are what it leaves unsaid.

### A. The public tool "Which rules apply" (checked first, live)

Tried live on 2026-12-22: complicequebec.ca FR (1 to 5, retail), complicequebec.ca EN (25 to 49, construction, payroll
over $2 million), compliceontario.ca EN (6 to 9, office), compliceontario.ca FR (25 to 49, construction, AI in hiring).
Code: src/Complice.Web/Pages/Tools/WhichRules.cshtml, WhichRules.cshtml.cs, _WhichRulesResult.cshtml,
Pages/Shared/_ObligationWhy.cshtml; texts in Resources/SharedResource(.fr).resx; summaries in
src/Complice.Database/Seed/Obligations{Quebec,Ontario}.sql.

Already right (keep): every result says "may apply" (`QuizResultCount`, resx line 1555); each item says why it is listed
and links its official source (#94); no "you must" written by Complice in the interface; no recommendation, no ranking,
no "you comply"; answers not stored; outside the province, no list (`QuizOutsideProvince`); the emailed result carries
the disclaimer (Tools/ToolResultEmailer.cs:101 and 114); the footer says not a law firm, no guarantee, ask a lawyer
(`Disclaimer`, line 28).

**Must change before launch**
1. **Say what the list is not, next to the list.** Today the only caveat is `PublicDisclaimer` (resx 1504), small and
   grey, *after* the trial offer (WhichRules.cshtml:29). It never says the list is incomplete, yet the tool asks about the
   sector and a union and then shows nothing sector- or union-specific (seen live: QC construction 25 to 49 shows no
   construction rule; "unionized" changes nothing). A business can read the list as "this is everything that applies to
   me": a verdict on its situation. Add a new key `QuizResultLimits` right under the count, inside
   _WhichRulesResult.cshtml (line 14) so the email gets it too:
   - EN: "This list is general information, built only from your answers and from the rules Complice presents. It is not
     a review of your business and it is not complete: other rules may apply, for example those of your sector or of a
     collective agreement. A rule that is not listed may still apply to you. Read each rule's official source; for your own
     situation, ask a lawyer or the government body named in the source."
   - FR: « Cette liste est de l'information générale, établie seulement à partir de vos réponses et des règles que
     Complice présente. Ce n'est pas une analyse de votre entreprise et elle n'est pas complète : d'autres règles peuvent
     s'appliquer, par exemple celles de votre secteur ou d'une convention collective. Une règle absente de la liste peut
     quand même s'appliquer à vous. Lisez la source officielle de chaque règle; pour votre situation, consultez une avocate
     ou un avocat, ou l'organisme public nommé dans la source. »

**Should change**
2. **Summaries written as orders to this business.** Under "may apply to your business", second-person imperatives read
   as instructions to the reader, e.g. ObligationsQuebec.sql:24-25 "have a written action plan" / « ayez un plan d'action
   écrit »; :39-40 "set up a health and safety committee" / « formez un comité »; :44-45 « Fournissez [...] Ayez »; :49-50
   « Inscrivez-vous à la CNESST »; ObligationsOntario.sql:27-28 "write a health and safety policy" / « rédigez »;
   :37-38 "Have a workplace violence policy" / « Ayez ». Rewrite as what the rule says, in the third person, same meaning
   (no new row needed: the meaning does not change). Pattern, QC action plan:
   - EN: "The Act requires an establishment with 19 workers or fewer to have a written action plan that identifies the
     risks [...]. The employer has 1 year from the time the obligation applies, unless [...]."
   - FR: « La loi exige qu'un établissement de 19 travailleuses et travailleurs ou moins ait un plan d'action écrit qui
     identifie les risques [...]. L'employeur dispose d'un an à compter du moment où l'obligation s'applique, sauf [...]. »
   Same pattern for every summary that starts with an imperative (about 20 rows; the harassment, francization, French at
   work and personal information rows already state the rule).
3. **The "why" line applies a threshold for the reader.** "Why it is listed: you answered “25 to 49” to “How many people
   work for your business in Québec?”" (`ObligationWhyAnswer`, _ObligationWhy.cshtml:13) is shown for rules counted per
   *establishment* (QC prevention program, committee) or per *workers regularly employed* (ON). Add the rule's own
   threshold so the reader checks it: EN "you answered “{0}” to “{1}”; the rule's threshold: {2}" / FR « vous avez
   répondu « {0} » à « {1} »; seuil de la règle : {2} » (needs the condition as text; effort M). Until then, append
   EN "check the exact threshold in the source" / FR « vérifiez le seuil exact dans la source ».
4. **Title promises a verdict.** `QuizTitle` (resx 1537) "Which workplace rules apply to my business?" / « Quelles
   règles du travail s'appliquent à mon entreprise? » → EN "Which workplace rules may apply to my business?" / FR
   « Quelles règles du travail peuvent s'appliquer à mon entreprise? ». Keep "apply" in `QuizDescription` for search if
   wanted; it already says "may".
5. **Offer under the result.** `QuizCtaTitle`/`QuizCtaText` (resx 1561, 1564) "Turn this list into a plan [...] each
   rule becomes a task you can check off" suggests the list is the business's plan. EN "Keep track of these rules in
   Complice" / "Official models and templates you choose and adapt, staff signatures, reminders before each review and a
   proof binder ready to print." FR « Suivez ces règles dans Complice » / « Des modèles officiels et des modèles à
   choisir et à adapter, la signature du personnel, des rappels avant chaque révision et un cahier de preuves prêt à
   imprimer. »

### B. The rest of the product

| Feature or wording | Verdict | Change |
|---|---|---|
| Templates and adoption (form per policy, `TemplateNotice` resx 403 "Model to review and adapt", owner clicks Adopt on each, guided pass) | Fine: the owner completes and adopts their own document (Ontario s. 1(8) para. 3) | Keep the #94 rule: never adopt, select or prefill a *choice* for the owner |
| Marketing "policies filled in from your answers": `HomeLead` (resx 6999) "your policies filled in from your answers" / « vos politiques remplies à partir de vos réponses »; `PrBetterComplice` (5787) "adopt policies filled in from your answers" | Should: reads as Complice completing the document "on behalf of" the business (s. 1(6) para. 2 vi) | EN "policy templates you complete with your own answers" / FR « des modèles de politique que vous remplissez avec vos propres réponses » |
| "Your obligations" as fact: `HomeLead` "Keep track of your HR obligations" / « Gardez le fil de vos obligations RH »; `PrFree` "keeps your obligations list"; `UgDashboardStep4`, `UgDashboardShot2` (6225, 6252) "the list of obligations for your business" | Should | EN "the rules that may apply to your business" / FR « les règles qui peuvent s'appliquer à votre entreprise » |
| Privacy policy purpose: _PrivacyEn.cshtml:53 "show the rules that apply to your business"; _PrivacyFr.cshtml:53 « afficher les règles qui s'appliquent à votre entreprise » (a contract document) | Should | "show the rules that may apply to your business" / « afficher les règles qui peuvent s'appliquer à votre entreprise » |
| `GuideGroup_policies` (2878) "Required policies, posters and training" / « Politiques, affiches et formation obligatoires » | Should, low | "Policies, posters and training the law requires of some employers" / « Politiques, affiches et formations que la loi exige de certains employeurs » |
| Harassment complaint kit: blank forms, the employer ticks "founded / partly founded / not founded" itself (_ComplaintForm*.cshtml) | Fine | Never prefill or suggest a conclusion |
| Support: AI drafts only, a person sends; prompt forbids advice (Core/Support/SupportPrompts.cs:68) | Fine | Should: when support starts (pilots), a written rule for the person answering: point to the rule and its source, never "in your case you must / you need not" |
| Holding out (B-1 s. 133 c, LSA s. 26.1(2)): "not a law firm" in the footer and terms; lawyer referral link takes no fee (_LawyerLink.cshtml) | Fine | Never take a fee or share revenue with a lawyer for referrals (B-1 s. 134) |
| Guides | Fine (each checked against its source in earlier entries) | none |

### C. Options beyond wording (risk reduced vs. effort)

1. **Limits box with every result** (item A1): high reduction, low effort. **Pick.**
2. **The owner confirms each criterion.** Each listed rule shows its condition and source ("from 20 workers in an
   establishment") with "This applies to my business / Not sure / Does not apply", and only confirmed rules move to the
   dashboard. The owner applies the law to their own situation (s. 1(8) para. 3); Complice only shows the rule. High
   reduction, effort M (dashboard and quiz). **Pick, after A1 to A3.**
3. **Government model first.** Where an official model exists (docs/legal/government-models-2026-12-16.md), show it
   first and present our template as that model with the owner's answers in it, with a link to the original. Medium to
   high reduction for Ontario (s. 1(6) para. 2 vi), effort M. **Pick for the Ontario policies.**
4. **Stop prefilling from key people** (owner types each field): low extra reduction (it is the owner's own data,
   placed mechanically), real loss of ease. Do not pick.
5. **Rename.** "Complice" (an accomplice or partner) suggests no lawyer or expert; no rename needed. Keep the retired
   words of #94 and the HomeMessageTests ban ("compliance", "conforme", "guarantee") in claims; drop "your obligations"
   as fact (table above). Low effort.
6. **Status "Done" / « Fait » on an obligation** can read as "compliant": optional "Marked done by you" / « Marqué fait
   par vous ». Low reduction, low effort.

**Could not verify:** any Barreau du Québec or Law Society of Ontario guidance (the Barreau's guide on generative AI,
https://cms.barreau.qc.ca/media/evwoin2s/guide-intelligence-artificielle-generative-personnes-seules-cour.pdf, returned a
web page instead of the PDF; no LSO page found); case law on online legal tools (not searched); whether a regulator
would see a rules engine applying thresholds to answers as "legal judgment": no text answers it, which is why A1 to A3
and option 2 put the judgment back with the owner.

## 2026-12-22 Rules that apply to Complice itself (part 2)

Same checker, same day; read 2026-12-22 unless said. Complice as a business selling to businesses in Québec and Ontario.

**Must**
1. **Law 25, written records Complice does not have yet** (CQLR c. P-39.1, LégisQuébec "à jour au 15 octobre 2026",
   https://www.legisquebec.gouv.qc.ca/fr/document/lc/P-39.1). s. 3.2: governance policies, including roles, retention and
   destruction and "un processus de traitement des plaintes", "approuvées par le responsable"; s. 3.3: a privacy impact
   assessment of "tout projet [...] de développement [...] de système d'information" handling personal information;
   s. 17: before communicating outside Québec, an assessment, and "Elle doit faire l'objet d'une entente écrite"; s. 3.8:
   "tenir un registre des incidents de confidentialité". The site already says so: _PrivacyFr.cshtml:60 « nous évaluons
   s'ils y bénéficieront d'une protection adéquate » (Azure Toronto, Stripe in the United States, line 68) and
   _SecurityFr.cshtml:78 « Nous suivons ces règles ». No such assessment, register or approved governance document was
   found in the repository or docs/private. Write them (short, in docs/private): our own incident register, a one-page
   assessment for the app (s. 3.3) and for Toronto and Stripe (s. 17) naming the written agreements relied on (the
   Microsoft and Stripe data processing terms: not read), and the governance note approved by the person in charge (the
   owner, s. 3.1). Until then the two sentences claim more than we can show.

**Should**
2. **Charter of the French language s. 57** (C-11, same version date): "Les factures, les reçus [...] sont rédigés en
   français. Nul ne peut transmettre un tel document dans une autre langue que le français lorsque sa version française
   n'est pas accessible [...]". Stripe invoices follow the page language (src/Complice.Web/Billing/StripeBilling.cs:333
   and 346 `PreferredLocales`), so a Québec customer who pays from the English page gets English-only invoices. On the
   Québec site, always "fr-CA".
3. **Retention** (Law 25 s. 23: destroy or anonymize "lorsque les fins [...] sont accomplies"; PIPEDA Principle 5, OPC
   page "PIPEDA fair information principles", modified 2025-05-29,
   https://www.priv.gc.ca/en/privacy-topics/privacy-laws-in-canada/the-personal-information-protection-and-electronic-documents-act-pipeda/p_principle/:
   "must only be kept as long as required"): backups "jusqu'à 7 ans" (_PrivacyFr.cshtml:85) need a written reason in
   the s. 3.3 assessment, or a shorter period.

**Fine**
- Law 25 s. 3.1 (title and contact of the person in charge published): Privacy §1 (_PrivacyFr.cshtml:9-12), provided
  the privacy address is set in production (else the page shows "to be completed"). s. 8.2 (published privacy policy in
  plain terms): yes.
- **Law 25 s. 12.1 (decision "fondée exclusivement sur un traitement automatisé")**: not triggered. The rules check
  decides nothing about a person (it shows general rules from business answers); the support AI only drafts, "Nothing is
  sent without you" (Core/Support/SupportAgent.cs:276), and person-only topics get an acknowledgement. The AI use is
  disclosed (_PrivacyFr.cshtml:63). Keep a person between the AI and any reply.
- **AI disclosure**: Ontario ESA (2000, c. 41, e-Laws version from 2026-12-10) s. 8.4(1) binds "Every employer who
  advertises a publicly advertised job posting and who uses artificial intelligence to screen, assess or select
  applicants". Complice posts no jobs and uses no AI on applicants (its job posting checker is rule-based), so it does
  not apply to us; our ON rule `ai_disclosure` covers customers. No Québec or Ontario text read today requires saying
  that texts were drafted with AI.
- Charter s. 52 and 52.1 (public documents and software in French, other languages only if the French is at least as
  available), s. 50.2 (serve business customers in French): the French site and app are complete. s. 55 (adhesion
  contract French first): done in #94; the folded English version is still open in the 2026-12-15 list.
- CASL: CRTC regulations SOR/2012-36 s. 2(1), Canada Gazette Part II 2012-03-28 (re-read today): a commercial message
  needs the sender's "mailing address, and either a telephone number [...], an email address or a web address".
  LegalInfo.cs:14 shows "never an address" on pages, and since 2026-12-19 the newsletter, "Email me this result" offers
  and the trial's purchase invitation stay off until `Newsletter:MailingAddress` is set. Keep that gate. Act and
  consolidated regulations not re-read (Justice Laws and CRTC: HTTP 403).
- Consumer law does not apply to our customers: Québec CPA (P-40.1) s. 1 e) "consommateur": "une personne physique,
  sauf un commerçant qui se procure un bien ou un service pour les fins de son commerce"; Ontario CPA 2002 (e-Laws
  version from 2025-12-11) s. 1 "consumer [...] does not include a person who is acting for business purposes". So their
  automatic renewal and cancellation rules do not apply; the terms (_TermsEn.cshtml:16, business use only) and the 30-day
  price notice already fit. The Civil Code adhesion rules do apply to business customers (art. 1379 contract of adhesion,
  1435 external clause void unless "expressément portée à la connaissance", 1436 illegible clause, 1437 abusive clause):
  no new finding; the liability cap question of 2026-12-15 (item 3) stays open.
- AODA, O. Reg. 191/11 (e-Laws version from 2026-03-30): "small organization" means "at least one but fewer than 50
  employees in Ontario"; Complice has no employee in Ontario, so it is not an obligated organization; the website rule
  (s. 14(4)) covers large organizations only.
- **Sales taxes (for the owner, information only):** QST Act (T-0.1, "à jour au 15 octobre 2026") s. 294: a person is a
  small supplier for a calendar quarter if taxable supplies by the person and its associates over the four preceding
  quarters do not exceed $30,000. The GST/HST rule (Excise Tax Act s. 148) was **not read** (Justice Laws 403;
  Revenu Québec pages 403/410): check it with the accountant before the first revenue.

**Could not verify today:** PIPEDA's own text, CASL's consolidated text, Excise Tax Act s. 148 (Justice Laws refused);
the CRTC and Revenu Québec pages; the Microsoft and Stripe data processing terms; whether the company's registered
details are set in production.

## 2026-12-22 Ontario job posting builder (#121): sections read, what the checker must re-read

New page /app/jobpostings (Ontario businesses only; a Québec business gets a 404): the owner types a title, duties,
optional qualifications, pay (fixed or a range, per hour, month or year, hours a week for hourly pay), "existing
vacancy" yes or no, "AI used" yes or no, and the employee count; the page lists the items the rules name, each with its
section, says whether the text includes it, warns when a range is wider than $50,000 a year or an answer is missing,
and writes the posting in English and French (copy, PDF). It never says a posting complies ("This list is not a
statement that the posting complies"); the notice "Information and a tool, not legal advice; no guarantee of
compliance" is on the page and in the PDF footer. Code: src/Complice.Core/Hiring/JobPostingBuilder.cs.

**Texts read today (2026-12-22)** through the e-Laws data service behind ontario.ca/laws (the pages need JavaScript):
- ESA 2000 (S.O. 2000, c. 41), current version from **2026-12-10**: Part III.1 ss. 8.1 (definitions; "employer"
  includes a prospective employer), 8.2 (expected compensation or range; (2) prescribed exception; (3) prescribed range
  limits), 8.3 (no requirement related to Canadian experience "in the posting or in any associated application form"),
  8.4 (statement when AI is used "to screen, assess or select applicants for the position"), 8.5 (statement "whether
  the posting is for an existing vacancy or not"), 8.6 (tell interviewed applicants), 8.7 (job posting platforms, not
  shown: it binds platform operators); s. 15 (7.1) (keep each posting and its application form 3 years after it is
  removed) and (7.1.1) (keep what was told under s. 8.6 for 3 years). All in force 2026-01-01 (2024, c. 3, Sched. 2;
  2024, c. 19, Sched. 2; 2025, c. 13, Sched. 2). https://www.ontario.ca/laws/statute/00e41
- O. Reg. 476/24 "Rules and exemptions re job postings" (only version, source law, filed 2024-11-29): s. 1 (Part III.1
  does not apply under 25 employees on the posting day); s. 2 (1) (definitions of artificial intelligence and publicly
  advertised job posting, with its four exclusions), 2 (2) ("compensation" means wages; "interview"); s. 3 (no pay
  required above the equivalent of $200,000 a year, or a range ending above it); s. 4 (a range "shall not exceed an
  amount equivalent to $50,000 annually"); s. 5 (45 days after the last interview; whether a hiring decision was made;
  in person, in writing or using technology). https://www.ontario.ca/laws/regulation/r24476
- ontario.ca "Your guide to the ESA: publicly advertised job postings" (updated 2026-02-24): every employee counts once,
  part-time and casual included; "existing vacancy" means "a position that is imminently available for a qualified
  candidate to fill"; the $85,000 to $135,000 and $85,000 to $140,000 examples; AI used by a recruiting firm counts.

**Guides vs. the law (Complice's guides ontario-job-posting-rules, pay-ranges-in-job-postings, ai-in-hiring-disclosure,
canadian-experience-in-job-postings):** they match the sections above on the 25 threshold, the $50,000 and $200,000
figures, the four statements and the 45 days. To re-read: (1) pay-ranges "Use the same pay information wherever the
same posting appears" has no source in the Act, the regulation or the ontario.ca page read today; (2) the guides say
"Under 25, these rules do not apply": true for Part III.1 (reg. s. 1), but the 3-year retention is in s. 15 (7.1),
outside Part III.1, and reg. s. 1 does not name it; whether it still binds an employer under 25 is open (the builder
lists it as "to do after posting" for everyone without saying it applies under 25); (3) the ESA notes that s. 8.2 "is
repealed" on a day to be named by proclamation (2024, c. 3, Sched. 2, s. 2 (2), not in force): watch it (law watch);
(4) the brief named the "Working for Workers Act, 2024"; the amending Acts are the Working for Workers Four Act, 2024
(c. 3) and Five Act, 2024 (c. 19), as the regulation's s. 6 says. No guide was changed.

**For the checker to re-read:** (a) the hourly conversion: the regulation sets no method; the builder compares an
hourly range at the hours a week the owner types (40 if empty) × 52 and says so on the page; (b) the statements the
builder writes: "This posting is for an existing vacancy." / "This posting is not for an existing vacancy." / "We use
artificial intelligence to screen, assess or select applicants for this position." and the French "Cette offre vise
(ne vise pas) un poste vacant existant." / "Nous utilisons l'intelligence artificielle pour trier, évaluer ou choisir
les candidatures à ce poste."; (c) the French section titles of the ESA ("Loi de 2000 sur les normes d'emploi") were
not opened in French today; (d) the Canadian experience check reuses the public checker's word list on the owner's own
text, a warning only. Status: open, low.

## 2026-12-21 Training the owner imports (#39, phase 1); who is responsible for the content, what the proof says

New (docs/design/imported-training-2026-12-16.md): the owner adds their own training (a PDF or a video link, up to 5
questions they write, an optional validity); staff take it through their personal link and confirm with their typed
name. Complice writes no training content and ties these trainings to no obligation: the app never says a training
meets a legal requirement. Wording for the checker: (1) on the form, "You choose this content and are responsible forit. Complice does not review it and does not say whether it meets a legal requirement." (EN and FR,
`OwnTrainingResponsibility`); (2) on the person's page, "Your name, the date and time, when you opened the training and
your quiz answers are kept as proof for {business}. The content was chosen by {business}; Complice does not review it."
(`OwnTrainingRecordNote`): the proof says what Complice knows (opened, answered, confirmed), never that the PDF was read
or the video watched to the end; (3) a video stays on YouTube, Vimeo or the owner's site: YouTube plays from
youtube-nocookie.com and Vimeo with dnt=1, only after the person clicks; another site opens in a new tab under that
site's own privacy terms. **From memory** (no official text opened today): (a) Law 25 (CQLR c. P-39.1, s. 8 and 28) and
PIPEDA Principle 4.5: the completion keeps the IP address and browser like a policy signature, until the account is
closed and purged; whether the privacy policy's list "What the business records" must name imported trainings and the
quiz answers explicitly; (b) whether a video host's own tracking after the click needs a sentence in the privacy
policy. No legal statement was added to the app. Status: open, medium.

## 2026-12-21 Erasing a person's details from the journal without breaking its proof (#93)

New (docs/design/journal-erasure-2026-12-21.md): the details of the journal entries about or by one person (or about
one record) can be erased; the erasure is itself a chained entry, "details erased", with its date, who did it, the
reason (`person_request`: the person asked to delete or anonymize what is about them; `retention`: no longer needed)
and how many entries, and never the erased text. The journal check then still says "intact" and counts the erased
entries; any other change is still found. An erasure is refused when an entry already no longer matches its
fingerprint, so it can never hide an earlier change. Not erased: the signature rows themselves (typed name, IP
address, browser), which are the employer's proof. No owner button yet: used through support for now, and by the
future employee deletion. For the checker, **from memory** (no official text opened today): (1) Law 25 / Act respecting
the protection of personal information in the private sector, CQLR c. P-39.1, s. 28 (deletion of information no
longer needed or collected unlawfully) and s. 28.1 (de-indexing), and PIPEDA Principle 4.5 (retention): whether
keeping the signature rows (typed name, IP, browser) after a person's deletion request is justified by the employer's
need to prove the signature, and for how long; (2) whether the record of the erasure (date, reason, count, actor id) is
itself personal information that must be kept or may be kept. No legal statement was added to the app. Status: open,
medium.

## 2026-12-21 Guided pass "Review and adopt, one after another" (#87, slice H); who chooses

New: from the policies page (and the dashboard once one policy is adopted), a pass opens, one at a time, the templates
listed as "may apply, based on your answers" that are not adopted and not covered by the owner's own policy, in the
policies page's order ("Policy 2 of 5"). On each, the owner reads the usual form and either clicks that policy's own
Adopt button or "Skip for now"; there is no "adopt all", the pass page has no form, and adoptions are recorded with
AdoptedVia = 'guided'. The standing rule of #94 (Ontario Law Society Act s. 1(6): the owner chooses and completes each
policy) is kept. Wording that could read as us choosing for the owner, for the checker: (1) the queue itself, "These
{0} policies may apply, based on your answers" / « Ces {0} politiques peuvent s'appliquer selon vos réponses » (the
same basis as the list's existing "May apply" badge, no new legal statement); (2) the order we open them in; (3) "Next
step: send the policies to your staff to sign" on the summary. No legal statement was added; nothing came from memory.
Status: open, low.

## 2026-12-21 Policy form drafts (#87, slice E); privacy policy words

New: the answers typed in a policy form (key people's names, phone numbers, emails, business details) are saved as a
draft while the owner types, kept until that policy is adopted, then deleted; they are included in the data export and
deleted with the account. The privacy policy (EN and FR) list "What the business records" gained those words. No legal
statement was added; nothing came from memory. For the checker: the wording in both languages. Status: open, low.

## 2026-12-21 Receipt emailed to the employee after signing (#93, slice 3); privacy policy sentence

New: after each signature, a person whose email address is on file gets their receipt PDF by email (what they signed,
version, date and time, exact text and fingerprint; no IP address). The PDF is built when the email leaves and is not
stored. The privacy policy (EN and FR) gained one sentence saying so, under "When an employee signs a policy". No legal
statement was added; nothing came from memory. For the checker: (1) the wording of that sentence; (2) whether the
email may be read as a promise about the legal value of the signature (it says only what is attached and to keep it).
Status: open, low.

## 2026-12-20 Québec prevention program and action plan obligations: the 1 year given

Read the same day on LégisQuébec, French and English: Regulation respecting prevention and participation mechanisms in
an establishment (S-2.1, r. 8.3), s. 4: 1 year to prepare and implement a program or a plan from the time the employer
becomes subject to it; no delay for an action plan when the employer already has or must have a prevention program.
Both obligations now say so and list the regulation as a third source. Changed in place (adds information, takes
nothing away), before the first customers. Not stated: the last paragraph of s. 4 (moving from a plan to a program
keeps the plan until the program is in place). To check: "from the time this obligation applies to you" for "à compter
du moment où il devient assujetti à cette obligation".

## 2026-12-20 Québec harassment policy obligation: the sexual violence regulation added to its sources (QA m-01)

Same day, #118 obligation text: the summary adds, from May 27, 2027, written information to all workers (s. 3), the
right of a person who complains or reports to be accompanied (s. 8), a designated person who acts impartially (s. 9), and
from May 27, 2028 training every 3 years (ss. 4 to 6), in the words of the guide quebec-sexual-violence-regulation (checked
2026-12-19). Not stated: the procedure (s. 7) and diligence (s. 10), to keep the summary short.

Third official source of the obligation, after LNT s. 81.19 and the CNESST page: O.C. 741-2026, Gazette officielle du
Québec, May 27, 2026 (EN 108144.pdf, FR 88106.pdf on publicationsduquebec.gouv.qc.ca), with "in force May 27, 2027,
training from May 27, 2028" in its title. Dates from the regulation, read in full on 2026-12-19 and 2026-12-20 (entries
below). Nothing from memory. To check: the title is the official one in both languages.

## 2026-12-20 guides: Ontario wage statements and reprisals (batch 10)

Files: ontario-wage-statement (FR releve-de-salaire-ontario), ontario-reprisals (FR represailles-ontario). Read the same
day on e-Laws (API, English and French): ESA ss. 11, 12, 12.1, 13, 15, 15.1, 16, 36(3), 74, 96, 97, 99, 104; OHSA s. 1
("Board") and s. 50. On ontario.ca, English and French: ESA guide chapters "Payment of wages", "Record keeping",
"Reprisals", "Filing a claim"; OHSA guide "Part VI: Reprisals by the employer prohibited". Nothing from memory.

- **Wage statement, our wording to check:** "The ESA lists what the statement sets out, not its layout" (our reading: s. 12
  sets content, not form); "Interac e-Transfer" counts as direct deposit and "keep this information separate from their
  cheque" come from Ontario's guide, not the Act. Salaried exception (s. 15(3)) shortened.
- **Director check before publishing (2026-12-20):** "Under both Acts" narrowed to "When an employee makes a complaint
  under either Act", in both languages, so it does not say more than OHSA s. 50(5).
- **Reprisals, our wording to check:** "Under both Acts, it is up to the employer to prove" (ESA s. 74(2) "in any
  proceeding under this Act", subject to s. 122(4); OHSA s. 50(5) only on an inquiry by the Board). The examples of daily
  situations (overtime question, sick day, safety concern) are ours; "refusal of unsafe work" is named by the OHSA guide.
  The 2-year limit is ESA s. 96(3); no time limit was found in OHSA s. 50 for a Board complaint, so none is stated.
- **Older pages:** the OHSA guide page (updated 2022) still names the "Law Society of Upper Canada"; not used. The Office
  of the Employer Adviser note (fewer than 50 employees) comes from that page only.
- French: the OHSA "travailleur" is written "la personne"; "inspecteur" replaced by "après une inspection".

## 2026-12-20 Québec harassment policy compared with the sexual violence regulation (#118, template 2026.5)

Read the same day, English and French PDFs: Regulation respecting the measures to prevent or put a stop to sexual
violence, O.C. 741-2026, Gazette officielle du Québec, Part 2, May 27, 2026, pp. 1688-1689 (ss. 1 to 11). In force
May 27, 2027; training (ss. 4 to 6) May 27, 2028. Moved forward from January.

| Section | 2026.4 | 2026.5 |
|---|---|---|
| 2 inside and outside the workplace, social activities, technology, clients, employer | covered (scope, our rule) | same |
| 3 written information to all workers: risks, social interactions, measures, procedure | partly (information on harassment, not in writing, no risks or measures) | added, in writing |
| 4 to 6 training every 3 years, sufficient length, trainer able to identify and analyze the risks | designated persons and managers only | added "by May 27, 2028 at the latest, then at least every 3 years" |
| 7 procedure with the steps, available in the workplace | covered | same |
| 8 right to be accompanied by a person of one's choosing | **missing** | added |
| 9 designated person, impartial, knowledge and skills | partly (trained, impartial in appendix 2) | added in the body |
| 10 diligence, secondary victimization, risks found while handling | partly (without delay) | added |

- **Done the same evening:** the Québec prevention program and action plan, 2026.5: the risks of sexual violence (s. 2:
  inside and outside the workplace, social activities, clients, technology) are part of the risks identified, and staff
  receive the s. 3 information in writing; the risks field hint names sexual violence.
- **Left for January:** the obligation text of `harassment_policy` (ObligationsQuebec.sql) does not name the regulation; a
  rule version on 2027-05-27 could name s. 3 (written information) and s. 7.
  The 5 subjects of s. 5 are for the training (#39), not the policy.
- **Our wording to check:** "Handle the situation so that it does not cause further harm" for « éviter que la prise en
  charge entraîne des risques supplémentaires » (s. 10); the French "identifier" (guide) and "repérés" (policy, as in 2026.4) for
  the same idea. Nothing from memory.

## 2026-12-20 Ontario exemptions read in O. Reg. 285/01 (five guides corrected)

Read the same day on e-Laws, English and French: O. Reg. 285/01, ss. 1 to 18, and ESA s. 22(9).

| Guide | Result |
|---|---|
| ontario-overtime-pay | corrected: managers only if other tasks are "irregular or exceptional" (s. 8(b)); jobs without overtime named (ss. 2, 8); 50 and 60 hour thresholds (ss. 14, 16, 17, 18); mixed work (ESA s. 22(9)) |
| public-holiday-pay | added: no exemption was mentioned; now ss. 2 and 9, and construction at 7.7% or 9.7% |
| vacation-pay | added: who is outside Part XI (s. 2) |
| ontario-eating-periods-and-rest | added: managers and construction employees keep the eating period but not the hours off (s. 4(1) excludes ESA ss. 17 to 19, not s. 20) |
| ontario-minimum-wage | added: who is outside Part IX (ss. 2, 7) |

- **Our shortening:** the lists name the jobs found in small businesses, not all of them; the guides send people to Ontario's tool.
  Not named: fruit and vegetable canning (s. 15), flower and tree growing, firefighters, ambulance staff.
- **Not read in detail:** ss. 24 to 27 (harvesters), said to have their own rules.

## 2026-12-20 guide: what to deduct from a pay in Québec

File: quebec-payroll-deductions. Read the same day: Revenu Québec (principal changes for 2027, WebRAS, TP-1015.3-V, frequency of
remittances, liability for payment, labour standards contribution); Canada.ca (Québec employees, EI rates, PDOC, TD1), read
through a reading tool and search results. LNT ss. 46 and 49 in the Act.

- **Our reading:** the CRA page gives no Québec employer EI rate, only "1.4 times". PDOC covers the federal amounts for Québec;
  the page excludes only the Québec ones.
- **Every December:** replace the rates with the new year's (Revenu Québec, "Principal changes", and the CRA page on EI).
- Tax figures are general information, not tax advice: said in the guide.

## 2026-12-20 older guides read against the Acts, part 3 (all older guides now done)

Read: LSST ss. 58 to 62, 68, 80, 97.1 to 97.5; prevention regulation S-2.1, r. 8.3, ss. 4 and 5; LATMP ss. 59, 60, 280, 316;
first aid regulation A-3.001, r. 10 (as amended by D. 37-2026); Pay Equity Act ss. 4 to 14.1, 35 to 38, 75 to 76.8; Charter
of the French language ss. 41 to 46, 139, 140; LNT ss. 50, 57, 58, 78 to 80.2, 87; D-8.3; P-39.1; food regulation P-29, r. 1,
ss. 2.2.4.1 to 2.2.4.9; Tobacco Control Act ss. 2, 10; ESA ss. 14.2 to 15, 18 to 23.1, 50 to 50.0.2, Part III.1; OHSA ss. 8, 9;
O. Regs. 476/24, 297/13, 125/16, 493/17; WSIA ss. 141 to 141.2, 151.2, 158.

| Guide | Result |
|---|---|
| quebec-accident-and-incident-register | corrected: net wages for the rest of the day, then 90% of net for 14 days (ss. 59, 60); serious accident: $150,000, report in 24 hours, scene unchanged (s. 62) |
| quebec-prevention-program-or-action-plan, quebec-hiring-your-first-employee | added: 1 year to put the plan in place (r. 8.3, s. 4); keep the program until December 31 of the next year (s. 58) |
| health-and-safety-representative-or-committee | corrected: designated substances mean a committee, at any size (s. 9(2)(c)); monthly paid inspection; meeting every 3 months |
| quebec-pay-equity | added: start date (s. 4), 4 years (s. 37), second 60-day posting (ss. 76, 76.4), 6 years from it (ss. 14.1, 76.8) |
| ontario-job-posting-rules, pay-ranges-in-job-postings | added: range ending above $200,000 is exempt; 3 years of records (ss. 15(7.1), (7.1.1)) |
| right-to-disconnect-policy, electronic-monitoring-policy | added: copy within 30 days of preparing or changing the policy |
| quebec-french-at-work | added: application forms, reasons for another language in the ad, writing to one person who asked |
| quebec-first-aid | added: CSA Z1220, what the poster says, people present under 30 minutes |
| quebec-health-and-safety-liaison-officer | added: training within a year, without loss of pay, CNESST pays |
| quebec-sick-days, quebec-law-25-personal-information, wsib-clearance-certificate | added: s. 79.4 second paragraph; no website; 3 years of keeping in construction (s. 141.2(9)) |
| The other older guides (both provinces) | no difference found |

- **To do with the January law content change:** the app's rules `prevention_action_plan` and `prevention_program` do not
  mention the 1 year given to an employer who becomes subject (r. 8.3, s. 4).
- **Not reread in an Act:** what Revenu Québec, the CNESST, the WSIB and ontario.ca say on their own pages about their online
  services and forms, and the minimum wage amounts (published by each government).

## 2026-12-20 older guides read against the Acts, part 2 (14 of 57 done with part 1)

Read: LNT ss. 52 to 77, National Holiday Act (F-1.1), ESA ss. 22 to 41 and "regular rate", OHSA ss. 25(2) to (5), 32.0.1 to
32.0.7, CNESST interpretation guide on s. 55.

| Guide | Result |
|---|---|
| quebec-harassment-policy | completed: social activities and 2 years of keeping documents (s. 81.19) |
| quebec-vacation-pay | added: extra unpaid vacation (s. 68.1), end of employment (s. 76), absences and leaves (s. 74) |
| quebec-statutory-holidays and calculator | corrected: commissions 1/60 of 12 weeks (s. 62); June 24 day off on the working day before or after, required for a fixed salary when June 24 is not a workday (F-1.1, ss. 5 and 6). Read as: "au temps ou au rendement ou sur une autre base" means everyone but a fixed salary. To confirm |
| quebec-overtime-pay | corrected: FR said the employee had to prove the hours, the CNESST guide says the CNESST must; refusal: 12 hours with variable hours, 5 days' notice (s. 59.0.1) |
| workplace-harassment-policy | corrected: who gets written results (s. 32.0.7(1)(b)); online harassment; electronic posting |
| workplace-violence-policy, health-and-safety-policy | added: electronic posting (ss. 25(2)(k), 32.0.1(2), since 2024-10-28) |
| vacation-pay (ON) | corrected: when it may be paid (s. 36) |
| public-holiday-pay | added: written statement and 3 or 12 months for the replacement day (ss. 27 to 30), restaurants and hotels (s. 28) |
| ontario-overtime-pay | matches ss. 1 and 22: no change (the exemptions in O. Reg. 285/01 not read) |

**Done 2026-12-20 (Director):** the Ontario health and safety, violence and harassment policy obligations now add "or made available electronically, in a format workers can easily open at work, once you have told them where and how" (wording of the guides above). To check: that wording against ss. 25(2)(k) and 32.0.1(2) as amended.
~~**To do:** the app's own Ontario obligations (Seed/ObligationsOntario.sql) say "posted" without the electronic option: true,
but add it with the next change of law content.~~ **Next:** hiring, written information for new employees, sick days, family
leaves, minimum wage, breaks, then the rest.

## 2026-12-20 older guides read against the Acts, part 1 (5 of 57)

The 18 guides added since 2026-12-18 were legal-checked before or just after publishing. The 57 older ones mostly rest on
official web pages, not on the Acts. They are now read against the texts, riskiest first. Read in full on 2026-12-20:
LNT (LégisQuébec, French), ESA 2000, O. Reg. 288/01 and OHSA (e-Laws API, English).

| Guide | Result |
|---|---|
| quebec-notice-of-termination | corrected: indemnity due when employment ends (s. 83; the CNESST page also says the pay that follows), notice during a layoff has no effect (s. 82), 45 days for a s. 124 complaint, collective dismissal: higher of the two indemnities (s. 84.0.14) |
| termination-pay | corrected: employment counted up to the day the notice is given (O. Reg. 288/01, s. 8(1)), periods 13 weeks apart or less added, fixed term over 12 months not exempt (s. 2(2)(b)), vacation in the notice only with consent (s. 7) |
| severance-pay | corrected: all time counts, continuous or not (s. 65(2)), missing notice weeks added (s. 65(4)), exceptions (s. 9), instalments 3 years at most (s. 66(2)) |
| harassment-complaint-next-steps | corrected: written results go to the worker who may have experienced the harassment, and to the alleged harasser only if a worker of the employer (s. 32.0.7(1)(b)) |
| quebec-harassment-complaint | matches ss. 81.18 to 81.20, 123, 123.6, 123.7: no change |

**Ontario termination calculator corrected too:** new optional field "Day you give the written notice". Before, the weeks
were counted to the last day (one week too many in some cases), and severance pay left out the notice not given (slightly
too low without notice). Not covered: earlier periods of employment, mass terminations, the exemptions.

**Not checked:** the French version of the Ontario Act and regulation. **Next:** harassment policies (both), vacation pay,
statutory and public holidays, overtime, then the rest.

## 2026-12-19 guide batch 9: Québec statement of wages

Director. Read the same day, in French: the CNESST pages listed as sources of `quebec-cnesst-statement-of-wages` (plus lines 1 to
8, line 5 and the excess calculation), and AIAOD ss. 18, 291, 319 on LégisQuébec. **To check:** (1) s. 319 sets a penalty of
$25 a day up to $2,500, while the CNESST page gives the lower of $25 a day or 5% of the assessment: the guide gives the CNESST's
rule; (2) "not covered as a worker for that role" for an officer (CNESST table, status « Dirigeant » : « Non »);
(3) **January:** remove the note on the online service closed until January 11, 2027; the pages still show the 2025 maximum.

Same day, `quebec-employee-handbook`: LNT ss. 1(4), 81.19, 87, 93, 94, Charter of the French language ss. 41 and 91, P-39.1 s. 3.2,
LSST ss. 51, 59, 61.2 (French, LégisQuébec) and the CNESST onboarding guide DC200-989 (January 2026). **To check:** "a rule
that gives less than the Act is void" applies s. 93 (« disposition d'une convention ») to a handbook rule, relying on the wide
definition of « convention » in s. 1(4) (« toute autre entente relative à des conditions de travail »).

**Checked by the legal checker before publishing (same evening), all corrections applied.** Officers are excluded whatever work they do
(AIAOD s. 2); s. 319 and the CNESST's lower penalty agree (its « Pénalités et intérêts » calls it a measure it can withdraw: check
yearly); line 2 is the labour part only; handbook step 3 now uses the Act's own words, since no official text says whether a rule
written by the employer alone is an « entente » (open). Ontario templates 2026.5: match the Act in both languages.
**Left for the next version of the Ontario health and safety policy (low):** "This policy is posted in the workplace" is a fact, the
Act makes it a duty (s. 25(2)(k)): "will be posted" / « sera affichée ».
**Still for January:** remove the note on the online service in the statement of wages guide.

## 2026-12-19 evening: guide batch 8 checked, Québec harassment template closed

Legal checker (independent reading), then applied by the Director the same evening. LégisQuébec answered from laptop 2 ("à jour
au 15 octobre 2026") with curl and a browser user agent: try it again before calling it refused. ola.org refused (403).

**Corrected:**
- QC worker status: line 2 takes only the labour part, or the CNESST percentage of the total (it said the whole amount); the
  detailed list of self-employed people is required, not a suggestion; s. 9 asks for short work "for each person", the 420
  hours are the CNESST's figure.
- QC layoff: the indemnity is owed only past 6 months. QC deductions: consent never covers operating costs (LNT s. 85.1) nor
  goods the employer sells; full list of s. 49 exceptions.
- ON layoff: conditions that make an extended layoff agreement valid (ESA s. 66.1(3)); a contract may require written notice.
- ON first aid: official French poster title « En cas de lésion au travail » (guide and rule); the number of workers decides
  the certificate, not how many first aiders. ON washrooms: s. 29.1 covers workers making or picking up deliveries.
- ON uniforms: Bill 105 as passed (S.O. 2026, c. 13) read: no rule on uniforms.

**Closed:** the 5 points of batch 8 below. C2: the Québec harassment template 2026.4 compared with LNT s. 81.19 para. 3: the
seven elements are there (1 prevention and risks, 2 information and training, 3 social activities, 4 complaint and designated
person, 5 protection, 6 handling and investigation, 7 confidentiality and 2 years); 81.18 definition and the 2-year delay of
s. 123.7 match; LSST ss. 49 and 51 match Annexe 1. P-39.1 ss. 3.5 and 3.8 match the privacy policy's incident paragraph.
**Open:** whether the 420 hours count per client or in total; whether breakage or a short till is an "operating cost"
(s. 85.1): no official text found, the guides do not conclude.

## 2026-12-19 late evening: anti-spam Act read, trial emails corrected

Director. Justice Laws and the CRTC refuse this laptop (403); read instead from other official copies: the Act as passed (S.C. 2010,
c. 23, Bill C-28, royal assent, https://www.parl.ca/DocumentViewer/en/40-3/bill/C-28/royal-assent/page-4), ss. 1(2) to (5), 6, 9 to
11, and the CRTC regulations in the Canada Gazette, Part II, 2012-03-28 (SOR/2012-36,
https://www.gazette.gc.ca/rp-pr/p2/2012/2012-03-28/html/sor-dors36-eng.html), ss. 2 to 4. English only. **These are the texts as
passed: later amendments not checked.**
- s. 6(6) (account and subscription information) lifts only the consent of s. 6(1)(a). The form rules of s. 6(2) stay for a message
  that is commercial under s. 1(2): sender's name, mailing address plus a phone, email or web address, and an unsubscribe link
  (valid 60 days, acted on within 10 business days, s. 11).
- **Corrected:** the trial emails now name the sender and the site; the last one invites a purchase ("See the plans") only once
  `Newsletter:MailingAddress` is set. Until then its button opens the app. The unsubscribe link was already there.
- **Policy update and weekly reminder emails:** factual information about the owner's own account, no offer in them; unchanged.
- **Newsletter and "Email me this result":** already off until the address is set.
- **Outreach to pilots by email (marketing):** a first email that presents Complice needs consent or an implied consent of s. 10(9)
  (for example (b): address conspicuously published, no statement refusing such messages, relevant to the person's role), and in
  every case the sender's name, mailing address and a way to unsubscribe. A phone call or a visit is not an electronic message.
- **Open:** whether a post office box is enough as "mailing address" (the CRTC's guidelines, not read); the current
  consolidated text; the French text; the Governor in Council regulations on exempt messages (s. 6(5)(c)).

## 2026-12-19 Ontario templates 2026.5: the program is a duty, not a fact

Director. Read on e-Laws the same day (EN and FR): OHSA ss. 25(2)(j), 25(4), 32.0.1, 32.0.2, 32.0.3(1). The violence policy
said "We have a workplace violence program" and "We assess the risks", the health and safety policy "A program carries it
out", although the program is its own line and may be to do (#119). Both now say who is responsible for it, and the violence
policy lists the contents required by s. 32.0.2(2)(a) to (d). The harassment policy only promises the yearly review: kept.
**To check:** the new wording in both languages (LawChanges/2026-12-19-template-*).

## 2026-12-19 guide batch 8 (7 guides), and two open items closed from laptop 1

Written by the Director from official texts opened the same day; nothing stated from memory. The legal checker has not
read these guides separately yet. **ontario.ca answered from this laptop** (it refused laptop 2): try it here first.

Read: ESA ss. 13, 54 to 57, 66.1 and OHSA ss. 1, 23.1, 25.3, 29.1 (EN, FR); O. Reg. 480/24 (EN, FR); Reg. 1101 (EN, the API
has no French version); the ontario.ca pages on payment of wages, termination and washrooms (EN, FR); the WSIB first aid page
(EN, FR); LNT ss. 49 to 50.1, 82 to 85.2, 84.0.1 (EN, FR, copy of LégisQuébec made 2026-12-18); the CNESST interpretation
guide on ss. 49, 82, 82.1, 83, 85, 85.1 and its page on worker or self-employed status (EN, FR).

To check in the next reading pass:
1. ON uniforms: "it contained no such rule" rests on a word search of the ESA in force from 2026-12-10. Final Bill 105 not read.
2. QC status: the exceptions and lines 1, 2 and 4 come from the CNESST page only; AIAOD s. 9 itself not read (403).
3. QC deductions: the note on setting off an undisputed debt summarizes court decisions as the CNESST guide reports them.
4. "A layoff usually also calls for a record of employment" rests on the reading made for the ROE guides (batch 6).
5. ON first aid: the WSIB gives the duration of the Basic course as 8 hours in English and 8.5 in French: left out.

**Closed:** C1 below: Schedule C of the Ministry's code of practice (https://www.ontario.ca/page/code-practice-address-workplace-harassment)
does say "except as necessary to protect workers, to investigate the complaint or incident, to take corrective action or as
otherwise required by law", and Part I asks for it: **keep our sentence**. C2 below, LNT part: ss. 81.18 to 81.20 read; s. 81.19
lists the same seven elements as 2024, c. 4, s. 18, all in the template. LSST and P-39.1 ss. 3.5 and 3.8 stay open.

## 2026-12-19 reading pass: the 6 changes of part A applied the same day, the rest confirmed or still open

Legal checker (not a lawyer, no legal opinion). Read on **2026-12-19**: e-Laws through its own API (OHSA and ESA, EN and
FR, versions from 2026-12-10; WSIA from 2026-11-23; Electronic Commerce Act; Evidence Act; Consumer Protection Act, 2002;
Smoke-Free Ontario Act, 2017 and O. Reg. 268/18), and the CNESST, CAI, OQLF, WSIB, ISED and OPC pages named below.
**Refused (HTTP 403):** LégisQuébec, the ontario.ca guide pages, Justice Laws, crtc.gc.ca. No code or page changed.

**A. Changes, highest first: all applied on 2026-12-19** (branch legal-fixes-1219)
1. **[Applied]** **Ontario: adopting the policy alone marks "policy and written program" as Done. High.** OHSA s. 32.0.6(1) asks every
   employer for a *written program* besides the policy, and s. 32.0.2(1) for a violence program. Our two templates are
   policies that mention "the program" as another document; tenant.Policy_Adopt marks the whole obligation done, and the
   public binder sample (samples/on/proof-binder-sample.pdf, page 2) shows "Workplace harassment policy and written
   program: Done", "Workplace violence policy and program: Done". Both guides also promise a program template.
   Source: https://www.ontario.ca/laws/statute/90o01.
   - src/Complice.Core/Guides/Content/workplace-harassment-policy.json line 31 EN "Complice has a bilingual harassment
     policy template you fill in with a few answers. The written program is a separate document. One adopted policy is
     free." Line 52 FR « Complice offre un modèle bilingue de politique contre le harcèlement, à remplir en quelques
     réponses. Le programme écrit est un document distinct. Une politique adoptée est gratuite. »
   - workplace-violence-policy.json, same folder, line 28 EN "Complice has a bilingual violence policy template you fill in
     with a few answers. The program is a separate document. One adopted policy is free." Line 46 FR « Complice offre un
     modèle bilingue de politique sur la violence, à remplir en quelques réponses. Le programme est un document distinct.
     Une politique adoptée est gratuite. »
   - Status (code, Director's call): keep the line to do until the owner says the program exists, or at least add to the
     note shown on the dashboard and in the binder: EN "Policy adopted. The Act also asks for a program to carry it out:
     not recorded here." FR « Politique adoptée. La Loi demande aussi un programme pour l'appliquer : non inscrit ici. »
     Then make the Ontario samples again.
   - **Done (Director's decision):** two lines instead of one. `ohs_policy`, `violence_policy` and `harassment_policy`
     cover only the policy; new `ohs_program` (6+ workers), `violence_program` (with the risk assessment) and
     `harassment_program` stay to do until the owner marks them done, with a note that Complice does not provide them.
     Texts written from the Act on e-Laws, read 2026-12-19 (EN and FR): ss. 25(2)(j), 25(4), 32.0.1 to 32.0.3, 32.0.6,
     32.0.7(1)(c). Yearly review only on the harassment program (32.0.7(1)(c)); the violence risks are reassessed "as often
     as is necessary" (32.0.3(4)) and s. 25(2)(j) gives no interval for the program. **To check:** the new wording in
     ObligationsOntario.sql, and whether the posters page should stay as second source of `ohs_program`.
     The Ontario binder sample was made again (2026-12-19): both policies Done, both programs To do. The policy and
     certificate samples do not show the status and keep their date of 2026-12-18.
2. **[Applied]** **Québec pay equity guide: the statement (DEMES) is not always yearly. Wrong today.** CNESST,
   https://www.cnesst.gouv.qc.ca/fr/demarches-formulaires/employeurs/travaux-equite-salariale/declaration-employeur-en-matiere-equite-salariale :
   « Vous devez la produire chaque année jusqu'à ce que vous attestiez avoir réalisé l'exercice initial », then « au moment
   où vous devez réaliser l'évaluation du maintien » (5 years later), « dans les 6 mois suivant la fin de votre année
   financière ». It is asked of businesses registered with the REQ that declared 11 workers or more the year before, or
   that already declared having to comply with the Act. In src/Complice.Core/Guides/Content/quebec-pay-equity.json (add
   that page as a source):
   - Line 16 EN, end: "check it every 5 years and file a pay equity statement (DEMES) with the CNESST when it is due."
     Line 34 FR, end: « l'évaluer tous les 5 ans et produire une déclaration (DEMES) à la CNESST aux moments prévus. »
   - Line 26 EN "Evaluate pay equity again every 5 years and post the results. If you must file the employer's pay equity
     statement (DEMES), send it to the CNESST within 6 months after the end of your financial year: every year until you
     attest that the initial exercise is done, then again when each 5-year evaluation is due."
     Line 44 FR « Évaluez le maintien de l'équité tous les 5 ans et affichez-en les résultats. Si vous devez produire la
     Déclaration de l'employeur en matière d'équité salariale (DEMES), transmettez-la à la CNESST dans les 6 mois suivant
     la fin de votre année financière : chaque année jusqu'à ce que vous attestiez avoir réalisé l'exercice initial, puis
     de nouveau au moment de chaque évaluation du maintien. »
   - Line 29 EN "Complice reminds you of the 5-year evaluation." Line 47 FR « Complice vous rappelle l'évaluation aux
     5 ans. » (the rule's only review interval is 60 months, ObligationsQuebec.sql line 51: no yearly reminder found).
   The 10-employee average, the 5 years and "6 years" (« au moins 6 ans ») match the CNESST pages.
3. **[Applied]** **Ontario WSIB clearance guide: the maximum fine is not what the Act says.** WSIA s. 158(1)
   (https://www.ontario.ca/laws/statute/97w16): up to $25,000 (and up to 6 months in prison) for an individual, up to
   $500,000 for a person that is not an individual. The $100,000 is on the WSIB's questions page
   (https://www.wsib.ca/en/clearancefaqs, updated 2026-07-20); the Act governs. In
   src/Complice.Core/Guides/Content/wsib-clearance-certificate.json:
   - Line 35 EN "In construction, starting work without a clearance is an offence for both the contractor and the
     business that hired it. The Workplace Safety and Insurance Act, 1997 (s. 158) sets fines of up to $25,000 for an
     individual, who can also be sentenced to up to 6 months in prison, and up to $500,000 for a business that is not an
     individual."
   - Line 58 FR « En construction, commencer les travaux sans certificat est une infraction pour l'entreprise
     sous-traitante comme pour l'entreprise qui l'a engagée. La Loi de 1997 sur la sécurité professionnelle et l'assurance
     contre les accidents du travail (art. 158) prévoit une amende maximale de 25 000 $ pour une personne physique, qui
     peut aussi recevoir une peine d'emprisonnement d'au plus 6 mois, et de 500 000 $ pour une entreprise qui n'est pas une
     personne physique. »
   - Source line 16: "sections 141 to 141.2, 151.2 and 158" / « articles 141 à 141.2, 151.2 et 158 » (construction is
     141.1 and 141.2, not 141). Optional: certificates are kept at least 3 years (s. 141.2(9)).
4. **[Applied]** **Québec incident register: one listed item has no place.** CAI,
   https://www.cai.gouv.qc.ca/protection-renseignements-personnels/information-entreprises-privees/incidents-confidentialite-mesures-securite-entreprises :
   the register also holds the reasons for concluding that there is or is not a risk of serious injury, why the
   information is unknown when it is, and whether public notices were given. Cheapest fix, `IncidentSeriousRiskHint`,
   line 4638 of SharedResource.resx and SharedResource.fr.resx, add at the end: EN "Write the reasons for your answer
   under “Measures taken”: the register must include them." FR « Inscrivez les raisons de votre réponse sous « Mesures
   prises » : le registre doit les contenir. » **5 years: confirmed** (« une période minimale de cinq ans », from the day
   the business learned of it).
5. **[Applied]** **`HomeJobCheck` (Ontario home), still the old text.** The 2026-12-17 verdict (item 5 of the home notice) was not
   applied. Line 1429 of both resx: EN "New: compare your job posting with Ontario's 2026 rules, free." FR « Nouveau :
   comparez gratuitement votre offre d'emploi aux règles ontariennes de 2026. »
6. **[Applied]** **Pilot certificate (FR), grammar.** docs/marketing/pilot-certificate.md line 64 and
   pilot-certificate.html line 240: « nous ne garantissons pas que votre entreprise **soit** conforme ». English: no change.

**B. Confirmed and closed**
- **Ontario sample PDF and template harassment_policy 2026.4, against the Act.** OHSA s. 1(1) definitions, 32.0.1(1),
  32.0.6(2)(a)-(c), 32.0.7(1)(a)-(c) (investigation, results in writing, yearly program review): match. The PDF does not
  read as a model approved for a real business: made-up names, "Template provided for information ... adopting it is your
  decision. It is not legal advice" on its last page, "An example only" beside the link. **Except** the confidentiality
  sentence, C1 below. Note, not a wording change: s. 32.0.6(2)(b) asks the *program* for someone other than the employer
  or supervisor when they are the alleged harasser; the sample's two contacts are the general manager and the owner.
- **Binder and certificate samples (#91), both provinces:** "General information, not legal advice" / « Information
  générale, pas un avis juridique » shows in the page footers; no approval claim. **Except** the status in A1 (Ontario).
- **Round 10 interface texts and pre-pilot fixes A:** no legal statement; « À titre de responsable de … » reads correctly.
- **Pilot certificate (#107) against the terms:** same promise and limits, no compliance promise.
- **Other Ontario templates 2026.4, against the Acts:** violence (OHSA ss. 1(1), 32.0.1 to 32.0.5), health and safety
  (s. 25(2)(j)-(k)), disconnecting (ESA ss. 21.1.1, 21.1.2, 15(8.1)), monitoring (ss. 41.1.1, 15(8.2)): match. The
  reference lines "s. 21.1.2" and "s. 41.1.1" are right. The monitoring policy is silent on agency workers (copy within
  24 hours of the start, s. 41.1.1(5)): low.
- **ESA poster:** s. 2(5), (6), (7) read in the Act itself; our wording matches. **Sick leave is s. 50**, not 50.0.1
  (family responsibility leave); the guide cites no section, and its French list of professions matches s. 50.
- **French definition of disconnecting:** the Act says « de manière à être en inactivité » (s. 21.1.1); our « afin de
  pouvoir se libérer de l'exécution du travail » is a paraphrase. Use the Act's words in the next template version.
- **Electronic signature, Ontario:** ECA s. 1(1) ("creates or adopts in order to sign a document"), s. 3 (consent needed,
  may be inferred from conduct) and s. 11 read. Evidence Act s. 34.1: the presumption of integrity is in **(7)**, not
  (5)-(6); (5.1) accepts proof by the system's integrity or reliable encryption. Whether ours is enough stays a
  professional's question.
- **No smoking signs belong in the Ontario posters guide:** Smoke-Free Ontario Act, 2017 s. 14(1)(c) (washrooms
  included), O. Reg. 268/18 s. 15 (sizes, signs dated April 1, 2020).
- **Ontario consumer law:** "consumer" excludes "a person who is acting for business purposes" (CPA, 2002, s. 1).
- **QC harassment policy 2026.4, against the CNESST pages only** (policy contents, definition, 2-year complaint limit,
  documents kept at least 2 years): every listed element is in the template. The Act: C2.
- **OQLF steps** (https://www.oqlf.gouv.qc.ca/francisation/entreprises/entreprises_plus/demarche.html, 2026-11-11): 25
  people over 6 months, 3 months for the analysis, program, certificate: match. The 6-month registration limit is not on
  that page; it rests on the Québec.ca page read earlier.
- **PIPEDA:** the OPC asks to communicate the privacy official's "name or title" (guidance), so a title is enough there;
  breach records are kept two years and reports go to the OPC.

**C. Still open**
1. **[Closed 2026-12-19 for the confidentiality sentence, see batch 8 above]** **Ontario templates against the ministry samples** (code of practice, Schedule C; guide section 5; Appendix A):
   ontario.ca refused. Main point: our "necessary to protect workers" in the confidentiality sentence is wider than
   s. 32.0.6(2)(d) (investigation, corrective action, or required by law); it was added from Schedule C on 2026-12-16. If
   Schedule C does not say it, remove "to protect workers," / « protéger le personnel, » from the next version.
2. **[Closed 2026-12-19, see the evening section above]** **QC harassment template against LNT ss. 81.18 to 81.20, and LSST, P-39.1 ss. 3.5 and 3.8:** LégisQuébec refused
   today. No reference line to 81.18-81.20 until s. 81.20 is read.
3. **[Act read 2026-12-19, see the late evening section above]** **CASL s. 6 and the CRTC questions page:** refused. The trial emails now carry the unsubscribe link. ISED
   (https://ised-isde.canada.ca/site/canada-anti-spam-legislation/en/getting-consent-send-email, 2019) asks for "a current
   mailing address and either a phone number, email or website address"; it does not say whether a PO box is enough.
4. Not reached in this pass: Competition Act, the Azure OpenAI and Microsoft 365 data pages, and the older notes below
   that cite no official text.

## 2026-12-19 guide batch 7: legal check done (2 guides, 1 news item), closed except two low items

Files: src/Complice.Core/Guides/Content/{ontario-accessibility-policy-training-report,
quebec-sexual-violence-regulation}.json. Nothing is stated from memory.

**Legal checker verdict (2026-12-19; not a lawyer, no legal opinion).** Read: O. Reg. 191/11 (EN, with the French terms,
version from 2026-03-30, https://www.ontario.ca/laws/regulation/110191) through the e-Laws API; Order in Council 741-2026
in full, EN and FR; 2024, c. 4, EN.
1. **ON, thresholds right, gaps fixed.** Right: policies for everyone (s. 3(1)), written documents from 50 (ss. 3(3),
   80.46(4)), plan and 5-year review from 50 (s. 4(1)), training for everyone (ss. 7, 80.49), training record from 50
   (ss. 7(5), 80.49(5)), websites from 50 (s. 14(2), (4)), no report under 20 and every three years from 2014 at 20 or
   more (s. 86.1). Fixed: "not in writing" was said only for under 20, it is under 50; the 20 to 49 report covers only
   customer service (s. 86.1(1)(b)); people who develop policies or provide services on your behalf **must** be trained
   (it said "may need to"); added the WCAG level, and the accommodation plan and return to work processes from 50
   (ss. 28, 29); added the hiring and emergency information duties that apply at every size (ss. 22 to 25, 27).
   The regulation is now a source.
2. **QC, nothing overstated.** Sections 1 to 11, both dates (s. 11), the 3 years (s. 4) and the definition (2024, c. 4,
   s. 33) match; no future duty is shown as in force. Fixed (EN): the right to be accompanied also covers a worker who
   makes a report (s. 8).
3. **News, accessibility report:** "The report confirms that you meet" replaced by "you say whether you meet"; the French
   name is now the portal's, « rapport de conformité sur l'accessibilité ».
4. **Side result:** 2024, c. 4, s. 18 gives the seven policy elements of LNT s. 81.19 as enacted; the Québec harassment
   template 2026.4 has all seven. The consolidated Act stays to be read when LégisQuébec answers.
**Open (low):** the live ontario.ca rules page and LégisQuébec (HTTP 403).

Writer's notes:

**1. ON, accessibility by size**
- Read: the ontario.ca page "Accessibility rules for businesses and non-profits" in our law watch copy of
  **2026-12-14** (the live page answers 403 to the reading tool), and the ministry's "Accessibility Compliance Reporting
  Portal User Guide" (February 2026, EN in full where cited, FR searched), opened 2026-12-19. A July 2023 ministry
  presentation (files.ontario.ca) gives the same thresholds; it is not cited because its filing steps are out of date.
- Under 20: policies (not necessarily written), training, service, information, employment; no report. 20: report every
  three years, December 31, 2026. 50: written policies, multi-year plan, written training record, websites: rules page.
- 1 question at 20 to 49, 6 at 50 or more, account, certification by a person with authority to bind, "No" accepted:
  portal guide, sections 2.1, 4.3, 4.4, 4.6 and 4.7.
- **Closed by the verdict above.** O. Reg. 191/11 was not read by the writer (e-Laws answers 403 here). The guide names the regulation but cites no
  section. Read the size thresholds (20 and 50) and the exemptions there, in the version in force.
- **Official sources disagree:** the French portal guide says in its section 4.3 that organizations of 1 to 19 "doivent
  soumettre un rapport", then in 4.7 that they "ne sont pas tenus" to. The English guide says "not required" in both, and so
  does the ministry's 2023 presentation. We follow "not required".
- The French follows the portal: « rapport de conformité sur l'accessibilité ». The 25-employee guide and
  the rule still say « en matière d'accessibilité »: the French editor may align them.
- Our suggestion, not a duty: a list of names and dates of training under 50 employees.

**2. QC, regulation on sexual violence (Order in Council 741-2026)**
- Read in full, section by section, FR and EN: Gazette officielle, Part 2, 2026-05-27 (88106 and 108144). Sections 1 to 11
  are covered. "No minimum number of workers", "no number of hours" and "does not say how to show it was given" are our
  reading of what the text leaves out.
- Definition of sexual violence, required content of the harassment policy, psychosocial risks in the program and the plan:
  2024, c. 4, ss. 18, 33, 35, 36 (annual statute EN, Gazette FR). **To confirm (low):** LégisQuébec answered 403, so the
  consolidated S-2.1 and N-1.1 were not reopened for this batch.
- CNESST page, read 2026-12-19 through a reading tool that returns quoted passages: "La CNESST développera des outils pour
  vous accompagner d'ici l'entrée en vigueur du règlement". No tool for the regulation seen. Read it again before
  May 2027.
- **Not stated:** fines (not looked up in an official text).
- Our suggestions, not duties: rereading the policy and the plan next to the regulation, keeping documents, names and dates.
- **Gap in our content, for the April 2027 update:** the Québec harassment template does not mention the right to be
  accompanied by a person of one's choosing (s. 8), and a policy posted or made available is not the written information
  sent to all workers (s. 3). Neither is required before 2027-05-27.

## 2026-12-18 quality round 10: read 2026-12-19, closed except C1 above (one new public PDF, no new legal statement)

- New public PDF on the Ontario home and pilot pages (QT18-07), first in the samples list as in Québec: the workplace
  harassment policy as adopted by the fictional "Sample Hardware Ltd." (src/Complice.Web/wwwroot/samples/on/
  harassment-policy-sample.pdf), printed by the browser from the app (scripts/make-samples.ps1). Its words are the
  Ontario template 2026.4 as it is today; nothing was written for it, and "Complice" does not appear in it (a test reads
  the PDF). The Ontario certificate and binder samples were made again in the same run, so the three files show the same
  business and dates. Same point to read as the #91 entry below: that it does not read as a model approved for a real
  business. Link text unchanged (`Sample_policy`, "The harassment policy as adopted (PDF)").
- New interface texts, none of them a legal statement: `SamePersonAsAbove` ("Same person as above" / « Même personne
  que ci-dessus », copies the complaints person into "Adopted by"; the owner still decides who adopts),
  `SignaturesRecentUnchecked` (the 24-hour rule of our own sending, moved above the list). `SendAllConfirmHint` lost its
  24-hour sentence; `PersonEmailedRecently` (FR) is now « lien envoyé par courriel le {0} ». User guide step
  `UgDashboardStep3` now says "See who has not signed" opens "Who has not signed".

## 2026-12-18 guide batch 6: legal check done (4 guides), closed except two items to confirm

Files: src/Complice.Core/Guides/Content/{quebec-record-of-employment, ontario-record-of-employment, quebec-pay-slip,
quebec-reprisals-prohibited-practices}.json. Read on **2026-12-18** by the legal checker (not a lawyer, no legal
opinion): LégisQuébec N-1.1 and its 7 regulations (r. 0.1 to r. 6), C-27 and C-11 (« à jour au 15 octobre 2026 »,
C-27 au 28 octobre 2026); EI Regulations SOR/96-332 in Justice Canada's laws-lois-xml (EN and FR, current-date
2026-11-29); ESA 2000 on e-Laws through its own API (EN and FR, version in force from 2026-12-10); the CNESST,
Québec.ca and ontario.ca pages cited. Nothing left from memory.

**To confirm (open, low):**
1. Justice Laws (laws-lois.justice.gc.ca) still answers 403 here: confirm EI Regulations ss. 14 and 19 there (the XML
   is Justice Canada's own publication, so a difference is unlikely).
2. canada.ca does not answer curl; Service Canada's ROE guide was read through WebFetch (first 100,000 characters,
   quoted passages). Its paper deadline says "within 5 calendar days of" the first day **or** the day the employer
   becomes aware; s. 19(3)(a) says 5 days after **the later of** the two. The guides follow the Regulations. No change
   unless a full read of the guide shows otherwise.

**Verdict per guide (closed):**
1. **QC record of employment: facts right, 3 fixed.** ROE duty s. 19(2), interruption s. 14(1)-(2) ("more than 40%"
   reduction = "below 60%"), electronic deadline s. 19(3.1)(a), work certificate LNT s. 84, RQAP page (updated
   2026-12-15): all match. Fixed: the answer's "paper ROE, within 5 days" now says from the later of the first day and
   the day you learn of it (s. 19(3)(a)); the English names the plan QPIP (its English name, as Service Canada writes
   it), keeping « RQAP » for the French form; the RQAP form case adds "because of the nature of their job", as Québec.ca
   says.
2. **ON record of employment: facts right, 2 fixed.** Same federal facts. **ESA s. 11(5) read** (EN and FR): wages due
   no later than the later of 7 days after employment ends and the day that would have been the next pay day. The step
   now cites s. 11(5) (new source, e-Laws) with the Act's "would have been the next pay day" (it said "next regular pay
   day"); that vacation, termination and severance pay are included stays attributed to the ontario.ca guide. Same
   paper deadline fix as item 1.
3. **QC pay slip: facts right, 2 fixed.** LNT ss. 42, 43, 46 (13 items), 47, 48, 49, 140 and the CNESST guide on s. 46
   (no format, remit not just make available, "where applicable", penal proceedings) match. **"No regulation under
   s. 46" confirmed:** none of the 7 regulations on LégisQuébec is made under s. 46 (enabling sections 29, 88, 89, 90,
   90.1, 91, 92.1, 92.7) and none mentions the pay slip; the note now cites that reading. Fixed: s. 43's one-month
   interval also covers some other workers (s. 1, para. 10), not only managers.
4. **QC reprisals: facts right, 4 fixed, wording made neutral.** LNT ss. 122, 122.1, 123, 123.1, 123.2, 123.3, 123.4,
   124 and Labour Code s. 17 match. **Charter of the French language s. 45 and s. 47 read:** the language ground is a
   Charter prohibition (not LNT s. 122), with its own 45-day complaint to the CNESST; the guide now says so and cites
   C-11. Fixed: s. 122(3) is a "seizure in the hands of a third person" (it said "seizure of wages"); jury and witness
   grounds now as in s. 122(18)-(19); s. 124 applies "unless another remedy, other than damages, is provided" (it said
   "can also complain", which read as cumulative). Wording: step 1 was an instruction ("check whether the person
   recently used a right"), now a description of what s. 122 can cover; "We suggest writing down the facts" now adds
   that whether a cause is good and sufficient is for the Tribunal to decide, so it does not read as a way around the
   presumption. No promise of compliance or protection left in the four guides.

**Law watch:** canada.ca and laws-lois.justice.gc.ca are still not watched hosts (tools/law-watch/build-sources.mjs),
so the two ROE guides' federal sources are not watched yet; ESA (statute/00e41) and LégisQuébec are.

## 2026-12-18 guide batch 5: legal check done (4 guides), closed except one item to watch

Files: src/Complice.Core/Guides/Content/{quebec-proof-staff-signed-policies, ontario-proof-staff-received-policies,
quebec-maternity-paternity-parental-leave, ontario-pregnancy-and-parental-leave}.json. Read on **2026-12-18** by the
legal checker: LégisQuébec LNT N-1.1 (answered this time, "à jour au 15 octobre 2026"), ESA and OHSA on e-Laws (EN and
FR, consolidations from 2026-01-01 and 2025-11-27, through the e-Laws API since the pages need JavaScript), the
ontario.ca ESA guide (2024-07-08), code of practice (2026-03-25) and "Understand the law" page, the CNESST and
Québec.ca pages cited. Nothing left from memory.

**To watch (open):** Ontario placement of a child leave (ESA s. 47.1, and s. 49(1) 61/62/63 weeks, 2024, c. 41,
Sched. 1) is still "not in force" on e-Laws; the guide says so with the date. When it is proclaimed, update the ON leave
guide (16 weeks, parental 62 weeks after it, s. 15(7) records).

**Closed, with what changed:**
1. LNT s. 81.19 was amended by **2024, c. 4, a. 18**: the CNESST interpretation-guide page (ends at 2018) is out of date.
   The current text keeps "adopter et rendre disponible" and now lists the policy contents, incl. complaint documents
   kept at least two years (para. 7). The guide now cites LégisQuébec instead of the old CNESST page, and attributes the
   2-year rule to s. 81.19.
2. OHSA: information and instruction on the harassment policy and program is **s. 32.0.8** (Act and code of practice
   Part IV); 32.0.7 is the investigation and yearly program review. The ontario.ca "Understand the law" page (3.6)
   misnumbers it. The guide cites 32.0.8: correct, no change.
3. Wording: "lets you show ... that the policy was known" implied proof of knowledge; now "it leaves a trace you can show
   if you are ever asked" / « c'est une trace que vous pourrez présenter si on vous la demande »; "a good practice we
   suggest" is now "a practice we suggest". "No signature is required" (QC descriptions) is now "The texts we read
   require no signature" / « Aucun texte lu n'exige de signature ». "Section 81.19 and the CNESST pages we read do not
   require a signature" is now true of what was read (the LSST itself was not read). ON "The texts we read do not require
   a signature": fine. No promise of protection or compliance left.
4. Placement of a child leave: correctly stated (passed in 2024, not in force on 2026-12-18). No change.
5. ESA s. 46(4)(b) says "legally qualified medical practitioner", defined in s. 46.1 (physician, midwife, RN with an
   extended certificate, a prescribed class); the official French is « médecin dûment qualifié ». « praticien de la
   santé » is a different ESA term (family medical leave, s. 49.1). EN and FR now use the statutory terms, with the ontario.ca
   guide's examples (médecin, sage-femme, infirmière praticienne ou infirmier praticien).
6. LNT s. 81.14: « est présumée avoir démissionné » (not « considérée comme démissionnaire », which is the CNESST page's
   paraphrase « peut considérer qu'il s'agit d'une démission »). Both languages now quote the Act with the article; the
   CNESST's "better to try to reach them" is kept and attributed.
7. Numbers: all checked against the Act and the pages. QC: 18 weeks (81.4), 16th week / 20 weeks after the week of the
   birth (81.5), 3 weeks' notice and certificate (81.6), 6th week and 8 days (81.8), 5 weeks and 78 weeks (81.2, 81.2.1),
   65 weeks and 85 weeks (81.10, 81.11), part-time return (81.13), split (81.14.1), insurance (81.15), reinstatement
   (81.15.1). Fixed: 78 and 85 weeks run from **the week** of the birth or of the placement, and 81.11 allows 104 weeks
   in cases set by regulation (now mentioned). ON: 13, 17, 61/63, 78 weeks, 2 and 4 weeks' notice, s. 15(7) 3 years,
   ss. 51-53: all match. Fixed: a birth parent on pregnancy leave **must** start parental leave when it ends unless the
   child is not yet in their care (s. 48(3)); it said "usually". Québec.ca RQAP pages (ROE, RQAP form, vacation during
   the maternity benefit period, top-ups without approval) match.

Tests: the QC source check now allows LégisQuébec; new pins on « présumée avoir démissionné (article 81.14) » and the
ESA terms.

## 2026-12-18 own policy replacing a template (quality rounds 7 and 8): read, closed

Legal checker (not a lawyer, no legal opinion). No legal statement and no source in these texts; read for "does it
confirm the owner's policy meets the law, or advise?". Changed and applied on branch legal-round8:

1. **Card line `PolicyCoveredByOwn`: CHANGED.** "Covered by your own policy “…”" / « Couverte par … » read as our status
   finding, and on the one-time purchase list (Billing) it shows alone, without the hint. Now "Replaced by your own
   policy “…”" / « Remplacé par votre propre politique « … » », the owner's own choice (same word as the form's "Does it
   replace one of our templates?").
2. **`PolicyCoveredByOwnHint`: CHANGED** to "You said your own policy replaces this template. We do not check its
   content." / « Vous avez indiqué que votre propre politique remplace ce modèle. Nous n'en vérifions pas le contenu. »
3. **Attest checkbox `OwnPolicyAttest`: CHANGED.** "The obligation is then marked done" hid who marks it. Now "I checked
   that my policy covers everything the rule asks for, and I mark the obligation as done." / « J'ai vérifié que ma
   politique couvre tout ce que la règle demande, et j'indique l'obligation comme faite. » (the owner's statement).
4. **Remove box `OwnPolicyRemoveIntro`: CHANGED** ("another of your policies covers it" was our judgment): "If you said
   it replaces one of our templates, that obligation shows as to do again, unless you adopted our template or said
   another of your policies replaces it." / « Si vous aviez indiqué qu'elle remplace l'un de nos modèles, cette
   obligation redevient à faire, sauf si vous avez adopté notre modèle ou indiqué qu'une autre de vos politiques le
   remplace. »
5. **User guide `UgPolicyNote5`: CHANGED** "its obligation is marked as done" to "... marked as done in your records,
   based on what you said" / « ... marquée comme faite dans vos dossiers, selon ce que vous avez indiqué ».
6. **Keep:** `PolicyUseOurTemplate`, `OwnPolicyObligationLabel`, `OwnPolicyObligationHint` ("compare it with what the
   rule asks for before you confirm" is a step of the tool, not advice on the owner's situation),
   `OwnPolicyAttestRequired`, `OwnPolicyNote`, `OwnPolicyRemovedNote` (neutral history notes).

## 2026-12-17 sample documents for a made-up business (#91): read 2026-12-19, closed except A1 above

- New public PDFs, linked from the home and pilot pages of each province's own site only: Québec (in French) the
  adopted harassment policy, one signature certificate and the proof binder of « Boulangerie Exemple inc. »; Ontario (in
  English) one signature certificate and the proof binder of "Sample Hardware Ltd.". Files: src/Complice.Web/wwwroot/samples/.
- Fictional: business names contain "Exemple"/"Sample", invented staff names, example.ca addresses, no real address or
  telephone number. Made by the real app (scripts/make-samples.ps1), so every word in them, including the certificate
  wording, is the app's own text of today; nothing was written for the samples. If a template or the certificate
  wording changes, rerun the script.
- Link texts (SamplesIntro, SamplesNote, Sample_*): "an example only, made with fictional names ... information and
  tools, not legal advice"; no compliance word. To read: that the sample policy and binder do not read as a model
  approved for any real business, and that the binder's own "not legal advice" notice shows in the PDFs.

## 2026-12-17 pre-pilot fixes A: read 2026-12-19, closed

- A person's title typed only in English now shows as « responsable » inside French policy text (e.g. « À titre de
  responsable de … »). Check it reads correctly in the harassment and prevention templates.
- Neutral French wording in proofs and pages: « Date d'adoption », « Signature enregistrée le … », « Adoption
  enregistrée. Affichez ce document là où le personnel peut le voir. »
- Renderer change (one period after a name ending with "."; one-line "- " answers as list items): older adoptions are
  shown with the new rules; before the pilots only test data is affected.

## 2026-12-17 QA wording items

Legal checker (not a lawyer, no legal opinion), from docs/qa/qa-report-prepilot-2026-12-17.md. Read today: CNESST « Aide
à la rédaction d'une politique de prévention et de prise en charge du harcèlement psychologique » (live page, no update
date, © 2021-2026). Re-used: the CNESST policy page (law-watch snapshot of 2026-12-14), the publishers' reuse terms in
docs/legal/government-models-2026-12-16.md (read 2026-12-16). **Not read:** LNT s. 81.19 on LégisQuébec (HTTP 403 again
today), the ESA and OHSA on e-Laws. Ranked, highest first. Developers apply the wording; published template versions
are pinned by hash (GovernmentModelTests), so template changes go in new versions (2026.4), not edits of 2026.3.

1. **Harassment templates, second designated person hint (QC, and the same text in ON): CHANGE.** "such as your
   accountant" / « par exemple votre comptable » picks a person for the owner. The CNESST says only: « L'employeur doit
   aussi désigner une ou plusieurs personnes responsables de recevoir et de prendre en charge les signalements ou les
   plaintes. Nous recommandons de désigner des personnes dont la crédibilité et l'indépendance sont établies à
   l'intérieur de l'entreprise [...]. Nous suggérons de choisir plus d'une personne si la taille de l'entreprise le
   permet. » and « L'employeur doit préciser [...] s'il a recours à des ressources internes ou externes pour réaliser les
   interventions, notamment pour diriger une enquête ou une médiation. » (aide page, read today). The policy page lists
   « le nom des personnes désignées pour recevoir et prendre en charge les plaintes ou les signalements » among what the
   policy must contain (snapshot 2026-12-14; LNT 81.19 itself not read). Nothing names an accountant or any outside
   person; "someone not under the first person's authority" is not in the CNESST text either.
   Where: field `alternate_name`, `hintEn`/`hintFr`, in a new version of
   src/Complice.Database/LawChanges/*-template-qc-harassment_policy-* and *-template-harassment_policy-* (ON).
   - QC FR « La personne qui reçoit les plaintes et les signalements si la première est visée. La CNESST recommande « de
     désigner des personnes dont la crédibilité et l'indépendance sont établies à l'intérieur de l'entreprise ». Le choix
     vous revient. »
   - QC EN "The person who receives complaints and reports if the first is involved. The CNESST recommends designating
     people whose credibility and independence are established within the business (our translation). The choice is
     yours."
   - ON EN "The person to report to if the first is the alleged harasser. The choice is yours." FR « La personne à qui
     s'adresser si la première est mise en cause. Le choix vous revient. » (No Ontario source read today: no statement.)
   - Note for the Director (product, not legal): the QC field is `required: true`; the CNESST says « une ou plusieurs
     personnes ». A one-person business may have no second person. Making it optional matches the source better.
2. **m-03, source note inside signed and posted policies: ACCEPTABLE to move it out; nothing must stay inside.**
   - Reuse terms: no licence has been granted and our templates do not reproduce a model's text (option b: structure
     only, our words; option c: no model). Ontario's "credit is given and Crown copyright is acknowledged" applies only to
     non-commercial reproduction without changes; the CNESST and CAI terms forbid reproduction without authorization and
     set no attribution duty for a text that only follows a structure. So no attribution is required inside the policy.
     If a licence is granted later (option a), its terms will say what must be printed in the document: read them then.
   - Keep inside the QC English bodies the line "Unofficial English translation for information. The French version
     is the one given to staff and is the reference text." It tells the reader which version governs; it is not a
     source note.
   - Remove from the body (all 2026.3 bodies and QC privacy 2026.2, EN and FR): the "Our text, written from..." /
     « Notre texte, rédigé à partir... » and "Based on the structure of the official model: ..." / « Texte fondé sur la
     structure du modèle officiel : ... » paragraphs.
   - Optional inside the body, at the end, laws only (an employer's policy normally cites the Act it answers; no
     "our", no date, no model): EN "Reference: Employment Standards Act, 2000, s. 21.1.2." FR « Référence : Loi de 2000
     sur les normes d'emploi, art. 21.1.2. » (same pattern with each template's statute; QC: LSST / P-39.1 art. 3.1 et
     3.2; QC harassment: LNT art. 81.18 à 81.20). Statutes may be cited freely.
   - Put the provenance on the owner's screen, in Pages/Shared/_TemplateNotice.cshtml (owner only, not printed, not on
     signing pages), as a new line after `TemplateNotice`, from a per-template value (b or c):
     - (b) EN "This template follows the structure of the official model: {model, linked}. You can also use that model
       directly." FR « Ce modèle suit la structure du modèle officiel : {modèle, en lien}. Vous pouvez aussi utiliser ce
       modèle directement. »
     - (c) EN "No government model existed when this template was written ({date}): it is written from the official
       sources below." FR « Aucun modèle gouvernemental n'existait à la rédaction de ce modèle ({date}) : il est rédigé à
       partir des sources officielles ci-dessous. » The date is the template version's date, so the sentence stays
       true; the "no model" claim must be rechecked when the CNESST publishes its prevention program form.
   - In the binder, in the notes for each adopted policy (not in the policy text), no "Complice", no "our": EN
     "Follows the structure of the official model: {model, URL}." / "Written from the official sources: {sources}."
     FR « Suit la structure du modèle officiel : {modèle, adresse}. » / « Rédigé à partir des sources officielles :
     {sources}. »
3. **m-10, accountant handover email: CHANGE.** « pour l'aider à respecter les règles du travail » / "to help it keep
   up with ... workplace rules" leans on compliance (the 2026-12-16 verdict already found "keep up with" can read as
   meeting the obligations). Where: SharedResource.resx / .fr.resx, `InviteEmailIntroOwner` and
   `InviteEmailIntroOwner__QC`. {0} = the practice name followed by the login email in parentheses, or the email alone
   when no practice name is known (developer: Pages/App/Team.cshtml.cs passes only the email today).
   - FR (both keys) « {0}, votre comptable, a créé {1} sur Complice, pour garder le fil de vos obligations RH.
     L'entreprise est prête pour vous. »
   - EN (both keys) "{0}, your accountant, set up {1} on Complice, to keep track of your HR obligations. It is ready
     for you to take over."
   - **Same lean, same fix:** `InviteEmailIntro` / `__QC` (manager invite): FR « {0} vous invite à suivre les
     obligations RH de {1} sur Complice. » EN "{0} invites you to keep track of {1}'s HR obligations on Complice."
     `AccDescription` / `__QC` (FR, last sentence): « Aidez vos entreprises clientes à garder le fil de leurs
     obligations RH. » EN (both keys, last sentence, now "Help your clients follow ... workplace rules."): "Help your
     client businesses keep track of their HR obligations."
4. **PP-15, Ontario new-hire email: CHANGE.** "Here is what the law asks us to give you when you start" / « Voici ce
   que la loi nous demande de vous remettre à votre arrivée » covers the whole email, including policies some
   businesses give by choice. Of its content, only the poster has a duty read in an official text: ESA s. 2(5), "Every
   employer shall provide each of his or her employees with a copy of the most recent poster", as quoted by the ESA
   Policy and Interpretation Manual read 2026-12-15 (the Act on e-Laws not read). Whether and when each policy must be
   given (ESA, OHSA) was not read and must not be stated. Use the Québec email's wording, which makes no legal
   statement (the poster paragraph `PackEmailPosterText` already says what the poster is). Where: `PackEmailIntro`.
   - EN "Welcome to {0}. Here is information for your first days and our policies to read and sign."
   - FR « Bienvenue chez {0}. Voici de l'information pour vos premiers jours et nos politiques à lire et à signer. »

**Applied (pre-pilot fixes C, developer, 2026-12-17).** Your wording, unchanged, in:
- Items 1 and 2: new template versions 2026.4 (published 2026-12-17) of all 9 templates, folders
  src/Complice.Database/LawChanges/2026-12-17-template-*-2026.4 (QC privacy went from 2026.2 to 2026.4, the same label
  as the others). Bodies: the "Our text…" / « Notre texte… » and "Based on the structure…" / « Texte fondé… » lines
  removed; the QC English line "Unofficial English translation…" kept. Earlier versions are unchanged (2026.3 and QC
  privacy 2026.2 now pinned by hash too). No other word of the policies changed.
- Reference line added only where the template's own source line already cited the section: ON disconnecting (ESA
  s. 21.1.2), ON monitoring (ESA s. 41.1.1), QC privacy (P-39.1 art. 3.1 et 3.2). Not added to QC harassment (sources
  cite LNT 81.19 only, not 81.18 à 81.20, and the LNT was not read), the QC prevention program and action plan (LSST
  cited with no section) and the three ON OHSA templates (their own source line named a model, not a section). To read.
- Owner's screen: Pages/Shared/_TemplateNotice.cshtml, a line after `TemplateNotice` from a per-template value
  (src/Complice.Core/Policies/TemplateProvenance.cs, the titles and links the 2026.3 bodies gave): (b) for the 4 model
  templates, (c) with the version's date and its sources linked for the 5 others. Not printed, not on signing pages.
- Binder: under each adopted template's "adopted by" line, « Suit la structure du modèle officiel : … » / « Rédigé à
  partir des sources officielles : … » (EN likewise), title and address, outside the policy text.
- Second person hint (QC and ON 2026.4, `alternate_name`): your wording. Director decision: QC `alternate_name` and
  `alternate_title` optional; when empty, the sentence naming that person and their Annexe 2 signature line are left
  out (template lines starting with "?? ", TemplateRenderer). ON stays required.
- Item 3: `InviteEmailIntroOwner`(/`__QC`) with "practice (email)" or the email alone (Team.cshtml.cs, accountant
  handover only); `InviteEmailIntro`(/`__QC`); `AccDescription`(/`__QC`). Item 4: `PackEmailIntro` EN and FR.
- To read: the (c) screen line says "No government model existed when this template was written (December 17, 2026)",
  the 2026.4 date; the model check itself was made 2026-12-16. Recheck when the CNESST publishes its prevention
  program form.

## 2026-12-17 pilot certificate (#107): read 2026-12-19, one grammar fix (A6 above)

New conditions added to docs/marketing/pilot-terms.md (EN and FR) the same day, from Clio's certificate text
(docs/marketing/pilot-certificate.md): the certificate cannot be given to another business, and a pilot that subscribes
before the end call gets the 3 months credited to its subscription. To read: the certificate's small print against the
terms, and that nothing in it promises compliance.

## 2026-12-17 home notice made calmer (Director decision, owner concern it scares customers away)

The home hero now shows HomeNotLawFirm: "Information and tools with their official sources, not legal advice. We do not
guarantee compliance." / « De l'information et des outils avec leurs sources officielles, et non des conseils juridiques.
Nous ne garantissons pas la conformité. » The full NotLawFirm notice (not a law firm, no lawyer review, no guarantee,
check with a lawyer) and the lawyer link stay in the footer of the same page (Disclaimer), on pricing before any
purchase, on every template and in the terms. To check: that the hero notice still meets the condition set for
slogan 1 (notice on the same screen) and that "with their official sources" is true of the tools and templates shown.

**Legal checker verdicts (2026-12-17; read in the code on main at b90af35). Ranked, highest risk first.**

1. **HomeNotLawFirm, "with their official sources": CHANGE.** Not exactly true. Guides: true (all 56 files under
   src/Complice.Core/Guides/Content list official URLs in `sources`). Quiz: true (it lists each rule's sources).
   Templates: our own text; `_TemplateNotice` links the sources of the rule the template answers, only when that rule
   has sources (not checked here that every rule has one). Signatures, reminders and the PDF binder: tools that make
   no legal statement and have no source. "Tools with their official sources" can also read as tools that come from,
   or are approved by, the government. Replace with:
   EN "Information that cites its official sources, and tools: not legal advice. We do not guarantee compliance."
   FR « De l'information qui cite ses sources officielles, et des outils : pas des conseils juridiques. Nous ne
   garantissons pas la conformité. »
2. **HomeQuizHint: CHANGE.** "you get the list of rules" / « la liste des règles » reads as the complete list of
   rules that apply; the button already says "may apply". EN "Free and without an account: a few questions, and you
   get the rules that may apply, with their official sources." FR « Gratuit et sans compte : quelques questions, et
   vous obtenez les règles qui peuvent s'appliquer, avec leurs sources officielles. »
3. **Slogan 1 condition (notice on the same screen): MET.** Pages/Index.cshtml line 39 shows HomeNotLawFirm inside
   the hero, under the buttons, the hint and the promise (the same place as before). The condition was there so
   "proof" is not read as proof of compliance: "We do not guarantee compliance" / « Nous ne garantissons pas la
   conformité » answers exactly that. On a phone the hero is longer than one screen: "same screen" means the hero
   block, not the first view. Rule for later edits: HomeNotLawFirm keeps both sentences and stays inside the hero.
4. **Where the full notice is, verified in the code:**
   - Footer of every page using the layout (the home page included, Pages/_ViewStart.cshtml): `@T["Disclaimer"]`
     plus `_LawyerLink`, Pages/Shared/_Layout.cshtml line 199 (Disclaimer = "Information and tools, not legal advice"
     + the full NotLawFirm text).
   - Pricing: `@T["NotLawFirm"]` plus `_LawyerLink`, Pages/Pricing.cshtml line 47. **Correction to the note above:** it
     sits after the two plan cards, before the "start" button and the one-time purchase line, not before the plans.
     That is enough (it comes before any button); every purchase also needs the box of Pages/Shared/_PurchaseTerms.cshtml
     ("not legal advice, does not guarantee that my business complies"), used in App/Billing (subscribe, once),
     App/Policies and App/Clients.
   - Templates: Pages/Shared/_TemplateNotice.cshtml (TemplateNotice "Model to review and adapt [...] no guarantee of
     compliance" + the rule's sources), in App/Policy, App/PolicyDocument, App/PolicyUpdate. It does not carry the
     "not a law firm / not reviewed by a lawyer / check with a lawyer" sentence or the lawyer link; the footer of the
     same pages does. OK.
   - Terms: Pages/Legal/_TermsEn.cshtml lines 9, 15 (not a law firm, not reviewed by a lawyer), 21, 22, 25, 9.1; same in
     _TermsFr; Pages/Legal/_DisclaimerEn.cshtml lines 5, 8-10.
5. **HomeJobCheck (Ontario only): LOW, change if cheap.** "check your job posting against Ontario's 2026 rules" can
   read as a compliance check. EN "New: compare your job posting with Ontario's 2026 rules, free." FR « Nouveau :
   comparez gratuitement votre offre d'emploi aux règles ontariennes de 2026. »
6. **HomePromise: OK**, already checked (#72): an update promise, no compliance promise; the terms (9.1) say content may
   not be up to date. Editorial only: its last sentence now repeats HomeNotLawFirm just below; it can go.
7. **HomeHeadline, HomeLead, HomeGetSign, HomeGetPack, HomeGetDates, HomeOffer, QuizTitle: OK as is** (same verdicts
   as section A below; QuizTitle is the reader's question, the button answers "may apply").

**Revenu Québec attestation guide (content writer, 2026-12-16/17): CLOSED, with one small fix.**
- revenuquebec.ca again refused automated reading on 2026-12-17 (HTTP 403, French and English). Checked against the
  owner's browser copy of 2026-12-16 (docs/private/revenu-quebec/attestation-page-fr-2026-12-16.txt) and the search
  engine's index of the same pages.
- **French address confirmed:** a search engine lists https://www.revenuquebec.ca/fr/entreprises/mesures-particulieres/attestation-de-revenu-quebec/
  under the title « Attestation de Revenu Québec ». **English page exists:**
  https://www.revenuquebec.ca/en/businesses/sector-specific-measures/attestation-de-revenu-quebec/ (indexed, not read).
  Link it from the English guide and the English subcontractor page once someone copies its text in a browser, and
  then replace "our translation" by Revenu Québec's own English wording.
- **Quotes match** the owner's copy word for word: « requise pour certains contrats dans certains secteurs
  d'activité, comme le secteur de la construction et celui de l'entretien d'édifices publics »; most public contracts
  and the AMP authorization; placement and recruitment agencies (valid attestation when applying for the CNESST permit
  and at all times); Mon dossier, filed immediately, print or PDF; a business that cannot register can still request
  it; the hyperlink « afin de faciliter sa vérification ».
- **Fix (small):** the page says « les déclarations **et les rapports** exigés »; the guide says only "returns" /
  « déclarations ». FR answer: « a produit les déclarations et les rapports exigés en vertu des lois fiscales
  québécoises »; EN: "has filed the returns and reports required by Québec tax laws".
- **Note, not a blocker:** Revenu Québec has a separate "Mandatory Verification" page (some clients are legally
  required to verify an attestation; not read). Step 4 "check it with the link inside it" stays a suggestion; do not
  say who must verify until that page is read. The note "the page does not give a validity period" is true of this
  page; other Revenu Québec pages (building service contracts) speak of an attestation "while it remains valid": keep
  no expiry prefilled.

## 2026-12-17 legal checks

Legal checker (not a lawyer, no legal opinion). Sources read on 2026-12-16; nothing below comes from memory unless
marked "not verified".

### A. "Proof" positioning wording (docs/marketing/positioning-proof-2026-12-16.md): verdict per line

Ranked by risk, highest first. No official text is needed for these lines: none makes a legal statement once the
fixes below are in. Risk looked for: "proof" read as proof of compliance or legal validity, a promise of compliance,
a claim about competitors.

1. **"Why a monthly price?" block, first paragraph: CHANGE.** « faire signer chaque personne [...] refaire signer quand
   un texte change » / "getting each person to sign [...] getting a new signature when a text changes" presents the
   signature as a duty the employer has. The positioning file itself says the law asks that the policy be available
   and known, and the signature is our tool (section 5). Replace with:
   FR « **Un document acheté une fois** vous donne le texte. La suite vous revient : le faire connaître à chaque
   personne et en garder la trace, recommencer à chaque embauche, le faire connaître de nouveau quand il change,
   surveiller les dates de renouvellement. »
   EN "**A document bought once** gives you the text. The rest is up to you: making it known to each person and
   keeping a record, starting over with every hire, doing it again when a text changes, watching renewal dates."
2. **Same block, last sentence: CHANGE per province.** « les modèles gratuits de la CNESST » is right only on the
   Québec site; the Ontario French page must not name the CNESST (one domain per province). Ontario FR: « les modèles
   gratuits du gouvernement de l'Ontario »; EN Ontario: "the free Ontario government templates"; EN Québec: "the free
   CNESST templates". **Not verified:** that a free Ontario government template exists for the policies we sell
   (OHSA workplace violence and harassment policy, for example). Until someone reads it on ontario.ca, the Ontario
   sentence ends at "may suit you better" after "one policy for {0}".
3. **Slogan 3 in ads: CHANGE; on the pricing page: OK as is.** « Les modèles, c'est le début. La preuve, c'est tous
   les mois. » is fine next to the block and the NotLawFirm notice. An ad stands alone, and a bare "la preuve" /
   "the proof" there can be read as proof of compliance. For ads: FR « Les modèles, c'est le début. Le suivi, c'est
   tous les mois. » EN "The templates are the start. The follow-up is every month."
4. **Slogan 2 (page title, search description, subtitle): FR OK as is; EN CHANGE.** « Gardez le fil » means keeping
   track. "Keep up with your HR obligations" can also mean meeting them (as in "keep up with payments"), which reads as
   a promise. EN: "**Keep track of your HR obligations, even without an HR department**". Same change in the subtitle's
   last sentence: "Keep track of your HR obligations."
5. **Hero subtitle, "then everything that comes after": CHANGE.** « puis tout ce qui suit » / "then everything that
   comes after" claims completeness (every obligation that follows). FR « puis le suivi, mois après mois »; EN "then the
   follow-up, month after month".
6. **Slogan 1, hero title: OK as is**, « La preuve qui avance avec votre équipe » / "The proof that keeps up with your
   team". It names no result and no law; the benefits under it say what the proof is (signatures, packs, dates, a
   binder). Two conditions: the NotLawFirm notice stays on the same screen (it does, under the button), and "preuve" /
   "proof" is never followed by "de conformité" / "of compliance", "légale" / "legal" or "valide" / "valid" anywhere
   (pages, ads, videos, YouTube).
7. **Benefit 1 (signing by link): OK as is.** It describes the tool; it does not say the law requires a signature.
8. **Benefit 2 (welcome pack): OK as is.** "with the due date" is the date the business tracks in the app. If a page
   adds the Québec "health and safety information before the first day" (section 1 of the file), that sentence needs
   its official source next to it.
9. **Benefit 3: OK as is, in the corrected form of the Director decisions** (same in both provinces): « les documents
   de vos sous-traitants qui ont une date d'expiration vous sont rappelés avant d'expirer » / "subcontractor documents
   with an expiry date are reminded before they expire". It says "documents" and an expiry the owner typed, not
   that the document is valid; it matches the "Not expired" status (not "Valid") of 2026-12-16. Do not use the older
   Québec and Ontario variants of section 3. « un seul cahier de preuves PDF » / "one PDF proof binder": OK.
10. **Block, second and third paragraphs: OK as is.** « fait ce travail avec vous » / "does that work with you" keeps
    the employer in charge (better than "for you"). No competitor is named and no rival price given: the comparison
    is between kinds of tools and our own options.
11. **Not for public use: the one-sentence positioning** « Les modèles, d'autres vous les donnent une fois » / "Others
    give you the templates once" is a claim about what competitors do. Keep it internal; the public lines above say
    "a document bought once" instead.

**Applied (developer, roadmap #111, 2026-12-16): to check on the live pages.** Home and pricing, both sites and
languages, with every correction above (1, 2 with the Ontario sentence ending after "one policy for {0}", 4, 5, 9; no
point 11 sentence). Page title « Complice Québec : gardez le fil de vos obligations RH, même sans service RH » (and
Ontario, and EN "keep track of"); search description "Keep track of your HR obligations, even without an HR department:
Québec workplace rules that may apply, your policies, signatures. Not legal advice." / « [...] : règles du Québec qui
peuvent s'appliquer, politiques, signatures. Aucun conseil juridique. » (160-character limit: "Information and tools"
shortened to "Not legal advice" / « Aucun conseil juridique » there only). Benefit 3 reads "Training certificates to renew
and subcontractor documents with an expiry date are reminded before they expire, and it all goes into one PDF proof
binder." The pricing meta description and slogan 3 in ads are unchanged (no ad text in the app). A unit test now fails
if any text says "preuve de conformité", "preuve légale/valide", "proof of compliance" or "legal/valid proof".
**Check:** the shortened notice in the search descriptions; NotLawFirm on the same screen as the hero (under the button).

### B. Loi 27 and businesses under 20 workers: what the official text says

**Verified** (read on 2026-12-16):
- LSST, chapter S-2.1, LégisQuébec, consolidated text "À jour au 15 octobre 2026":
  https://www.legisquebec.gouv.qc.ca/fr/document/lc/S-2.1
- Règlement sur les mécanismes de prévention et de participation en établissement, S-2.1, r. 8.3 (D. 1155-2025),
  "À jour au 1er août 2026": https://www.legisquebec.gouv.qc.ca/fr/document/rc/S-2.1,%20r.%208.3
- CNESST, "Plan d'action":
  https://www.cnesst.gouv.qc.ca/fr/prevention-securite/organiser-prevention/mesures-specifiques-etablissements/appliquer-mecanismes-prevention-participation/mecanismes-prevention/faire-plan-action/plan-action
- CNESST publication "Établissements de 19 travailleurs ou moins" (dated 2026-10-01; description page read, PDF not
  readable by our tools): https://www.cnesst.gouv.qc.ca/fr/organisation/documentation/formulaires-publications/etablissements-19-travailleurs-moins

The articles below carry the history note "2021, c. 27" (the Loi modernisant le régime de santé et de sécurité du
travail), read in the consolidated LSST, not in the annual act.

1. **Prevention program: 20 or more.** LSST art. 58, al. 1: « L'employeur doit élaborer et mettre en application un
   programme de prévention propre à chaque établissement groupant au moins 20 travailleurs au cours de l'année. »
   Al. 3: « Si un établissement groupe moins de 20 travailleurs, l'employeur doit élaborer et mettre en application un
   programme de prévention dans les cas et selon les conditions prévus par règlement. » Al. 4: the Commission « peut
   exiger [...] un programme de prévention [...] sans égard au nombre de travailleurs ». Al. 5: workers « dont les
   services sont loués ou prêtés à l'employeur » are counted.
2. **Action plan: under 20.** Art. 61.1: « Lorsqu'aucun programme de prévention ne doit être élaboré ou mis en
   application pour un établissement, l'employeur doit élaborer et mettre en application un plan d'action propre à cet
   établissement. » CNESST: « Les employeurs des établissements groupant 19 travailleuses et travailleurs ou moins
   doivent élaborer un plan d'action, l'appliquer sans délai et le mettre à jour annuellement. »
   Regulation r. 8.3, art. 4: one year from becoming subject to the obligation (« un délai d'un an »), with exceptions
   in al. 2 and 3; art. 5: « L'employeur doit mettre à jour annuellement son programme de prévention ou son plan
   d'action. » Art. 6: the hierarchy of prevention measures (elimination first, PPE last).
   **Not reconciled:** CNESST says « sans délai »; r. 8.3 art. 4 gives one year from becoming subject. A guide quotes
   both with their sources, or only the regulation, and does not pick one.
3. **Psychosocial risks are in the action plan.** Art. 61.2, al. 2, 1°: the plan must include « l'identification des
   risques pouvant affecter la santé des travailleurs de l'établissement, dont les risques chimiques, biologiques,
   physiques, ergonomiques et psychosociaux liés au travail [...] »; al. 3: « les risques psychosociaux comprennent les
   risques liés à la violence à caractère sexuel »; al. 2, 6°: the plan includes « la politique de prévention et de prise
   en charge des situations de harcèlement psychologique visée à l'article 81.19 de la Loi sur les normes du travail ».
   **Difference to state exactly:** the action plan asks for *identification* of risks (61.2, 1°); the prevention
   program asks for « l'identification et l'analyse » (59, 1°). The plan also needs the measures and priorities to
   eliminate or control them, with timelines (61.2, 2°), and « la formation et l'information » (61.2, 5°).
4. **Exceptions where under 20 needs a program instead.** CNESST "Plan d'action" lists three: an employer included in
   a multi-establishment grouping (art. 58.1), one with a contractual obligation to its mutuelle de prévention, one
   that had a direct obligation from the CNESST (art. 58, al. 4). Regulation r. 8.3 (read in full) sets **no** "cas"
   under art. 58, al. 3 or art. 88. **Not verified:** that no other regulation does.
5. **Committee: 20 or more.** Art. 68, al. 1: « Un comité de santé et de sécurité doit être formé au sein d'un
   établissement groupant au moins 20 travailleurs au cours de l'année. » Art. 69: one « peut être formé » elsewhere
   (optional). The Commission may require one regardless of size (art. 68, al. 3).
6. **Representative vs liaison officer.** Art. 88: under 20, a représentant en santé et en sécurité is designated only
   « dans les cas et selon les conditions prévus par règlement » (none found in r. 8.3, see 4); art. 88.1: the
   Commission may require one. Art. 97.1: « Lorsqu'aucun représentant en santé et en sécurité ne doit être désigné pour
   un établissement, les associations accréditées qui représentent les travailleurs et les travailleurs non représentés
   par une association accréditée désignent un agent de liaison en santé et en sécurité [...] » (the **workers**
   designate, not the employer). Art. 97.2: role « de coopérer avec l'employeur afin de faciliter la communication des
   informations en matière de santé et de sécurité ». Art. 97.3: collaborates on the program or action plan by written
   recommendations, may recommend on risk identification; « L'employeur est tenu de répondre à une recommandation dans
   un délai de 30 jours »; if not, a complaint to the Commission. Art. 97.4: protection against reprisals (art. 97
   applies) and « peut s'absenter de son travail le temps nécessaire ». Art. 97.5: training « dans l'année suivant sa
   désignation », content and length set by the Commission.
7. **Counting.** Art. 58 and 68 say « au cours de l'année » and count loaned or leased workers; art. 58 al. 2 and 68
   al. 2 keep the program and committee until 31 December of the following year when the number falls below 20.
   Art. 101 (asked about) is on sector associations, not on small establishments.

**Not verified:** the exact in-force date of r. 8.3 and of the end of the interim regime (its transitional articles
37-39 refer to 30 September 2025 and 1 October 2025); the CNESST PDF guide's content; the English version of these
articles; whether a CNESST tool or template for the action plan exists (to link in the guide).

**Decision input for the free guide « Risques psychosociaux : ce que la loi 27 demande à l'employeur »:** the
threshold is confirmed. Under 20 workers: an action plan (61.1) that identifies psychosocial risks, including sexual
violence (61.2), with measures, timelines and the harassment policy; no mandatory committee (68); a liaison officer
designated by the workers (97.1) unless a representative is required. The guide can be written if every sentence
quotes these articles, says "establishment" (not "business": the count is per établissement), notes the exceptions
in point 4, and does not tell a reader which regime applies to them. Wording to avoid: « obligatoire pour toutes les
PME », « évaluer » or « analyser » the risks for under 20 (the text says « identification »), « l'employeur nomme
l'agent de liaison ».

**Content writer, Québec guides (2026-12-16, acquisition plan 4.1b): to check before they ship.** Québec site only.
- **New guide « Attestation de Revenu Québec : qui doit la demander » / "Revenu Québec attestation: who needs it"**
  (src/Complice.Core/Guides/Content/quebec-revenu-quebec-attestation.json). Sources, each with what came from it:
  - Revenu Québec, « Attestation de Revenu Québec », https://www.revenuquebec.ca/fr/entreprises/mesures-particulieres/attestation-de-revenu-quebec/ :
    **HTTP 403 to automated reading again on 2026-12-16; checked only against the owner's browser copy of the same
    day** (docs/private/revenu-quebec/, not in git). From it: (1) what it confirms, at the date of the request (returns
    filed under Québec tax laws; no overdue account, or a payment agreement respected, or collection legally
    suspended, all three in the guide); (2) quoted:
    « requise pour certains contrats dans certains secteurs d'activité, comme le secteur de la construction et celui
    de l'entretien d'édifices publics »; (3) most public contracts, and an AMP authorization to sign public contracts or
    subcontracts; (4) personnel placement agencies and temporary foreign worker recruitment agencies: valid attestation
    when applying for the CNESST permit and at all times for it to stay in force; (5) requested in Mon dossier pour les
    entreprises, filed there immediately when the conditions are met, printable or PDF; (6) a business that cannot
    register for Mon dossier can still request it; (7) « Un hyperlien est inclus dans l'attestation [...] afin de
    faciliter sa vérification » (the guide's "how a client checks it").
  - Québec.ca, « Attestation de Revenu Québec » (gestion contractuelle),
    https://www.quebec.ca/gouvernement/faire-affaire-gouvernement/gestion-contrats-gouvernementaux/gestion-contractuelle/autres-exigences/attestation-revenu-quebec :
    **read 2026-12-16**. From it: required by public bodies for supply, service and construction contracts of
    25 000 $ or more; required to ask the AMP for an authorization to contract.
  - **Not stated, on purpose:** no validity period (neither page gives one; the guide says so and sends the reader to
    the attestation and Revenu Québec); no $25,000 private construction threshold (the construction-contracts page is
    not read; the existing subcontractor guide's note still states it, see item 4 of the pass below); no English
    Revenu Québec page (both languages link the French page, marked "in French").
  - **Our words, to check they read as information:** EN quote is our translation, said so; step 5 "Keep a copy with the
    contract" is a record-keeping suggestion, not a legal duty; the description says "en règle sur le plan fiscal" /
    "up to date with its Québec tax filings" as a summary of the two conditions; the note that it is not the CNESST
    attestation de conformité (premiums) repeats the existing subcontractor guide. The guide now also answers a "yes" to
    the subcontractors quiz question, next to the subcontractor guide.
  - **Product statement:** Complice emails a reminder 14 days before the expiry date the owner enters
    (SubcontractorDocuments.ReminderDays); no expiry is prefilled for this document.
- **Harassment policy guide (title and first lines, 2026-12-16):** "Oui, elle est obligatoire" (same fact as before);
  new: "la CNESST offre un modèle de politique à adapter", from the CNESST page « Politique de prévention et de prise
  en charge du harcèlement psychologique » (**read 2026-12-16**: « vous pouvez utiliser le Modèle de politique de
  prévention et de prise en charge du harcèlement psychologique »), linked as a new source:
  https://www.cnesst.gouv.qc.ca/fr/organisation/documentation/formulaires-publications/modele-politique-en-matiere-harcelement .
  The next step now says "See the template" (the rule page lists Complice's template).
- **Prevention guide (title and first lines, 2026-12-16):** "Depuis le 1er octobre 2025, l'un des deux est
  obligatoire" restates the guide's existing "who" line; thresholds re-read on the CNESST mechanisms page 2026-12-16
  (« 19 travailleurs ou moins » / « 20 travailleurs ou plus »; that page adds the program also applies to members of a
  prevention mutual, not in the guide). **No CNESST model** for the action plan or the program was found on that page
  or by search: the guide says the steps give "an example of content" and Complice includes a template; it does not say
  the CNESST offers one. Next step now leads to the action plan rule page (its template).
- **Subcontractor guide:** one sentence added to the Revenu Québec note, pointing to the new guide; no new fact.

**Quality loop round 3, UI reviewer (2026-12-16): wording to check; no new legal fact, nothing from memory.**
- The pilot page now repeats the thank-you certificate of docs/marketing/pilot-terms.md (#107) in its words: "Thank-you
  certificate: after our end-of-pilot call, 3 more months free, every paid feature included, starting when the 4 weeks
  end. No card, no commitment; it cannot be exchanged for money." / « Certificat de remerciement : après notre appel de
  fin de projet pilote, 3 mois de plus gratuits [...]; il ne peut pas être échangé contre de l'argent. » **Check:** it
  matches the terms (same promise, same limits).
- Owner rule 2026-12-16 (no "Complice" in what the business adopts, prints or gives): the notice printed under each
  adopted template now reads "Template provided for information. [...] It is not legal advice." (was "provided by
  Complice"); own policies "Written by your business. Its content was not reviewed."; the complaint form footer
  "{business} · Information, not legal advice."; the binder footer "Prepared from what the business recorded. General
  information, not legal advice." The no-guarantee and not-legal-advice meaning is unchanged. **Check:** each still
  says it is information, not advice, with no guarantee where it said so before.

**HR-extension positioning (Clio, 2026-12-16, Director decision of the same day): wording to check.** Home and pricing
pages, both sites and languages; no new legal fact (docs/marketing/positioning-hr-extension-2026-12-16.md). New headline
"Keep up with your HR obligations, even without an HR department" / Â« Gardez le fil de vos obligations RH, mÃªme sans
service RH Â», and "Like an extension of your HR" on the pricing page. New notice `NotLawFirm` on the home page and next
to the plans, and the footer `Disclaimer` now adds it after "Information and tools, not legal advice.": "Complice is not
a law firm and its templates are not reviewed by a lawyer. No guarantee of compliance: for your situation, check with a
lawyer." / Â« Complice n'est pas un cabinet d'avocats et ses modÃ¨les ne sont pas rÃ©visÃ©s par une avocate ou un avocat.
Aucune garantie de conformitÃ© : pour votre situation, vÃ©rifiez auprÃ¨s d'une avocate ou d'un avocat. Â» The table row
"No guarantee of compliance" below still quotes the old footer words. **Check:** (1) "keep up with your HR obligations"
and "extension of your HR" read as tools, not as taking over the employer's duties or as an HR advice service; (2) the
notice is true as worded (no lawyer has reviewed the templates; government models are adapted, not reviewed). Sources:
none needed (no legal statement added); the terms Â§2 and Â§9.1 already say the same.
**Terms accepted before use, "document management tool" wording (developer, 2026-12-16, Director decisions of the
same day): to check.** Nothing below comes from a legal source; no official text was read for it.
- **New acceptance page** (`/account/acceptterms`): every person who signs in (owner, manager, accountant, operator)
  accepts once per version of the terms, before any app page; a new owner right after the first sign-in, before setting
  up the business (the trial starts at set-up). Employees and subcontractors use links and are never asked. Four points,
  then a required box linked to the terms (QuÃ©bec site in English: French first, as before a purchase):
  EN "Complice is a document management tool for HR: policies, contracts, signatures and proof." / "Complice is not a
  law firm, gives no legal advice, and its templates are not reviewed by a lawyer." / "No guarantee of compliance: you
  choose, adapt and check your documents, with a lawyer if needed." / "You remain responsible for your obligations as
  an employer." / box "I accept the terms of use".
  FR Â« Complice est un outil de gestion documentaire en ressources humaines : politiques, contrats, signatures et
  preuves. Â» / Â« Complice n'est pas un cabinet juridique, ne donne aucun conseil juridique, et ses modÃ¨les ne sont pas
  rÃ©visÃ©s par une avocate ou un avocat. Â» / Â« Aucune garantie de conformitÃ© : vous choisissez, adaptez et vÃ©rifiez vos
  documents, avec une avocate ou un avocat au besoin. Â» / Â« Vous demeurez responsable de vos obligations
  d'employeur. Â» / case Â« J'accepte les conditions d'utilisation Â».
- **Terms changed:** "In short" and Â§1 "Who we are" now call Complice a document management tool for human resources
  (prepare, keep and send policies and contracts, collect signatures, keep the proof), "not a law firm, and its templates
  are not reviewed by a lawyer"; Â§3 "Your account" says the terms are accepted by ticking a box before first use and at
  each change, recorded with the date, version and language. The no-guarantee clauses (Â§2, Â§9) are unchanged.
- **Recorded** (auth.TermsAcceptance): user, the business they had then (none for a new owner), terms version (the date
  `LegalInfo.Updated`, still 2026-12-16: the change is the same day, so acceptances of the purchase box earlier today
  carry the same version as the new text), language, province site, UTC time. **No IP address**: the privacy policy
  says IP addresses are used in memory only (signatures excepted), and the purchase acceptance keeps none either.
- **Check:** (1) whether a click-through acceptance with these four points binds the business (QuÃ©bec: contract of
  adhesion, C.c.Q. art. 1379, 1435-1437 on external and illegible clauses; not read); (2) whether "not reviewed by a
  lawyer" and "document management tool" sit well with the no-guarantee clause and the disclaimer; (3) whether storing
  the IP would be worth a privacy policy change; (4) the trial emails now carry "Stop reminder emails" (the same
  preference as the weekly reminder): whether that settles the CASL question below for the trial series.
- **Subcontractor documents:** the status of a document still in force is now "Not expired" / Â« Non expirÃ© Â» (was
  "Valid" / Â« Valide Â»): we record the expiry date, we do not check with the issuer (WSIB, CNESST).

**Identity and trust pages (developer, 2026-12-16, Director decisions of the same day): to check.** The legal pages no
**Market scan 2026-12-16 (docs/research/market-scan-quebec-2026-12-16.md, section 7): to check before any marketing uses it.**
- **Loi 27 threshold:** sources disagree on which businesses (under or over 20 workers) must assess psychosocial risks and
  in which document (action plan or prevention program). Read the law and the CNESST pages before any guide or page says it.
- **Comparisons:** no page names a competitor or states its price without a dated source; prefer comparing kinds of
  offer (one-time documents vs proof that stays current) to naming anyone.

**Revenu Québec attestation as a subcontractor document (Director, 2026-12-16): to check before round 3 ships it.**
- **Source read:** Revenu Québec, « Attestation de Revenu Québec » (Entreprises > Mesures particulières), text copied from the
  page by the owner on 2026-12-16 because the site refuses automated reading (kept in docs/private/revenu-quebec/).
  Address inferred from the breadcrumb, to confirm: https://www.revenuquebec.ca/fr/entreprises/mesures-particulieres/attestation-de-revenu-quebec/
- **What the page says, used as is:** the attestation confirms, at the date of the request, that the filings required by
  Québec tax laws are made and there is no unpaid account (or a payment agreement is respected); it is requested in
  Mon dossier pour les entreprises and can be downloaded as a PDF; « Un hyperlien est inclus dans l'attestation [...] afin
  de faciliter sa vérification »; it « est requise pour certains contrats dans certains secteurs d'activité, comme le
  secteur de la construction et celui de l'entretien d'édifices publics », and for most public contracts.
- **Planned wording in the app:** only that sentence, quoted with the link; the owner chooses whether to ask a
  subcontractor for it. No amount threshold, no statement that a given contract needs it (the page does not say which
  contracts; the construction details page was not read). The app records the date and the file; it does not check
  validity: it tells the owner to use the link inside the attestation.
- **Check:** (1) the exact address and the English page; (2) whether the attestation has a validity period the app
  should show (not on this page; from memory it is short, so we record no expiry unless the owner types one); (3) the
  wording of the planned sentence in both languages.
- **Shipped (developer, round 3, roadmap #104; branch of 2026-12-16): to check.** Subcontractors page, under « Ajouter
  un autre document » / "Add another document", documents the owner chooses to keep; none is said to be required, each
  shows for a subcontractor only once one is on file, the expiry date is optional, typed by the owner, never suggested.
  - **Revenu Québec attestation (Québec site only).** FR: « Selon la page de Revenu Québec : « L'attestation de Revenu
    Québec est requise pour certains contrats dans certains secteurs d'activité, comme le secteur de la construction et
    celui de l'entretien d'édifices publics. » Vérifiez-la avec l'hyperlien inclus dans l'attestation. » Link text
    « Revenu Québec : Attestation de Revenu Québec ». EN (our translation, said so): "Translation of Revenu Québec's
    page (in French): “The Revenu Québec attestation is required for certain contracts in certain sectors of activity,
    such as the construction sector and that of the maintenance of public buildings.” Check it with the link inside the
    attestation." Link text "Revenu Québec: Attestation de Revenu Québec (in French)".
  - **English page not confirmed:** revenuquebec.ca refuses automated reading, so both languages link the French page
    above (address still inferred from the breadcrumb). Legal checker: confirm the French address and, if an English
    page exists, give its address to link it from the English site.
  - **Both provinces, no legal statement:** "Certificate of liability insurance" / « Certificat d'assurance
    responsabilité » ("A certificate from the subcontractor's insurer, if you choose to ask for one."); "Licence or
    permit" / « Licence ou permis », example "an RBQ licence" / « une licence de la RBQ » (Québec) and "a trade or
    municipal licence" / « une licence de métier ou un permis municipal » (Ontario); "Other document" / « Autre
    document », named by the owner. Intro of the form: "Keep other documents you choose to ask this subcontractor for.
    Complice does not say which ones your contract requires." Expiry hint: "The expiry date is optional: Complice
    suggests none. Type the one shown on the document to follow it and get the reminder email."
  - **Check:** (1) the French address and any English page; (2) the English translation of the sentence; (3) that
    "licence de la RBQ" as an example reads as an example only, not as a statement that a subcontractor needs one.

## Legal checker pass on the 2026-12-16 items (2026-12-16, afternoon)

Not legal advice: what the official pages say, and what the code does. **Reading conditions today:** LÃ©gisQuÃ©bec,
Justice Laws (laws-lois.justice.gc.ca), ontario.ca (pages and e-Laws, EN and FR), crtc.gc.ca (EN and FR) and
revenuquebec.ca (EN and FR) all answered HTTP 403 to automated reading; cnesst.gouv.qc.ca and wsib.ca were readable.
Statements resting on the refused sites are marked "not read".

**Verified and closed today**

- **Help page, QuÃ©bec site, CNESST links.** Verified 2026-12-16: https://www.cnesst.gouv.qc.ca/fr/conditions-travail
  (Â« Conditions de travail Â», index of labour standards: leave, wages, schedule, end of employment, categories of
  workers; Â« Les contenus de ce site sont informatifs et ont pour objectif d'aider Ã  la comprÃ©hension Â», the law
  prevailing) and https://www.cnesst.gouv.qc.ca/en/working-conditions ("The site's content is informative and has no
  legal value"). _HelpEn/_HelpFr link exactly these on the QuÃ©bec site; the Ontario site keeps the ESA guide (EN) and
  the Act (FR). Closed.
- **QuÃ©bec notice of termination sentence** ("Apart from the notice or the indemnity in lieu of notice, QuÃ©bec labour
  standards provide no separate severance pay", quebec-notice-of-termination.json). Verified 2026-12-16 on the
  CNESST interpretation guide, s. 83
  (https://www.cnesst.gouv.qc.ca/en/node/1147646/interpretation-guide/act-respecting-labour-standards/chapter-iv-larbour-standards-section-391-97/division-vi-notice-termination-employment-or/section-83):
  s. 83 "An employer who does not give the notice prescribed by section 82, or who gives insufficient notice, must pay
  the employee a compensatory indemnity equal to his regular wage excluding overtime for a period equal to the period
  or remaining period of notice"; the guide: "it is important to distinguish the indemnity for termination of
  employment (stipulated in section 83 ALS) from severance pay", a special indemnity for loss of a job being something
  a labour agreement may provide; "The indemnities mentioned in section 84.0.13 ALS (collective dismissal) and in this
  section are not cumulative." The collective dismissal page
  (https://www.cnesst.gouv.qc.ca/en/working-conditions/termination-employment/collective-dismissal) describes its
  indemnity as compensation for missing notice ("the worker is entitled to an indemnity, that is, monetary
  compensation"; the worker receives "only the higher of the compensatory indemnities"). So the collective dismissal
  indemnity is also an indemnity in lieu of notice and the sentence holds without naming it. The Act on LÃ©gisQuÃ©bec
  was not read (403); the guide quotes s. 83. Closed.
- **No-guarantee wording.** Our own wording (no official text to compare). Checked 2026-12-16: the four places (Terms
  Â§2 EN/FR, PurchaseTermsText, TemplateNotice, Disclaimer footer) say the same thing in plain words, none promises
  anything; a search of both resx files and every page for "stay/be/become compliant", "ensure compliance", "peace of
  mind", Â« Ãªtre conforme Â», Â« assurer la conformitÃ© Â» and similar found no promise. Only difference: FR TemplateNotice
  says Â« et non un avis juridique Â», the others Â« et non des conseils juridiques Â» (both correct; the QuÃ©bec French
  editor may align them). Closed.
- **Subcontractor documents texts.** WSIB re-read 2026-12-16 (https://www.wsib.ca/en/businesses/premiums-and-payment/clearances):
  "A clearance is a unique number issued by the WSIB to registered businesses", it "shows that a business, contractor
  or subcontractor is registered and up-to-date with us"; "valid for all your contracts and is valid for up to 90
  days". SubDocAbout_wsib_clearance matches. CNESST: the leaflet PDF could not be parsed by the reader today; the
  quotes in docs/legal/subcontractor-documents-2026-12-16.md (read by the developer the same morning) match
  SubDocAbout_cnesst_attestation word for word in French (Â« sert Ã  libÃ©rer l'employeur donneur d'ouvrage d'une
  Ã©ventuelle responsabilitÃ© de payer la cotisation due par l'entrepreneur Â»), each statement prefixed "According to the
  CNESST". No text says the business is protected, released or compliant. **Changed:** SubToolsNote ended "the official
  pages linked above do" / Â« les pages officielles ci-dessus le prÃ©cisent Â», which promised that the linked pages say
  whether a document is required for the business's contract (the WSIB page does not); now "see the official pages
  linked above" / Â« consultez les pages officielles ci-dessus Â». "No document" / Â« Aucun document Â» is neutral (it says
  nothing about a requirement): keep. Subcontractor reminder emails go only to the business's own users, carry an
  unsubscribe link and no offer; the subcontractor's contact email is stored but never emailed (code checked:
  SubcontractorReminderService). Closed, except the "Valid" label (open list, item 6).
- **Information security and data retention pages, claim by claim against the code** (scripts/azure-provision.ps1,
  azure-monitoring.ps1, azure-support-mailbox.ps1, Program.cs, UserClaims, LoginCode_Create/Verify, Retention_Purge,
  Tenant_Close, GitHub ruleset). Matches: codes valid 10 minutes, typed codes refused for 24 hours after repeated
  failures, hashes only; HttpOnly + Secure cookie; HSTS 365 days; TLS 1.2 minimum (web app and storage); Entra-only
  SQL, firewall limited to the web app's outbound addresses; storage without shared keys or public access, GRS (two
  Canadian regions); key vault with RBAC; data protection keys wrapped by Key Vault; backups 7 days point in time, LTR
  P5W/P12M/P7Y, geo-redundant backup storage; blob soft delete and old versions 30 days; Log Analytics 30 days; login
  codes deleted 30 days after expiry, sent emails 90 days, unconfirmed newsletter 30 days, tool-email counts 30 days,
  contact and pilot messages 1 year, support text 90 days and ticket 1 year, errors 30 days; closed business purged
  after 30 days; main branch protected ("Protect main" ruleset: no force push, no deletion, active). **Changed:** the
  session cookie is sliding (ExpireTimeSpan 30 days, SlidingExpiration, ShouldRenew), so "lasts at most 30 days" / Â« dure
  au plus 30 jours Â» was wrong: now "expires after 30 days without use" / Â« expire aprÃ¨s 30 jours sans utilisation Â».
  Still ours, not from the code: yearly review, telling a business promptly, the vulnerability process, "if the law
  requires us to keep longer". Open: the mailbox nuance (item 7) and P-39.1 ss. 3.5/3.8 (item 8).
- **New hire's checklist, Ontario "Your rights" step.** "s. 2" is right as far as the Act could be read: the ESA
  Policy and Interpretation Manual read 2026-12-15 quotes s. 2(5) "Every employer shall provide each of his or her
  employees with a copy of the most recent poster" (see item A of the new-hire pack below). The step gives the poster
  PDFs themselves (_SignPackRights, Sign.cshtml.cs: French PDF first for a French reader, then English), and "has
  {business} give you a copy" matches "provide ... with a copy". The Act on e-Laws not read today (403). Closed, with
  the French link suggestion in the open list (item 5).

**Not verified today, ranked for the Director (one recommendation each)**

1. **CASL: trial welcome series without identification or unsubscribe. High.** TrialEmailService sends three emails
   to owners; the third ("Your Complice trial ends", button "See the plans" to /billing) invites a purchase, and none
   carries a mailing address or an unsubscribe link (only "there are three of these emails, then they stop"). The Act
   (Justice Laws, EN and FR, section page and PDF) and the CRTC FAQ (EN and FR) were **not read** (403). Search-engine
   summaries of the Act's text (not a reading) say s. 6(6) (factual information about an ongoing subscription, account
   or use of a service) lifts only the consent requirement of s. 6(1)(a), not the form requirements of s. 6(2)
   (identification and an unsubscribe mechanism). *Recommendation:* treat the three trial emails as commercial
   electronic messages: add the existing email-preferences unsubscribe link now, and the sender identification with a
   mailing address as soon as the company exists (whether a post office box or a virtual office address is enough
   must be read on the CRTC's pages: from memory only, the CRTC regulations ask for a "mailing address" plus a phone
   number, email or web address). Until then, start trials only for invited pilots. A person should open
   https://laws-lois.justice.gc.ca/eng/acts/E-1.6/section-6.html and https://crtc.gc.ca/eng/com500/faq500.htm in a browser.
2. **Pages without the operator's legal name before the company exists. High.** What official texts say, as read:
   P-39.1 s. 3.1 para. 3 (read 2026-12-15 on LÃ©gisQuÃ©bec): Â« Le titre et les coordonnÃ©es du responsable [...] sont
   publiÃ©s sur le site Internet de l'entreprise Â»: a title and contact details, not a name or a postal address; the
   pages give a role ("the person with the highest authority in the business that operates Complice") and the privacy
   email. **Not read** (403): PIPEDA Schedule 1 principle 4.1.4 (identity of the accountable person), the federal and
   provincial company laws on showing the corporate name on contracts and invoices, and P-39.1 s. 8 on naming who
   collects. *Recommendation:* no paid plan and no terms acceptance by the public until the company exists and
   `Legal:OperatorNames:QC` is set; then show the company name in the terms' "Who we are" and the person in charge's
   title (for example Â« la prÃ©sidence Â» / "the president") instead of the description. Free pilots may go ahead.
3. **Ontario templates (b) against the ministry samples. Medium.** Not compared today: ontario.ca refused (EN and FR).
   QC harassment_policy 2026.3 compared with the CNESST .docx (downloaded today from
   https://www.cnesst.gouv.qc.ca/sites/default/files/documents/modele-politique-harcelement.docx): out of 1,818 words,
   16 shared runs of 7 to 13 words, all titles (the policy's name), statutory wording quoted by both (LNT definition of
   harassment, Charter s. 10 grounds, LSST ss. 49 and 51, the Acts' names) or short common phrases ("recevoir les
   plaintes et les signalements"). Closest: our "what is not harassment" sentence follows the model's list in the same
   order (Â« un conflit [...] stress liÃ© au travail, des contraintes professionnelles difficiles ou l'exercice normal
   du droit de gÃ©rance Â»). *Recommendation:* reword that one sentence in the next template version; have a person
   compare the three Ontario templates with Schedule C, guide section 5 and Appendix A in a browser.
4. **Attestation de Revenu QuÃ©bec. Medium.** Tried again 2026-12-16, FR and EN: HTTP 403. Not read; stays out of the
   app. *Recommendation:* a person opens the page in a browser and pastes who must ask, the threshold and the validity
   into docs/legal/subcontractor-documents-2026-12-16.md; add the document kind only after that.
5. **Ontario "Your rights" step, French source link. Low.** A French page appears in the search index:
   https://www.ontario.ca/fr/page/affiches-requises-en-milieu-de-travail (not read, 403). *Recommendation:* once a person
   confirms it in a browser, link it for French readers and drop Â« (page en anglais) Â».
6. **Subcontractor status "Valid". Low.** Computed only from the date the owner typed; "Valid" / Â« Valide Â» can read as
   checked with the issuer (the page's note says it is not). *Recommendation:* rename to "Not expired" / Â« Non expirÃ© Â»
   (UI wording, Director's call; tests reference the key, not the text).
7. **Support mailbox "deleted after 1 year". Low.** The Exchange tag is `DeleteAndAllowRecovery`: deleted emails stay
   recoverable for a period afterwards (Exchange's recoverable items; length from memory, about 14 days by default).
   *Recommendation:* switch the tag to `PermanentlyDelete`, or say "deleted after 1 year, then recoverable by us for a
   short time".
8. **P-39.1 ss. 3.5 and 3.8 on the QuÃ©bec security page. Low.** "Reasonable measures to reduce the risk of injury",
   notification of the CAI and the people concerned for a "risk of serious injury", and the register: from memory,
   LÃ©gisQuÃ©bec refused today (and 2026-12-16 morning). *Recommendation:* read ss. 3.5 to 3.8 in a browser; until then the
   wording stays (it paraphrases, does not quote).

**Identity and trust pages (developer, 2026-12-16, Director decisions of the same day).** Status 2026-12-16: security and retention pages checked against the code (one fix); identity and CASL still open, items 1, 2, 7, 8 of the pass above. The legal pages no
longer show an operator name or a mailing address. They say "Complice, a Canadian service based in QuÃ©bec" / Â« Complice,
un service canadien Ã©tabli au QuÃ©bec Â» on the QuÃ©bec site and "Complice, a Canadian service" / Â« Complice, un service
canadien Â» on the Ontario site (one QuÃ©bec company serves both); contact by email only (the privacy address). The
company's legal name (`Legal:OperatorNames:QC`/`ON`, else `Legal:OperatorName`, Azure app settings only) shows only in
the terms' "Who we are" line ("operated by ...") when set. Law 25: the person in charge is "the person with the highest
authority in the business that operates Complice", without naming it. New pages, both sites and languages:
`/information-security` and `/data-retention`, linked from the footer, the legal header and the privacy policy.
- **Check:** (1) whether a privacy policy and terms without the operator's legal name are enough before the company exists
  (P-39.1 s. 3.2 and s. 8 ask for the person in charge's title and contact, and who collects; PIPEDA principle 4.1.4 asks
  for the identity of the person accountable: neither was read today); (2) CASL: newsletter and tool-result emails stay
  off while `Newsletter:MailingAddress` is empty (code checked, no newsletter has ever been sent: production has no
  address). The trial welcome series (TrialEmailService) carries no mailing address: is it a commercial electronic
  message that needs one (CASL s. 6(2)), or exempt as information about the subscription? Not read today.
- **Read today (2026-12-16):** OPC "What you need to know about mandatory reporting of breaches of security
  safeguards" (EN and FR: report to the OPC and notify people when there is a real risk of significant harm; records
  of every breach kept two years); CRA "Where to keep your records, for how long..." (EN and FR: generally six years from
  the end of the last tax year they relate to); Microsoft Learn: Azure Storage encryption at rest (always on, cannot be
  disabled) and Azure SQL TDE (on by default for new databases, backups included). **Not read today:** P-39.1 ss. 3.5
  and 3.8 (cited from the reading of 2026-12-15 above; LÃ©gisQuÃ©bec and the Justice Laws site refused automated reading
  today) and the breach regulations (SOR/2018-64: "two years" comes from the OPC page). "Reasonable measures to reduce
  the risk of injury" (s. 3.5 para. 1) is from memory.
- **Commitments that are ours, not from the code:** the yearly review of both policies, telling a business promptly when
  an incident touches its records, the vulnerability report process (to the province's support@ with "Security" in the
  subject: no security@ exists), "if the law requires us to keep information longer", and the monthly restore drill
  (docs/ops/restore-drill.md; the page only says a drill script exists). Everything else on both pages comes from
  scripts/azure-*.ps1, Program.cs, SecurityHeaders, Retention_Purge, Tenant_Close/Tenant_Purge and AppUser_Delete.

**Government models inventory (legal checker, 2026-12-16): [docs/legal/government-models-2026-12-16.md](legal/government-models-2026-12-16.md).**
Four templates have an official fill-in model (QC harassment: CNESST Word model; ON harassment, violence, health and
safety policy: ministry samples). None of the publishers (CNESST, King's Printer for Ontario, CAI, QuÃ©bec) allows
commercial reproduction without permission, so: follow the model's structure and link it now, and ask the CNESST and
the King's Printer for a licence (a person must send these). The other five have no model: keep our text, marked
"our text". QuÃ©bec English templates should be labelled an unofficial translation, French being the reference text.
QuÃ©bec guides and templates cite no Ontario source (one comparison sentence to remove).

**Templates rewritten after the inventory (developer, 2026-12-16, roadmap #99).** Status 2026-12-16: QC harassment compared with the CNESST model, Ontario ones not (item 3 of the pass above). New versions dated
2026-12-16, in src/Complice.Database/LawChanges/2026-12-16-template-*; published versions unchanged (pinned by hash in
tests/Complice.Tests/GovernmentModelTests.cs). Models and laws were downloaded and read that day (ontario.ca pages, the
CNESST .docx, P-39.1 on LÃ©gisQuÃ©bec, current to 2026-10-15); nothing below is from memory unless said.

- **(b) follow the model's structure, our own words, model named and linked at the top** (EN "Based on the structure of
  the official model: ..."; FR Â« Texte fondÃ© sur la structure du modÃ¨le officiel : ... Â»). Compare each with its model,
  point by point, and check no sentence is close enough to count as copying:
  - QC harassment_policy 2026.3 vs CNESST DC1000-304-2: added staff duties, consultation of staff, exit meetings,
    mediation with consent, outside investigator, designated persons' role, training and release time, note that the
    policy does not prevent a CNESST complaint, Annexe 1 (criteria, Charter s. 10 grounds, examples, what is not
    harassment, LSST s. 49 and 51) and Annexe 2 (commitment with signature lines). Check: Charter s. 10 grounds list
    (paraphrased from the model's quote, s. 10 itself not read); LSST s. 49 and 51 wording (from the model, the Act not
    read); the Annexe 2 sentence is our rewording of the model's commitment.
  - ON harassment_policy 2026.3 vs Code of practice Schedule C: added "every manager, supervisor and worker ... held
    responsible", disclosure "to protect workers", and the further-help list (union, JHSC or representative, Human Rights
    Legal Support Centre, employee assistance program). Definitions kept from 2026.2 (OHSA s. 1).
  - ON violence_policy 2026.3 vs guide section 5: reordered as the sample (commitment and employer responsibility, who
    it applies to, program, information and instruction, supervisors, workers, reporting with no negative consequence,
    fair and timely investigation respecting privacy, pointer to the harassment policy); our definition, risk
    assessment and domestic violence paragraphs kept. The FR guide is older (2025-03-24) than the EN (2026-08-17).
  - ON ohs_policy 2026.3 vs OHSA guide Appendix A: added the signer's personal commitment ("As {title} of {business}, I
    personally commit ...") and supervisor accountability; worker rights and yearly review kept.
- **(c) no model: "Our text, written from the official sources listed; no government model exists as of December 16,
  2026." with the sources** (FR Â« Notre texte, rÃ©digÃ© Ã  partir des sources officielles indiquÃ©es; ... Â»): ON
  disconnect_policy and monitoring_policy (ESA s. 21.1.2 / 41.1.1 and the ESA guide pages), QC prevention_action_plan
  (LSST and CNESST "Contenu du plan d'action"), QC prevention_program (LSST and the CNESST program page; switch to (b)
  when the CNESST form is published). Texts otherwise unchanged.
- **QC privacy_policy 2026.2: now the s. 3.2 governance policy.** Title "Personal information governance policy" /
  Â« Politique de gouvernance en matiÃ¨re de protection des renseignements personnels Â» (also the template title in
  Seed/TemplatesQuebec.sql); says it is not the s. 8.2 confidentiality policy for collection by technological means and
  links the CAI guide; adds staff roles and responsibilities through the life cycle and approval by the person in
  charge (both in s. 3.2 para. 1, read); "published on our website" replaced by s. 3.2 para. 2 (detailed information on
  the website or, without one, by another appropriate means) and s. 3.1 para. 3 (title and contact of the person in
  charge). Check the staff roles list is proportionate and not more than s. 3.2 asks. Not done: the QuÃ©bec Law 25 guide
  (quebec-law-25-personal-information.json) still says "Adopt a personal information protection policy ... Publish it";
  the guide writer should align it with s. 3.2 / 8.2.
- **QuÃ©bec English**: every QC template's English text starts with "Unofficial English translation for information. The
  French version is the one given to staff and is the reference text."; French has no such line.
- **Licence still open**: (b) avoids reproducing the models; the CNESST and King's Printer licence requests in the
  inventory are still for the owner tasks page.

**Subcontractor documents (developer, 2026-12-16, roadmap #101).** Status 2026-12-16: verified, one wording fix; "Valid" label and Revenu QuÃ©bec open (items 4 and 6 of the pass above). Sources read that
day and quotes: [docs/legal/subcontractor-documents-2026-12-16.md](legal/subcontractor-documents-2026-12-16.md). The
Subcontractors page (/app/subcontractors) keeps, per subcontractor, the documents of the business's province only
(QuÃ©bec: CNESST attestation de conformitÃ©; Ontario: WSIB clearance certificate), each
with the date obtained, an expiry date, the file and links to the official pages. Texts are in the resx under `Sub*`,
`DashSub*`, `BinderSub*`, `UgSubcontractors*`.

- **What each document is for, said as the source says it** ("According to the CNESST/the QuÃ©bec government/the
  WSIB, ..."): CNESST: requested at the end of each contract, "serves to release the client from a possible liability
  to pay the premiums the contractor owes" (leaflet DC100-2037-4, verified); WSIB: "shows that a business is registered and up to date", "valid for up to 90 days". Check
  that none reads as "you are protected" or "you are compliant"; the page never says either, and its footer says
  Complice does not check the documents with the issuer nor say whether one is required for a contract.
- **Expiry prefilled for the WSIB clearance only**: the earlier of 90 days and the next 20th of February, May, August
  or November (both from WSIB pages); editable, and the form asks to copy the date printed on the clearance.
  **CNESST**: no expiry (requested per contract at the end of the contract; no validity stated).
- **The attestation de Revenu QuÃ©bec is left out of the app for now** (Director, 2026-12-16): Revenu QuÃ©bec's own
  pages refused automated reading (HTTP 403), so what it is for, which contracts need it and its validity ("end of
  the month of issue plus three months" appears only in third-party sources: Mallette, CFIB) were not read on the
  publisher's page. **Legal checker: please open
  https://www.revenuquebec.ca/fr/entreprises/mesures-particulieres/attestation-de-revenu-quebec/ (and /en/...) in a
  browser**; once read, it can be added as a third document kind (code `rq_attestation`, QuÃ©bec only). The
  quebec.ca page read on 2026-12-16 is quoted in the sources file.
- **Statuses** are computed from the dates the owner typed: "Valid" (an expiry date not within 30 days), "On file" (no
  expiry date), "Expires within 30 days", "Expired", "No document". "No document" is shown for every kind of the
  province: is the neutral "No document" enough? The app never says a document was checked with the issuer; a later
  pack lets the owner record "I checked it on the official service" themselves.
- **Reminder email** 14 days before an expiry date: "These subcontractor documents recorded for {business} expire
  within 14 days" and "To keep your records up to date, get the new document from the official page and add it in
  Complice." No claim about liability.

## For the reviewing professional

Complice is a bilingual web app for small employers in QuÃ©bec and Ontario. Our position: it gives information and
tools, not legal advice. From the owner's answers (province, number of employees, sector, union, payroll and so on), a
fixed set of rules lists the obligations that **may apply**, each with its threshold and its official source. Complice
offers policy templates that the owner fills in, adopts or not, and has employees sign. The owner decides. Nobody at
Complice looks at a customer's situation. The questions below are the ones a professional really needs to answer,
ranked by risk. Each line says where it is in the app. The detailed notes further down give the sources and what was
checked (marks "Verified 2026-12-15" mean the official text was read that day on LÃ©gisQuÃ©bec or e-Laws).

**New-hire pack (legal checker, 2026-12-15, QA findings NH-03, NH-04, NH-05), ranked.** Not legal advice; what the
texts say and what the app should do.

- **A. Ontario ESA poster: the email link and the "given" record (NH-04, NH-03). High.** *Read today:* ESA Policy and
  Interpretation Manual, Part II (updated 2026-03-31), which quotes the Act:
  https://www.ontario.ca/document/employment-standard-act-policy-and-interpretation-manual/part-ii-posting-information-concerning-rights-and-obligations;
  "Your guide to the ESA", "Mandatory information for employees" (updated 2025-11-18):
  https://www.ontario.ca/document/your-guide-employment-standards-act-0/mandatory-information-employees;
  "Posters required in the workplace" (updated 2025-07-21): https://www.ontario.ca/page/posters-required-workplace.
  *Not read:* the Act itself on ontario.ca/laws (HTTP 403 to automated reading; the wording below is as the Manual
  quotes it). What the texts say: s. 2(5) "Every employer shall provide each of his or her employees with a copy of the
  most recent poster"; s. 2(7) "within 30 days of the day the employee becomes an employee"; s. 2(3) (posting) and
  2(4) were repealed on 2019-04-03 (our "s. 2(4) to (6)" was wrong). Given once only. Form, the ministry's position,
  not the Act: a printed copy; an email attachment if the employee has access to a printer; or "a link to the
  document on an internet database" if the employee has reasonable access to a device that opens "a working link to
  the document", to a printer, and knows how to use them. s. 2(6): on request for a translation, the employer gives
  the Director's translation if one exists, "in addition to a copy in English" (Manual). The French poster exists:
  https://www.ontario.ca/files/2024-11/mlitsd-employment-standards-poster-fr-2023-08-28.pdf (EN:
  https://www.ontario.ca/files/2024-11/mlitsd-employment-standards-poster-en-2023-08-28.pdf).
  Our reading: a link to the general posters page is a link to a list, not to "the document"; the Manual's conditions
  (device, printer) are facts the app cannot know. Before the first day: the texts set only an end date (30 days); the
  day a person "becomes an employee" (hire or first day) is not defined in what was read. *App:* link to the poster PDF
  itself (EN always; FR too for French employees), or attach it; on the printed set and the link page, put a page with
  the PDF link and QR code first; record "Poster sent by email on {date} (link to the poster PDF)" / Â« Affiche envoyÃ©e
  par courriel le {date} (lien vers l'affiche en PDF) Â», and "opened on {date}" when the person opens it on the signing
  page, never "given" from sending alone; keep the reminder until the owner records how it was given. Wording to show
  the owner: "The Employment Standards Act, 2000 (s. 2) has employers provide each employee with a copy of the most
  recent employment standards poster within 30 days of the day they become an employee. Ontario's guide lists a
  printed copy, an email attachment or a link to the poster as ways to provide it, with conditions (access to a device
  and a printer). Source: ontario.ca." / Â« La Loi de 2000 sur les normes d'emploi (art. 2) prÃ©voit que l'employeur
  remet Ã  chaque personne employÃ©e une copie de la plus rÃ©cente affiche sur les normes d'emploi dans les 30 jours suivant le jour
  oÃ¹ la personne devient employÃ©e. Le guide de l'Ontario mentionne une copie imprimÃ©e, une piÃ¨ce jointe Ã  un courriel
  ou un lien vers l'affiche, Ã  certaines conditions (accÃ¨s Ã  un appareil et Ã  une imprimante). Source : ontario.ca. Â»
  *For the professional:* is a link to the PDF in our email, plus "opened on", enough proof; and does giving it before
  the first day count?
- **B. Typed-name signature prefilled (NH-05). Medium.** *Read today on LÃ©gisQuÃ©bec (current to 2026-10-15):* C-1.1
  s. 39: "la signature d'une personne peut servir Ã  l'Ã©tablissement d'un lien entre elle et un document. La signature
  peut Ãªtre apposÃ©e au document au moyen de tout procÃ©dÃ© qui permet de satisfaire aux exigences de l'article 2827 du
  Code civil", and is "opposable" when the document's integrity is ensured and the link kept
  (https://www.legisquebec.gouv.qc.ca/fr/document/lc/C-1.1); Civil Code art. 2827: "La signature consiste dans
  l'apposition qu'une personne fait Ã  un acte de son nom [...] pour manifester son consentement"
  (https://www.legisquebec.gouv.qc.ca/fr/document/lc/CCQ-1991). The text makes the signature an act the person does
  themselves ("qu'une personne fait") to show consent. *Not read:* Ontario Electronic Commerce Act, 2000, s. 1 and 11
  (ontario.ca/laws and CanLII refused automated reading, HTTP 403). From memory only: an "electronic signature" is
  information a person "creates or adopts in order to sign a document". *App:* the empty box the developer is making is
  the right fix; on later policies of the same link, prefill only with what this person typed on this link. The
  certificate line "Nom tapÃ© pour signer" / "Name typed to sign" is then accurate; on later policies say "Nom tapÃ© Ã  la
  premiÃ¨re politique et conservÃ© pour signer celle-ci" / "Name typed on the first policy and kept to sign this one",
  or record per signature whether it was typed or kept. Signatures already made with a prefilled name keep a certificate
  that should not say "tapÃ©": "Nom confirmÃ© pour signer" / "Name confirmed to sign".
- **C. QuÃ©bec equivalent of the Ontario poster (NH-03, QuÃ©bec side). Low.** *Read today:* LNT s. 87: "L'employeur doit
  remettre Ã  la personne salariÃ©e tout document d'information relatif aux normes du travail fourni par la Commission"
  (https://www.legisquebec.gouv.qc.ca/fr/document/lc/N-1.1); CNESST "Accueil et intÃ©gration de personnel"
  (https://www.cnesst.gouv.qc.ca/fr/demarches-formulaires/employeurs/accueil-integration-personnel), a guidance page
  that lists the information "Ã  leur transmettre" (pay, hours, vacation, policies including the harassment policy, SST
  rights and emergency procedures, pay equity). No CNESST document that every employer must hand to every new hire was
  found, and no Act read sets a new-hire delay like Ontario's 30 days. LSST s. 51 9Â° (inform of risks) was verified
  earlier. *App:* keep the CNESST page optional; do not call it required. Wording: "The CNESST lists information to
  give new workers (pay, hours, policies, health and safety). Source: CNESST." / Â« La CNESST Ã©numÃ¨re les
  renseignements Ã  transmettre aux nouvelles personnes salariÃ©es (salaire, horaire, politiques, santÃ© et sÃ©curitÃ©).
  Source : CNESST. Â» *For the professional:* does the CNESST currently "fournir" any document under s. 87 that the pack
  should include?

**Question 1, both provinces (the most important).** Is a rules-based list of obligations that may apply (from the
owner's answers: province, number of employees and so on), showing each rule's threshold and official source, with the
owner deciding what to adopt, legal information or legal advice (unauthorized practice)? The same question applies to
the policy templates the app fills in from the owner's answers. Texts read 2026-12-15:
- QuÃ©bec, *Loi sur le Barreau* (CQLR c. B-1) s. 128(1): reserved to advocates, "exÃ©cutÃ©s pour le compte d'autrui":
  "a) donner des consultations et avis d'ordre juridique; b) prÃ©parer et rÃ©diger un avis, une requÃªte, une procÃ©dure et
  tout autre document de mÃªme nature destinÃ© Ã  servir dans une affaire devant les tribunaux; c) [documents on the
  constitution or organization of a legal person]". https://www.legisquebec.gouv.qc.ca/fr/document/lc/B-1
- QuÃ©bec, *Loi sur le notariat* (CQLR c. N-3) s. 15: "nul autre qu'un notaire ne peut, pour le compte d'autrui: [...]
  5Â° donner des avis ou des consultations d'ordre juridique". https://www.legisquebec.gouv.qc.ca/fr/document/lc/N-3
- Ontario, *Law Society Act* (R.S.O. 1990, c. L.8, version from 2024-12-04) s. 1(5): "a person provides legal
  services if the person engages in conduct that involves the application of legal principles and legal judgment with
  regard to the circumstances or objectives of a person"; s. 1(6) para. 1: "Gives a person advice with respect to the
  legal interests, rights or responsibilities of the person"; para. 2 vi: "Selects, drafts, completes or revises, on
  behalf of a person, [...] a document that affects the legal interests, rights or responsibilities of a person";
  s. 26.1(1): no one other than a licensee "shall practise law in Ontario or provide legal services in Ontario";
  s. 26.2(1): fine up to $25,000, then $50,000. https://www.ontario.ca/laws/statute/90l08
  Our concern: the list applies legal thresholds to the owner's answers (does that count as "legal judgment with regard
  to the circumstances" of the owner?), and the templates are "completed" with the owner's details (para. 2 vi).
  Where: the quiz `/tools/which-rules-apply`, the dashboard list and `/app/policies` (badge "Required, based on your
  answers"), the templates in `src/Complice.Database/Seed/Templates*.sql`. What would make it safe?

**QuÃ©bec (a QuÃ©bec notary or lawyer can review)**

2. **French first for the QuÃ©bec terms (Charter of the French language s. 55, verified).** The terms are a contract of
   adhesion. s. 55 binds the parties to the English version only "aprÃ¨s que sa version franÃ§aise a Ã©tÃ© remise Ã 
   l'adhÃ©rent" and by "volontÃ© expresse". The English QuÃ©bec terms (Â§12) say "These terms were first given to you in
   French", but a visitor on the English site sees only the English page, and the checkbox before payment links to the
   terms in the page's language. Is that enough? If not, what flow is needed? Where: `/en/terms` on the QuÃ©bec site,
   `_PurchaseTerms.cshtml`, sign-in page.
3. **Adhesion contract clauses (Civil Code arts. 1435 to 1437 and 1474, verified).** The disclaimer, privacy policy and
   price page are part of the terms by reference (an external clause, art. 1435, void unless "expressÃ©ment portÃ©e Ã  la
   connaissance" of the adhering party). Are the liability cap (the greater of 12 months' fees and $100, Terms Â§9.2) and
   the indemnity for the business's "employment decisions" (Â§9.3) at risk of being abusive (art. 1437)?
4. **The QuÃ©bec templates.** Do the harassment policy (LNT s. 81.19, current text read today, with the 2024 elements),
   the action plan and the prevention program (LSST) and the Law 25 privacy policy template cover what the law
   requires, and is offering them filled in from answers acceptable under question 1? Where: `TemplatesQuebec.sql`,
   `LawChanges/` versions 2026.2.
5. **Complice's own Law 25 duties.** The database is in QuÃ©bec City (Canada East); the web app, files and email are in
   Toronto (Canada Central). s. 17 requires an assessment and a written agreement before communicating outside QuÃ©bec
   or entrusting a task to someone outside QuÃ©bec; s. 8 requires telling people of that possibility. Is the privacy
   policy (Â§5) enough, and what record of the s. 17 assessment should exist? Same question for Azure OpenAI drafts of
   support replies (s. 12.1 read today: applies only to decisions "fondÃ©e exclusivement sur un traitement automatisÃ©").
6. **Signatures (CQLR c. C-1.1 ss. 2, 5, 39 and Civil Code art. 2827, verified).** Is the link signature (typed name,
   time, IP, SHA-256 of the exact text, several policies from one link, typed name prefilled) a signature under
   art. 2827 ("apposition [...] de son nom [...] pour manifester son consentement") with integrity kept (s. 39)? And
   a paper signature recorded only by the employer? Where: signing page, `tenant.Acknowledgment`, `tenant.PaperSignature`.
7. **Harassment complaint kit, QuÃ©bec.** Are the letters of conclusions (founded, partly founded, not founded) and the
   2-year keeping (CNESST guidance, not in the Act) fit for QuÃ©bec practice? Where: `/app/complaints` on the QuÃ©bec site.

**Ontario (needs an Ontario lawyer)**

8. **Question 1 for Ontario, applied to templates:** filling in the harassment, violence, health and safety,
   disconnecting and monitoring policies with the owner's answers, under Law Society Act s. 1(6) para. 2 vi (above).
9. **Terms enforceability.** Do the liability cap and exclusions hold for a sole proprietor (Consumer Protection Act,
   2002), and is a checkbox before Stripe Checkout with a stored record (`billing.PurchaseAcceptance`) enough?
10. **CASL.** Trial emails without an unsubscribe link, policy-update emails, pilot emails, "Email me this result":
    which are commercial electronic messages? (The federal Justice Laws site refused automated reading today, HTTP 403:
    nothing in CASL was read.)
11. **Harassment complaint kit, Ontario.** The results letters under OHSA s. 32.0.7(1)(b) (verified: "informed in
    writing of the results of the investigation and of any corrective action"), and the 90/10-day targets shown as
    Code of Practice guidance. Where: `/app/complaints`.
12. **PIPEDA retention and access.** Backups up to 7 years after deletion; a closed business's records downloadable
    for 30 days from an emailed link without sign-in. Reasonable safeguards? Where: Privacy Â§6, account closing.
13. **Advertising claims (Competition Act ss. 52 and 74.01, not read).** "No contract", price ranges of other kinds of
    tools, "From $29/month" before tax, "updated when the law changes". Where: `/pricing`, home page.

---

> **Owner decision, 2026-12-14: no lawyer for now.** The owner decided not to consult a lawyer at this stage. The terms
> and the disclaimer were rewritten without one (roadmap #78) to protect Complice as far as careful drafting can. This
> file stays as the list of what a lawyer should check later, when one is consulted (at the latest before the first
> paying customers in volume, or if a claim is made).

Complice Ontario has three legal pages in English and French:

| Page | English | French |
|---|---|---|
| Terms of use | `/en/terms` | `/fr/terms` |
| Privacy policy | `/en/privacy` | `/fr/privacy` |
| Disclaimer | `/en/disclaimer` | `/fr/disclaimer` |

The texts were drafted without a lawyer. Each legal page, and each page where people pay, shows the notice "Complice gives information and tools, not legal advice. Read our terms before you buy." (resource `LegalDraft`). Since #78 it always shows; `Legal:Reviewed` no longer hides it.

The text is in `src/Complice.Web/Pages/Legal/`, with one file per page and language (for example `_TermsEn.cshtml` and `_TermsFr.cshtml`). Each page shows "Last updated" from `LegalInfo.Updated` in `src/Complice.Web/Legal/LegalInfo.cs`; change that date whenever the text changes.

## 1. Decisions to confirm

These are business choices written into the terms. Change any of them before review if you want something different.

| Topic | What the draft says | Where |
|---|---|---|
| Free trial | 14 days, no card needed | Terms Â§4 |
| Billing | Monthly or yearly (a year costs ten months), in Canadian dollars, through Stripe; no sales tax charged for now, prices exclude tax | Terms Â§4 |
| Cancelling | Any time; takes effect at the end of the paid month or year | Terms Â§4 |
| Refunds | No refund for a month or year already started | Terms Â§4 |
| One-time purchases | $49 a policy or $99 for every policy; new versions for 12 months; not refunded once paid | Terms Â§4 |
| Accountant plan | $149 a month for up to 25 client businesses, which pay nothing; the business owner can remove the accountant at any time; the business then goes back to its own trial or free plan | Terms Â§4 |
| Price changes | 30 days' notice by email | Terms Â§4 |
| Customer's employee data | Complice acts as the customer's service provider; the customer stays responsible for it | Terms Â§5, Privacy Â§1 |
| Shutting down the service | 60 days' notice, with time to download data | Terms Â§8 |
| Not legal advice | Information and tools only; no lawyer-client or other professional relationship; the business alone is responsible for its compliance, for checking against official sources and for its decisions | Terms Â§2, Disclaimer |
| Acknowledgement before purchase | The confirmation recorded in billing.PurchaseAcceptance (date, terms version) is part of the contract | Terms Â§4 |
| Reporting errors | "Report a problem" link; known errors corrected within a reasonable time, without creating liability | Terms Â§7 |
| No guarantee | "As is"; no warranty of accuracy, completeness, being up to date, fitness, or that Complice makes a business compliant or avoids fines, claims or inspections | Terms Â§9.1 |
| No guarantee of compliance (2026-12-16, terms version 2026-12-16) | Same words in four places, EN and FR. Terms Â§2, new first item: "No guarantee of compliance. Complice does not guarantee that your business complies with the law, even if it uses every feature and adopts every template. The owner of your business reviews each document and result, and decides what to adopt and do." / Â« Aucune garantie de conformitÃ©. Complice ne garantit pas que votre entreprise respecte la loi, mÃªme si elle utilise toutes les fonctions et adopte tous les modÃ¨les. La personne propriÃ©taire de votre entreprise examine chaque document et chaque rÃ©sultat, et dÃ©cide de ce qu'elle adopte et de ce qu'elle fait. Â» (and the "In short" box). Purchase box (PurchaseTermsText): "â€¦not legal advice, and does not guarantee that my business complies with the law." / Â« â€¦et non des conseils juridiques, et ne garantit pas que mon entreprise respecte la loi. Â» Template pages (TemplateNotice, with the rule's official sources): "Model to review and adapt to your business. Information, not legal advice; no guarantee of compliance." / Â« ModÃ¨le Ã  examiner et Ã  adapter Ã  votre entreprise. Information, et non un avis juridique; aucune garantie de conformitÃ©. Â» Footer (Disclaimer): "Information and tools, not legal advice. No guarantee of compliance." / Â« Information et outils, et non des conseils juridiques. Aucune garantie de conformitÃ©. Â» Checked 2026-12-16: plain, consistent, no promise (see the pass at the top); acceptances recorded before 2026-12-16 keep the old version | Terms Â§2, billing and policies pages, footer |
| Liability cap | The greater of the fees paid in the 12 months before the claim and $100 (Director 2026-12-14: a zero cap for free accounts risked the whole clause being set aside); no indirect, consequential, special or punitive damages, lost profits, or fines and penalties imposed on the business; all "to the extent permitted by law", with liability the law does not allow to exclude kept | Terms Â§9.2 |
| Indemnity | The business indemnifies Complice for misuse, for the documents it adopts and for its employment decisions, except for Complice's own fault | Terms Â§9.3 |
| General terms | Entire agreement (terms, disclaimer, privacy policy, prices, purchase confirmation), severability, no waiver, transfer | Terms Â§13 |
| Closing an account | A copy of the data on request within 30 days; deletion within 90 days, except backups | Terms Â§10, Privacy Â§6 |
| Changes to the terms | 30 days' notice by email | Terms Â§11 |
| Governing law | Ontario law and Ontario courts | Terms Â§12 |
| Languages | Both versions have equal value | Terms Â§13 |

## 2. Facts to check

These were written from memory and have not been checked against a source.

- **New hire's checklist, "Your rights" step (roadmap #103, NH-A, 2026-12-16).** Closed 2026-12-16 (see the pass at the top; French link: item 5). The Ontario step says "Ontario's
  Employment Standards Act, 2000 (s. 2) has {business} give you a copy of this poster, which explains your rights at
  work. Source: ontario.ca" (FR Â« La Loi de 2000 sur les normes d'emploi de l'Ontario (art. 2) prÃ©voit que
  {entreprise} vous remet une copie de cette affiche [...] Source : ontario.ca (page en anglais) Â»), linking
  https://www.ontario.ca/page/posters-required-workplace. Not read by the developer: ontario.ca refuses automated
  reading; the statement repeats the owner's hint already on the person's page (ESA s. 2(5) and (7), the legal
  checker's reading of 2026-12-15). Please confirm "s. 2" and that the French reader may be sent to the English page
  (marked "(page en anglais)"; a French ontario.ca page may exist). The QuÃ©bec step reuses the existing CNESST
  sentence (information, no obligation stated). The owner's "finished" email states no rule.

- **QuÃ©bec notice of termination guide, comparison removed (2026-12-16, Director: no Ontario name on QuÃ©bec pages).** Verified 2026-12-16 (CNESST interpretation guide s. 83; see the pass at the top).
  "QuÃ©bec labour standards have no severance pay like Ontario's" became "Apart from the notice or the indemnity in
  lieu of notice, QuÃ©bec labour standards provide no separate severance pay." / Â« En dehors de l'avis ou de l'indemnitÃ©
  qui le remplace, les normes du travail du QuÃ©bec ne prÃ©voient pas d'indemnitÃ© de licenciement distincte. Â» Same claim,
  from memory; to check against the sources the guide cites (CNESST page on notice and indemnity; Act respecting labour
  standards ss. 82, 83 and 124), and whether the collective dismissal indemnity (s. 84.0.1 and following) needs naming.
- **Help page, QuÃ©bec site (2026-12-16, owner report: it linked Ontario's ESA).** Verified 2026-12-16 (see the pass at the top). "Can you tell me what to do?" now
  links the CNESST "Working conditions" / Â« Conditions de travail Â» pages on the QuÃ©bec site
  (https://www.cnesst.gouv.qc.ca/en/working-conditions, https://www.cnesst.gouv.qc.ca/fr/conditions-travail; both read
  2026-12-16: the overview of labour standards; the pages say they are information without legal value). The Ontario
  site keeps the ESA guide.
- **Terms and disclaimer rewrite (#78, 2026-12-14), all from memory, no source checked:**
  - Civil Code of QuÃ©bec art. 1474: liability for material injury cannot be excluded or limited for intentional or gross fault, and never for bodily or moral injury. The terms (Â§9.2) name it on the QuÃ©bec site and say in general that nothing excludes what the law does not allow. **Verified 2026-12-15:** art. 1474 read on LÃ©gisQuÃ©bec (https://www.legisquebec.gouv.qc.ca/fr/document/lc/CCQ-1991): no exclusion or limit for material injury from "une faute intentionnelle ou une faute lourde", and "aucunement" for "le prÃ©judice corporel ou moral". The terms' wording matches.
  - Civil Code of QuÃ©bec arts. 1435 to 1437 (contracts of adhesion): an external clause, an illegible or incomprehensible clause, or an abusive clause can be null or reduced. The terms are online, in plain language, with the disclaimer declared part of them (Â§2) and the liability section flagged "read it carefully"; please confirm this is enough, especially the zero-dollar cap for free users and the indemnity (Â§9.3). **Verified 2026-12-15 (the text, not its application):** arts. 1435 (external clause void in an adhesion contract unless "expressÃ©ment portÃ©e Ã  la connaissance" of the adhering party), 1436 (illegible or incomprehensible clause) and 1437 (abusive clause void or reducible) read on LÃ©gisQuÃ©bec, same URL. Note: the cap is no longer zero for free users (now the greater of 12 months' fees and $100, Â§1 above).
  - Charter of the French language s. 55 (as amended in 2022): a contract of adhesion must first be given in French; English only at the express request of the parties. The QuÃ©bec site keeps "the French version prevails" (Â§12), and Â§13 says both versions are equal "subject to section 12" there. **Verified 2026-12-15, with a gap:** s. 55 read on LÃ©gisQuÃ©bec (https://www.legisquebec.gouv.qc.ca/fr/document/lc/C-11): the parties may be bound by another language only "aprÃ¨s que sa version franÃ§aise a Ã©tÃ© remise Ã  l'adhÃ©rent" and if that is "leur volontÃ© expresse"; no fee may be charged for the French version. The English QuÃ©bec terms (Â§12) say "These terms were first given to you in French", which the current flow does not do (an English visitor sees only the English page). Question 2 at the top; the Director decides the flow.
  - Ontario: limitation and exclusion clauses between businesses are generally enforced unless unconscionable or against public policy (Tercon Contractors v. British Columbia, 2010 SCC 4). The Ontario Consumer Protection Act and QuÃ©bec's Consumer Protection Act are assumed not to apply, because Â§1 says Complice is offered to businesses, not to consumers; please confirm for sole proprietors.
  - Whether an indemnity for the business's "employment decisions" is enforceable, and whether the exclusion of fines and penalties imposed on the business holds when a template or a calculator was wrong.

- **Information, not advice: is that what Complice really does? (added 2026-12-13)** The site says it gives information and tools, not legal advice, but a court looks at what the product does. Complice gives ready policies that a business adopts as its own (harassment policy, prevention program, privacy policy), fills them with the business's details, and tells the business which obligations apply to it. Please confirm this stays outside the acts reserved to lawyers in QuÃ©bec (from memory: Act respecting the Barreau du QuÃ©bec, s. 128, legal opinions and preparing certain documents for others) and in Ontario (Law Society Act, s. 26.1, unauthorized practice), and whether the disclaimer, the terms' liability cap (Terms Â§9) and the wording of the obligation results are enough, or what must change. Sources: none checked; all from memory. **Verified 2026-12-15:** Barreau Act s. 128, Notaries Act s. 15 and Law Society Act ss. 1(5), 1(6), 26.1, 26.2 read on LÃ©gisQuÃ©bec and e-Laws; quoted in question 1 at the top. The Ontario reference "s. 26.1" is right; the Ontario definition of "legal services" (s. 1(5) and (6)) is the part that matters.
- **Database region changed (2026-12-13):** Azure refused new databases in Canada Central, so the database is in Canada East (QuÃ©bec City); the web app, files and email stay in Canada Central (Toronto). The privacy policy (Privacy Â§5, EN and FR) now says so; please confirm the wording, including the QuÃ©bec sentence on information communicated outside QuÃ©bec. Source: the provisioning scripts (scripts/azure/AzureNames.ps1).
- **Where the data is stored:** the draft says Azure Canada Central, in Toronto. Confirm the region when the Azure account is set up.
- **Email service:** the draft says emails are sent by Azure from the same Canada Central region (Privacy Â§5). If another provider is chosen, change that section.
- **Stripe:** the draft says payment data may be processed in the United States. Confirm this in Stripe's privacy notice for Canada.
- **PIPEDA:** the draft says access requests are answered within 30 days. It also says that a breach creating a real risk of significant harm is reported to the Office of the Privacy Commissioner and to the people affected.
- **Backups:** the draft says backups are kept up to 7 years. Azure SQL keeps long-term backups only if that is set up, so make the setting and the text match.
- **Backups on Azure (desk audit, 2026-12-13):** the scripts keep point-in-time database backups 7 days and long-term ones weekly 5 weeks, monthly 12 months, yearly 7 years, with geo-redundant copies in Canada East; uploaded files keep deleted copies and old versions 30 days. So a closed business's data can remain in backups up to 7 years and its files up to 30 days after deletion. The privacy policy says backups are kept up to 7 years and used only to restore the service: ask whether that is enough for PIPEDA and Law 25 (deletion on request, s. 28 P-39.1), and whether a shorter yearly retention is wiser. Retention figures come from the scripts; the Azure behaviour is from memory.
- **Logs:** the draft says 30 days. Make it match the logging setting when hosting is chosen.
- **CASL:** the draft treats "Email me this result" as an email the visitor asked for, not a commercial message. Ask the lawyer to confirm this.
- **Harassment complaint kit:** the forms and the timeline page say the law requires an appropriate investigation and written results (OHSA s. 32.0.7), and present the 90-day and 10-day times as the Code of Practice's guidance. Ask the lawyer to check the wording of the forms, especially the results letters. Complaint cases hold only a reference and dates (AD-31). **Verified 2026-12-15:** OHSA s. 32.0.7(1) read on e-Laws (version from 2025-11-27, https://www.ontario.ca/laws/statute/90o01): "an investigation is conducted [...] that is appropriate in the circumstances" and the two people "are informed in writing of the results of the investigation and of any corrective action".
- **QuÃ©bec (roadmap #28):** the QuÃ©bec site uses the same terms, privacy policy and disclaimer, which name Ontario law and PIPEDA. Before QuÃ©bec customers sign up for real, these need QuÃ©bec versions: QuÃ©bec law and courts, French as the version that prevails (Charter of the French language), and Law 25 (person in charge of personal information, incident register, privacy impact assessment for data sent outside QuÃ©bec). This is planned in roadmap #32. Ask the lawyer to check the 12 QuÃ©bec obligations as well: who each applies to (number of employees, $2M payroll), the dates in force (prevention mechanisms 2025-10-01, OQLF registration at 25 employees 2025-06-01) and the official sources listed for each.
- **QuÃ©bec templates (roadmap #29):** the harassment policy follows the 9 elements of LNT s. 81.19 as the CNESST lists them, checked on the CNESST page, not on the Act itself (LÃ©gis QuÃ©bec refused automated reading). Its definition of psychological harassment paraphrases s. 81.18 from memory. Ask the lawyer to compare both with the Act, and to check the 2-year limit for a CNESST complaint and the 2-year keeping of case documents. **Verified 2026-12-15** on LÃ©gisQuÃ©bec (https://www.legisquebec.gouv.qc.ca/fr/document/lc/N-1.1): s. 81.18 (the definition: "une conduite vexatoire [...] rÃ©pÃ©tÃ©s, qui sont hostiles ou non dÃ©sirÃ©s", sexual conduct included, "une seule conduite grave"), s. 81.19 (current text, policy elements 1Â° to 5Â° and more, including sexual conduct, training for the people who handle complaints, conduct at work-related social activities) and s. 123.7 ("dans les deux ans de la derniÃ¨re manifestation"). Still for the lawyer: comparing the template's paraphrase with these texts. The 2-year keeping is CNESST guidance, not in the Act. The action plan and the prevention program follow the CNESST content pages; check that a small business can rely on them as written.
- **QuÃ©bec posters, training and new hires (roadmap #30):** from CNESST pages, checked December 2026. Posting the names of the first aiders and the 3-year renewal of the first aid certificate come from the CNESST first aid training page. The signs to the first aid kits come from s. 13 of the first aid regulation, as a MontrÃ©al public health guide quotes it; the regulation itself was not read. Posting pay equity results for 60 days comes from the CNESST pay equity page. The harassment policy is listed because it must be "available" to employees, not because the law asks to post it. The new-hire step "health and safety information by the first day" applies LSST s. 51 (inform and train workers about the risks of their work); the law sets no date, and "by the first day" is Complice's reading. **Verified 2026-12-15:** LSST s. 51 para. 9Â° read on LÃ©gisQuÃ©bec (https://www.legisquebec.gouv.qc.ca/fr/document/lc/S-2.1): "informer adÃ©quatement le travailleur sur les risques reliÃ©s Ã  son travail et lui assurer la formation, l'entraÃ®nement et la supervision appropriÃ©s"; no date indeed. Ask the lawyer whether other notices must be posted (for example the names of the health and safety committee members or representative), and whether the construction course (SantÃ© et sÃ©curitÃ© gÃ©nÃ©rale sur les chantiers de construction, 30 hours) should be added for construction businesses.
- **QuÃ©bec calculators and guides (roadmap #31):** the vacation, statutory holiday and notice rules follow the CNESST pages (checked December 2026), not the Act itself. Ask the lawyer to check: the vacation table (3 weeks and 6% from 3 years, since the 2018 amendment); the holiday indemnity of 1/20 of the 4 complete pay weeks without overtime, and the day off within 3 weeks; the notice table and its exceptions; the 2-year recourse against a dismissal without good and sufficient cause (s. 124, from memory: the complaint is filed within 45 days, not shown on the pages); and the 2-year limit for a harassment complaint (s. 123.7, from memory). The pay equity guide says the DEMES is filed every year, also from memory. **Verified 2026-12-15** on LÃ©gisQuÃ©bec (LNT): s. 68 (2 weeks after 1 year), s. 69 (3 weeks after 3 years), s. 74 (4% and 6%), s. 62 (1/20 of the 4 complete pay weeks, without overtime), s. 82 (written notice: 1, 2, 4 or 8 weeks by service), s. 124 (2 years of continuous service, complaint "dans les 45 jours de son congÃ©diement"), s. 123.7 (2 years). **Still unverified:** the yearly DEMES. *Loi sur l'Ã©quitÃ© salariale* s. 4 (read today) says the Act applies from 10 employees counted as s. 6 says, and that the statement is filed "dans les cas et aux conditions prÃ©vus par un rÃ¨glement"; that regulation (E-12.001, r. 1) was not read. The QuÃ©bec site's guides are in French and English; Ontario's stay on the Ontario site.
- **Law 25 and the French language (roadmap #32):** written from the private-sector privacy act (P-39.1) and the Charter of the French language as I know them; the texts were not re-read for this item. Ask the lawyer to check:
  - **Our own QuÃ©bec pages.** The terms say the French version prevails and that the English one is given at the customer's request (Charter s. 55, as amended by Bill 96, for contracts of adhesion). The privacy policy says we assess the protection of information before it leaves QuÃ©bec (s. 17), since the data sits in Azure Canada Central (Toronto). It names, as the person in charge, the person with the highest authority at the operator (s. 3.1). It also mentions portability (in force since September 2024) and complaints to the CAI. **Verified 2026-12-15** on LÃ©gisQuÃ©bec (https://www.legisquebec.gouv.qc.ca/fr/document/lc/P-39.1): s. 3.1 (the person with the highest authority is the person in charge, may delegate in writing; title and contact details published on the website), s. 17 (assessment before communicating outside QuÃ©bec or entrusting a task outside QuÃ©bec, written agreement), s. 8 (tell the person, among other things, of "la possibilitÃ© que les renseignements soient communiquÃ©s Ã  l'extÃ©rieur du QuÃ©bec"). Charter s. 55: see above.
  - **The incident register.** Entries are kept 5 years after the business learned of the incident. This comes from the confidentiality incident regulation, from memory. The fields follow what I recall the register must hold: the circumstances, the kinds of information, the number of people, the risk assessment, the dates of notice to the CAI and to the people concerned, and the measures taken. Should the register also hold the time of the incident and its description as sent to the CAI? **Partly verified 2026-12-15:** P-39.1 s. 3.8 (keep a register; its content set by regulation; a copy to the CAI on request) and s. 3.5 (notify the CAI and the people concerned when there is a risk of serious harm) read on LÃ©gisQuÃ©bec. **Still unverified:** the regulation on confidentiality incidents (the 5 years and the fields): its LÃ©gisQuÃ©bec page returned only the site's frame to automated reading.
  - **The privacy policy template.** It states 30 days to answer an access request (s. 32), the right to have dissemination stopped or a link de-indexed (s. 28.1), and portability (s. 27). The "6 years" in the retention example for payroll records is from memory (Revenu QuÃ©bec). Ask whether the template should also cover the privacy impact assessment for new systems (s. 3.3) and the consent rules for minors under 14. **Verified 2026-12-15** (P-39.1 on LÃ©gisQuÃ©bec): s. 32 ("au plus tard dans les 30 jours", and no answer counts as a refusal), s. 28.1 (stop dissemination or de-index, under the conditions it lists), s. 27 para. 3 (portability: "dans un format technologique structurÃ© et couramment utilisÃ©"), s. 3.3 (assessment for any project to acquire, develop or overhaul an information system). The "6 years" for payroll records is still unverified (Revenu QuÃ©bec, not read).
  - **The French at work guide.** It covers French for written communications to staff, job offers and contracts (s. 41), the posting of offers in French at the same time and with comparable reach, the limit on requiring another language (s. 46 and 46.1), and the OQLF registration from 25 employees. It also says a contract may be in another language only if the person asks after seeing the French version. Check this against s. 41 and s. 55. **Verified 2026-12-15** (Charter on LÃ©gisQuÃ©bec): s. 41 covers job offers (1Â°), written individual contracts (2Â°), written communications to staff (3Â°) and application forms, documents on working conditions and training documents (4Â°); an adhesion employment contract binds in another language only "aprÃ¨s avoir pris connaissance de sa version franÃ§aise" and by "volontÃ© expresse"; the employer may write to one worker in another language only when that worker asked. s. 46 (no other-language requirement unless the task needs it, after all reasonable means; give the reasons in the offer) also read. **To correct (Director):** the QuÃ©bec obligation `french_at_work` summary says "the documents your employees need for their work"; s. 41(4Â°) names application forms, documents on working conditions and training documents. The seed rule says not to change the meaning of a row in place, so this needs a new row version.
- **Where to get a person (roadmap #73, 2026-12-13):** a page per province at /help/where-to-get-a-person, linked from Help. Each name, phone number, hour and link was read on the official site that day:
  - Ontario Employment Standards Information Centre 416-326-7160, 1-800-531-5551, TTY 1-866-567-8893, Mon-Fri 8:30-5, many languages, "can give general information ... but cannot provide advice" (ontario.ca/page/ministry-labour-immigration-training-skills-development; ontario.ca/document/your-guide-employment-standards-act-0 and its "employee-status" page).
  - Health and Safety Contact Centre (InfoCentre de santÃ© et de sÃ©curitÃ© au travail) 1-877-202-0008, TTY 1-855-653-9260, 24/7 for immediate danger, Mon-Fri 8:30-5 otherwise (ontario.ca/page/filing-workplace-health-and-safety-complaint and its French page). The duty to call it right away after a death or critical injury is quoted from wsib.ca/en/contact-us.
  - WSIB 416-344-1000, 1-800-387-0750, TTY 711, Mon-Fri 7:30-5; deaths 24/7 (wsib.ca/en/contact-us, wsib.ca/fr/contactez-nous).
  - Law Society Referral Service: free consultation up to 30 minutes, online at findlegalhelp.ca, crisis line 1-855-947-5255 / 416-947-5255 Mon-Fri 9-5, no free legal work (lso.ca, English and French pages).
  - CNESST 1 844 838-0808, hours by weekday, option 1 for the on-call inspector (cnesst.gouv.qc.ca/fr/service-clientele/nous-joindre, /en/client-services/contact-us).
  - OQLF 514 873-6565, 1 888 873-6202 (Canada only): read on quebec.ca (page "ConformitÃ© des entreprises Ã  la Charte de la langue franÃ§aise pour la validation d'une offre d'emploi"), because oqlf.gouv.qc.ca showed a maintenance notice that day. OQLF hours were not verified and are left out.
  - CAI 1 888 528-7741, 418 528-7741, 514 873-4196, Mon-Fri 8:30-12 and 13-16:30 (cai.gouv.qc.ca/commission-acces-information/nous-joindre).
  - Info Justice, the new name of the Centres de justice de proximitÃ© (quebec.ca news release of 2026-07-13; justicedeproximite.qc.ca now redirects to info-justice.ca). Its FAQ says services are free and open to "toute personne vivant une situation de nature juridique". Not verified: whether the centres serve a business (not only individuals), and a phone number (each regional centre has its own). Barreau du QuÃ©bec referral services were not checked and are left out (see the next item, 2026-12-16).
  - **"Need a lawyer?" link (quality round 1, UI reviewer, 2026-12-16; owner idea).** Québec site only: footer (after the "check with a lawyer" notice), next to `NotLawFirm` on the home and pricing pages, and one line under "When to see a lawyer" on /help/where-to-get-a-person. Label EN "Need a lawyer?" / FR « Besoin d'une avocate ou d'un avocat? ». Help page line: "the Barreau du Québec lists referral services by region (Montréal, Longueuil, Québec City, the Beauce and Montmagny). You contact them directly. Complice recommends no one and receives nothing for this referral." No price quoted, no endorsement. **Verified 2026-12-16** on https://www.barreau.qc.ca/fr/grand-public/acces-justice/services-reference/ (« Service de référence – Trouver un avocat »): Montréal 514 866-2490, « 60 premières minutes de consultation à 60 $ »; Longueuil et les environs (through the Barreau de Longueuil site), « 30 premières minutes de consultation à 50 $ »; Québec, Beauce et Montmagny 418 529-0301, poste 21, « 60 premières minutes de consultation à 60 $ »; « Ces références ne constituent toutefois pas des recommandations du Barreau du Québec. » **Verified 2026-12-16** on https://www.barreau.qc.ca/en/general-public/access-justice/referral-services/: the same three services and prices, "These referrals do not constitute a recommendation from the Barreau du Québec." Also read, not linked: https://www.barreau.qc.ca/fr/grand-public/acces-justice/besoin-avocat/ (the « Trouver un avocat » directory). **Ontario skipped:** https://lso.ca/public-resources/finding-a-lawyer-or-paralegal/law-society-referral-service answered 403 to automated reading on 2026-12-16, so no new Ontario link; the Ontario "Where to get a person" page keeps its entry checked on 2026-12-13 (above). **Check:** the label and the help line read as a pointer, not a recommendation; the referral services cover three regions only, so a business elsewhere in Québec may find none there (the Barreau's directory could be linked instead).
  - From memory, to check: the "Cannot" lines for the WSIB, CNESST, OQLF and CAI (no advice, no representation), that the CAI receives confidentiality incident notices (Law 25), and the "When to see a lawyer" lists (dismissal, a claim or notice, a contract, serious harassment facts, a running deadline).
- **Your own policy (roadmap #40):** a business can add a policy it wrote itself. Complice does not read or check its content, and the policy page says so ("Written by your business: Complice did not review its content"). No new source was read for this item. Ask the lawyer to check:
  - **Replacing a template.** The owner may say the policy replaces one of our templates by ticking "I checked that my policy covers everything the rule asks for". Complice then marks that obligation done, with the note "Own policy: <title>". Is this tick enough to show the check was the owner's, not ours? Should the page list the required parts of the rule (for example OHSA s. 32.0.6 for the harassment program) next to the tick? (**Verified 2026-12-15:** OHSA s. 32.0.6(2) read on e-Laws: reporting to the employer or supervisor, to someone else when that person is the alleged harasser, how complaints are investigated, confidentiality, how both people are informed of the results, and more.)
  - **Removing it.** When an own policy is removed, the obligation it marked done stays done. Should the app warn the owner, or reopen the obligation?
  - **Language.** In QuÃ©bec, the French title and text are required, from the Charter's rule on written communications to staff (s. 41, from memory, the same reading as the French at work guide; **verified 2026-12-15**, s. 41 3Â° and 4Â° b), see the French at work note). In Ontario, one language is enough and the French page shows the English text when there is no French. This assumes Ontario private employers have no French-language duty, from memory.
  - **Signatures.** Employees sign an own policy by link like a template, without a quiz. A signature still counts after a new save with the same wording in the language read, as for templates.
  - **Review reminder (roadmap #108, 2026-12-16).** On save the owner picks "Every 12 months" (default), "Every 24 months" or "No reminder"; the dashboard and the weekly reminder email then list the review when due. The hint reads "Your own choice: you get a reminder on the dashboard and in the weekly email. Not a legal requirement." (FR « Votre propre choix [...] Ce n'est pas une exigence légale. »). No source read: no law is cited because none is claimed. Check that the wording cannot read as a legal deadline.
  - **Policies as PDFs (roadmap #109 step 1, 2026-12-16).** An owner may upload up to 20 PDFs at once; each becomes a draft, and nothing is adopted before "Adopt all", with the same tick as above when a PDF replaces a template. The PDF is the policy: Complice does not read, change or summarize it; employees see the file itself and sign its SHA-256 fingerprint, which the proof certificate and the binder print. In Québec a PDF in English only is refused, from the same Charter s. 41 reading as above (no new source read); the page says "In Québec, choose French, or English and French, for each document given to staff.". Check: (1) that refusing English-only but accepting "both languages" on the owner's word (we do not check the file's language) is acceptable; (2) that signing a fingerprint of a file the employee viewed (not a text we rendered) is described fairly on the certificate ("SHA-256 fingerprint of the PDF file signed").
- **Trial emails (roadmap #50):** three emails to the owner during the 14-day trial (welcome, day 7, 2 days before it ends), with no unsubscribe link. I treat them as messages about the account the owner opened, which CASL exempts from the unsubscribe rule (from memory, CASL s. 6(6); **still unverified 2026-12-15:** laws-lois.justice.gc.ca refused automated reading, HTTP 403). The ending email names what the free plan keeps and links to the plans: ask whether that makes it a commercial message that needs an unsubscribe link.
- **Poster pack (roadmap #36):** a PDF with a cover and one page per poster that applies, from the same poster and obligation data as the Posters page (sources listed there and in roadmap #30); no new source was read. It does not copy any government poster: each page gives the official link and a QR code to it, because the right to redistribute the posters is not verified yet (roadmap #37). For a document the business prepares itself and that has no link of its own (its policies, the pay equity results in English), the page says there is no government poster and links to the obligation's first official source. Ask the lawyer to check that "why it is required" (the obligation's title and summary) is accurate for each poster, and whether the QuÃ©bec harassment policy, which must be "available" rather than posted, should be presented as something to display.
- **QuÃ©bec news items (roadmap #65, 2026-12-13):** four "What changed in QuÃ©bec law" items on the QuÃ©bec site (`src/Complice.Core/News/Content/quebec-*.json`). Sources read this run:
  - Minimum wage $16.60 and tip rate $13.30 since May 1, 2026, up $0.50 and $0.40, announced January 22, 2026: quebec.ca news release (https://www.quebec.ca/nouvelles/actualites/details/le-taux-general-du-salaire-minimum-passera-a-1660-lheure-le-1er-mai-2026-68123) and the CNESST minimum wage and tips pages (EN and FR). The earlier rate of $16.10 is from the release; the earlier tip rate is not stated, only the rise.
  - Prevention mechanisms since October 1, 2025 (RÃ¨glement sur les mÃ©canismes de prÃ©vention et de participation en Ã©tablissement): CNESST news release of October 1, 2025, and the CNESST guides for establishments of 19 or fewer and of 20 or more workers (PDF, read in full). "Develop an action plan, apply it without delay, update it every year" and "count the workers over one year" come from the guides. Not verified: how long a newly covered employer has to comply, so the item does not say.
  - Francization from 25 employees since June 1, 2025: the government's timeline of the Charter changes (PDF, "3 ans suivant la sanction (1er juin 2025)", Act 14 s. 83) and quebec.ca's obligations page (25 or more people over 6 months, register with the OQLF within the 6 months after; French for job offers, contracts, documents on working conditions and written communications to staff). The OQLF site was down during this run, so its own pages were not read.
  - CNESST wage statement (DÃ©claration des salaires): due "before March 15" every year, even with no wages paid, with a penalty and interest if late; the online service is closed until January 11, 2027. Source: the CNESST production-transmission page. The item shows March 14, 2027 as the deadline because the CNESST says "before March 15"; confirm whether a statement filed on March 15 is on time. That page does not say which year's wages are reported, so the item does not either.
  - Ask the lawyer whether the "what to do" steps of each item read as advice.
- **Partner pages (roadmaps #59 and #63, 2026-12-13):** /for-business-support and /for-accountants on each province's site. No legal source was used; the accountant plan wording reuses Terms Â§4 and the Clients page. To check: (1) "Complice pays no commission, fee or reward for recommending it", and the statement that linking does not make an organization a partner. No organization is named; types such as SADC and Small Business Enterprise Centres are given only as examples of who may link. (2) Whether the description offered for copying becomes a commercial electronic message under CASL when an organization reprints it in its own newsletter. From memory: no, since we do not send it.
- **Disclaimer:** check that the wording "general information, not legal advice" is enough, for example for the termination and vacation pay calculators.
- **Gender-neutral French (roadmap #54):** the French texts now use epicene or collective forms ("membre du personnel", "personne employÃ©e", "personne propriÃ©taire", "travailleuses et travailleurs"). Wording only; no meaning was meant to change. To check: (1) the French terms and privacy policy and the disclaimer ("une personne juriste" for "un avocat"; "la personne propriÃ©taire"; "les membres du personnel"); (2) the Ontario guides now say "personnes employÃ©es" where the ESA French says "employÃ©s", and "travailleuses et travailleurs" where the OHSA French says "travailleurs"; whether a quote of a threshold should keep the statute's word. Official titles were kept as written in the law: "dÃ©lÃ©guÃ© Ã  la santÃ© et Ã  la sÃ©curitÃ©" (OHSA), "agent de liaison" and "reprÃ©sentant en santÃ© et en sÃ©curitÃ©" (LSST), "relation avocat-client", and the titles of official courses and guides ("Sensibilisation des travailleurs Ã  la santÃ© et Ã  la sÃ©curitÃ©", "renseignements obligatoires pour les employÃ©s"). From memory, not checked against the statutes today: that these are the exact official titles. The policy template texts were changed afterwards by new versions (next item).
- **Gender-neutral policy templates (follow-up of roadmap #54):** new template versions 2026.2, published 2026-12-13, for Ontario `ohs_policy`, `violence_policy`, `harassment_policy`, `disconnect_policy`, `monitoring_policy` and QuÃ©bec `harassment_policy`, `prevention_program` (folders in `src/Complice.Database/LawChanges`). Only the French text and French field labels and hints changed; English and the blanks are the same as 2026.1. The lawyer should review these versions before real businesses adopt them, in particular: (1) the OHSA definitions of workplace violence and harassment, now "une travailleuse ou un travailleur" where the OHSA French says "un travailleur", and "Ã  cette personne" in the sexual-solicitation part; (2) "la personne mise en cause" for "l'auteur prÃ©sumÃ© du harcÃ¨lement" (Ontario and the QuÃ©bec "peu importe la personne qui les commet"); (3) "de refuser un travail en ayant des raisons de croire qu'il est dangereux" (OHSA s. 43, from memory); (4) "afin de pouvoir se libÃ©rer de l'exÃ©cution du travail" for the ESA s. 21.1.1 definition "afin d'Ãªtre libÃ©rÃ© de l'exÃ©cution du travail" (from memory; **partly verified 2026-12-15:** the English s. 21.1.1 read on e-Laws, "so as to be free from the performance of work"; the French text was not read); (5) "secouristes ayant reÃ§u la formation requise" in the QuÃ©bec prevention program. Kept as in the law: "dÃ©lÃ©guÃ© Ã  la santÃ© et Ã  la sÃ©curitÃ©", "comitÃ© mixte sur la santÃ© et la sÃ©curitÃ©", "agent de liaison en santÃ© et en sÃ©curitÃ©", "l'employeur". No source was re-read for this change; the statute wording cited above is from memory.
- **Eight more QuÃ©bec guides (roadmap #61), checked 2026-12-13.** LÃ©gis QuÃ©bec and Revenu QuÃ©bec refused automated reading and the OQLF site was down for maintenance, so no statute or regulation was read directly: each statute is cited as the governing text, but the facts come from the pages named below. Ask the lawyer to check each guide against the Acts.
  - **Hiring your first employee in QuÃ©bec** (`quebec-hiring-your-first-employee`): Revenu QuÃ©bec registration for source deductions (file number on registration or first remittance) and RL-1 slips by the last day of February come from Revenu QuÃ©bec pages as shown in search results, not read in full. The CNESST 60 days (and registering up to 30 days early) and the statement of wages before March 15 come from the CNESST pages, read today. The harassment policy, action plan, liaison officer and first aid kit repeat the existing QuÃ©bec rules (#28, #31). From memory: the list of deductions (income tax, QPP, QPIP) and that a self-employed person may count as a worker for the CNESST.
  - **CNESST registration** (`quebec-cnesst-registration`): "S'inscrire Ã  la CNESST" (60 days from the first worker's first day, up to 30 days before, late fees) and "Obligation de dÃ©clarer les salaires" (before March 15, even with no wages), read today. The 45 days after the last worker leaves and the penalty and interest come from CNESST pages as shown in search results. From memory: that the classification unit sets the premium rate, and that LATMP s. 290 is the registration section. **Verified 2026-12-15** on LÃ©gisQuÃ©bec (https://www.legisquebec.gouv.qc.ca/fr/document/lc/A-3.001): s. 290 is the registration section ("L'employeur qui commence ses activitÃ©s doit en aviser la Commission [...] dans le dÃ©lai prÃ©vus par rÃ¨glement"); the 60 days are in a regulation, not read.
  - **First aid** (`quebec-first-aid`): the kit table (1 to 25 workers: one small kit; 26 to 50: one medium or 2 small) from the CNESST "MatÃ©riel de premiers secours" page; the first aider table (1 for 50 or fewer per shift, 2 for 51 to 150, one more per additional hundred or part of a hundred; construction from 10 workers), the 16-hour course renewed every 3 years, the duty to post the names, the subsidy paid to the training provider and the employer paying wages and travel, from the CNESST leaflet DC 100-543, read today. The regulation itself was not read.
  - **Health and safety liaison officer** (`quebec-health-and-safety-liaison-officer`): the CNESST "Agent de liaison en santÃ© et en sÃ©curitÃ©" page, read today (19 workers or fewer during the year; chosen by the workers by consensus or vote; the employer acts if nobody volunteers; training; time off with pay; written recommendations answered within 30 days; complaint to the CNESST; no reprisals). The October 1, 2025 date is from the quebec.ca news already used in #31. The page gives no training length or deadline, and the guide gives none.
  - **Harassment complaint** (`quebec-harassment-complaint`): the 2-year limit from the last incident, free mediation and investigation, from the CNESST complaint page, read today. The employer's duty to take reasonable means to prevent harassment and to make it stop comes from a CNESST leaflet as shown in search results (LNT s. 81.19). The steps (receive through the named person, protect, impartial look at the facts, confidentiality, measures, keep the file) follow the policy elements the CNESST lists (#29); they are Complice's practical reading, not wording from the Act. The 45-day limit for a reprisal complaint was seen in a CNESST document but left out of the guide.
  - **Accident and incident register** (`quebec-accident-and-incident-register`): LATMP s. 280 as quoted in the CNESST register booklet (2019), read today; the first aider's duty to fill it in (first aid regulation s. 15), the content of an entry, signatures and keeping it near the kit, from the same booklet. Reporting serious accidents "as quickly as possible" and paying the day of the accident in full, from the CNESST page "DÃ©marche de l'employeur lors d'un accident du travail", read today; that page's dollar amount for material damage changes each year and is not repeated in the guide. From memory: that the employer must give the worker a copy of their entry and show the register to the CNESST on request (s. 280, as described in search results). **Verified 2026-12-15:** LATMP s. 280 read on LÃ©gisQuÃ©bec: the worker signs the entry, the register is made available to the Commission and a representative union, and the worker or their representative gets "sur demande" a copy of the extract that concerns them.
  - **French at 25 employees** (`quebec-francization-25-employees`): 25 people over 6 months and registration within the following 6 months from the quebec.ca language obligations page, read today; June 1, 2025 for businesses with 25 to 49 from the quebec.ca news. The 3 months to assess the use of French after the registration certificate, the francization program and the certificate come from the OQLF process page as shown in search results (the page itself was down). The note on public contracts, grants and job offer validation (since December 17, 2025, from a quebec.ca page in search results) was kept general. Not stated, from memory: the francization committee for 100 or more employees.
  - **The 1% training rule** (`quebec-1-percent-training-rule`): payroll over $2 million, 1% on eligible training or the shortfall paid to the Fund, payroll as reported for the Health Services Fund, reporting on the RLZ-1.S by the last day of February and carrying an excess forward, all from the Revenu QuÃ©bec page as shown in search results, not read in full. The CPMT guide on eligible expenditures was not read.
- **Optional sign-in with Google or Microsoft (added 2026-12-13).** The sign-in page may offer "Continue with Google" and "Continue with Microsoft" next to the email code (each only once the owner sets it up; design in `docs/design/sign-in-providers.md`). Only the verified email address is kept; no name, photo or provider key. The privacy policy (EN/FR) says so in Â§2, names Google and Microsoft in Â§5 (as services the person chooses, not our service providers) and mentions it in Â§7. Please check: (1) whether Google and Microsoft belong in Â§5 "Who processes it for us" or need their own paragraph, since they act under their own policies; (2) for QuÃ©bec, whether the person's choice of that button is enough as consent for Google or Microsoft learning that they use Complice, and whether it is a communication outside QuÃ©bec that needs the assessment of s. 17 of the private sector act (from memory: Act respecting the protection of personal information in the private sector, s. 17, as amended by Law 25); (3) whether Google's and Microsoft's own terms for sign-in clients (Google API Services User Data Policy, Microsoft identity platform terms) require extra wording in our privacy policy. Sources: none checked; all from memory.

- **Subcontractor guides and quiz question (roadmap #77, 2026-12-14).** Two free guides and one new set-up and quiz question, "Do you hire contractors or subcontractors?" (Ontario) / "Do you hire other businesses (subcontractors)?" (QuÃ©bec), whose "yes" points the quiz result to that province's guide; the answer is also asked in the business set-up and counted (`ops.UsageDaily`, event `quiz.answer`, no person). Facts behind epic #76; Mary's research `docs/research/subcontractor-documents-2026-12.md` Â§7 lists the same open points.
  - **QuÃ©bec** (`quebec-hiring-subcontractors`, FR `sous-traitance-attestation-conformite-cnesst`). **Read today:** the CNESST leaflet DC100-2037-4 (2026-09), "ConformitÃ© du dossier de l'employeur en matiÃ¨re de prime d'assurance" (liability for another employer's unpaid premiums, amount from the labour cost of the contract, footnote LATMP s. 316; the three services in MonEspace CNESST; only the contractor can request the validation; 14 days for the contractor to approve or object; "Seul ce document dÃ©gage l'employeur donneur d'ouvrage"; the CNESST may require payment before the attestation; the leaflet says it has no legal value); the CNESST pages "Services de vÃ©rification de conformitÃ©" and "Paiement de la cotisation due par un autre employeur" (French only); the RBQ "Check a contractor's licence" page (the register lists valid licence holders, classes and subclasses). **Not read:** LATMP s. 316 itself (LÃ©gis QuÃ©bec refuses automated reading); Revenu QuÃ©bec's construction-contracts page (HTTP 403): the $25,000 threshold and the duty to obtain and verify the subcontractor's attestation come from a search engine's summary of Revenu QuÃ©bec's own pages and from Mary's third-party sources (Mallette, CFIB), so the guide only says it in one note and sends the reader to Revenu QuÃ©bec. Please check: (1) that the end-of-contract attestation is the only release under s. 316 and how long the CNESST can claim (how long to keep it); (2) whether the Revenu QuÃ©bec attestation rule binds a business that is not a construction contractor; (3) that "any sector" is right for s. 316 (the leaflet says "employeur qui retient les services d'un autre employeur pour un contrat", with no sector limit); (4) the self-employed person with no employees (not an "employeur" for s. 316, but possibly a deemed worker under LATMP s. 9): the guide does not discuss it. **Verified 2026-12-15:** LATMP s. 316 read on LÃ©gisQuÃ©bec: "La Commission peut exiger de l'employeur qui retient les services d'un entrepreneur le paiement de la cotisation due par cet entrepreneur", amount from the share of the price that is labour cost, with a right to be repaid and to withhold. The Act says "entrepreneur", not "autre employeur" as the leaflet does: point (4) stays open. The end-of-contract attestation is not in s. 316 (CNESST practice).
  - **Ontario** (`wsib-clearance-certificate`, FR `certificat-decharge-cspaat`). **Read today:** WSIB "Questions and answers: Clearances" (valid up to 90 days, most expire on the 20th of February, May, August and November, a new one issued automatically in good standing, free, quick access without login, search by business name, verify a number; in construction a clearance before work begins and for its duration, an offence for both, maximum fine $100,000 under the WSIA; not required when a home's occupant or family hires the contractor); WSIB "Clearances" page (online services keep a contractor list and send reminder emails); operational policy 14-02-04 "Clearance Certificate" (applies to decisions from 2025-09-22, principals in any Schedule 1 or 2 industry, liability up to the labour portion of the contract(s), WSIA s. 141); operational policy 14-02-19 "Clearance Certificate in Construction" (failing to keep clearance records is an offence for the principal). **Not read:** WSIA s. 141 itself (ontario.ca/laws refused automated reading); the French WSIB pages were opened only to check that they exist. Please check: (1) the guide's advice to get a new clearance before each expiry for the whole contract outside construction (the policy speaks of the validity period; how often to check is our reading, not a stated rule); (2) whether a principal outside construction should also check before each payment, which some sources advise (from memory, not in the guide).

- **French language review of the legal pages (2026-12-14).** The French terms, privacy policy and disclaimer were revised for language only, meaning unchanged: the subjunctive after Â« ne garantit pas que Â» (Terms Â§9.1, the summary box, the disclaimer), Â« fonctionnalitÃ©s Â» for Â« fonctions Â», Â« raisons indÃ©pendantes de notre volontÃ© Â» for Â« hors de notre contrÃ´le Â» (Terms Â§8), Â« pour une entreprise cliente Â» (Terms Â§3), Â« Personnes qui visitent le site public Â» and Â« entreprises clientes Â» (Privacy Â§2), and non-breaking spaces before colons and inside guillemets. Please check two points found on the way, not changed:
  - **Deletion after closing: 30 or 90 days?** Privacy Â§6 (table) and Terms Â§10 say records are deleted within 90 days of closing; Privacy Â§8, the Help page and the account page (`AccountCloseDelete`, `ClosedBusinessText`) say 30 days. The app setting decides; the texts should say one number.
  - **Privacy Â§7, Ontario:** Â« le Commissaire Ã  la protection de la vie privÃ©e du Canada Â» names the federal officer (Â« commissaire Â» is Ã©picÃ¨ne); Â§8 names the Â« Commissariat Â». Confirm which one receives breach reports (from memory: reports go to the Office, the Commissariat).
  - Sources: OQLF Vitrine linguistique (spacing table and Â« Vendredi saint Â»), read today; the rest is grammar, no source needed.
- **Weekly guides, batch 1 (2026-12-14): sick days and overtime in each province.** Four free guides; topic choice and evidence in `docs/research/guide-topics-2026-12.md`. Every statement comes from a page opened on 2026-12-14; nothing is from memory except where noted.
  - **QuÃ©bec sick days** (`quebec-sick-days`, FR `conges-de-maladie-quebec`). **Read today:** CNESST "Maladie ou accident non liÃ© au travail" (FR) and "Non-work-related accident or illness" (EN): 26 weeks over 12 months, 2 paid days per calendar year after 3 months of uninterrupted service, calculated like the holiday indemnity, no carry-over or payout, splitting "pas prÃ©vu par la loi" (FR) but "if authorized by the employer, these days may be divided" (EN), no sanction for the absence, group or private insurance; the FR page also says "pour les 3 premiÃ¨res pÃ©riodes d'absence de 3 jours de suite ou moins par pÃ©riode de 12 mois, l'employeur ne peut pas exiger de document officiel, comme un billet mÃ©dical" (the EN page does not yet say it); CNESST "Family or parental obligations" (the 2 paid days are a total shared with family obligations); the CNESST interpretation guide, ss. 79.1 and 79.2 (EN; notice as soon as possible, reasons need not be written, document only if warranted, privacy; it does not yet show the 2025 medical-note limit); quebec.ca "RÃ©duction de la paperasse des mÃ©decins" (Bill 68, in force 2025-01-01: no medical note for the first 3 absences of 3 consecutive days or less per year; it says "annuellement" while the CNESST says "par pÃ©riode de 12 mois": the guide uses the CNESST wording). **Not read:** the Act itself, ss. 79.1, 79.2, 79.7 (LÃ©gis QuÃ©bec refuses automated reading, HTTP 403), so the amended text of s. 79.2 after Bill 68 was not seen. Please check: (1) the exact wording and counting period of the medical-note limit; (2) whether the employer may still ask for "other" proof (a sworn statement) for those 3 absences; (3) the advice to write the rules down is ours, not a legal duty.
  - **QuÃ©bec overtime** (`quebec-overtime-pay`, FR `heures-supplementaires-quebec`). **Read today:** CNESST "Overtime" (EN, FR at the same path in French): 40 hours, time and a half, shift premiums excluded, vacation and a holiday on a normal workday count as hours worked, banked time at the worker's request, the list of excluded workers; CNESST interpretation guide s. 55 (leave only at the employee's request, the employer decides, 12 months, paid with the final pay; the CNESST must show the hours were worked at the employer's request or knowledge; no averaging except s. 53), s. 53 and the "Staggered work hours" page (written agreement, up to 4 weeks, no week more than 10 hours over, free consent, 2 weeks' notice; otherwise CNESST authorization), s. 54 (exclusions; senior managers excluded from the whole Act by s. 3(6)); CNESST "Right to refuse to work overtime" (2 hours beyond usual daily hours, 14 hours in 24 (12 for flexible schedules), 50 hours a week unless staggered, the exceptions). **Not in the guide, not checked:** the right to refuse for family obligations (s. 122(6), from memory) and the 5-day schedule notice rule (only the refusal page's mention was read); special regular weeks set by regulation (the guide only says they exist). **Our advice, not a quoted duty:** "keep a record of the hours" (the register duty of the Regulation respecting a registration system was not read).
  - **Ontario sick days** (`ontario-sick-days`, FR `conges-de-maladie-ontario`). **Read today:** ontario.ca "Your guide to the Employment Standards Act: Sick leave" (updated 2026-02-05; fetched with a browser user agent because ontario.ca refused the automated reader): 3 unpaid days per calendar year after 2 consecutive weeks, no pro-rating, part day may count as a full day, oral notice, no medical note since 2024-10-28 (physician, registered nurse, psychologist), reasonable evidence, contract days count against ESA days, no carry-over, reprisal protection, medical information for accommodation or return to work still possible. The French page title was checked, not its full text. **Not read:** the ESA text itself (s. 50.0.1, from memory; the guide cites the Act's page without section numbers). Please check the French wording of the professions ("mÃ©decin, infirmiÃ¨re ou infirmier autorisÃ©, psychologue").
  - **Ontario overtime** (`ontario-overtime-pay`, FR `heures-supplementaires-ontario`). **Read today:** ontario.ca "Overtime pay" (updated 2026-02-05): 44 hours, 1Â½, no daily overtime, managers and supervisors, banked time by written or electronic agreement within 3 or 12 months, payment when the job ends (7 days or next pay day), averaging over 2 to 4 weeks, 2-year expiry without a union, no early revocation without both, waivers void, no lowering the rate; "Hours of work" (8 hours a day and 48 a week, written or electronic agreement, the latest information sheet and the acknowledgement statement, meal breaks not counted toward overtime); "Mandatory poster and information sheets" (links to the 2024-12-12 information sheet, EN and FR, both opened: HTTP 200). **Not checked:** whether a newer version of the information sheet exists after 2024-12-12; the exemptions in the special rules tool (the guide sends the reader there).

- **Weekly guides, batch 2 (2026-12-14): minimum wage, probation and breaks in each province.** Six free guides; topic choice in `docs/research/guide-topics-2026-12.md`. Every statement comes from a page opened on 2026-12-14 with curl (browser user agent); nothing is from memory except where noted. LÃ©gis QuÃ©bec and the ESA text on ontario.ca/laws were not read: the guides rely on the CNESST interpretation guide and the ontario.ca ESA guide.
  - **QuÃ©bec minimum wage** (`quebec-minimum-wage`, FR `salaire-minimum-quebec`). **Read today:** CNESST "Salaire minimum" (FR) and "Minimum wage" (EN): $16.60 general rate "actuellement", full and part time, benefits such as a car or housing do not count, piece and commission pay at least the hourly equivalent, no duty to raise a wage already above a new rate, the FAQ list of exceptions; CNESST "Salaire au pourboire" (FR and EN): $13.30, the four kinds of businesses, wage counted without tips; quebec.ca news of 2026-05-01 (+$0.50, 3.11 %, $16.60, tipped $13.30, a table with an increase every May since 2019, previous rate $16.10). **Next increase:** the quebec.ca news search on 2026-12-14 shows no announcement of a 2027 rate (the ministry's news before 2026-10-21 is archived after the change of government). The guide says no 2027 rate was announced as of 2026-12-14 and that increases have taken effect on May 1 since 2019 (a fact from the table, not a legal rule). **Recheck the guide** when the 2027 rate is announced. **Our advice, not a quoted duty:** keeping a record of hours.
  - **Ontario minimum wage** (`ontario-minimum-wage`, FR `salaire-minimum-ontario`). **Read today:** ontario.ca ESA guide "Minimum wage" (EN and FR, updated 2026-09-28): $17.95 general, $16.90 student, $19.70 homeworker from 2026-10-01 to 2027-09-30, the previous rates ($17.60, $16.60, $19.35), the student definition, compliance per pay period, commission top-up, room and board amounts ($2.55 a meal), a new rate published on or before April 1 and in force October 1, the split pay period, the three-hour rule; "Recent changes" (updated 2026-12-11): no minimum wage change listed. **Not checked:** the exemptions in the special rule tool (the guide sends the reader there).
  - **QuÃ©bec probation** (`quebec-probation-period`, FR `periode-de-probation-quebec`). **Read today:** CNESST interpretation guide s. 82 (written notice; a verbal or posted notice does not count unless the employee admits it; not an exclusive recourse, Civil Code art. 2091), s. 82.1 (no notice under 3 months of uninterrupted service, fixed-term expiry, serious fault, superior force), s. 93 (standards of public order; a clause below the standard is null) and s. 1(12) (uninterrupted service continues during leave and sick leave); CNESST complaint pages "prohibited practice" (examples, 45 days) and "dismissal without just and sufficient cause" (2 years, 45 days); CNESST "Temps travaillÃ©, pauses..." (any trial or training period required by the employer is paid). **Our reading, please check:** (1) that a contract probation longer than 3 months cannot remove the s. 82 notice (drawn from s. 93 and its example about a shorter notice); (2) the CNESST pages do not use the word "probation": the guide says what counts is uninterrupted service; (3) the prohibited-practice protection is described without a minimum service, which the CNESST page does not state either way; (4) the advice to raise concerns early and keep notes is ours.
  - **Ontario probation** (`ontario-probation-period`, FR `periode-de-probation-ontario`). **Read today:** ontario.ca ESA guide "Termination of employment" (EN and FR, updated 2026-07-23): 3 months of continuous employment, no reason required, reprisal examples, exemptions (wilful misconduct, construction, fixed term, under 3 months), how to deliver written notice, "minimum requirements" and greater common-law rights; "Hours of work" (a trial period is work since 2024-03-21); "Mandatory information for employees" (probationary employees count toward 25). **Our reading, please check:** "a contract cannot give less than the ESA" (from "minimum requirements"; ESA s. 5 itself was not read; **verified 2026-12-15:** ESA s. 5(1) read on e-Laws, no contracting out or waiving an employment standard, "void") and that a probation clause does not change the 3-month ESA threshold. The common-law effect of probation clauses is left to a lawyer on purpose.
  - **QuÃ©bec meal breaks** (`quebec-meal-breaks`, FR `pause-repas-quebec`). **Read today:** CNESST "Temps travaillÃ©, pauses et indemnitÃ© de prÃ©sence de 3 heures" (FR and EN): other breaks not mandatory but paid and counted if given, a 30-minute unpaid meal break after 5 consecutive hours, paid if the person must stay at their post, an appropriate and hygienic place, 32 consecutive hours of weekly rest, time required before or after a shift is paid, the 3-hour indemnity and its exceptions; CNESST interpretation guide s. 79 (FR; a collective agreement or decree may differ; the employer must give it; not paid if the person may not leave the building but is relieved of all work) and s. 78 (FR; weekly rest subject to staggering; farm workers may postpone it). The EN interpretation pages for ss. 78 and 79 answered HTTP 200 but were not read in full.
  - **Ontario eating periods and rest** (`ontario-eating-periods-and-rest`, FR `pauses-repas-et-repos-ontario`). **Read today:** ontario.ca ESA guide "Hours of work" (EN and FR; the page says updated 2024-07-08): a 30-minute eating period after 5 hours, split by oral or written agreement, unpaid unless the contract says so, not counted toward overtime; coffee breaks not required but paid at least minimum wage if the employee must stay; 11 consecutive hours off a day (cannot be agreed lower; on-call exception); 8 hours between shifts (13-hour and agreement exceptions); 24 hours a week or 48 in 2 weeks; 8 hours a day and 48 a week unless a written or electronic agreement after the information sheet; exceptional circumstances and non-examples. **Not checked:** which jobs are exempt (the guide sends the reader to the special rule tool).

- **Weekly guides, batch 3 (2026-12-14): food handler training, family leaves and tips in each province.** Six free guides; topic choice in `docs/research/guide-topics-2026-12.md`. Every statement comes from a page opened on 2026-12-14 with curl (browser user agent); nothing is from memory. This time LÃ©gis QuÃ©bec answered (HTTP 200): the Regulation respecting food (P-29, r. 1, "Ã  jour au 1er aoÃ»t 2026") and the Act respecting labour standards ("Ã  jour au 15 octobre 2026") were read in French. The Ontario regulation was read through the e-Laws API (consolidated from 2025-01-01, amended by O. Reg. 471/19 and 497/24); the Health Protection and Promotion Act itself was not read (cited only as the Act the regulation is made under).
  - **QuÃ©bec food handler training** (`quebec-food-handler-training`, FR `formation-hygiene-salubrite-alimentaires-quebec`). Staff side only, as asked (roadmap #82). **Read today:** RÃ¨glement sur les aliments ss. 2.2.4.1 (control entrusted to a holder of the manager certificate), 2.2.4.2 (option 1: the person in charge or one certified staff member present during operating hours; option 2: at least 10% of staff assigned to preparation or to washing food-contact equipment, the person in charge included), 2.2.4.3 (register, kept on site, 12 months after a person leaves), 2.2.4.4 and 2.2.4.5 (6 and 12 hours, 60% pass mark, ITAQ exam), 2.2.4.5.1 (equivalent certificates from elsewhere in Canada), 2.2.4.7 (2 or 3 years of experience to go straight to the exam); quebec.ca "Types de formation et inscription" (updated 2026-09-16: exemptions, the two options, the register template, exams in French or English), "Formation de manipulateur d'aliments" and "Formation de gestionnaire d'Ã©tablissement alimentaire" (updated 2025-08-28: certificate belongs to the person, valid for life), "Reconnaissance des acquis et Ã©quivalences", the restaurant permit page (since 2025-07-08 no manager number on a new permit application, the duty remains); montreal.ca "Inspection des aliments" (FR and EN: the City inspects as MAPAQ's agent). **Our reading, please check:** (1) the guide says "MAPAQ inspects" from the MontrÃ©al page (the City is its agent) and the permit page; no MAPAQ page about inspection itself was read; (2) the exemptions in the "Who" line are summarized from quebec.ca, not from s. 2.2.4.8 and 2.2.4.9 in detail. The MAPAQ information sheet for counting the 10% (PDF) was not read; the guide only says it exists. The English quebec.ca pages for most of these topics do not exist; the EN guide cites the French pages and says so. **Law watch:** montreal.ca is not a provincial site and is not watched by `tools/law-watch`.
  - **Ontario food handler certification** (`ontario-food-handler-certification`, FR `certification-manipulation-aliments-ontario`). Staff side only. **Read today:** O. Reg. 493/17 s. 1 (definitions of food handler, food handler training, food service premise; s. 1(2) the public health inspector of the health unit where the premise is), s. 2 (exemptions: boarding houses under 10 boarders, some religious, service club or fraternal events, farmers' market vendors), s. 6 (post inspection results as the inspector asks), s. 32 (one trained food handler or supervisor on site every operating hour of a food service premise), s. 33 (food handler hygiene duties); French title from the e-Laws API; ontario.ca "Food handler training and certification" (EN and FR, updated 2026-11-05: training by public health units or recognized commercial programs, all units accept listed programs after their equivalency date); "Public Health Unit locations" (EN and FR). **Note:** ontario.ca's overview says "food premises" must have a certified handler, but s. 32 applies to "food service premises"; the guide follows the regulation. **Left out:** how long a certificate stays valid (5 years is said by some health units, not by ontario.ca or the regulation): the guide tells the reader to ask the health unit or provider.
  - **QuÃ©bec family obligations and death** (`quebec-family-obligations-and-bereavement`, FR `obligations-familiales-et-deces-quebec`). **Read today:** LNT ss. 79.6.1 (family member), 79.7 (10 days; split into days, a day split only with consent; a document may be asked but not a medical certificate; first 2 days paid after 3 months, s. 62 formula), 79.8 and 79.8.1 (16, 36, 27 weeks; 104 weeks), 80, 80.1, 80.2 (death: 5 days with 2 paid; 1 unpaid day; notice); CNESST "Obligations parentales ou familiales" (FR and EN: 2 paid days per calendar year shared with illness and other reasons, not carried over or paid out, calculated like the holiday indemnity; the FR page states the no-medical-note rule, the EN page does not yet), "DÃ©cÃ¨s et funÃ©railles" (FR and EN: between the death and the funeral, any length of service and status), "Proches aidants" (FR; the professionals who attest caregiver status and the CNESST form). **Our reading, please check:** "per year" for the 10 days is written as "a year" (the Act says "par annÃ©e"); the paid days are "per calendar year" from the CNESST.
  - **Ontario family responsibility and bereavement leave** (`ontario-family-responsibility-and-bereavement-leave`, FR `obligations-familiales-et-deuil-ontario`). **Read today:** ontario.ca ESA guide "Family responsibility leave" and "Bereavement leave" (EN and FR, both updated 2026-02-05): 3 and 2 unpaid days per calendar year after 2 consecutive weeks, relatives covered, urgent matter examples, no pro-rating or carry-over, part day may count as a full day, oral notice, reasonable evidence, no medical note and no details of a relative's condition, contract days count against ESA days, one absence counts against only one leave, reprisal protection, professionals' special rule. **Not read:** the ESA text itself (the guide cites the Act's page without section numbers).
  - **QuÃ©bec tips** (`quebec-tips-and-tip-sharing`, FR `pourboires-et-partage-quebec`). **Read today:** LNT s. 50 (tip belongs to the employee; includes service charges, not administrative fees; employer gives collected tips in full; cannot impose sharing or intervene in a sharing agreement; indemnities under ss. 58, 62, 74, 76, 79.7, 80 and others calculated on wages plus tips declared or allocated under the Taxation Act) and s. 50.1 (no credit card fees charged to the employee); CNESST "Pourboire et convention de partage" (FR and EN: majority 50% + 1, verbal or written, employer must comply and may apply it if asked, new hires must follow it and it may be a condition of hiring, no keeping tips as discipline, template agreement); CNESST "Salaire au pourboire" (FR and EN: $13.30 "actuellement", the four kinds of businesses). **Left out:** income tax reporting of tips (Revenu QuÃ©bec, 8% allocation): out of scope, said so in the guide.
  - **Ontario tips** (`ontario-tips-and-tip-pooling`, FR `pourboires-et-mise-en-commun-ontario`). **Read today:** ontario.ca ESA guide "Tips or other gratuities" (EN and FR, updated 2024-07-08): definition, the credit card fee exclusion (greater of the card rate or 1.5%), no debit or other fees, tips are not wages, no deductions for spillage or breakage, no waiver, debt enforceable as wages, cash, cheque or direct deposit since 2024-06-21 with the account rules, reasonable time, the three allowed deductions, tip pool terms set by the employer without consent, participation as a condition of employment, contributions only from tips, managers, employer sharing conditions, posting and keeping the policy 3 years, collective agreements before 2016-06-10. **Our reading, please check:** step 2 says the employer "may keep" the credit card fee share; the page says that share is excluded from the definition of a tip.

- **Workplace poster guides (roadmap #90, 2026-12-15): direct links to each official poster, never a hosted copy.** Every statement comes from a page or file opened on 2026-12-15 with curl (browser user agent; no site refused); nothing is from memory. Complice does not host any poster: the right to redistribute is not verified, and a copy could go stale.
  - **Ontario** (`required-workplace-posters`, FR `affiches-obligatoires`, rewritten). **Read today:** ontario.ca "Posters required in the workplace" (EN updated 2025-07-21, FR "Affiches requises en milieu de travail" updated 2025-03-24): who posts what under the OHSA (poster, Act, JHSC names; policies over 5 regularly employed workers; conspicuous place or readily accessible electronic format with directions), the WSIB Form 82 and the annual WSIB summary on request, the ESA poster given within 30 days and no longer posted, the health and safety poster in English and the majority language on paper at least 8.5 x 11, private sellers' posters do not comply. **PDFs opened today:** health and safety poster EN/FR (`mltsd-prevention-poster-*-2020-07-22.pdf`, printed date February 2020), ESA poster EN/FR (`mlitsd-employment-standards-poster-*-2023-08-28.pdf`, "Version 9.0"), WSIB Form 82 EN/FR (`0082a_eng`/`0082b_fre_1234poster202601`, printed "0082A (01/2026)"/"0082B (01/2026)"); wsib.ca "In Case of Injury poster (Form 82)" EN (updated 2026-07-29) and FR "Affiche Â« En cas de lÃ©sion au travail Â» (document 82)" (the French name is "lÃ©sion", not "blessure" as the old guide said). ontario.ca "No smoking, no vaping signs for businesses" (EN and FR, updated 2021-09-23): employers and owners of an enclosed workplace post the signs at each entrance, exit and washroom; signs dated April 1, 2020; minimum 10 x 10 cm single, 15 x 20 cm combined; the combined sign PDFs EN/FR opened. ontario.ca "Guide for health and safety committees and representatives": JHSC where 20 or more workers are regularly employed (s. 9(2)(a)), with other cases. Please confirm the no smoking signs belong in this list (Smoke-Free Ontario Act, 2017 and O. Reg. 268/18 not read today, only the ministry page).
  - **QuÃ©bec** (`quebec-required-workplace-posters`, FR `affiches-obligatoires-quebec`, new, QuÃ©bec site only). **Read today on LÃ©gisQuÃ©bec (version of 2026-12-14):** RÃ¨glement sur les normes minimales de premiers secours et de premiers soins ss. 13 (signs to the kits) and 14 (poster with the first aiders' workplace, function and name; hard hat with a cross on construction sites); LSST ss. 68 (committee from 20 workers) and 80 (post the committee members' names); LNT ss. 81.19 (policy adopted and made available) and 87 (hand out any information document the CNESST provides); Loi sur l'Ã©quitÃ© salariale ss. 4 (10 employees or more), 14 (post or hand out documents at the CNESST's request), 35, 75 and 76.3 (results posted 60 days); Loi concernant la lutte contre le tabagisme ss. 2 (para. 9: workplaces, except in a dwelling, among the enclosed places where smoking is prohibited) and 10 (signs showing where smoking is prohibited). **CNESST pages read today:** "Affiche - Premiers secours" (DC900-801, 2021-01-18, French; PDF opened), "La formation Secourisme en milieu de travail" (employer obligations, post the first aiders' names), "Politique de prÃ©vention et de prise en charge du harcÃ¨lement psychologique" (post it or share it online) and its "ModÃ¨le de politique" (DC1000-304-2, 2025-09-03, DOCX), "Afficher les rÃ©sultats â€“ entreprises de 10 Ã  49" (60 days, dated, then a second posting within 30 days; digital posting only with easy access to a device, without asking permission) and its "ModÃ¨le d'affichage â€“ 10 Ã  49" (2022-03-31, DOCX), "Premier affichage des rÃ©sultats â€“ entreprises de 50 et plus", "Afficher les rÃ©sultats de l'Ã©valuation du maintien" (60 days plus a second 60 days; MonÃ‰quitÃ©Salariale produces the postings). **MSSS (publications.msss.gouv.qc.ca):** poster "Interdiction de fumer et de vapoter avec logos officiels" (19-534-03W, 8.5 x 11, last updated 2019-09-26; PDF opened) and its terms: full reproduction of the templates allowed without changes. No CDPDJ page was used: no poster obligation from the Commission des droits de la personne was found. To confirm: whether an employer who does not "operate" the premises (a tenant in a shared building) is the "exploitant" under s. 10 of the Tobacco Control Act; and that the CNESST publishes no general poster every QuÃ©bec employer must display (none was found today; the guide does not claim there is none).

- **Sources moved, found by the law watch (2026-12-14):** the Ã‰ducaloi article that was the second source of the QuÃ©bec rule "French at work" (`french_at_work`) is gone (HTTP 404); it is replaced by the government page "Obligations des commerces, des entreprises, des ordres professionnels et de l'Administration en matiÃ¨re de langue franÃ§aise" on quebec.ca (section "Obligations des entreprises en tant qu'employeurs": the right to work in French, written communications, job offers and contracts in French, the reasonable steps before requiring another language), opened today. The first source stays the Charter of the French language, chapter VI (LÃ©gis QuÃ©bec, not opened: HTTP 403). The rule's summary was not changed; please confirm it still matches that page. Eleven other official pages moved (CNESST, Revenu QuÃ©bec, ontario.ca, WSIB): only the links were updated, each new address opened today; the text we wrote from them was not changed. The OQLF francization page (`/francisation/entreprises/entreprises_plus/demarche.html`) was not changed: the whole OQLF site was in planned maintenance today and sent every address to its home page, and the short address that the QuÃ©bec government gives for the francization process (on QuÃ©bec.ca) still sends to that page. Check it once the OQLF site is back.

- **Wording review (legal checker, 2026-12-15): "may apply", no recommendation, no compliance promise.** Changed in both languages, wording only: the obligations list title, the quiz result line, the quiz intro, description and button, and the calls to action of the tools and guides now say the rules "may apply" / Â« peuvent s'appliquer Â»; the policy badge "Required for your business" is now "Required, based on your answers" / Â« Obligatoire selon vos rÃ©ponses Â», and "Not required by your answers, but recommended" lost "but recommended" (Complice does not recommend policies); "Know exactly what applies to your business" is now "See what may apply to your business"; the job posting checker no longer says Complice lists "every" Ontario rule; accountant invitations say "help {business} keep up with" the rules instead of "keep it compliant"; the poster pack says what the business "may have to display"; the template disclaimer adds "Check it against the official sources [...]: adopting it is your decision"; the two QuÃ©bec harassment guides say the template is "built on the elements the CNESST lists" instead of "every required part"; the quiz's headcount hint now says each law counts in its own way (for example, workers "regularly employed") and to check the rule's official source near a threshold. **Left for the Director:** the binder title "Workplace compliance binder" / Â« Cahier de conformitÃ© Â» and the QuÃ©bec tagline "compliance sidekick" / Â« complice en conformitÃ© Â» (they name a field, not a promise, but read close to one); "Every policy template, updated when the law changes" (a promise about updates, covered by the terms); showing each obligation's official source and the answer that triggered it directly in the dashboard list and the quiz result (today the threshold is in the summary and the sources are one click away on the obligation page: a code change, not wording).

### Proof that holds up (#93): questions from the design

From Winston's design (docs/design/proof-that-holds-up.md), 2026-12-15. **All article references are from memory**: the legal checker verifies them before a professional reads this. Receipts by email (slice 3) and the sealed nightly copy (slice 6) are not built yet; the certificate, receipt download and journal are being built now.

- **Proof that holds up (roadmap #93, 2026-12-15).** What Complice will give once all slices are built: (1) a signature certificate the owner
  prints (who, policy and version, date and time, how the link reached the person, language, quiz, IP address and
  browser, SHA-256 fingerprint, the exact text as an annex and as a text file whose SHA-256 equals the fingerprint);
  (2) a receipt emailed to the employee after each signing session, with the exact text attached, and a notice to the
  employee when the employer records a paper signature; (3) a journal of events where each entry carries the
  fingerprint of the one before, sealed nightly in storage that cannot be changed for 7 years. **Questions for the
  lawyer or notary:**
  1. Does the typed-name signature through a personal emailed link, with the records above, meet: QuÃ©bec, Act to
     establish a legal framework for information technology, CQLR c. C-1.1, s. 5 and 6 (integrity of a document), s. 39
     (signature of a technology-based document); Civil Code of QuÃ©bec, art. 2827 (what a signature is) and art. 2860
     (best evidence, the original); Ontario, Electronic Commerce Act, 2000, S.O. 2000, c. 17, s. 11 (electronic
     signatures); Evidence Act, R.S.O. 1990, c. E.23, s. 34.1 (electronic records, integrity of the system)?
  2. Do the hash chain and the sealed nightly copy help show integrity under C-1.1 s. 6 and 7 and Civil Code art. 2840
     (from memory: integrity presumed unless contested) and Evidence Act s. 34.1(5)-(6) (from memory: presumption of
     integrity of the electronic records system)? Is the certificate, printed from Complice, acceptable as a copy or
     a transfer of the record (C-1.1 s. 12 to 17), or should the owner also keep the export?
  3. Paper signature recorded by the employer: does the notice emailed to the employee strengthen it, and should
     the scan be required?
  4. The receipt goes to the address on file, often a work address the employee loses on leaving. Is that enough as
     "giving a copy", or should we ask whether to also send it to a personal address?
  5. Retention: signatures and the journal are deleted 30 days after a business closes its account (the owner gets the
     full export). Do employers' own retention duties (for example the 2 years after a harassment case in QuÃ©bec,
     records under the Ontario OHSA) mean the closing email should say more about keeping the export? The nightly
     sealed copies keep only a business number, a count and a fingerprint for 7 years: confirm this is not personal
     information under CQLR c. P-39.1 and PIPEDA.
  6. Receipts and paper notices are transactional messages about a job task, with no unsubscribe link: confirm they
     are not commercial electronic messages under Canada's anti-spam legislation (S.C. 2010, c. 23).

- **Certificate and receipt as built (#93 slices 1 and 2, 2026-12-15).** Questions added by the developer, all to check:
  1. The certificate wording: "What Complice recorded for this signature, taken from the business's records", the facts listed and the "How to check" steps. It never says legally valid, never mentions courts, never says the business complies (a test blocks those words).
  2. Paper signatures: the certificate prints the rebuilt text of that version and states the signed sheet is the original; the scan fingerprint is the one taken at upload when it exists, otherwise today's file hash, and it says which.
  3. The receipt is downloadable while the link is valid (30 days) or printed by the owner from the person's page; nothing proves the employee received it until the receipt email (slice 3). Is offering it enough as "giving a copy"?
  4. The certificate shows the IP address and browser (the receipt does not). Should it say what the IP address is used for (Law 25)?
  5. For links, the certificate states only whether the employer's Complice account was open in the browser used to sign, and that Complice does not know whose device it was. Check this wording, and whether recording it helps or hurts.

- **Contracts signed like policies (#102, 2026-12-16).** The owner uploads their own PDF contract; each person and then the owner put drawn or typed initials on every page and a drawn or typed signature; Complice keeps the original unchanged (SHA-256 at upload) and builds a signed copy: the original's pages with the initials and date stamped in the bottom-right margin, plus a certificate page (names, times, method, original fingerprint, journal entries). The signed copy's own fingerprint is recorded in the journal and shown on the contract page (it cannot be printed inside itself). The copy is emailed to the person and the countersigning user only (attached up to 7 MB, otherwise a download link), never to Complice. **All references from memory; to check:**
  1. New wording shown to owners (EN/FR): "This is your own document. Complice does not review or comment on its content; it records who signed which exact file and when." / "Ce document est le vÃ´tre. Complice n'en examine pas le contenu et ne le commente pas. Il consigne qui a signÃ© quel fichier exact, et quand." Also the guide note "Complice does not review or comment on your contracts and cannot guarantee that they comply with the law." and the email line "Keep this copy: it is your signed contract." / "Gardez cette copie : c'est votre contrat signÃ©."
  2. Signer confirmation: "I have read this document and I sign it." / "J'ai lu ce document et je le signe." Is a drawn mark plus a typed name through a personal link a signature under Civil Code art. 2827 and C-1.1 s. 39 (QuÃ©bec) and Electronic Commerce Act, 2000 s. 11 (Ontario)? Same question for a typed-only signature.
  3. Integrity: the stamped copy is a new document derived from the original; is citing the original's fingerprint on the certificate, keeping the original byte-identical, and recording the copy's fingerprint in the journal enough under C-1.1 s. 6, 7 and 17 (transfer of a document) and Evidence Act s. 34.1?
  4. Initials per page, with the time of each: does the record of "initials on every page" add anything in law, or only follow habit? The certificate does not say it does.
  5. Retention: contracts, marks and signed copies are deleted with the business (30 days after closing); the export includes them. Same questions as #93 point 5.

## 3. Settings to fill in

Until the privacy address is set, the pages show a highlighted *[to be completed: â€¦]* placeholder.

| Setting | What it is | Example |
|---|---|---|
| `Legal:OperatorNames:QC` / `:ON` (or `Legal:OperatorName`) | Optional: the legal name shown only in the terms' "Who we are" line; no address anywhere | "9999-9999 QuÃ©bec inc." |
| `Legal:PrivacyEmail` | The address for privacy requests | privacy@ your domain |
| `Legal:PrivacyEmails:QC` | The privacy address shown on the QuÃ©bec site (its own domain); without it, the QuÃ©bec site shows `Legal:PrivacyEmail` | confidentialite@complicequebec.ca |
| `Newsletter:MailingAddress` | The postal address in every newsletter and tool-result email (CASL), never on the pages; both stay off until it is set | A PO box |
| `Support:Email` | Where contact-form messages are sent (they are also stored in the database) | support@ your domain |
| `Legal:Reviewed` | Set to `true` after the lawyer's review; this hides the draft notice | `true` |

In development, set them with user-secrets. In production, set them as app settings.

## 4. What the app already does to match the texts

- **Deleting old data:** a daily job (`ops.Retention_Purge`) deletes:
  - sign-in codes 30 days after they expire;
  - sent or failed emails after 90 days;
  - newsletter sign-ups never confirmed after 30 days;
  - tool-email counters after 30 days;
  - contact-form messages after 1 year;
  - pilot programme applications after 1 year;
  - support emails: the text after 90 days, the ticket after 1 year (roadmap #80);
  - the app's error log (`ops.AppError`) 30 days after an error was last seen, matching the 30 days the privacy policy gives for logs.
- **Usage counts:** `ops.UsageDaily` counts events per day (tool results, accounts, adopted policies, signatures, subscriptions) with no person or business attached. Privacy Â§2 says so.
- **Email contents:** sign-in codes and tool results lose their body as soon as they are sent.
- **Data separation:** each business's data is separated in the database by row-level security.
- **Newsletter:** sign-up uses double opt-in and keeps a record of consent. Every email has an unsubscribe link and the one-click unsubscribe headers.
- **Sign-in page:** it states that continuing means accepting the terms and the privacy policy.
- **Employee import (roadmap #42):** the uploaded spreadsheet is read in memory and never stored; only the people the owner confirms are saved, with the same fields as the add form.
- **Report a problem (roadmap #43):** the contact form also keeps the page the person wrote from and, after a crash, a short reference code (`E-` plus 6 characters, derived from the error type and place, never from personal data). The privacy policy now lists both; they are deleted with the message after 1 year.
- **Name "Complice" (Director decision 2026-12-13):** before the public launch (R2), check that no registered Canadian trademark conflicts with "Complice" for software or compliance services (CIPO trademarks database). Nothing was searched yet; the French meaning "accomplice" was weighed and accepted. If there is a conflict, rename before launch.
- **Marketing and pilot recruiting (docs/marketing/acquisition-plan.md, 2026-12-13):** to check before any outreach is sent: CASL rules for the cold emails to accounting firms and the newsletter (personal/business relationship exemptions, s. 6(5); content of a commercial message, s. 6(2); penalties, s. 20); B2B phone calls and the National Do Not Call List rules; using names and images of pilot businesses in testimonials (Civil Code of QuÃ©bec art. 36) and testimonials under the Competition Act; CPA ethics rules before any referral reward to accountants (#49); the OHSA s. 32.0.1 threshold quoted in the English pitch (**verified 2026-12-15** on e-Laws: the violence and harassment policies are for every employer; written form and posting do not apply when "the number of workers regularly employed at the workplace is five or fewer, unless an inspector orders otherwise", s. 32.0.1(3)). All from memory (Clio); sources from the repo: ObligationsQuebec.sql, docs/marketing/videos.
- **How did you hear about Complice? (roadmap #57):** the business set-up asks this optional question (a fixed list: search engine, AI assistant, accountant, word of mouth, social media or YouTube, business association, other; no free text). The answer is stored on the business (`tenant.Tenant.HeardFrom`), not on the person, is part of the business's data export and is deleted with the business. The admin page only shows counts and rates per month and per answer. Privacy Â§2 (EN and FR) now names it and why we count it. To check: that a business-level marketing answer needs no separate consent under PIPEDA or QuÃ©bec's private-sector act (we treat it as information about the business, not about a person, and it is optional); no source was looked up for this, it is our reading.
- **Pilot programme page, form and banner (roadmap #58, 2026-12-14):** each province's site has a pilot page (`/en/pilot`, `/fr/pilot`) from the acquisition plan's text (section 4.3), with a short application form: business name, contact name, work email, number of employees (band), sector, and "What do you hope Complice will help you fix?". A required, unchecked box: "I agree that Complice may contact me at this email address about this pilot application only. I will not be added to the newsletter or any other mailing." (FR: Â« J'accepte que Complice me joigne Ã  cette adresse courriel uniquement au sujet de cette demande au programme pilote. Cet accord ne m'inscrit ni Ã  l'infolettre ni Ã  aucun autre envoi. Â»). The words shown are stored with each application (`ops.PilotApplication.ConsentText`), kept 1 year, then deleted by `ops.Retention_Purge`; privacy Â§2 and Â§6 (EN and FR) now list them. A dismissible banner on public pages links to the page; closing it is remembered in the browser's local storage only (privacy Â§2, technical information). The page says Complice gives information and tools, not legal advice, and that taking part does not make a business compliant. **Left out on purpose:** the plan's "50% off for 3 months if you continue" (a proposal John has not decided; it would be a price promise) and "the site's legal texts are under review during the pilot" (no longer true since the owner's decision of 2026-12-14). To check: that this consent is enough under CASL to send the pilot's weekly 3-question emails and the end-of-pilot call invitation (we read them as replies to the person's own request, s. 6(6) and the inquiry/application implied consent of s. 10(9)(b), from memory, no source opened); whether these emails must still carry the sender identification and unsubscribe mechanism of s. 6(2) (we think not if they are not commercial electronic messages, our reading); the plain-words pilot terms that accepted pilots sign (release plan R1, not written yet); and whether a 1-year retention fits declined applications (our choice, the same as contact messages).
- **Pilot terms in plain words (release plan R1, 2026-12-14):** `docs/marketing/pilot-terms.md` (EN and FR, version 2026-12-14), sent in the acceptance email; the business agrees by replying "I agree" / Â« J'accepte Â» (`docs/releases/pilot-playbook.md`). They say: 4 free weeks from the first call, every paid feature, help setting up; two 20-minute calls, 3 weekly questions by email, "Report a problem"; quotes without the name allowed by joining, quotes by name only with a separate written OK that can be withdrawn; we look at which steps the business finished and when; no card, so no automatic charge; at the end subscribe, move to the free plan or leave (download from My account, close, deletion per the privacy policy); either side may end the pilot at any time; not legal advice; the regular terms, disclaimer and privacy policy apply, and the pilot terms prevail for the pilot where they differ. No discount is promised (PM recommendation, Director to decide). To check, all our reading, no source looked up: (1) whether an email reply "I agree" is enough written agreement, and whether the pilot terms fit the terms' "entire agreement" clause (Terms Â§13 does not name them; we say they add to the terms); (2) whether anonymous quotes may be used on the strength of joining alone, and whether a quote "without the name" can still identify a small business in a small town (Civil Code of QuÃ©bec art. 36 and 35, from memory; QuÃ©bec private-sector act on de-identified information, from memory); (3) whether looking at a pilot's progress (dates of the first adopted policy and first signature) fits the privacy policy's purposes as written, or needs a line in the privacy policy (for QuÃ©bec, the private-sector act's purposes rule, from memory); (4) testimonials from pilots must say the pilot was free (Competition Act, from memory, already listed above); (5) the release plan's R1 entry still asks pilots to accept that "the legal texts are drafts", which is no longer true since #78; the pilot terms leave it out.
- **Extending a trial (roadmap #56):** the operator can extend a business's free trial from the admin page (for example 4 weeks for the pilot businesses). It is recorded with the operator's sign-in email, the days and the old and new end (`ops.TrialExtension`), deleted with the business. To check: that the terms' wording on the 14-day trial allows a longer trial offered to some businesses (no source looked up).
- **Accepting the terms before buying (Director decision 2026-12-13):** every form that starts a Stripe Checkout (subscribe on the plan page, buy a policy once on the plan page or the policies page, the accountant plan on the clients page) has a required checkbox: "I understand that Complice gives information and tools, not legal advice. I check that the documents fit my business, and I accept the terms of service." (FR: Â« Je comprends que Complice donne de l'information et des outils, et non des conseils juridiques. Je vÃ©rifie que les documents conviennent Ã  mon entreprise et j'accepte les conditions d'utilisation. Â»), linked to the terms. The server refuses to start the Checkout without it. Each acceptance is kept in `billing.PurchaseAcceptance`: the business (or the accountant's practice), the signed-in person, the time (UTC), the terms version (`LegalInfo.Updated`), the language shown and what was bought; it is part of the business's data export and deleted with the business. To check: that a checkbox before payment, with this record, is enough to make the terms binding for these online contracts (Ontario Consumer Protection Act, 2002 and QuÃ©bec Consumer Protection Act distance-contract rules if a buyer counts as a consumer; QuÃ©bec Charter of the French language s. 55 for contracts of adhesion in French); whether the link should say "terms of use" (the page's title) rather than "terms of service" (the wording of the decision); whether the record must be kept for a set time after the business is deleted. No source was looked up; this is our reading.
- **Stripe's own terms checkbox (`Stripe:RequireTermsConsent`):** Stripe Checkout can also show "I agree to the terms of service" (`consent_collection[terms_of_service]=required`). It is off by default because Stripe refuses it until the Stripe account has a terms of service URL (Stripe Dashboard, Settings, Public details). Once the terms URL is set there, set `Stripe:RequireTermsConsent` to `true`. Source: Stripe Checkout documentation on collecting terms of service consent (from memory, not opened).
- **QuÃ©bec harassment complaint kit (roadmap #70, 2026-12-13):** on the QuÃ©bec site, the app's complaint kit shows the QuÃ©bec complaint guide (`quebec-harassment-complaint`, rewritten for this kit), a QuÃ©bec timeline, the official sources and six printable forms and letters in French and English (complaint or report form, acknowledgement of receipt, interview notes, letters of conclusions to the person who complained and to the person complained about, file checklist). Ontario keeps its OHSA kit. **Checked today on official pages:** LNT s. 123.7 (2 years from the last incident), s. 123.6 (written complaint, non-profit organizations, CDPDJ for discrimination), s. 81.20 (collective agreements: sections deemed part of them, the union route), s. 123.15 (the Tribunal's orders), s. 81.18 (definition, a single serious incident), all read in the CNESST interpretation guide of the Act (English), not in LÃ©gis QuÃ©bec, which refused automated reading (HTTP 403) in both languages; the employer's duty to take reasonable action and to stop the harassment once aware (s. 81.19) also from that guide and the CNESST "PrÃ©venir le harcÃ¨lement et intervenir" page; the policy content and "dÃ©lai de conservation d'au moins 2 ans" from the CNESST policy page; "dans les meilleurs dÃ©lais", support, follow-up with the person who reported, and no reprisals from the CNESST policy-writing help page; the 2-year limit and the CNESST process (mediation, investigation, Tribunal) from the CNESST complaint page (English and French); 45 days for a prohibited-practice complaint, including reprisals for reporting harassment or helping with a complaint, from the CNESST prohibited practice page. **Complice's reading, not in the sources:** the acknowledgement of receipt (no source requires one); an outside investigator when the complaint is about the owner or someone with authority over the person named; written conclusions to both people (the Act does not require writing, unlike Ontario); the "keep until" date counted 2 years from the day the conclusions were sent (the CNESST does not say from when); temporary measures such as separate schedules. The case tracker still shows planning targets of 90 and 10 days (the Ontario Code of Practice numbers); on the QuÃ©bec site they are labelled as Complice's targets, not QuÃ©bec law. The interpretation guide's text of s. 81.19 showed only the 2018 amendment; please confirm the current wording after the 2024 amendments (2024, c. 4) and whether the letters' wording (founded, partly founded, not founded; confidentiality exceptions) suits QuÃ©bec practice. **Rechecked 2026-12-14 (roadmap #84):** all source links answer. LÃ©gis QuÃ©bec still refuses automated reading (HTTP 403), so the Act is cited by reference. The CNESST model policy (DOCX DC1000-304-2, 2025-09-03) says an investigation is done "sans tarder et de faÃ§on objective, neutre et impartiale" and goes to an outside resource "si les ressources Ã  l'interne ne sont pas disponibles ou si elles n'ont pas les compÃ©tences requises", and that the people concerned "seront informÃ©es de la conclusion". It also says following the policy does not prevent a CNESST recourse. The CNESST employer guide (DC200-1003-1, 2025-01) says "Intervenez le plus rapidement possible". The guide steps and the file checklist now follow that wording: the outside investigator is tied to the lack of internal resources or skills, not to the complaint being about the owner, and "in writing" was dropped from the decide step. The letters of conclusions stay as an optional written record.
- **Pricing page, "no contract" and the comparison by kind of tool (roadmap #71, 2026-12-14):** a public page `/pricing` (FR Â« Tarifs et forfaits Â») on each province's site shows the plans, a "No contract" box and a table comparing Complice with kinds of tools (free government models, template and policy sites, HR software and HR advice services, an HR consultant or a lawyer). It names no product or company. **What "no contract" rests on:** the terms, section 4 (cancel at any time from the billing page, the plan stays active until the end of the month or year already paid, then the free plan; a started period is not refunded except where the law requires it; 30 days' notice of a new price) and the Stripe Customer Portal settings in `scripts/stripe-setup.ps1` (`subscription_cancel` enabled, `mode=at_period_end`); a test checks both. "Without a credit card" for the 14-day trial follows the sign-up, which asks for no card. **Facts about the other kinds of tools** come from docs/research/competitors-2026-12.md (Mary, 2026-12-13): prices "about $6 to $55 per employee a month" (the lowest is a third-party figure, the highest a vendor page), "HR advice plans from about $280 a month" (one vendor's FAQ page), "about $1,700 a year for a full library" (one vendor's price page), "some advice services ask for 1 to 5 years" (two vendors' own pages); the page labels them as ranges seen on published price pages in December 2026, before tax. The other cells ("rarely", "often", "varies", "not usually") are our general reading, not measured. **Government models, checked today on official pages:** the CNESST harassment policy page offers a model policy (Word, DC1000-304-2, published 2025-09-03) and help writing it; the CNESST prevention program page explains the content and links guides (its program form is "pas encore disponible"). The Ontario Code of Practice to address workplace harassment (a sample policy and program) and the ministry's free awareness modules were not re-read today (ontario.ca refused automated reading, HTTP 403); they are the sources the app already cites. **To check:** that the comparison meets the Competition Act's rules on false or misleading representations (s. 52 and 74.01, general impression test) and on ordinary price claims, even with no competitor named; that a comparison by category with price ranges needs no further substantiation file than the research note; QuÃ©bec Consumer Protection Act s. 219 and following if a buyer counts as a consumer; that "No contract" is accurate wording when the terms of use are themselves a contract (we mean no minimum term; the page says "There is no minimum term"). From memory: the Competition Act sections named here.
- **Promise when the law changes (roadmap #72, 2026-12-14):** the home page says "When the law changes, we publish an updated template and email you what changed and who must sign again. Information and tools, not legal advice." (FR: Â« Quand la loi change, nous publions un modÃ¨le mis Ã  jour et vous Ã©crivons pour dire ce qui a changÃ© et qui doit signer de nouveau. De l'information et des outils, pas des conseils juridiques. Â»), and the plan page lists the email as a feature. It promises updated templates and a notice, never compliance. The notice goes to each person of the business who keeps reminder emails on (same one-click unsubscribe as the weekly reminder, CASL s. 11 from memory) and says who will be asked to sign the new version once adopted. To check: that "when the law changes, we publish an updated template" does not read as a guarantee that every change is caught or caught in time (the terms should say templates are updated on a best-effort basis); that the notice is a transactional message about a service the business uses, not a commercial electronic message (CASL s. 6(6), from memory). No source was looked up.
- **Staff without an email address: a link to text, a QR code, a signature on paper (QA-002, 2026-12-14):** on each policy's page the owner can show one employee's personal signing link (the same single-use link as the email, valid 30 days, only its hash stored) to send by text message or WhatsApp, or as a QR code the employee scans; nothing is sent by Complice and no outside service is used. The owner can also record that an employee signed on paper: the date written on the sheet (between the adoption of the version in force and today), the language of the text read, and optionally the scanned or photographed signed sheet (PDF, PNG or JPEG up to 5 MB). Complice keeps who recorded it and when, and who removed a record entered by mistake and when (`tenant.PaperSignature`; part of the business export with the files, deleted with the business). It counts as a signature (same rule as electronic signatures: a new wording in the language read must be signed again), but the policy page and the binder always show it as "Signed on paper on â€¦, recorded by â€¦ on â€¦", never as an electronic signature. A printable one-page sign-off sheet per policy (`/app/signoffsheet/{code}`) says: "By signing below, I confirm that I received and read the policy "â€¦" of â€¦, in the version named above, and that I can ask questions about it." (FR: Â« En signant ci-dessous, je confirme avoir reÃ§u et lu la politique Â« â€¦ Â» de â€¦, dans la version indiquÃ©e ci-dessus, et pouvoir poser des questions Ã  son sujet. Â»). **To check:** the evidential value of a paper signature that the employer only records in Complice (Complice holds the employer's statement and, if uploaded, a copy of the sheet; the original stays with the employer and should be kept), compared with the electronic signature through the link (typed name, time, IP address and the SHA-256 of the exact text read); for QuÃ©bec, the Act to establish a legal framework for information technology (CQLR c. C-1.1: technology neutrality and equal legal value of a document whatever its medium, s. 2 and 5; signature of a technology-based document, s. 39; a copy or transferred document and its integrity, s. 12 to 17) and the Civil Code of QuÃ©bec (art. 2827, what a signature is; art. 2826 and following, private writings); for Ontario, the Electronic Commerce Act, 2000 (S.O. 2000, c. 17: electronic signatures, s. 11; use of electronic documents is not mandatory, s. 3) and the Evidence Act (R.S.O. 1990, c. E.23, s. 34.1, electronic records); whether the scan of the sheet should be required rather than optional; whether the employee should confirm the language of the text they read; whether a sign-off sheet listing several people's names and signatures on one page is acceptable for privacy (each person sees who else signed). **All the statute references here are from memory:** LÃ©gis QuÃ©bec and ontario.ca refused automated reading again today (HTTP 403), so no official text was opened for this note. **Verified 2026-12-15:** C-1.1 s. 2 (choice of medium), s. 5 (same legal value when integrity is ensured) and s. 39 (signature by any process meeting art. 2827; binding on a technology-based document when integrity is ensured and the link between signature and document is maintained), Civil Code art. 2827 ("l'apposition qu'une personne fait Ã  un acte de son nom [...] pour manifester son consentement"), Ontario Electronic Commerce Act, 2000 s. 11(1) ("a legal requirement that a document be signed is satisfied by an electronic signature", subject to (3) and (4)) and Evidence Act s. 34.1 (definitions of electronic record) read on LÃ©gisQuÃ©bec and e-Laws. Ontario ECA s. 3 was not read.
- **Support agent on support@ (roadmap #80, 2026-12-14):** the web app reads the support mailbox (support@complicequebec.ca, with the aliases privacy@complicequebec.ca, support@ and privacy@compliceontario.ca) every 15 minutes through Microsoft Graph, with its own managed identity limited by Exchange to that one mailbox. Each email, contact-form message and pilot application becomes a ticket (`ops.SupportTicket`: sender's address and name, address written to, subject, a 280-character excerpt, category, province, language, and the account when the sender's address is an account's sign-in email). The email's text is kept 90 days in the database, then cleared by `ops.Retention_Purge`; the ticket is deleted after 1 year or with the business; the mailbox itself deletes its emails after 1 year (Exchange retention policy set by `scripts/azure-support-mailbox.ps1 -Grant`). For questions on how to use the app, Azure OpenAI (GPT-4o, regional Standard deployment in Canada East, QuÃ©bec City) writes a draft reply; it receives the message, its subject, the province's guide titles and links and, for an account, only the business's province and plan or trial status (never its name, its people or any other business's data). Privacy, billing, complaints and anything legal (lawyer, lawsuit, legal advice, an error in a rule) get only a fixed acknowledgement and an email to the operator, with no AI-written content. Every draft waits in the mailbox's Drafts folder; a person reads it and sends it; nothing is sent automatically and no decision about a person is made by the AI. Privacy Â§2, Â§5 and Â§6 (EN and FR, both provinces) now say so. **From memory, to confirm on Microsoft's pages:** that Azure OpenAI does not use prompts or answers to train models and may keep them up to 30 days for abuse monitoring, stored in the resource's geography (Microsoft's "Data, privacy, and security for Azure OpenAI Service" page, https://learn.microsoft.com/legal/cognitive-services/openai/data-privacy, not opened today), and whether to ask Microsoft for modified abuse monitoring so nothing is kept; where Microsoft 365 stores the mailbox (Microsoft 365 admin center > Settings > Org settings > Organization profile > Data location; the privacy page does not name a place for it). **To check, our reading, no source looked up:** that suggesting replies with an AI service under a person's control is not a "decision based exclusively on automated processing" requiring notice under the QuÃ©bec private-sector act (s. 12.1, from memory; **verified 2026-12-15:** s. 12.1 applies to "une dÃ©cision fondÃ©e exclusivement sur un traitement automatisÃ©"; s. 8 read too); that the privacy page's description is enough notice of this use for people who write to us (PIPEDA principle 4.2, QuÃ©bec s. 8, from memory); that communicating the message to Azure OpenAI in QuÃ©bec City needs no assessment for communication outside QuÃ©bec (it stays in QuÃ©bec; the mailbox's location is to be confirmed above).

- **User guide (customer education, 2026-12-14):** a public guide on each province's site (`/en/user-guide`, `/fr/guide-utilisation`), one page a task, with screenshots of a fake business ("Boulangerie Exemple", "Alex Tremblay", addresses at example.com). It explains how to use the app and makes no legal statement of its own; where it touches the terms it repeats them: cancel any time, the plan ends at the end of the month or year already paid, a started period is not refunded except where the law requires it (terms section 4); a closed business's records and files are deleted 30 days after closing (privacy policy, `AccountData.ClosedKeepDays`); a paper signature always shows as recorded by the employer, never as an electronic signature (see the paper-signature note above); templates are information, not legal advice. To check: that the guide's short wording of these points matches the terms and privacy policy closely enough, and that screenshots of the app need no notice of their own. No source was looked up; all from the app's texts.
- **"Up to date" and AI in marketing (docs/marketing/acquisition-plan.md section 6, 2026-12-14):** Director decision: we never say "we use AI to always be up to date" nor "toujours Ã  jour"; we say the official sources are checked every week and a person reviews each change before it touches the customer's documents (weekly law watch #79, policy update emails #72). To check: that "Ã  jour quand la loi change" / "up to date when the law changes" and the short line "en ordre et Ã  jour" meet the Competition Act rules on misleading representations (s. 52 and 74.01, general impression test) and the QuÃ©bec Consumer Protection Act (s. 219 and following) given a weekly, not same-day, check; whether naming AI anywhere (support reply drafts) needs a line in the privacy policy. All from memory, no source looked up.

- **Guide videos (roadmap #64, 2026-12-14):** on the QuÃ©bec site only, the guides list and every QuÃ©bec guide show video 01 ("What a QuÃ©bec employer must have in place") in the page's language. Nothing comes from YouTube with the page: the visitor sees a link, and only a click loads the player from youtube-nocookie.com (YouTube's privacy-enhanced mode), which then receives the visitor's IP address, browser information and this site's address as referrer. The QuÃ©bec privacy policy (Â§5, EN and FR) now names YouTube, only after a click, under its own privacy policy. To check, our reading, no source looked up: whether a visitor's click is enough consent for this under QuÃ©bec's private-sector act (Law 25, the rules on technology that can identify or locate a person and on communicating information outside QuÃ©bec, from memory), given that Complice itself sends YouTube nothing and the visitor chooses to load a third party's player; whether the privacy policy should say that YouTube may process the information outside Canada.

- **QA round 2 fixes and closing the business (2026-12-14):** (1) The paper-signature line on the policy page and in the binder now says "recorded on {date}", with the recorder's name only when their account has one, never their sign-in email; the sign-off sheet's sentence now reads "I received and read the document "â€¦"" / Â« avoir reÃ§u et lu le document Â« â€¦ Â» Â» (it covers action plans and programs too). (2) The Ontario incident register page no longer says the register is required in QuÃ©bec; it says only that it is good practice. Whether a record of privacy breaches is required in Ontario for customer information (PIPEDA s. 10.3, breach records, from memory, no source opened) is left unsaid on purpose; to check before saying it. (3) The pilot page now uses the words of `docs/marketing/pilot-terms.md` (version 2026-12-14): reports and suggestions read first, 4 weeks from the first call, quotes without the name, the steps we look at, no automatic charge, the 3 choices at the end, either side can end it; the earlier "we may ask for a short testimonial" line is gone. (4) **Closing a business (Director decision):** before the "Close" button, the account page offers the binder (PDF, when the plan includes it) and the ZIP of all records. On closing, Complice saves a copy of that ZIP in the business's own storage folder and emails the owner (their address is read just before it is erased) a link that downloads it without signing in until the records are deleted (30 days, `AccountData.ClosedKeepDays`); the copy is deleted with the business. Only the SHA-256 of the link's secret is stored (`ops.TenantClosure.DownloadTokenHash`), the email's body is cleared once sent, the address is masked in logs and closed to search engines. To check, our reading, no source looked up: that a link that opens a closed business's records (employees' names, signatures, files) without a sign-in, for 30 days, is a reasonable safeguard under PIPEDA principle 4.7 and the QuÃ©bec private-sector act s. 10 (from memory), compared with asking the owner to write to us; whether the privacy policy should mention this copy and link (it already says records are deleted 30 days after closing).

- **Several policies signed from one link (roadmap #87, slice A, 2026-12-14):** each person now gets one email and one personal link for every policy they still have to sign (`docs/design/fast-adoption-and-signing.md`). Each policy is still a separate electronic act: its own text shown in the language read, its own quiz, its own "I have read and understood this policy." checkbox, its own typed name and its own time, recorded as one `tenant.Acknowledgment` row with the SHA-256 of the exact text, the language, the IP address and the browser. New: each signature records which link was used and how it reached the person (emailed by Complice, with the address it was sent to; shown to the owner as a link or QR code; or made by the signing page to "continue with the rest" after a one-policy link sent before this change), and the page refuses a signature when the text changed while the person was reading. The typed name is filled in with the name typed for the previous policy (and, on the first, with the employee's name, as before); the person can change it. The link covers what is pending when it is opened, so a policy adopted after the email was sent shows up in it. It works 30 days and is used up when nothing is left. The binder line says how the link reached the person, with the address partly hidden ("dâ€¦@example.com"); the export has it whole. **To check:** that this meets the electronic signature rules as the single-policy link does: Ontario, Electronic Commerce Act, 2000, S.O. 2000, c. 17, s. 11; Evidence Act, R.S.O. 1990, c. E.23, s. 34.1. QuÃ©bec, Act to establish a legal framework for information technology, CQLR c. C-1.1, s. 39 (signature), s. 5 and 6 (integrity); Civil Code of QuÃ©bec, art. 2827. Also: whether prefilling the typed name with the name typed for the previous policy (and with the employee's name, as before) weakens it as an act of signing; and whether a link that also signs policies adopted after it was sent needs a line in the email or on the page. **All references from memory** (Winston's design note); no official text was opened for this note.
- **Key people, asked once (roadmap #87 slice B, 2026-12-14):** the business names once who adopts and signs its policies, who receives reports and complaints (also the person who answers questions about the Ontario disconnecting and monitoring policies), the second person and, in QuÃ©bec, the person in charge of the protection of personal information with a contact to publish (prefilled with the account's sign-in email, editable, with the note "This is published in your privacy policy"). They are stored once (`tenant.KeyPerson`: name, position from a bilingual list `rules.Position` or free text, contact for the privacy officer, who saved it and when; under row-level security, part of the business export as `key-people.csv`, deleted with the business) and every policy form is filled in from them; each adopted policy still keeps its own copy of the names in its answers, so changing a key person never changes an adopted policy (the list shows "Names changed: review" and nothing is re-adopted without the owner's click). Until the owner saves the page, it suggests the names typed in the business's latest adopted policies; nothing is written until saved. Copied from the architect's note (docs/design/fast-adoption-and-signing.md, "For docs/legal-review.md", item 4), **from memory, no official text opened**: to check the QuÃ©bec requirement to publish the title and contact details of the person in charge of the protection of personal information (Act respecting the protection of personal information in the private sector, CQLR c. P-39.1, s. 3.2; **corrected 2026-12-15:** it is s. 3.1, third paragraph, read on LÃ©gisQuÃ©bec: "Le titre et les coordonnÃ©es du responsable [...] sont publiÃ©s sur le site Internet de l'entreprise ou, si elle n'a pas de site, rendus accessibles par tout autre moyen appropriÃ©"; s. 3.2 is the governance policies, also to be published in plain terms; the app cites no section number), and whether the people named in the policies should be told that they are named. Also our reading: the positions list's French names are gender-neutral (Â« Personne propriÃ©taire Â», Â« Gestionnaire Â», Â« Agente ou agent de liaison en santÃ© et en sÃ©curitÃ© Â») and still need the QuÃ©bec French editor's review; a free-text position is published as typed.
- **"Already working here / new hire" when adding someone by hand (roadmap #87, 2026-12-14):** the add form asks first whether the person already works here or is a new hire. A new hire must give the first day (it starts the new-hire deadlines: the Ontario employment standards poster within 30 days, and the written job information before the first day at 25 or more employees, ESA s. 2 and 2.1; the QuÃ©bec safety information, LSST s. 51; all as the app already cites them). Someone already working here may give an approximate date or none and is never counted as a new hire (`tenant.Employee.AddedAsNewHire = 0`), whatever the date says. To check, our reading: that an owner who says "already working here" for a person who in fact started less than 30 days before still has the poster duty in Ontario (the app then no longer reminds them); the hint says only that the date may be approximate.
- **"Send all unsigned policies" in one click (roadmap #87, slice D, 2026-12-14):** the page *Signatures by person* emails each checked person one link for every policy they still have to sign, as slice A does (one separate electronic act per policy). People emailed in the last 24 hours start unchecked; a second click within a minute sends nothing twice. Nothing new is recorded as proof beyond slice A. To check, our reading: nothing beyond the slice A note; a business that emails many policies at once still has to give staff a fair time to read them (no rule found or cited; from memory).
- **Combined sign-off sheet per person, for staff without email (roadmap #87, slice F, 2026-12-14):** the owner prints, for one person, the text of every policy they have to sign in that person's language, then one sheet: a line per policy (title, version, adoption date, the first 8 characters of the SHA-256 fingerprint of the exact text printed, a box for initials), the statement below and one signature and date line. Recording the signed sheet makes one `tenant.PaperSignature` row per policy initialled, with the same date, language, optional scan and `SheetId`, all or nothing; a policy adopted again after printing makes the whole sheet refused. Statement used: EN "By initialling each policy above and signing below, I confirm that I received and read each policy I initialled, in the version shown, and that I can ask questions about them." FR Â« En inscrivant mes initiales Ã  cÃ´tÃ© de chaque politique ci-dessus et en signant ci-dessous, je confirme avoir reÃ§u et lu chacune des politiques oÃ¹ figurent mes initiales, dans la version indiquÃ©e, et pouvoir poser des questions Ã  leur sujet. Â» (the architect's proposed wording, `docs/design/fast-adoption-and-signing.md`, legal note 2). To check: initials per policy and one signature, against a signature per policy; one scan backing several records; the printed fingerprint as the link between the paper and the exact text; and that the owner, not the employee, ticks which policies were initialled when recording. References **from memory**, not opened: Civil Code of QuÃ©bec, art. 2827 (signature) and the Act to establish a legal framework for information technology, CQLR c. C-1.1, s. 5 and 6 (integrity of a document); Ontario Evidence Act, R.S.O. 1990, c. E.23, s. 34.1 (electronic records, for the scan). The per-person link and QR code (`Channel = 'shown'`) follow the slice A note.
- **Product review and site messaging (Mary, 2026-12-15, `docs/research/product-review-2026-12-15.md`):** (1) any "time to set up" or "minutes" claim on the site must come from measured data and must not imply compliance; (2) the Ontario comparison text about the free CCOHS Business Safety Portal must stay factual and dated, saying only what the portal's own page says; (3) any new template added without a lawyer has every statement sourced and is flagged as a draft for this list.
- **Home page message, trial page and the CCOHS portal on the Ontario pricing page (roadmap #91, 2026-12-15):** (1) the home page of both sites now leads with "Your required workplace policies, signed by your employees, with the proof" (FR Â« Vos politiques obligatoires, signÃ©es par votre personnel, avec la preuve Â»), a three-item list (the province's policies filled in from your answers; staff sign on their phone from a link, no account; the proof in one PDF binder) and "From $29/month. No contract: cancel online any time. Try it free for 14 days, no credit card." The price is the pricing page's own text (`PriceEssentials`), the 14 days come from `PlanInfo.TrialDays` and `billing.fn_Access` (trial from the business's creation, no card), "cancel online" from the Stripe portal settings in `scripts/stripe-setup.ps1`. No compliance or time claim. To check: that "required policies" next to the list is fair (in Ontario the disconnecting-from-work and electronic-monitoring policies apply from 25 employees, so the list names harassment, violence and health and safety only; in QuÃ©bec the action plan or prevention program depends on the number of workers, LSST as in ObligationsQuebec.sql), and that "From $29/month" with prices shown "before tax" on the pricing page is a fair price statement (Competition Act drip pricing, from memory, not looked up). (2) The "Try free" buttons open the sign-in page headed "Start your free 14-day trial / No credit card. No contract." (3) Ontario pricing page only: a dated paragraph on the free Business Safety Portal. Sources read 2026-12-15: CCOHS, https://www.ccohs.ca/products/business-portal (page "Date modified: 2026-12-15": templates and guides, courses to take and assign, storage of "health and safety policies, plans, training certificates, and other records", $0 for WSIB-registered businesses, English and French; signatures not mentioned) and WSIB, https://www.wsib.ca/en/businesses/health-and-safety/sign-business-safety-portal (page "Updated: August 20, 2026": "As a WSIB-registered business, you have free access", "templates, online courses and fact sheets", "free digital filing cabinet"; signatures not mentioned). Our text says only that, adds "These pages do not mention employee signatures", then "Already using the free templates? Complice gets every employee's signature and keeps the proof in one binder: add your document as your own policy." The government column's signature cell for Ontario adds "(on paper, or in the online records of the free CCOHS portal)". To check: that naming CCOHS and the WSIB (public bodies) in a comparison is fine and that "do not mention" stays true; re-read both pages before launch and update `ToolComparison.OntarioPortalCheckedOn`. The portal's French name was not checked: the French page keeps "Business Safety Portal".
- **Reminders to staff and "Ask for a new link" (roadmap #87, slice G, 2026-12-15):** (1) *Automatic reminders.* 3 and 7 days after Complice emailed a person a signing link at the owner's request, if that person still has a policy to sign, Complice emails them a reminder with a new personal link (the earlier link keeps working). Never more than 2 for one request; a new request starts again. Only Monday to Friday between 9:00 and 17:00, Toronto time (public holidays are not skipped). They stop as soon as everything is signed (electronically or on paper), the person is archived or has no address, the business is on the free plan, or the owner turns them off on the business page (on by default). The email is in the person's language, says "{business} asked Complice to send you this reminder" and "Sent by Complice for {business}", and has **no unsubscribe link**. Each reminder link is recorded (`Channel = 'reminder'`, the address it went to, and the request it follows up), so a signature made through it shows how the link reached the person. Links emailed before this change get no reminders. (2) *"Remind" on Signatures by person:* the owner's own click emails the same reminder at once; it counts as a new request. (3) *"Ask for a new link"* on an expired link: with an address on file, a new link goes only to that address (never shown on screen), at most 1 an hour and 3 a day; without one, the business's owners get a short note naming the person (at most 1 a day). The page answers the same in every case ("If we have your email address, a new link is on its way. Otherwise, we told {business}."), so it never reveals whether an address is on file. **To check**, copied from the architect's note (`docs/design/fast-adoption-and-signing.md`, legal note 3), **all from memory, no official text opened**: that these reminders are not commercial electronic messages under Canada's anti-spam legislation (S.C. 2010, c. 23, s. 1(2)), or fall under the exemption for messages sent within an organization or to a person with whom it has a relationship (Electronic Commerce Protection Regulations, SOR/2013-221, s. 3(a)), so that no unsubscribe link and no sender identification beyond the business name are needed; and that using the employee's email address this way fits the purpose it was collected for (PIPEDA where it applies to Ontario employers; QuÃ©bec, Act respecting the protection of personal information in the private sector, CQLR c. P-39.1, s. 12). Also our reading: whether telling the owners that a named employee asked for a new link is a use of personal information that the privacy policy should mention.
- **Legal risk fixes before real QuÃ©bec customers (roadmap #94, 2026-12-15), from questions 1, 2 and 13 above:** (1) *French first.* On the QuÃ©bec site, the English pages of the terms and the disclaimer now show the French text first, a note that the French version prevails, and the English text folded below ("Read the English version"); the checkbox before payment shows the French sentence first, linked to `/fr/terms`, then the English one. Charter s. 55 as quoted above (read by the legal checker on 2026-12-15); whether a folded English text on the same page counts as given "at the request" of the adhering party is still for the professional. (2) *Why each item appears.* Each line of the dashboard and of the quiz result now says the answer that made it appear ("you answered â€œ25 to 49â€ to â€œHow many people workâ€¦?â€"), or that it may apply to every employer of the province, with its first official source; built from the rule conditions, not hand-written. The policies badge "Required, based on your answers" now reads "May apply, based on your answers". The owner still chooses and completes every policy (Law Society Act s. 1(6), question 1): nothing was added that selects or adopts a policy. (3) *Names.* "Compliance binder" / Â« Cahier de conformitÃ© Â» and "inspection binder" / Â« cahier d'inspection Â» became "proof binder" / Â« cahier de preuves Â» (PDF title, menu, pages, user guide, help); the unused "compliance sidekick" / Â« complice en conformitÃ© Â» tagline was removed. A test keeps these words out of the texts and pages. (4) *Law changes.* "Updated when the law changes" became "each week we check the official sources; when a change affects a template, we publish a new version with its date" (pricing, home page, user guide, help, marketing plan); it no longer says every change is caught. Competition Act ss. 52 and 74.01 still not read (question 13). (5) *French at work.* New version of the QuÃ©bec rule `french_at_work` from 2026-12-15 (law change folder `2026-12-15-rule-french_at_work`), citing Charter s. 41: job offers, written individual contracts, written communications to staff, and application forms, documents on working conditions and training documents, with the contract-of-adhesion and one-worker rules. Written from the legal checker's reading of s. 41 on 2026-12-15; the developer could not open LÃ©gisQuÃ©bec (HTTP 403 to automated reading), so the French wording of 4Â° (Â« formulaires de demande d'emploi, documents se rapportant aux conditions de travail, documents de formation Â») is from memory and matches that reading but was not compared with the official text word for word.
- **New-hire pack fixes (QA NH-01 to NH-19, 2026-12-15), as built from the legal checker's entry A to C above:** (1) *Ontario ESA poster.* The pack email, the signing page and the printed set link the poster PDF itself (English always; for a French-speaking person, English and French), with the ontario.ca posters page as the source. The two PDF URLs are the ones the legal checker opened on 2026-12-15; the developer could not reopen them (ontario.ca refused automated reading), so they sit in one constant (`NewHirePackEmail.EsaPosterPdfEn/Fr`) that the law watch must follow when the poster changes. (2) *What is recorded.* Sending the pack records "Poster sent by email on {date}", never "given". When the person opens the poster through the signing page (a redirect through our site), the first open is recorded as "Opened from the signing page on {date}"; links inside the email go straight to ontario.ca so that mail scanners do not record false opens. An open is not proof of reading. The reminder stays until the owner records with one click how the poster was given (printed, by email or by link); the hint quotes s. 2(5) and (7) of the ESA in factual words, no "you must". Please confirm a link in an email or on the signing page fits Ontario's conditions (access to a device and a printer), and whether the "opened" record adds anything. (3) *Typed name (NH-05).* The name box is empty on the first policy; later policies on the same link prefill only what this person typed earlier on that link. If the typed name does not resemble the name on file (no shared word after ignoring case, accents and punctuation), a gentle message asks once, then the person may continue. Each signature stores how the name was entered (`NameEntry`: typed, or kept from the first policy), and it joins the signature's proof record. Certificates say "Name typed to sign", "Name typed on the first policy and kept", or, for signatures made before this change while the name was prefilled, "Name confirmed to sign". Please confirm that a typed name, with the name check and these words on the certificate, is enough as a signature under the Electronic Commerce Act, 2000 (Ontario) and the Act to establish a legal framework for information technology (QuÃ©bec); not read for this change. (4) *QuÃ©bec.* The pack and the signing page link the CNESST page on rights at work as information, never called required (entry C above). (5) *Sender name.* Emails to staff show "{Business} via Complice" with Complice's own sending address and no reply-to the owner; the email names the business, the first day and says to contact the business with questions. With Azure Communication Services the display name is set on the sender address, not per message, so in production staff see "Complice" with the business named in the subject and the first line. No legal source was used for (5).
