# French review: January pilot ads → pilot page → confirmation → reply emails → privacy (2026-12-25)

Québec French editor. Read side by side: `docs/marketing/ads/complice-pilot/` (ads.csv, campaign.md, keywords.csv,
after commit fa33bfa), `src/Complice.Web/Pages/Pilot.cshtml` with its `Pilot*` and `Sample*` strings in
`Resources/SharedResource.fr.resx` (Québec variants `__QC` where they exist), the confirmation `PilotSent`, the
reply emails in `docs/releases/pilot-playbook.md` §3 (the app emails nothing to the applicant: `Pilot.cshtml.cs`
sends only an internal notice to support@), the French pilot terms (`docs/marketing/pilot-terms.md`) and
`Pages/Legal/_PrivacyFr.cshtml` line 39 (source label).

**What already holds:** the offer claims (free, 4 weeks, help to install, 1st policy, 5 to 49 people, Québec, no HR
department, no card, 3 places, "Proposer votre entreprise", "pas un avis juridique") are all backed by the page,
in the same words. The ads never say conforme, garanti, obligatoire. Gender-neutral wording holds everywhere
(personnel, personnes, personne propriétaire). Non-breaking spaces are in place before « : » in the resx and the
privacy page; no space before ? and ; follows our resx rule (accepted by the OQLF in word processing). The privacy
paragraph on the source label is clear and matches what the code stores (`PilotData.CleanSource`). The reply
emails match the page (20-minute call, staff and first policy, no card, 4 weeks from the call, « J'accepte »).

**Main finding:** the ads land on `/fr/pilot`, not on the home page, but 3 of the 4 ad groups sell product features
that only the home page states. A visitor who clicked "Signature sur cellulaire" or "Formations à renouveler" finds
nothing about it on the page they land on (and Google rates landing-page relevance).

## Must fix before the ads start (2027-01-06)

| # | File, key or line | Current text | Proposed text | Why |
|---|---|---|---|---|
| M1 | `Pilot.cshtml` after `PilotIntro` + new key `PilotWhat__QC` in SharedResource.fr.resx (and EN `PilotWhat__QC`; an Ontario `PilotWhat` from Ontario facts only, or no line on the Ontario page) | *(nothing: the page never says what Complice does)* | « Complice vous aide à garder le fil de vos obligations RH&nbsp;: les règles du Québec qui peuvent s'appliquer, avec leurs sources officielles; des modèles de politique, de plan d'action et de programme de prévention que vous remplissez avec vos propres réponses; la signature de votre personnel sur son téléphone, à partir d'un lien et sans compte; la trousse d'accueil; les rappels des formations à renouveler, et un seul cahier de preuves PDF. » (non-breaking space before « : » in the resx) | Message match. Ad claims not backed on the landing page: Signature sur cellulaire / par un lien et sans compte (groups Harcèlement, Logiciel), Trousse d'accueil du personnel, Rappels avant l'échéance, Formations à renouveler, Sources officielles citées, Modèles à remplir, Plan d'action / Programme de prévention, Règles du Québec (qui peuvent s'appliquer), Le fil de vos obligations RH. Every phrase above is the home page's own wording (`HomeTitle__QC`, `HomeDescription__QC`, `HomeLead`, `HomeGetSign`, `HomeGetPack`, `HomeGetDates`, `HomeNotLawFirm`), so no new legal statement. "qui peuvent s'appliquer" keeps it information, not a reading of their situation. Optional: add « les affiches à installer » if the keyword "affichage obligatoire employeur québec" stays (the app has the posters page; the pilot page and ads never mention it). |

## Should fix (before the first `gads-jan` application if possible)

| # | File, key or line | Current text | Proposed text | Why |
|---|---|---|---|---|
| S1 | resx `PilotIntro__QC` | Vous avez de 5 à 49 personnes à votre emploi au Québec et pas de service RH? Essayez Complice gratuitement pendant 4 semaines, avec notre aide pour l'installer. | Vous avez de 5 à 49 personnes à votre emploi au Québec et pas de service RH? Essayez Complice gratuitement pendant 4 semaines, avec notre aide pour l'installer. Aucune carte de crédit. Il y a 3 places. | Above the fold on a phone, only the intro shows. "Aucune carte de crédit" and "3 places" are in every ad but are stated on the page only far below (`PilotEnd1`, `PilotSelection`). |
| S2 | `Pilot.cshtml` under the intro (reuse key `PilotBannerLink`) | *(no button before the form; on a phone the form is several screens down)* | A link-button « Proposer votre entreprise » to `#apply` | Every ad ends on "Proposez votre entreprise"; the page should offer that action where the visitor lands. Layout change for Sally/Amelia. |
| S3 | resx `PilotCertificate` **and** pilot-terms.md FR ("appel de fin de projet pilote", "certificat de projet pilote") | … après notre appel de fin de projet pilote, 3 mois de plus gratuits … | … après notre appel de fin du programme pilote, 3 mois de plus gratuits … (terms: « certificat du programme pilote ») | Everywhere else (ads, page, privacy, emails) it is « programme pilote ». Change page and terms together: they must stay word for word the same (QA2-010). |
| S4 | resx `PilotSelection` | Il y a 3 places. Nous lisons chaque demande et répondons par courriel, que votre entreprise soit retenue ou non. | Il y a 3 places. Nous lisons chaque demande et répondons par courriel d'ici 3 jours ouvrables, que votre entreprise soit retenue ou non. | The playbook (§2) commits to 3 business days; say it once, the same way. |
| S5 | resx `PilotSent` (confirmation) | Merci, votre demande est envoyée. Nous vous répondrons par courriel. | Merci, votre demande est envoyée. Nous la lirons et vous répondrons par courriel d'ici 3 jours ouvrables, que votre entreprise soit retenue ou non. | No confirmation email is sent, so this message is all the applicant gets; it should repeat the page's promise, not a shorter one. |
| S6 | pilot-playbook.md §3, « Refuser, français » | Le programme pilote s'adresse aux entreprises qui comptent de 5 à 49 personnes … Nous ne pouvons donc pas inclure [nom de l'entreprise] cette fois-ci. | Keep for businesses outside the criteria; add a second decline for a fitting business not chosen: « Merci de votre demande. Les places du programme pilote au Québec sont maintenant prises : nous ne pouvons donc pas inclure [nom de l'entreprise] cette fois-ci. Vous pouvez quand même essayer Complice gratuitement pendant 14 jours, sans carte : [adresse du site]. Votre demande est conservée 1 an, puis supprimée. » | §2 says "the rest are declined with the 14-day trial offer", but the only decline text tells a fitting business it does not fit. With ads, several fitting businesses may apply. |
| S7 | ads.csv, all groups, Description 2 | PME du Québec de 5 à 49 personnes, sans service RH. Il y a 3 places. Aucune carte. | PME du Québec de 5 à 49 personnes, sans service RH. 3 places. Aucune carte de crédit. (85 chars) | « Aucune carte. » alone is unclear (carte = card, map, menu); headline 13 already says « de crédit ». Update campaign.md table too. |
| S8 | ads.csv, QC - Prévention SST, Description 3 | Rappel des certificats de formation à renouveler et un seul cahier de preuves en PDF. | Rappels des formations à renouveler, et un seul cahier de preuves en PDF. (73 chars) | « Rappel … et un seul cahier » does not read as one sentence; two parallel noun phrases do. |

## Nice

| # | File, key or line | Current text | Proposed text | Why |
|---|---|---|---|---|
| N1 | ads.csv, QC - Obligations employeur, Headline 2 | Vos obligations RH au Québec | Obligations RH au Québec (24) | Without « vos », the ad does not suggest we know this business's obligations; the page says « qui peuvent s'appliquer ». Low risk (description 4 with "Pas un avis juridique" is pinned). |
| N2 | ads.csv, QC - Obligations employeur, Headline 4 | Le fil de vos obligations RH | Gardez le fil de vos règles RH (30) | A verbless fragment reads oddly alone; this is `HomeLead`'s wording (« Gardez le fil des règles RH »). |
| N3 | resx `PilotGetTitle`, `PilotAskTitle` | Vous recevez / Nous vous demandons | Ce que vous recevez / Ce que nous vous demandons | More natural as headings; same as the pilot terms' headings. |
| N4 | resx `PilotEnd2` and pilot-terms.md FR | … vous abonner à un forfait au prix affiché sur la page de facturation, ou ne rien faire et votre compte passe au forfait gratuit (rien n'est supprimé), ou partir. | … vous abonner à un forfait au prix affiché sur la page de facturation, ne rien faire (votre compte passe alors au forfait gratuit et rien n'est supprimé) ou partir. | « ne rien faire et votre compte passe » breaks the list of three infinitives. Change both files together. |
| N5 | resx `PilotTitle` (add `PilotTitle__QC`) | Programme pilote Complice | Programme pilote Complice : gratuit pendant 4 semaines | The H1 then repeats the ads' main promise. Optional if S1 is done. |
| N6 | pilot-playbook.md §1, first check | The page says "a 30-minute session" and "one 15-minute call at the end" … | Mark done: the page now says two calls of about 20 minutes (`PilotAsk2`), the same as the terms. | Out of date; avoids a needless check before the first acceptance. |

Not changed on purpose: « Signature sur cellulaire » (natural in Québec; the page says « téléphone », both fine);
« Aide à l'installation incluse » (matches the page's « aide pour vous installer »); « Pas un avis juridique » in the
ads versus « pas des conseils juridiques » on the page (both correct; the longer form does not fit description 4's
90 characters). No legal statement is added by this review; M1 only reuses home page wording already in
docs/legal-review.md.
