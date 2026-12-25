# Complice pilot: Google Ads search campaign, January 2027 (Québec, French)

Clio's brief (brand voice, titles and hooks), 2026-12-24. Director decisions: ads are the main channel since
2026-12-23 ([acquisition-plan.md](../../acquisition-plan.md), top and "Source labels"); this campaign looks for
pilot businesses only. Mirrors the CondoNote Phase 0 files (`C:\git\CondoNote\docs\ads\`): same CSV shape, same checker.

Files in this folder:

| File | What |
|---|---|
| `keywords.csv` | Ad group keywords for Google Ads Editor: Campaign, Ad group, Keyword, Match type (Phrase or Exact) |
| `negatives.csv` | Campaign negative keywords (empty Ad group, match type "Campaign negative phrase") |
| `ads.csv` | One responsive search ad per ad group: Campaign, Ad group, Headline 1–15, Description 1–4, Path 1, Path 2, Final URL |
| `check-ads.js` | `node docs/marketing/ads/complice-pilot/check-ads.js` (see below) |

CSV files are UTF-8 with a byte order mark (accents import correctly), Windows line ends.

**Check (script, 2026-12-24):** `OK: 4 ad groups, 60 headlines <= 30 chars, 16 descriptions <= 90 chars, display
paths <= 15, 47 keywords (10-15 per ad group), 64 campaign negatives (none blocks a keyword), every final URL is
https://complicequebec.ca/fr/pilot?src=gads-jan, no forbidden wording.` The script also refuses any `:` `;` `?` `!`
`%` `«` `»` in the ads (French needs a non-breaking space with most of them; the ads simply avoid them), gendered
words for staff (employés, travailleurs, salariés), a missing headline or description, and duplicate headlines.
Characters are counted as Unicode characters (é and ’ count as 1, as Google counts them).

## What the ads may say

The ads only say what the pilot page (`/fr/pilot`, `Pilot*` texts in SharedResource.fr.resx) and the Québec home page
say, in the same words where possible:

- **Offer (pilot page):** programme pilote, free for 4 weeks, every paid feature included, help to install (add the
  staff and adopt the first policy on the first call), no card, 5 to 49 people, no HR department, 3 places, about
  2 minutes to apply ("Proposer votre entreprise"). Not used in ads: the 3 extra free months (only after the end call;
  too many conditions for a headline, the page explains it).
- **Product (home page and the sample PDFs on the pilot page):** "gardez le fil de vos obligations RH, même sans
  service RH", the rules of Québec "qui peuvent s'appliquer", policy templates filled in with your own answers
  (harassment policy, health and safety action plan, prevention program: TemplatesQuebec.sql), signing on a phone by
  a link without an account, onboarding kit, reminders for training certificates, one evidence binder PDF ("cahier de
  preuves"), official sources cited.
- **Never:** conforme, conformité, garanti, amendes, évitez, pénalités, en règle, obligatoire, 100 %, légal,
  certifié, approuvé. Every ad carries "Pas un avis juridique" in description 4, pinned to position 2 (step 10). (Keywords may contain
  "conformité": that is what people type; it never appears in the ad text.)

**Read 2026-12-24 (legal checker, then Québec French editor; entry in docs/legal-review.md).** Where each feature
headline is shown on the site (FR texts in SharedResource.fr.resx):

| Ad wording | Where the site says it |
|---|---|
| 3 places au programme pilote, Il y a 3 places | Pilot page `PilotSelection` "Il y a 3 places."; banner `PilotBannerText__QC` "3 PME du Québec" ("3 places seulement" removed: the page does not say "seulement") |
| Gratuit pendant 4 semaines, Aide à l’installation incluse, Adoptez votre 1re politique | `PilotIntro__QC`, `PilotGet1`, `PilotGet2` |
| Aucune carte (de crédit) | `PilotEnd1` "nous ne demandons jamais de carte pendant le programme pilote" |
| Sources officielles citées | Home `HomeNotLawFirm` "De l’information qui cite ses sources officielles, et des outils" |
| Gardez le fil de vos règles RH | Home `HomeTitle__QC`, `HomeDescription__QC` |
| Règles du Québec qui peuvent s’appliquer | `HomeDescription__QC` |
| Modèles à remplir, plan d’action, programme de prévention | Home `HomeLead` "des modèles de politique que vous remplissez avec vos propres réponses"; TemplatesQuebec.sql `prevention_action_plan`, `prevention_program`, `harassment_policy` |
| Formations à renouveler, Rappels avant l’échéance | Home `HomeGetDates` "Les certificats de formation à renouveler … vous sont rappelés avant d’expirer" |
| Cahier de preuves en PDF | `HomeGetDates` "un seul cahier de preuves PDF"; sample `Sample_binder` on the pilot page |
| Trousse d’accueil du personnel | Home `HomeGetPack` "Chaque nouvelle personne reçoit sa trousse d’accueil" |
| Signature sur cellulaire, par un lien et sans compte | Home `HomeGetSign` "Votre personnel signe sur son téléphone, à partir d’un lien et sans compte" |
| Certificats de signature, Voyez un exemple de politique | Pilot page samples `Sample_certificate`, `Sample_policy` |
| Pas un avis juridique (description 4, every ad) | `HomeNotLawFirm`, `PilotLimits` "de l’information et des outils, et non des conseils juridiques" |

Keyword "loi 42 harcèlement employeur" kept: the Assemblée nationale's bill page names it "Projet de loi n° 42, Loi
visant à prévenir et à combattre le harcèlement psychologique et la violence à caractère sexuel en milieu de travail"
(sanctioned 2024-03-27, L.Q. 2024, c. 4), read 2026-12-24.

## Settings

| Setting | Value |
|---|---|
| Campaign name | `CP-JAN27-QC-FR` |
| Campaign type | Search, goal "Website traffic" (no conversion goal: no Google tag, no pixel, no ad cookies on our site) |
| Networks | Google Search only. **Search partners off. Display Network off.** |
| Location | Québec (province). Presence: **"People in or regularly in your included locations"** (not "interest") |
| Language | French |
| Dates | Start 2027-01-06, end 2027-01-31 (26 days), after the owner opens the account on 2027-01-04/05 |
| Budget | **CA$15/day** (CA$400 / 26 days ≈ CA$15.38). Google may spend up to 2× on a single day; the month stays within 30.4 × daily. Total planned ≈ CA$390. |
| Account budget limit | CA$400 (Billing > Account budgets), so nothing can go over even if a setting is wrong |
| Bidding | **Maximize clicks, maximum CPC bid limit CA$4.00** [ESTIMATE: HR and health-and-safety words in Québec French are B2B terms; we expect CA$2 to CA$5 a click, no dated source]. Fallback: Manual CPC at CA$4.00 if the day's budget is gone before noon. |
| Ad schedule | Every day, 06:00–22:00, Eastern time [ASSUMPTION: owners of small businesses also search evenings and weekends] |
| Ad rotation | Optimize |
| Auto-tagging | **Off** (Admin > Account settings): no gclid; the `src=gads-jan` label alone records the channel |
| Automatically created assets | **Off**, and **auto-apply recommendations off**, and no AI Max / broad match / final URL expansion: Google must not write headlines that break the rules above or send people to another page |
| Final URL (every ad) | `https://complicequebec.ca/fr/pilot?src=gads-jan` |
| Sitelinks, callouts | None at first (every link must carry `gads-jan`; one page is enough) |

**Clicks expected:** about 100 to 190 in the month [ESTIMATE: CA$390 at CA$2 to CA$4 a click].

## Success and stop rule

- **Success:** at least **2 fitting applications** (5 to 49 people, Québec) labelled `gads-jan` on the admin
  pilot page by **2027-01-31**.
- **Stop rule:** **0 applications labelled `gads-jan` after CA$250 spent** → pause the campaign the same day; the
  Director writes why in the roadmap and the next Friday report.
- **Before starting:** the pilot page must be open (the form shows, not "Les places du programme pilote sont
  comblées"). If the 3 places fill during January, pause the campaign the same day: an ad must not lead to a closed form.
- **Every 2 to 3 days** (Director, from the owner's screenshots or access): Search terms report. Add as campaign
  negatives the searches by employees (plaintes, recours), job seekers, schools, France, and free-template
  seekers. Pause a keyword with 15+ clicks and no application while others work.

## Ad groups and why

Search themes come from the Québec obligations Complice covers (ObligationsQuebec.sql) and from what an owner with
no HR department types when a rule lands on their desk.

1. **QC - Politique harcèlement.** Every Québec employer must have the policy (Loi sur les normes du travail,
   art. 81.19), and since 2024 it has more required parts: the most common "what do I need" search for a small
   employer [ASSUMPTION]. It is also Complice's strongest proof: the sample PDF on the pilot page *is* that policy,
   and the first call adopts the first policy. Keywords all contain "politique" or "employeur": "harcèlement
   psychologique" alone is searched mostly by employees, so it is not bought.
2. **QC - Prévention SST.** The prevention regime in force since 2025-10-01 (plan d'action under 20 workers,
   programme de prévention at 20 or more) is new and confusing; Complice has both as templates.
3. **QC - Obligations employeur.** The broad question ("obligations employeur québec"): the page answers it with
   "gardez le fil de vos obligations RH". Wider, so the costliest in wasted clicks; watch it first.
4. **QC - Logiciel RH PME.** People already shopping for a tool. Complice is not payroll or scheduling software,
   so paie, horaire, feuille de temps, pointage are negatives.

Not bought: "modèle politique harcèlement psychologique gratuit" and the like. The CNESST gives a free model; people
looking for a free download leave a pilot page with calls and weekly questions. Phrase keywords like
"politique harcèlement psychologique" still show for "modèle politique …" searches, which is fine; "gratuit",
"exemple", "word", "télécharger" are negatives.

## Ads, keywords

Every ad uses the same final URL. Headlines 8–15 (the offer) are the same in every group; Google combines them with
the group's own headlines 1–7. Descriptions 2 and 4 are the same in every group.

#### Ad group « QC - Politique harcèlement »

Display URL: complicequebec.ca/pilote/harcèlement

Keywords: "politique harcèlement psychologique", [politique harcèlement psychologique], "politique de prévention du harcèlement psychologique", "politique harcèlement psychologique employeur", "politique harcèlement psychologique entreprise", "politique harcèlement psychologique pme", "politique harcèlement au travail québec", "politique harcèlement sexuel travail", "politique prise en charge harcèlement", "politique harcèlement cnesst", "obligation employeur harcèlement psychologique", "loi 42 harcèlement employeur".

| # | Headline | Chars |
|---|---|---|
| 1 | Politique sur le harcèlement | 28 |
| 2 | Harcèlement psychologique | 25 |
| 3 | Adoptez votre 1re politique | 27 |
| 4 | Prévention du harcèlement | 25 |
| 5 | Signature sur cellulaire | 24 |
| 6 | Certificats de signature | 24 |
| 7 | Voyez un exemple de politique | 29 |
| 8 | Programme pilote gratuit | 24 |
| 9 | Gratuit pendant 4 semaines | 26 |
| 10 | PME de 5 à 49 personnes | 23 |
| 11 | Pour les PME sans service RH | 28 |
| 12 | Aide à l’installation incluse | 29 |
| 13 | Aucune carte de crédit | 22 |
| 14 | 3 places au programme pilote | 28 |
| 15 | Proposez votre entreprise | 25 |

| # | Description | Chars |
|---|---|---|
| 1 | Essayez Complice gratuitement 4 semaines. Nous vous aidons à adopter votre 1re politique. | 89 |
| 2 | PME du Québec de 5 à 49 personnes, sans service RH. 3 places. Aucune carte de crédit. | 85 |
| 3 | Votre personnel signe la politique sur son téléphone, par un lien et sans compte. | 81 |
| 4 | De l’information qui cite ses sources officielles, et des outils. Pas un avis juridique. | 88 |

#### Ad group « QC - Prévention SST »

Display URL: complicequebec.ca/pilote/prévention

Keywords: "programme de prévention cnesst", "programme de prévention pme", "programme de prévention entreprise", [programme de prévention], "plan d'action sst", "plan d'action santé sécurité", "plan d'action cnesst", "mécanismes de prévention cnesst", "règlement sur les mécanismes de prévention", "nouveau règlement prévention cnesst", "obligations sst employeur", "obligations santé sécurité travail".

| # | Headline | Chars |
|---|---|---|
| 1 | Programme de prévention | 23 |
| 2 | Plan d’action en SST | 20 |
| 3 | Prévention SST en PME | 21 |
| 4 | Modèles à remplir | 17 |
| 5 | Sources officielles citées | 26 |
| 6 | Formations à renouveler | 23 |
| 7 | Cahier de preuves en PDF | 24 |
| 8 | Programme pilote gratuit | 24 |
| 9 | Gratuit pendant 4 semaines | 26 |
| 10 | PME de 5 à 49 personnes | 23 |
| 11 | Pour les PME sans service RH | 28 |
| 12 | Aide à l’installation incluse | 29 |
| 13 | Aucune carte de crédit | 22 |
| 14 | 3 places au programme pilote | 28 |
| 15 | Proposez votre entreprise | 25 |

| # | Description | Chars |
|---|---|---|
| 1 | Modèles de plan d’action et de programme de prévention à remplir avec vos réponses. | 83 |
| 2 | PME du Québec de 5 à 49 personnes, sans service RH. 3 places. Aucune carte de crédit. | 85 |
| 3 | Rappels des formations à renouveler, et un seul cahier de preuves en PDF. | 73 |
| 4 | De l’information qui cite ses sources officielles, et des outils. Pas un avis juridique. | 88 |

#### Ad group « QC - Obligations employeur »

Display URL: complicequebec.ca/pilote/obligations

Keywords: "obligations employeur québec", "obligations de l'employeur québec", "obligations employeur pme", "obligations employeur cnesst", "obligations légales employeur québec", "obligations employeur petite entreprise", "affichage obligatoire employeur québec", "obligations employeur normes du travail", "responsabilités employeur québec", "obligations rh pme", [obligations employeur québec].

| # | Headline | Chars |
|---|---|---|
| 1 | Obligations de l’employeur | 26 |
| 2 | Obligations RH au Québec | 24 |
| 3 | Règles du Québec pour PME | 25 |
| 4 | Gardez le fil de vos règles RH | 30 |
| 5 | Sources officielles citées | 26 |
| 6 | Politiques et signatures | 24 |
| 7 | Rappels avant l’échéance | 24 |
| 8 | Programme pilote gratuit | 24 |
| 9 | Gratuit pendant 4 semaines | 26 |
| 10 | PME de 5 à 49 personnes | 23 |
| 11 | Pour les PME sans service RH | 28 |
| 12 | Aide à l’installation incluse | 29 |
| 13 | Aucune carte de crédit | 22 |
| 14 | 3 places au programme pilote | 28 |
| 15 | Proposez votre entreprise | 25 |

| # | Description | Chars |
|---|---|---|
| 1 | Gardez le fil de vos obligations RH, même sans service RH. Gratuit pendant 4 semaines. | 86 |
| 2 | PME du Québec de 5 à 49 personnes, sans service RH. 3 places. Aucune carte de crédit. | 85 |
| 3 | Règles du Québec qui peuvent s’appliquer, politiques à signer et rappels avant l’échéance. | 90 |
| 4 | De l’information qui cite ses sources officielles, et des outils. Pas un avis juridique. | 88 |

#### Ad group « QC - Logiciel RH PME »

Display URL: complicequebec.ca/pilote/pme

Keywords: "logiciel rh pme", "logiciel rh québec", "logiciel rh petite entreprise", "logiciel conformité rh", "outil rh pme", "gestion rh petite entreprise", "gestion rh pme québec", "logiciel santé sécurité travail pme", "logiciel sst pme", "signature politiques employés", "accusé de lecture politique", [logiciel rh pme].

| # | Headline | Chars |
|---|---|---|
| 1 | Logiciel RH pour PME | 20 |
| 2 | Outil RH pour PME du Québec | 27 |
| 3 | Politiques et signatures | 24 |
| 4 | Trousse d’accueil du personnel | 30 |
| 5 | Signature sur cellulaire | 24 |
| 6 | Cahier de preuves en PDF | 24 |
| 7 | Rappels avant l’échéance | 24 |
| 8 | Programme pilote gratuit | 24 |
| 9 | Gratuit pendant 4 semaines | 26 |
| 10 | PME de 5 à 49 personnes | 23 |
| 11 | Pour les PME sans service RH | 28 |
| 12 | Aide à l’installation incluse | 29 |
| 13 | Aucune carte de crédit | 22 |
| 14 | 3 places au programme pilote | 28 |
| 15 | Proposez votre entreprise | 25 |

| # | Description | Chars |
|---|---|---|
| 1 | Politiques à signer, trousse d’accueil, rappels et un seul cahier de preuves en PDF. | 84 |
| 2 | PME du Québec de 5 à 49 personnes, sans service RH. 3 places. Aucune carte de crédit. | 85 |
| 3 | Votre personnel signe sur son téléphone, par un lien, sans compte. Aide à l’installation. | 89 |
| 4 | De l’information qui cite ses sources officielles, et des outils. Pas un avis juridique. | 88 |

## Negative keywords (campaign level, phrase match)

emploi, emplois, offre d'emploi, carrière, salaire, stage, cours, formation gratuite, formation en ligne, certificat, attestation, diplôme, université, cégep, avocat, avocate, avocats, notaire, plainte, porter plainte, victime, recours, dénoncer, témoignage, congédiement, indemnité, arrêt de travail, tribunal, tat, syndicat, convention collective, gratuit, gratuite, word, docx, pdf gratuit, télécharger, exemple, définition, c'est quoi, wikipedia, école, élèves, enfants, famille, france, belgique, suisse, inrs, code du travail, légifrance, service-public, ontario, paie, logiciel de paie, feuille de temps, horaire, pointage, consultant, consultante, conseiller, conseillère, firme, agence de placement.

Why: job seekers and training buyers (emploi, cours, formation gratuite, certificat, attestation…); employees with a
complaint, and lawyers (plainte, victime, recours, avocat, tribunal, tat, syndicat…), who would read the ad as legal
help; free-template seekers (gratuit, exemple, word, télécharger); schools and families (école, élèves, enfants);
France, Belgium and Switzerland (code du travail, légifrance, inrs, service-public); Ontario (the Québec domain never
shows Ontario content); payroll and scheduling software (paie, horaire, pointage); consultants and agencies
(consultant, conseiller, firme, agence de placement), who sell the same help rather than buy it.
The checker makes sure no negative blocks one of our own keywords.

## What the owner clicks in Google Ads (about 30 minutes, after the account is open)

1. Open **ads.google.com**, signed in with the Complice Google account. If Google offers "Smart campaign", choose
   **Switch to Expert mode**; then "Create an account without a campaign". Country Canada, time zone **Eastern
   (Toronto)**, currency **CAD** (these three cannot be changed later).
2. **Billing**: add the payment method. Then **Billing > Account budgets > New**: CA$400, start now, end 2027-01-31.
3. **Admin > Account settings > Auto-tagging**: off. **Recommendations > Auto-apply**: turn every item off.
4. **Campaigns > + New campaign** > "Create a campaign without a goal's guidance" > **Search** > tick only
   "Website visits", enter `https://complicequebec.ca/fr/pilot?src=gads-jan`, name `CP-JAN27-QC-FR`.
5. **Bidding**: Clicks (Maximize clicks), tick "Set a maximum cost per click bid limit": **4.00**.
6. **Campaign settings**: Networks: untick "Search Network partners" and "Display Network". Locations: "Enter
   another location" > **Québec, Canada** > Target; Location options: **Presence**. Languages: **French** only (remove
   English). Turn off any "AI Max", "broad match" or "automatically created assets" switch. More settings: start
   **2027-01-06**, end **2027-01-31**; Ad schedule every day 06:00–22:00.
7. Skip the keyword and ad step Google offers (or make one placeholder ad group to get through it, and delete it after
   step 9). **Budget**: CA$15.00 per day. Publish.
8. Install **Google Ads Editor** (free, ads.google.com/editor), sign in, download the account.
9. **Account > Import > From file**: first `keywords.csv`, then `negatives.csv`, then `ads.csv` (in that order: the
   ad groups are created by the keyword file). Check the column mapping: "Match type" → "Criterion type"; Path 1 and
   Path 2 → "Path 1", "Path 2"; if asked, the ad type is "Responsive search ad". Click **Keep** on the review screen.
10. In Editor, look over the 4 ad groups (each 15 headlines, 4 descriptions). In each ad, **pin Description 4**
    ("… Pas un avis juridique.") **to position 2** (pin icon next to the description): Google shows at most 2 of the
    4 descriptions, and the disclaimer must be one of them. Then **Post**. In ads.google.com, ads
    show "Under review" for up to a working day.
11. Tell the Director when it is posted, and give access to read the reports (or send a screenshot of the Search
    terms report every 2 to 3 days).

If Google asks for **advertiser verification** (identity and the business), that is for the owner only: use the
company's details once the company exists, or the owner's own as the paying person.
