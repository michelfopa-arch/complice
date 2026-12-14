# Subcontractor documents: what small employers must collect, keep and check (Québec first, then Ontario)

Author: Mary (analyst). Written 2026-12-13. Every web source below was accessed 2026-12-13.
Idea from the owner: remind a business to collect its subcontractors' documents and warn before they expire.
Input read first: CLAUDE.md, docs/roadmap.html, docs/research/competitors-2026-12.md.

**Labels** (same as the competitor study). [VERIFIED] = read on the government's or vendor's own page or PDF this run.
[SEARCH SUMMARY] = seen only in a search engine's summary of an official page, the page itself could not be opened
(Revenu Québec and LégisQuébec refuse automated readers: HTTP 403). [THIRD-PARTY] = law firm, association, accounting
firm, review site or blog. [NOT VERIFIED] = looked for and not found this run. [FROM MEMORY] = not checked; do not
rely on it. [ESTIMATE] = our judgment. Nothing here is legal advice; every rule needs the lawyer's check before it goes
into the app (see section 7).

---

## 1. The short answer

- **The big finding: the main Québec document does not expire. It is requested once per contract, at the end.** The
  CNESST's own leaflet (DC100-2037-4, dated 2026-09) says that a business that hires another employer can be held
  liable for that employer's unpaid CNESST premiums, calculated on the labour cost of the contract, and that **only the
  "Attestation de conformité", requested at the end of each contract, releases it**. The "Validation de conformité" a
  contractor shows before the contract does **not** release the client. So in Québec the feature is a per-contract
  checklist with a reminder at the contract's end, not an expiry tracker. [VERIFIED]
  https://www.cnesst.gouv.qc.ca/sites/default/files/documents/feuillet-conformite-employeur.pdf ,
  https://www.cnesst.gouv.qc.ca/sites/default/files/documents/validation-conformite_0.pdf
- **This applies to any sector**, not only construction: any employer that "retient les services d'un autre employeur
  pour un contrat" (a cleaning company, a renovation firm, a mover) [VERIFIED, same leaflet]. That is Complice's audience.
- **Construction adds three more checks**: Revenu Québec attestation (contracts of $25,000 or more between the same
  parties in a calendar year; valid to the end of the month of issue plus 3 months; the contractor must verify its
  authenticity by the 10th day after work starts), the RBQ licence (annual dues; lapses if unpaid), the CCQ
  "lettre d'état de situation" (joint liability for unpaid wages, R-20 s. 54). These matter to general contractors,
  a buyer Complice does not target today.
- **Staffing agencies (any sector)**: the agency must hold a CNESST permit; the client must check it; client and agency
  can be jointly liable for wages owed; and the client must get the agency's Revenu Québec attestation once contracts
  reach $25,000. [SEARCH SUMMARY + THIRD-PARTY, section 2.6]
- **Ontario is the classic expiry case**: a WSIB clearance is valid up to 90 days, most expire on the 20th of February,
  May, August and November, it is free, it can be looked up without a login, and without one the principal can be liable
  for the contractor's premiums up to the labour part of the contract. In construction a clearance must be in place
  before work starts and for the whole job. [VERIFIED] https://wsib.ca/en/clearancefaqs
- **Market**: cheap and even free trackers already exist (Vendorpass free up to 25 vendors, $99/month Pro, Ontario-first,
  no CNESST found; COI trackers from $0 to $99/month), and enterprise prequalification platforms (Avetta, ISNetworld,
  ComplyWorks, Alcumus Cognibox) charge the subcontractors. No tool was found that does the **Québec per-contract CNESST
  attestation** in French for a small non-construction employer. [VERIFIED / THIRD-PARTY, section 4]
- **Recommendation (section 6)**: worth doing, **after launch**, small: a "Contractors" page inside existing plans
  (no new price), Québec per-contract checklist and Ontario clearance expiry, with reminders in the weekly email; first
  a free sourced guide and a demand question, to test interest before building.

---

## 2. Québec

### 2.1 CNESST: the client's liability for a contractor's premiums (LATMP s. 316)

| Point | What the source says | Evidence |
|---|---|---|
| The liability | "En tant qu'employeur qui retient les services d'un autre employeur pour un contrat, si ce dernier ne paie pas ses cotisations dues à la CNESST, vous pourriez être tenu responsable du paiement de ses cotisations." Footnote: article 316 LATMP. "Le montant est calculé en fonction du coût de la main-d'oeuvre du contrat qui vous unit." | [VERIFIED] CNESST leaflet "Conformité du dossier de l'employeur en matière de prime d'assurance", DC100-2037-4 (2026-09), https://www.cnesst.gouv.qc.ca/sites/default/files/documents/feuillet-conformite-employeur.pdf |
| Chain of contracts | A hires B, B hires C: A is "donneur d'ouvrage" for contract 1; B is contractor for 1 and donneur d'ouvrage for 1A. Each level has its own exposure. | [VERIFIED] same leaflet |
| Three services, in MonEspace CNESST | **Before**: "Validation de conformité", only the contractor can request it, shows compliance on the day of the request. **During**: "Suivi de l'état de conformité", client or contractor, changes are notified for the whole contract. **At the end**: "Attestation de conformité", client or contractor, "sert à libérer l'employeur donneur d'ouvrage d'une éventuelle responsabilité de payer la cotisation due par l'entrepreneur à la fin de chaque contrat". | [VERIFIED] same leaflet |
| Only the end attestation protects | "Une Attestation de conformité doit être demandée pour chaque contrat. Seul ce document dégage l'employeur donneur d'ouvrage de sa responsabilité quant au paiement de la cotisation due par l'entrepreneur." The validation form says its answer "n'aura pas l'effet de libérer un donneur d'ouvrage". | [VERIFIED] leaflet; form https://www.cnesst.gouv.qc.ca/sites/default/files/documents/validation-conformite_0.pdf (PDF modified 2023-05-09) |
| The contractor's 14 days | When the client requests the attestation or the follow-up, the contractor has 14 days to approve or object to the contract details; silence = validated. | [VERIFIED] leaflet |
| What the CNESST looks at | Labour cost, compliance of sub-subcontractors, businesses on the contract not registered with the CNESST; it may ask the contractor to pay before issuing the attestation. | [VERIFIED] leaflet |
| Who it covers | Any employer registered with the CNESST hired for a contract. Not limited to construction. A self-employed person with no workers is not an "employeur"; but under LATMP s. 9 a self-employed person doing activities "similaires ou connexes" to the client's may be deemed the client's **worker** (the client then declares them), a point contested in recent case law (2025 QCCS 4692). | [VERIFIED] leaflet for scope; s. 9 [SEARCH SUMMARY + THIRD-PARTY] https://www.cnesst.gouv.qc.ca/en/node/9981/distinction-between-worker-and-self-employed , https://www.canadianlawyermag.com/cl-plus/cases/14074 |
| Validity / expiry | None: the attestation is a per-contract document. The validation is a snapshot "à la date de la demande". | [VERIFIED] leaflet |
| How long the CNESST can claim (prescription) | [NOT VERIFIED]. Lawyer to answer: it sets how long to keep the attestation. |

**Consequence for the product**: in Québec the reminder is "contract X ended on <date>: request the Attestation de
conformité in MonEspace CNESST, then upload it here", and optionally "at the start, ask for a Validation de conformité"
and "turn on Suivi de l'état de conformité". The status is "attestation received / missing", not "expires on".

### 2.2 Revenu Québec attestation (attestation de Revenu Québec, ARQ)

| Point | What the source says | Evidence |
|---|---|---|
| Construction, private contracts | Required when the value of a contract, alone or added to those already concluded in the calendar year between the same contractor and subcontractor, reaches $25,000 before taxes, for work in Québec that requires a licence under chapter IV of the Loi sur le bâtiment. Applies at every level of subcontracting. | [THIRD-PARTY, accounting firm, Sept. 2026] https://www.mallette.ca/actualites/actualites-fiscales-septembre-2026 ; [SEARCH SUMMARY] https://www.revenuquebec.ca/fr/entreprises/mesures-particulieres/attestation-de-revenu-quebec/contrats-autorisation-et-permis-necessitant-lattestation/contrats-de-construction/ |
| Once reached, permanent | Once the $25,000 is reached between two parties, "cette obligation devient permanente" even if later years are below. | [THIRD-PARTY, CFIB, 2026-05-26] https://www.cfib-fcei.ca/fr/ressources/attestation-conformite-revenu-quebec |
| Deadlines | Subcontractor: hold a valid attestation and give a copy between the bid and the end of the 7th day after work starts. Contractor: "obtenir l'attestation, s'assurer de sa validité et en vérifier l'authenticité au plus tard le 10e jour suivant le début des travaux". Construction: no new attestation needed while a contract runs, but one for each new contract. | [THIRD-PARTY] Mallette; CFIB (same URLs); [SEARCH SUMMARY] Revenu Québec construction page |
| Validity | "valide jusqu'à la fin du mois de sa délivrance et durant les trois mois suivants"; the expiry date is printed on it; automatic renewal can be turned on if the business stays compliant. | [THIRD-PARTY] Mallette, CFIB |
| How to verify | Mandatory verification is done in "Mon dossier pour les entreprises" (the contractor's own login); a voluntary verification service also exists (French only); small suppliers verify by phone. Mon dossier keeps 3 years of verifications. | [SEARCH SUMMARY] https://www.revenuquebec.ca/fr/entreprises/mesures-particulieres/attestation-de-revenu-quebec/comment-verifier-une-attestation/verification-obligatoire-dune-attestation/ , https://www.revenuquebec.ca/fr/entreprises/mesures-particulieres/attestation-de-revenu-quebec/comment-verifier-une-attestation/verification-volontaire-dune-attestation/ |
| Penalties | 1% or 5% of sums received or paid, with caps; earlier materials cite a maximum of $1,250 for failing to verify authenticity. Exact amounts not confirmed on Revenu Québec's page. | [THIRD-PARTY] Mallette; APCHQ https://media.apchq.com/download/fddaf16bfae9bcbd8672e49af0d00c18476e08dd.pdf |
| Public contracts | Required for public supply, service and construction contracts of $25,000 or more. | [SEARCH SUMMARY] https://www.quebec.ca/gouvernement/faire-affaire-gouvernement/gestion-contrats-gouvernementaux/gestion-contractuelle/autres-exigences/attestation-revenu-quebec |
| Staffing agencies | Agencies need an ARQ; clients get and verify it once contracts reach $25,000; a new one within 15 days of expiry while the contract runs; the client verifies within 30 days of the old one's expiry. | [THIRD-PARTY] CFIB (same URL) |
| Does it apply to a non-construction client hiring a construction firm (a café renovating)? | [NOT VERIFIED]. The rule is worded contractor/subcontractor; a client that is not a construction contractor seems outside it. Lawyer to confirm. |

### 2.3 RBQ licence (construction work)

- Check any time in the "Registre des détenteurs de licence": name, NEQ, licence subcategories, the surety, and bond
  claims paid over 5 years. The contractor must hold the subcategories needed for the work. [VERIFIED] RBQ release
  2026-01-12 https://www.rbq.gouv.qc.ca/salle-de-presse/les-nouvelles/nouvelles-detail/item/2026-01-12-communique-entrepreneurs-sans-licence-de-la-rbq-redoublez-de-vigilance/ ;
  [SEARCH SUMMARY] https://www.rbq.gouv.qc.ca/vous-etes/citoyen/verifier-la-licence-dun-entrepreneur
- **Renewal**: dues each year; a notice comes 60 days before the due date printed on the licence; unpaid at the due
  date, "the licence ceases to have effect". [SEARCH SUMMARY] https://www.rbq.gouv.qc.ca/en/licence/fulfilling-your-obligations/paying-your-licence-maintenance-dues/
- **Fines (2026)** are on the contractor working without the right licence (s. 197.1: individuals $7,051 to $105,734,
  corporations $21,148 to $211,465, by paragraph). No fine found for the client who hires one. [VERIFIED]
  https://www.rbq.gouv.qc.ca/lois-reglements-et-codes/penalites-financieres/amendes/
- Why the client cares anyway: the CCQ says the client that makes sure the contractor holds a valid RBQ licence during
  the work does not run the joint-liability risk for wages (2.4). [VERIFIED] https://www.ccq.org/fr-CA/annexes/lettre-etat-situation

### 2.4 CCQ (construction under R-20)

- Wages owed by a subcontractor are a joint (solidaire) obligation with the contractor that hired it (R-20 s. 54).
  The CCQ "lettre d'état de situation" helps the donneur d'ouvrage assess that risk; it is requested by the
  **registered employer** about its own file, for a bid or for a specific site, costs $30, and has no stated validity.
  The CCQ says withholding payment on the basis of a site letter is not justified. [VERIFIED]
  https://www.ccq.org/fr-CA/annexes/lettre-etat-situation ; [SEARCH SUMMARY] https://www.ccq.org/fr-CA/Pied-de-page/publications/faits-saillants/2023/lettre-etat
- Exact text of s. 54 R-20: [NOT VERIFIED] (LégisQuébec refused the reader).

### 2.5 Insurance certificates

- No law found that requires a small client to collect a subcontractor's liability insurance certificate; it is a
  contract term (and the RBQ bond is separate). Certificates carry an expiry date (the policy term). [NOT VERIFIED: no
  official source looked at; industry practice, FROM MEMORY]. Treated in the product as a document the owner may ask for,
  with an expiry date, no legal claim attached.

### 2.6 Staffing agencies (any sector)

- Agencies must hold a CNESST permit, "obligatoire". [VERIFIED] https://cnesst.gouv.qc.ca/agences . A list of licensed
  agencies exists, French only. [VERIFIED] https://cnesst.gouv.qc.ca/en/working-conditions/categories-workers/personnel-placement-agency-workers
- The client must check with the CNESST that the agency holds a valid permit when it retains it; agency and client can
  be jointly liable for amounts owed to workers (LNT s. 95, CNESST c. PF Résolu Canada, 2022 QCCS 4888); fines $600 to
  $6,000, doubled on repeat. [SEARCH SUMMARY of the government's impact analysis https://cdn-contenu.quebec.ca/cdn-contenu/adm/min/finances/publications-adm/AINFR__AIR_Agences.pdf ;
  THIRD-PARTY] https://www.blg.com/fr/insights/2025/10/normes-du-travail-la-definition-dagence-de-placement-de-personnel-confirmee-par-la-cour-dappel ,
  https://www.fasken.com/fr/knowledge/2023/09/application-de-la-loi-95-recours-a-des-salaries (Fasken page refused the reader).
- Permit validity period: [NOT VERIFIED].

---

## 3. Ontario

| Point | What the source says | Evidence |
|---|---|---|
| WSIB clearance validity | "valid for up to 90 days from the date of issue"; "Most clearances expire on the 20th of February, May, August and November each year"; a new one is issued automatically if the account is in good standing; a clearance can only be obtained to the end of the current period. | [VERIFIED] https://wsib.ca/en/clearancefaqs |
| Principal's protection | With a clearance, principals have the assurance that the WSIB "will not hold them liable for unpaid premiums" and other amounts the contractor owes, for the validity period. | [VERIFIED] same |
| Principal's liability without it | Up to the value of the labour portion of the contract(s) (WSIA s. 141; operational policies 14-02-03 construction and 14-02-04 other industries). | [SEARCH SUMMARY of wsib.ca policy pages] https://www.wsib.ca/sites/default/files/2025-09/140204comparisondoc20250922.pdf ; [THIRD-PARTY] https://lawyerinfo.ca/guides/ontario/workers-compensation-ontario/wsib-claims-ontario/wsib-clearances-and-managing-subcontractor-liability-in-ontario/ |
| Construction | "Clearances must be in place before any construction work begins and for the duration of the work"; both the contractor and the person who hired them commit an offence otherwise; maximum fine under the WSIA $100,000. Home renovations by the occupant or family: no clearance needed. | [VERIFIED] https://wsib.ca/en/clearancefaqs |
| Cost and lookup | Free; "Quick access clearances" with no login; clearance numbers can be verified online; businesses searchable by name. | [VERIFIED] same |
| Electrical work | Only ESA-licensed electrical contractors may do electrical work for hire; public Contractor Locator, no login; a Skilled Trades Ontario certificate is not an ESA licence. | [SEARCH SUMMARY] https://esasafe.com/hiring-an-electrician-or-contractor/ , https://skilledtradesontario.ca/public-register/ |
| Gas (TSSA), other trades | [NOT VERIFIED] this run. |
| Insurance | Contractual, as in Québec. [NOT VERIFIED] |

Ontario fits an expiry tracker exactly: one main document, a fixed quarterly expiry, a free public check.

---

## 4. Who needs it, how they do it today, competitors and prices

### 4.1 Who needs it most [ESTIMATE unless cited]

1. **Québec construction firms that subcontract** (general and specialty contractors): all four Québec checks apply. The
   CCQ counts about 27,965 active employers in 2025 and "78 % des entreprises ont cinq salariés ou moins" [VERIFIED]
   https://www.ccq.org/fr-CA/En-tete/qui-sommes-nous/industrie-de-la-construction . Many are subcontractors themselves
   (they produce documents more than they collect them). Their associations (APCHQ, ACQ) already explain the rules.
2. **Any Québec employer that hires another employer**: property managers, condo syndicates, restaurants and shops
   hiring cleaning, snow removal, renovation, maintenance; manufacturers hiring maintenance firms; any user of a staffing
   agency. The CNESST s. 316 exposure and agency permit check apply to them, and most do not know (no survey found;
   [NOT VERIFIED] how many request end-of-contract attestations).
3. **Ontario principals in construction and property maintenance** for WSIB clearances.

Size: from 1 employee up; the smaller the business, the less likely an office manager tracks this.

### 4.2 How they do it today [ESTIMATE, consistent with vendors' own pitches]
Email and paper: ask for the paper at the start, file it, forget the end-of-contract step and the renewals; larger
clients use prequalification platforms and make the subcontractor pay.

### 4.3 Tools and prices

| Tool | What | Price | Evidence |
|---|---|---|---|
| **Vendorpass** (Ontario) | Collects and checks WSIB clearances, licences and insurance "against public registers"; vendors never pay. No CNESST or French seen. | Free up to 25 vendors; Pro $99/month or $999/year; Managed from $499/month (50 vendors, $20 each beyond) | [VERIFIED] https://vendorpass.ca/ , https://vendorpass.ca/pricing |
| **Entuitive Workforce** compliance tracker | COIs, licences, WSIB clearances, background checks, training; lists "CNESST attestations (Quebec)"; each contractor gets an onboarding link. French not mentioned. | Not shown | [VERIFIED] https://entuitiveworkforce.com/compliance-tracker/ |
| **VerifyFlow** | Insurance, WSIB, licences, expiry alerts | "pilot pricing", no amount | [SEARCH SUMMARY] https://app.verifyflow.ca/ |
| **Dyonysos Odoo add-on** | Canadian clearances incl. CNESST and WSIB, payment hold, Odoo only | €79 one-time | [SEARCH SUMMARY; page unreachable] https://dyonysos.fr/ |
| **Alcumus Cognibox** (Québec origin) | Contractor prequalification for large clients (insurance, prevention manuals, financial health, audits) | Quote | [THIRD-PARTY] https://fr.capterra.ca/reviews/169976/cognibox |
| **Avetta, ISNetworld, ComplyWorks** | Enterprise prequalification; the contractor pays (ISNetworld about US$680 to $875/year for the smallest, plus setup) | Paid by subcontractors | [THIRD-PARTY] https://www.capterra.ca/software/145737/isnetworld , https://slashdot.org/software/comparison/Avetta-vs-ComplyWorks/ |
| COI trackers (bcs, COISafe, CertCove, SubDoc) | Insurance certificates only, US-centred | $0 (bcs ≤25 vendors), $14 to $99/month | [THIRD-PARTY] https://getbcs.com/pricing , https://www.getapp.com/all-software/a/subdoc/ |

**Could not find**: a French, Québec-first tool for small non-construction employers that reminds them to request the
CNESST end-of-contract attestation. Two searches in French found none; that is not proof.

### 4.4 Willingness to pay [ESTIMATE]
- The free tiers (Vendorpass, bcs: 25 vendors free) set the price of plain expiry tracking near zero. A small employer
  with 3 to 10 contractors a year will not pay a separate $99/month.
- The money at stake is real but rare and invisible: unpaid premiums on the labour cost of a contract, joint wages,
  fines of $600 to $100,000. People pay for this as part of "being covered", not as a tool.
- So: inside Complice's plans as a reason to choose and stay (Québec French, the per-contract rule nobody explains), not
  a new paid plan. The accountant plan ($149) is a good channel: accountants see the CNESST premium side.

### 4.5 Fit with Complice
- Fits: Québec first, French, sourced rules, reminders, signature-by-link pattern (a link instead of an account),
  binder as proof, small employers in any sector.
- Does not fit: deep construction workflows (bids, payment holds, prequalification questionnaires, audits). That is
  Cognibox/Avetta territory and a different buyer (general contractors). Stay with "the documents and the dates".
- Risk to the message: Complice is "HR compliance for your employees"; contractors are a neighbouring topic. It
  belongs as one more obligation in the CNESST area, not a new product line.

---

## 5. What could not be verified this run

- LATMP s. 316 exact text, prescription (how long the CNESST can claim), and the s. 9 deeming rule's current reading.
- Revenu Québec's own pages (HTTP 403): thresholds, validity, deadlines and penalties come from Mallette, CFIB and
  search summaries; whether a non-construction client is covered.
- R-20 s. 54 text; CCQ letter validity.
- Agency permit validity period, the exact client duty text, the official list's URL.
- Ontario WSIA s. 141 and policy 14-02-04 current text (only the 2025 comparison document's summary).
- Insurance requirements; TSSA and other Ontario trade licences.
- Demand: no survey of how many small employers hire subcontractors or request attestations.

## 6. Mary's recommendation

Build it, **after launch**, in a small form, and test demand first:

1. **Now to launch (no code)**: one free guide per province, "Hiring a contractor: the documents that protect you",
   sourced as above (search traffic, and it tells us if people care). Add "Do you hire contractors or a staffing
   agency?" to the pilot application (#58) or the obligation quiz (#60).
2. **After launch, first version**: a Contractors page in every paid plan: contractor list, per-contract Québec
   checklist (CNESST end-of-contract attestation; agency permit; ARQ and RBQ when construction), Ontario WSIB clearance
   with its expiry, upload of the file, weekly-email reminders. Then the contractor's upload link.
3. **Measure**: guide visits and trial starts from them; share of Québec businesses answering "yes, contractors" in
   the quiz; after release, share of paying businesses with at least one contractor recorded within 30 days, share of
   ended Québec contracts with an attestation uploaded within 30 days, and churn of those businesses against the rest.

## 7. For the lawyer (to add to docs/legal-review.md when this is scheduled; this run edits no other file)

- Is the end-of-contract Attestation de conformité the only protection under LATMP s. 316, and for how long can the
  CNESST claim? How long should the client keep it?
- Does the ARQ rule bind a non-construction business that hires a licensed contractor?
- The agency client duties (permit check, joint liability), with the regulation's exact text.
- Ontario: principal's liability in non-construction industries (policy 14-02-04).
- Whether storing a sole proprietor's documents raises anything beyond the business's own Law 25 / PIPEDA duties.
