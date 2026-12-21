# Law watch 2026-12-21: 4 changes, 10 new items to check, 107 new failures

Deterministic comparison of the official sources with last week's snapshot. Nothing here changes our content by itself: the Director triages, then the guide, rule or template is updated and a new version is published (docs/law-watch/README.md).

| | Québec | Ontario | Total |
|---|---|---|---|
| Sources checked | 133 | 72 | 205 |
| Fetched OK | 18 | 71 | 89 |
| Changed (pages, laws, regulations) | 2 | 2 | 4 |
| New feed items that may concern us | 0 | 10 | 10 |
| First snapshot (baseline) | 11 | 31 | 42 |
| Unchanged | | | 38 |
| Failed | 115 | 1 | 116 (107 new) |

## Changed sources

### on-ontario-statute-00e41

- Employment Standards Act, section 41.1.1: <https://www.ontario.ca/laws/statute/00e41> (ON, law)
- Affects: Guides: `electronic-monitoring-policy`, `ontario-eating-periods-and-rest`, `ontario-family-responsibility-and-bereavement-leave`, `ontario-minimum-wage`, `ontario-overtime-pay`, `ontario-pregnancy-and-parental-leave`, `ontario-probation-period`, `ontario-record-of-employment`, `ontario-reprisals`, `ontario-sick-days`, `ontario-temporary-layoff`, `ontario-tips-and-tip-pooling`, `ontario-uniforms-breakage-and-pay-deductions`, `ontario-wage-statement`, `public-holiday-pay`, `right-to-disconnect-policy`, `severance-pay`, `termination-pay`, `vacation-pay`; Rules (obligations): `ON/disconnect_policy`, `ON/monitoring_policy`; Pages and calculators: `src/Complice.Web/Pages/_HelpFr.cshtml`; Templates: `ON/disconnect_policy`, `ON/monitoring_policy`
- 2 lines added, 1 removed

```diff
- statute/00e41 | current | from 2026-01-01 | Employment Standards Act, 2000, S.O. 2000, c. 41
+ statute/00e41 | current | from 2026-12-10 | Employment Standards Act, 2000, S.O. 2000, c. 41
+ statute/00e41/v84 | historical | from 2026-01-01 to 2026-12-09 | Employment Standards Act, 2000, S.O. 2000, c. 41
  statute/00e41/v83 | historical | from 2025-11-27 to 2025-12-31 | Employment Standards Act, 2000, S.O. 2000, c. 41
  statute/00e41/v82 | historical | from 2025-06-19 to 2025-11-26 | Employment Standards Act, 2000, S.O. 2000, c. 41
```

### on-ontario-statute-90o01

- Occupational Health and Safety Act, sections 32.0.6, 32.0.7 and 55.3: <https://www.ontario.ca/laws/statute/90o01> (ON, law)
- Affects: Guides: `harassment-complaint-next-steps`, `health-and-safety-policy`, `health-and-safety-representative-or-committee`, `ontario-proof-staff-received-policies`, `ontario-reprisals`, `ontario-washroom-cleaning-records`, `required-workplace-posters`, `workplace-harassment-policy`, `workplace-violence-policy`; Legal review list: `docs/legal-review.md`; Rules (obligations): `ON/harassment_policy`, `ON/harassment_program`, `ON/hs_representative`, `ON/jhsc`, `ON/ohs_policy`, `ON/ohs_poster`, `ON/ohs_program`, `ON/violence_policy`, `ON/violence_program`; Posters: `ON/ohs_act`; Templates: `ON/harassment_policy`, `ON/ohs_policy`, `ON/violence_policy`
- 2 lines added, 1 removed

```diff
- statute/90o01 | current | from 2025-11-27 | Occupational Health and Safety Act, R.S.O. 1990, c. O.1
+ statute/90o01 | current | from 2026-12-10 | Occupational Health and Safety Act, R.S.O. 1990, c. O.1
+ statute/90o01/v52 | historical | from 2025-11-27 to 2026-12-09 | Occupational Health and Safety Act, R.S.O. 1990, c. O.1
  statute/90o01/v51 | historical | from 2025-07-01 to 2025-11-26 | Occupational Health and Safety Act, R.S.O. 1990, c. O.1
  statute/90o01/v50 | historical | from 2025-01-01 to 2025-06-30 | Occupational Health and Safety Act, R.S.O. 1990, c. O.1
```

### qc-oqlf-entreprises-plus-demarche-html

- OQLF: Francization process for businesses: <https://www.oqlf.gouv.qc.ca/francisation/entreprises/entreprises_plus/demarche.html> (QC, guidance)
- Affects: Guides: `quebec-francization-25-employees`; Legal review list: `docs/legal-review.md`
- 136 lines added, 17 removed

```diff
+ Aller directement au contenu
  Office québécois de la langue française
- Commission de toponymie
- # Interruption de l’accès au site Web
- Veuillez réessayer plus tard.
- L’Office québécois de la langue française est désolé des inconvénients que cette situation pourrait occasionner.
- La Commission de toponymie est désolée des inconvénients que cette situation pourrait occasionner.
- Merci de votre compréhension!
- document.addEventListener("DOMContentLoaded", function() {
- var domaineActuel = window.location.hostname;
- if (domaineActuel.indexOf('oqlf.gouv.qc.ca') > -1) {
- document.getElementById('lien_oqlf').style.display = 'block';
- document.getElementById('txt_oqlf').style.display = 'block';
- } else {
- document.getElementById('lien_topo').style.display = 'block';
- document.getElementById('txt_topo').style.display = 'block';
- }
- });
- </script
+ Nous joindre
+ Vitrine linguistique
+ # Entreprises
+ Les entreprises qui emploient au Québec 25 personnes ou plus durant une période de 6 mois ont l’obligation de s’inscrire à l’Office québécois de la langue française afin d’entamer une démarche de francisation. Celles qui ne sont pas encore inscrites doivent le faire via le Portail OQLF. Notez que la …
+ #### Accéder au Portail OQLF pour entreprendre une démarche de francisation
+ #### Règlement sur la langue du commerce et des affaires
+ #### Balado
+ ## Obligations des entreprises
+ Toutes les entreprises ont des obligations en ce qui concerne la langue du travail ainsi que la langue du commerce et des affaires. Elles ont notamment l’obligation de respecter le droit fondamental des travailleurs et travailleuses d’exercer leurs activités en français. Elles sont aussi tenues de r …
+ ### Démarche de francisation des entreprises employant 25 personnes ou plus
+ Afficher tout le contenu
+ Analyse de la situation linguistique
+ +
+ Dans les trois mois suivant la date de délivrance de l’attestation d’inscription, l’entreprise évalue la situation de l’utilisation du français dans le cadre de son fonctionnement général ainsi que dans ses communications internes et externes, et elle transmet les renseignements pertinents à l’Offic …
+ ##### Évaluation de la généralisation de l’utilisation du français
+ Si, après avoir examiné l’analyse de la situation linguistique de l’entreprise, l’Office estime que l’utilisation du français est généralisée à tous les niveaux de celle-ci, il lui délivre un certificat de francisation. L’entreprise devra ensuite assurer la permanence de l’utilisation du français. S …
+ Programme de francisation
+ (si nécessaire, selon la situation de l’entreprise)
+ +
+ #### Demande d’élaboration d’un programme de francisation
+ L’Office demande à l’entreprise de lui soumettre un programme de francisation portant sur les éléments qui doivent être corrigés (Charte de la langue française, articles 140, 141 et 142). Ce programme doit avoir pour but la généralisation de l’utilisation du français au sein de l’entreprise.
  … 115 more diff lines (see the snapshot diff in the pull request)
```

### qc-quebec-exercer-droits-langue-francaise-obligations

- Québec: Language obligations of businesses: <https://www.quebec.ca/culture/langue-francaise/exercer-droits-langue-francaise/obligations> (QC, guidance)
- Affects: Guides: `quebec-francization-25-employees`, `quebec-hiring-your-first-employee`; News: `quebec-francization-25-employees-2025`; Rules (obligations): `QC/french_at_work`
- 1 line added, 1 removed

```diff
  À propos de la Charte de la langue française
  Utilisation d’une autre langue que le français par l’administration publique
- 5 août 2026
+ 15 décembre 2026
  
```

## New items in the official feeds

### Gazette officielle du Québec, Partie 2: Lois et règlements (latest issues)

<https://www.publicationsduquebec.gouv.qc.ca/gazette-officielle/partie-2-lois-et-reglements/>

- Nothing that matches our subjects.

<details><summary>24 other new items (no match with our subjects)</summary>

- 2026-12-16: Arrêtés ministériels: Mise en œuvre du Programme général d'assistance financière lors de sinistres relativement à l'imminence de mouvement de sol menaçant le bâtiment sis au 123, place des Phares, dans la municipalité de Saint-Antoine-de-Tilly
- 2026-12-16: Décisions: Régimes complémentaires d'avantages sociaux dans l'industrie de la construction
- 2026-12-16: Décisions: 13265 Prix du lait de consommation
- 2026-12-16: Décisions: 13266 Catégories de producteurs, leur représentation et leur cotisation annuelle à l'Union des producteurs agricoles
- 2026-12-16: Décrets administratifs: 1454-2026 Modification du décret numéro 1151-2026 du 15 juillet 2026 concernant la nomination de membres dont le président du conseil d'administration de la Société de développement des entreprises culturelles
- 2026-12-16: Décrets administratifs: 1455-2026 Approbation de l'Avenant au Protocole d'entente modifié et mis à jour afin de permettre la tenue de la compétition F1 Academy et d'une étape des championnats de Formule 2 et de Formule 3 dans le cadre du Grand Prix du Canada de Formule 1 à Montréal entre le gouvernement du Québec, l'Agence de développement économique du Canada pour les régions du Québec, L'Office des congrès et du tourisme du grand Montréal inc. et la Société du parc Jean-Drapeau et l'autorisation à la Société du parc Jean-Drapeau de conclure cet avenant
- 2026-12-16: Décrets administratifs: 1457-2026 Composition et mandat de la délégation officielle du Québec à la rencontre provinciale-territoriale des ministres des Finances qui se tiendra le 26 novembre 2026
- 2026-12-16: Décrets administratifs: 1458-2026 Renouvellement du mandat de membres et nomination de membres à temps partiel du Tribunal administratif du logement
- 2026-12-16: Décrets administratifs: 1459-2026 Monsieur Ross Robins, membre à temps partiel du Tribunal administratif du logement
- 2026-12-16: Décrets administratifs: 1461-2026 Désignation de monsieur Gérald Lemoyne comme président de l'Office de la sécurité économique des chasseurs cris
- 2026-12-16: Décrets administratifs: 1462-2026 Composition et mandat de la délégation officielle du Québec à la réunion fédérale-provinciale-territoriale du Forum des ministres du marché du travail qui se tiendra le 2 décembre 2026
- 2026-12-16: Décrets administratifs: 1463-2026 Ministre et ministère de l'Immigration et de l'Intégration
- 2026-12-16: Projets de règlement: Élaboration, mise en œuvre et soutien financier d'un système de consigne de certains contenants
- 2026-12-16: Règlements et autres actes: Règlement 52-112 sur l'information concernant les mesures financières non conformes aux PCGR et d'autres mesures financières
- 2026-12-16: Règlements et autres actes: Règlement 11-102 sur le régime de passeport
- 2026-12-16: Règlements et autres actes: Règlement 31-103 sur les obligations et dispenses d'inscription et les obligations continues des personnes inscrites
- 2026-12-16: Règlements et autres actes: Déclaration obligatoire de certaines émissions de contaminants dans l'atmosphère
- 2026-12-16: Règlements et autres actes: Prolongation de la suspension de l'interdiction de circuler avec un véhicule routier sur le pont P-10942 de l'autoroute 30 assujetti à un péage en vertu de la Loi concernant les partenariats en matière d'infrastructures de transport à moins que le montant du péage et les frais ne soient acquittés conformément à cette loi
- 2026-12-16: Règlements et autres actes: 1469-2026 Application de la Loi sur le régime de retraite des élus municipaux
- 2026-12-16: Règlements et autres actes: 1480-2026 Permis de comptabilité publique de l'Ordre des comptables professionnels agréés du Québec
- 2026-12-16: Règlements et autres actes: 1481-2026 Personnel d'entretien d'édifices publics de la région de Montréal
- 2026-12-16: Règlements et autres actes: 1482-2026 Personnel d'entretien d'édifices publics de la région de Québec
- 2026-12-16: Règlements et autres actes: 1489-2026 Contenu obligatoire de l'avis de modification du bail d'un logement
- 2026-12-16: Règlements et autres actes: 1490-2026 Formulaires de bail obligatoires et sur les mentions de l'avis au nouveau locataire

</details>

### Ontario e-Laws: most recently amended regulations

<https://www.ontario.ca/laws?type=regulation>

- Nothing that matches our subjects.

<details><summary>1 other new item (no match with our subjects)</summary>

- 2026-12-10: O. Reg. 241/19: GREENHOUSE GAS EMISSIONS PERFORMANCE STANDARDS (Environmental Protection Act)

</details>

### Ontario e-Laws: most recently amended statutes

<https://www.ontario.ca/laws?type=statute>

- 2026-12-10: Ontario Labour Mobility Act, 2009, S.O. 2009, c. 24 (Ontario Labour Mobility Act, 2009) <https://www.ontario.ca/laws/statute/09o24>
- 2026-12-10: Employment Standards Act, 2000, S.O. 2000, c. 41 (Employment Standards Act, 2000) <https://www.ontario.ca/laws/statute/00e41>
- 2026-12-10: Occupational Health and Safety Act, R.S.O. 1990, c. O.1 (Occupational Health and Safety Act) <https://www.ontario.ca/laws/statute/90o01>

<details><summary>38 other new items (no match with our subjects)</summary>

- 2026-12-10: Intimate Images Protection Act, 2026, S.O. 2026, c. 15, Sched. 10 (Intimate Images Protection Act, 2026)
- 2026-12-10: Building Highways Faster Act, 2024, S.O. 2024, c. 25, Sched. 2 (Building Highways Faster Act, 2024)
- 2026-12-10: Fixing Long-Term Care Act, 2021, S.O. 2021, c. 39, Sched. 1 (Fixing Long-Term Care Act, 2021)
- 2026-12-10: Child, Youth and Family Services Act, 2017, S.O. 2017, c. 14, Sched. 1 (Child, Youth and Family Services Act, 2017)
- 2026-12-10: Ministry of Infrastructure Act, 2011, S.O. 2011, c. 9, Sched. 27 (Ministry of Infrastructure Act, 2011)
- 2026-12-10: Animal Health Act, 2009, S.O. 2009, c. 31 (Animal Health Act, 2009)
- 2026-12-10: Metrolinx Act, 2006, S.O. 2006, c. 16 (Metrolinx Act, 2006)
- 2026-12-10: Municipal Act, 2001, S.O. 2001, c. 25 (Municipal Act, 2001)
- 2026-12-10: Ministry of Health and Long-Term Care Appeal and Review Boards Act, 1998, S.O. 1998, c. 18, Sched. H (Ministry of Health and Long-Term Care Appeal and Review Boards Act, 1998)
- 2026-12-10: Denturism Act, 1991, S.O. 1991, c. 25 (Denturism Act, 1991)
- 2026-12-10: Dental Hygiene Act, 1991, S.O. 1991, c. 22 (Dental Hygiene Act, 1991)
- 2026-12-10: Chiropractic Act, 1991, S.O. 1991, c. 21 (Chiropractic Act, 1991)
- 2026-12-10: Audiology and Speech-Language Pathology Act, 1991, S.O. 1991, c. 19 (Audiology and Speech-Language Pathology Act, 1991)
- 2026-12-10: Courts of Justice Act, R.S.O. 1990, c. C.43 (Courts of Justice Act)
- 2026-12-10: Fuel Tax Act, R.S.O. 1990, c. F.35 (Fuel Tax Act)
- 2026-12-10: Construction Act, R.S.O. 1990, c. C.30 (Construction Act)
- 2026-12-10: Ministry of Health and Long-Term Care Act, R.S.O. 1990, c. M.26 (Ministry of Health and Long-Term Care Act)
- 2026-12-10: Ministry of Community and Social Services Act, R.S.O. 1990, c. M.20 (Ministry of Community and Social Services Act)
- 2026-12-10: Ministry of Training, Colleges and Universities Act, R.S.O. 1990, c. M.19 (Ministry of Training, Colleges and Universities Act)
- 2026-12-10: Environmental Protection Act, R.S.O. 1990, c. E.19 (Environmental Protection Act)
- 2026-12-10: Environmental Assessment Act, R.S.O. 1990, c. E.18 (Environmental Assessment Act)
- 2026-12-10: Agricultural Tile Drainage Installation Act, R.S.O. 1990, c. A.14 (Agricultural Tile Drainage Installation Act)
- 2026-12-10: Planning Act, R.S.O. 1990, c. P.13 (Planning Act)
- 2026-12-10: Highway Traffic Act, R.S.O. 1990, c. H.8 (Highway Traffic Act)
- 2026-12-10: Health Protection and Promotion Act, R.S.O. 1990, c. H.7 (Health Protection and Promotion Act)
- 2026-12-10: Ombudsman Act, R.S.O. 1990, c. O.6 (Ombudsman Act)
- 2026-12-10: Bees Act, R.S.O. 1990, c. B.6 (Bees Act)
- 2026-12-10: Health Insurance Act, R.S.O. 1990, c. H.6 (Health Insurance Act)
- 2026-12-10: Drug and Pharmacies Regulation Act, R.S.O. 1990, c. H.4 (Drug and Pharmacies Regulation Act)
- 2026-12-10: Healing Arts Radiation Protection Act, R.S.O. 1990, c. H.2 (Healing Arts Radiation Protection Act)
- 2026-12-07: Public Hospitals Act, R.S.O. 1990, c. P.40 (Public Hospitals Act)
- 2026-11-30: Supplementary Interim Appropriation for 2026-2027 Act, 2026, S.O. 2026, c. 12, Sched. 24 (Supplementary Interim Appropriation for 2026-2027 Act, 2026)
- 2026-11-30: Veterinary Professionals Act, 2024, S.O. 2024, c. 15, Sched. 1 (Veterinary Professionals Act, 2024)
- 2026-11-30: Protecting Farmers from Non-Payment Act (Regulating Agricultural Product Dealers and Storage Operators), 2023, S.O. 2023, c. 9, Sched. 30 (Protecting Farmers from Non-Payment Act (Regulating Agricultural Product Dealers and Storage Operators), 2023)
- 2026-11-30: Towing and Storage Safety and Enforcement Act, 2021, S.O. 2021, c. 26, Sched. 3 (Towing and Storage Safety and Enforcement Act, 2021)
- 2026-11-30: Securities Commission Act, 2021, S.O. 2021, c. 8, Sched. 9 (Securities Commission Act, 2021)
- 2026-11-30: Provincial Animal Welfare Services Act, 2019, S.O. 2019, c. 13 (Provincial Animal Welfare Services Act, 2019)
- 2026-11-30: Special Investigations Unit Act, 2019, S.O. 2019, c. 1, Sched. 5 (Special Investigations Unit Act, 2019)

</details>

### Ontario Regulatory Registry: news (new and updated proposals, approved regulations)

<https://www.regulatoryregistry.gov.on.ca/api/api/rss?type=news&lang=en>

- Nothing that matches our subjects.

<details><summary>14 other new items (no match with our subjects)</summary>

- 2026-10-01: Targeted Amendments to the Leave to Construct Framework for Electricity Transmission Projects
- 2026-07-10: Revoking the Class Environmental Assessment for Resource Stewardship and Facility Development Projects
- 2026-12-18: Proposed regulatory amendments under the Provincial Parks and Conservation Reserves Act, 2006 to expand Ontario's protected areas network (Summer 2026)
- 2026-07-10: Proposing a Project Evaluation Policy that would replace the Class Environmental Assessment for MNR (Ministry of Natural Resources) Resource Stewardship and Facility Development Projects
- 2026-12-17: Proposed Licensing Exemption for the Sale of GAP and Other Incidental Insurance Products
- 2026-11-10: Proposed amendments to O. Reg. 783/20 (General) under the Farm Registration and Farm Organizations Funding Act, (FRFOFA), to support program delivery.
- Land Transfer Tax Exemption for Neighbourhood Link Homes to transfer a 131-unit housing portfolio to The Neighbourhood Group Community Services in the City of Toronto.
- 2026-07-13: Proposed Amendments to O. Reg. 620/05 (High Occupancy Vehicle Lanes) and Possible Consequential Amendments to O. Reg. 227/16 (Pilot Project - HOT Lanes) under the Highway Traffic Act
- 2026-12-17: Advancing Critical Transmission Projects in Northeastern Ontario
- 2026-12-17: Advancing Critical Transmission Projects in South and Central Ontario
- 2026-12-17: Advancing A Critical Transmission Project in Eastern Ontario
- 2026-05-29: Proposed regulatory amendments to Ontario Regulation 484/09: Grain - Plan
- 2026-12-14: Proposed Amendments to O. Reg.272/14: Veal Cattle - Plan under the Farm Products Marketing Act.
- Amendments to the Regulations under the Construction Act

</details>

### Ontario Ministry of Labour, Immigration, Training and Skills Development: news

<https://news.ontario.ca/mlitsd/en/rss/news.rss>

- 2026-12-18: Ontario Making Construction Safety Training More Affordable <https://news.ontario.ca/en/release/1008434/ontario_making_construction_safety_training_more_affordable>
- 2026-12-17: Construction Companies Fined $285,000 Total After Workplace Fatality <https://news.ontario.ca/en/court/1008432/construction_companies_fined_285000_total_after_workplace_fatality>
- 2026-12-17: Ontario Investing Over $8.3 Million to Protect and Train Workers Across Eastern Ontario <https://news.ontario.ca/en/release/1008427/ontario_investing_over_83_million_to_protect_and_train_workers_across_eastern_ontario>
- 2026-12-16: Construction Company and Subcontractor Director Fined $155,000 Total After Workplace Fatality <https://news.ontario.ca/en/court/1008419/construction_company_and_subcontractor_director_fined_155000_total_after_workplace_fatality>
- 2026-12-16: Minister Jones to Hold a Press Conference <https://news.ontario.ca/en/advisory/1008423/minister_jones_to_hold_a_press_conference>
- 2026-12-15: Recycling Company Fined $100,000 Following Workplace Injury <https://news.ontario.ca/en/court/1008418/recycling_company_fined_100000_following_workplace_injury>
- 2026-12-14: Workplace Injury Results in $85,000 fine for Ottawa-based Company <https://news.ontario.ca/en/court/1008406/workplace_injury_results_in_85000_fine_for_ottawa_based_company>

## Failed sources

| Source | URL | Status | Error | Failing since |
|---|---|---|---|---|
| qc-feed-cnesst-communiques (new) | <https://www.cnesst.gouv.qc.ca/fr/salle-presse/communiques> | 403 | HTTP 403 | 2026-12-21 |
| qc-feed-legisquebec-mises-a-jour | <https://www.legisquebec.gouv.qc.ca/fr> | 403 | HTTP 403 | 2026-12-14 |
| on-payequity-i-hire-in-ontario (new) | <https://payequity.gov.on.ca/i-hire-in-ontario/> | 200 | almost no text extracted (0 characters): blocked or layout changed | 2026-12-21 |
| qc-cnesst-accidents-maladies-maladie-accident-non-lie-au-travail (new) | <https://www.cnesst.gouv.qc.ca/fr/conditions-travail/conges/accidents-maladies/maladie-accident-non-lie-au-travail> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-adoption-naissance-conge-maternite (new) | <https://www.cnesst.gouv.qc.ca/fr/conditions-travail/conges/lies-famille/adoption-naissance/conge-maternite> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-adoption-naissance-conge-parental (new) | <https://www.cnesst.gouv.qc.ca/fr/conditions-travail/conges/lies-famille/adoption-naissance/conge-parental> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-adoption-naissance-conge-paternite (new) | <https://www.cnesst.gouv.qc.ca/fr/conditions-travail/conges/lies-famille/adoption-naissance/conge-paternite> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-communiques-nouveau-reglement-prevention (new) | <https://www.cnesst.gouv.qc.ca/fr/salle-presse/communiques/nouveau-reglement-prevention> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-conditions-travail (new) | <https://www.cnesst.gouv.qc.ca/fr/conditions-travail> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-conformite-paiement-cotisation-due-autre-employeur (new) | <https://www.cnesst.gouv.qc.ca/fr/demarches-formulaires/employeurs/assurance-sante-securite-travail/gestion-dossier-dassurance/conformite/paiement-cotisation-due-autre-employeur> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-conformite-services-verification-conformite (new) | <https://www.cnesst.gouv.qc.ca/fr/demarches-formulaires/employeurs/assurance-sante-securite-travail/gestion-dossier-dassurance/conformite/services-verification-conformite> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-conges-jours-feries (new) | <https://www.cnesst.gouv.qc.ca/fr/conditions-travail/conges/jours-feries> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-conges-vacances-annuelles (new) | <https://www.cnesst.gouv.qc.ca/fr/conditions-travail/conges/vacances-annuelles> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-declaration-salaires-declaration-salaires-en-retard (new) | <https://www.cnesst.gouv.qc.ca/fr/demarches-formulaires/employeurs/assurance-sante-securite-travail/obligations-annuelles-prime-assurance/declaration-salaires/declaration-salaires-en-retard> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-declaration-salaires-obligation-declarer-salaires (new) | <https://www.cnesst.gouv.qc.ca/fr/demarches-formulaires/employeurs/assurance-sante-securite-travail/obligations-annuelles-prime-assurance/declaration-salaires/obligation-declarer-salaires> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-declaration-salaires-production-transmission (new) | <https://www.cnesst.gouv.qc.ca/fr/demarches-formulaires/employeurs/assurance-sante-securite-travail/obligations-annuelles-prime-assurance/declaration-salaires/production-transmission> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-division-ii-hours-work-section-52-5901-section-55 (new) | <https://www.cnesst.gouv.qc.ca/en/node/1147646/interpretation-guide/act-respecting-labour-standards/chapter-iv-larbour-standards-section-391-97/division-ii-hours-work-section-52-5901/section-55> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-division-ii-recourse-against-psychological-section-1237 (new) | <https://www.cnesst.gouv.qc.ca/en/node/1147646/interpretation-guide/act-respecting-labour-standards/chapter-v-recourses-section-98-135/division-ii-recourse-against-psychological/section-1237> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-division-ix-effect-labour-standards-section-93-97-section-93 (new) | <https://www.cnesst.gouv.qc.ca/en/node/1147646/interpretation-guide/act-respecting-labour-standards/chapter-iv-larbour-standards-section-391-97/division-ix-effect-labour-standards-section-93-97/section-93> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-division-v01-absences-owing-sickness-organ-or-section-791 (new) | <https://www.cnesst.gouv.qc.ca/en/node/1147646/interpretation-guide/act-respecting-labour-standards/chapter-iv-larbour-standards-section-391-97/division-v01-absences-owing-sickness-organ-or/section-791> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-division-v01-absences-owing-sickness-organ-or-section-792 (new) | <https://www.cnesst.gouv.qc.ca/en/node/1147646/interpretation-guide/act-respecting-labour-standards/chapter-iv-larbour-standards-section-391-97/division-v01-absences-owing-sickness-organ-or/section-792> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-division-vi-notice-termination-employment-or-section-82 (new) | <https://www.cnesst.gouv.qc.ca/fr/organisation/documentation/acces-linformation/documents-servant-prise-decision/normes-travail/loi-sur-normes-travail/chapitre-iv-normes-travail-art-391-97/section-vi-lavis-cessation-demploi-mise-pied/article-82> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-division-vi-notice-termination-employment-or-section-821 (new) | <https://www.cnesst.gouv.qc.ca/en/node/1147646/interpretation-guide/act-respecting-labour-standards/chapter-iv-larbour-standards-section-391-97/division-vi-notice-termination-employment-or/section-821> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-division-vi-notice-termination-employment-or-section-83 (new) | <https://www.cnesst.gouv.qc.ca/fr/organisation/documentation/acces-linformation/documents-servant-prise-decision/normes-travail/loi-sur-normes-travail/chapitre-iv-normes-travail-art-391-97/section-vi-lavis-cessation-demploi-mise-pied/article-83> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-documents-affichage-10-49-0-docx (new) | <https://www.cnesst.gouv.qc.ca/sites/default/files/documents/affichage-10-49_0.docx> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-documents-dc-100-543-pdf (new) | <https://www.cnesst.gouv.qc.ca/sites/default/files/documents/dc-100-543.pdf> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-documents-dc200-989web-pdf (new) | <https://www.cnesst.gouv.qc.ca/sites/default/files/documents/dc200-989web.pdf> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-documents-dc900-801web-1-pdf (new) | <https://www.cnesst.gouv.qc.ca/sites/default/files/documents/dc900-801web_1.pdf> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-documents-etablissements-19-travailleurs-ou-moins-pdf (new) | <https://www.cnesst.gouv.qc.ca/sites/default/files/documents/etablissements-19-travailleurs-ou-moins.pdf> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-documents-etablissements-20-travailleurs-plus-0-pdf (new) | <https://www.cnesst.gouv.qc.ca/sites/default/files/documents/etablissements-20-travailleurs-plus_0.pdf> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-documents-feuillet-conformite-employeur-pdf (new) | <https://www.cnesst.gouv.qc.ca/sites/default/files/documents/feuillet-conformite-employeur.pdf> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-documents-guide-declaration-salaires-2026-pdf (new) | <https://www.cnesst.gouv.qc.ca/sites/default/files/documents/guide-declaration-salaires-2026.pdf> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-documents-modele-politique-harcelement-docx (new) | <https://www.cnesst.gouv.qc.ca/sites/default/files/documents/modele-politique-harcelement.docx> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-documents-penalites-et-interets-0-pdf (new) | <https://www.cnesst.gouv.qc.ca/sites/default/files/documents/penalites-et-interets_0.pdf> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-droit-refus-droit-refuser-faire-heures-supplementaires (new) | <https://www.cnesst.gouv.qc.ca/fr/conditions-travail/horaire-travail/droit-refus/droit-refuser-faire-heures-supplementaires> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-droits-obligations-pour-tous-en-matiere-travail-droits-obligations-emp (new) | <https://www.cnesst.gouv.qc.ca/fr/organisation/cnesst/droits-obligations-pour-tous-en-matiere-travail/droits-obligations-employeurs> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-droits-obligations-travailleuses-travailleurs (new) | <https://www.cnesst.gouv.qc.ca/fr/droits-obligations-travailleuses-travailleurs> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-employeurs-accueil-integration-personnel (new) | <https://www.cnesst.gouv.qc.ca/fr/demarches-formulaires/employeurs/accueil-integration-personnel> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-employeurs-demarche-lemployeur-lors-dun-accident-travail (new) | <https://www.cnesst.gouv.qc.ca/fr/demarches-formulaires/employeurs/demarche-lemployeur-lors-dun-accident-travail> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-employeurs-inscription-cnesst (new) | <https://www.cnesst.gouv.qc.ca/fr/demarches-formulaires/employeurs/inscription-cnesst> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-entrevues-declaration-employeur-equite-salariale (new) | <https://www.cnesst.gouv.qc.ca/fr/entrevues/declaration-employeur-equite-salariale> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-equite-salariale-votre-droit-lequite-salariale (new) | <https://www.cnesst.gouv.qc.ca/fr/equite-salariale/votre-droit-lequite-salariale> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-evaluation-maintien-afficher-resultats-evaluation-maintien (new) | <https://www.cnesst.gouv.qc.ca/fr/demarches-formulaires/employeurs/travaux-equite-salariale/realiser-travaux/evaluation-maintien/afficher-resultats-evaluation-maintien> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-exercice-initial-resultats-entreprises-10-49-travailleurs (new) | <https://www.cnesst.gouv.qc.ca/fr/demarches-formulaires/employeurs/travaux-equite-salariale/realiser-travaux/exercice-initial/resultats-entreprises-10-49-travailleurs> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-faire-plan-action-plan-action (new) | <https://www.cnesst.gouv.qc.ca/fr/prevention-securite/organiser-prevention/mesures-specifiques-etablissements/appliquer-mecanismes-prevention-participation/mecanismes-prevention/faire-plan-action/plan-action> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-faire-programme-prevention-programme-prevention-etablissement (new) | <https://www.cnesst.gouv.qc.ca/fr/prevention-securite/organiser-prevention/mesures-specifiques-etablissements/appliquer-mecanismes-prevention-participation/mecanismes-prevention/faire-programme-prevention/programme-prevention-etablissement> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-fin-demploi-avis-cessation-demploi-indemnite (new) | <https://www.cnesst.gouv.qc.ca/fr/conditions-travail/fin-demploi/avis-cessation-demploi-indemnite> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-formulaires-publications-etablissements-19-travailleurs-moins (new) | <https://www.cnesst.gouv.qc.ca/fr/organisation/documentation/formulaires-publications/etablissements-19-travailleurs-moins> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-formulaires-publications-modele-politique-en-matiere-harcelement (new) | <https://www.cnesst.gouv.qc.ca/fr/organisation/documentation/formulaires-publications/modele-politique-en-matiere-harcelement> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-harcelement-au-travail-politique-prevention-prise-en-charge-harcelemen (new) | <https://www.cnesst.gouv.qc.ca/fr/prevention-securite/milieu-travail-sain/harcelement-au-travail/politique-prevention-prise-en-charge-harcelement> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-horaire-travail-etalement-heures-travail (new) | <https://www.cnesst.gouv.qc.ca/fr/conditions-travail/horaire-travail/etalement-heures-travail> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-horaire-travail-presence-au-travail-pauses-repos-hebdomadaire (new) | <https://www.cnesst.gouv.qc.ca/fr/conditions-travail/horaire-travail/presence-au-travail-pauses-repos-hebdomadaire> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-labour-standards-complaints-complaint-concerning-prohibited-practice (new) | <https://www.cnesst.gouv.qc.ca/fr/service-clientele/plaintes-recours/plaintes-en-normes-travail/plainte-pour-pratique-interdite> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-lies-famille-deces (new) | <https://www.cnesst.gouv.qc.ca/fr/conditions-travail/conges/lies-famille/deces> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-lies-famille-obligations-parentales-familiales (new) | <https://www.cnesst.gouv.qc.ca/fr/conditions-travail/conges/lies-famille/obligations-parentales-familiales> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-liste-informations-prevention-violence-caractere-sexuel-en-milieu-trav (new) | <https://www.cnesst.gouv.qc.ca/fr/prevention-securite/identifier-corriger-risques/liste-informations-prevention/violence-caractere-sexuel-en-milieu-travail> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-mecanismes-participation-agent-liaison-sante-securite (new) | <https://www.cnesst.gouv.qc.ca/fr/prevention-securite/organiser-prevention/mesures-specifiques-etablissements/appliquer-mecanismes-prevention-participation/mecanismes-participation/agent-liaison-sante-securite> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-mesures-specifiques-etablissements-mecanismes-prevention-participation (new) | <https://www.cnesst.gouv.qc.ca/fr/prevention-securite/organiser-prevention/mesures-specifiques-etablissements/mecanismes-prevention-participation-etablissement> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-montants-declarer-distinction-entre-travailleur-travailleur-autonome (new) | <https://www.cnesst.gouv.qc.ca/fr/demarches-formulaires/employeurs/assurance-sante-securite-travail/obligations-annuelles-prime-assurance/declaration-salaires/montants-declarer/distinction-entre-travailleur-travailleur-autonome> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-montants-declarer-explications-sur-lignes-remplir (new) | <https://www.cnesst.gouv.qc.ca/fr/demarches-formulaires/employeurs/assurance-sante-securite-travail/obligations-annuelles-prime-assurance/declaration-salaires/montants-declarer/explications-sur-lignes-remplir> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-montants-declarer-travailleurs-autonomes-consideres-comme (new) | <https://www.cnesst.gouv.qc.ca/fr/demarches-formulaires/employeurs/assurance-sante-securite-travail/obligations-annuelles-prime-assurance/declaration-salaires/montants-declarer/travailleurs-autonomes-consideres-comme> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-paye-paye-bulletin-paye (new) | <https://www.cnesst.gouv.qc.ca/fr/conditions-travail/salaire-paye/paye/paye-bulletin-paye> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-plaintes-en-normes-travail-plainte-pour-congediement-sans-une-cause-ju (new) | <https://www.cnesst.gouv.qc.ca/fr/service-clientele/plaintes-recours/plaintes-en-normes-travail/plainte-pour-congediement-sans-une-cause-juste> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-plaintes-en-normes-travail-plainte-pour-harcelement-psychologique-sexu (new) | <https://www.cnesst.gouv.qc.ca/fr/service-clientele/plaintes-recours/plaintes-en-normes-travail/plainte-pour-harcelement-psychologique-sexuel> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-politique-prevention-prise-en-charge-harcelement-aide-redaction-politi (new) | <https://www.cnesst.gouv.qc.ca/fr/prevention-securite/milieu-travail-sain/harcelement-au-travail/politique-prevention-prise-en-charge-harcelement/aide-redaction-politique-prevention-harcelement> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-publications-registre-accidents-incidents-et-premiers-secours-pdf (new) | <https://www.cnesst.gouv.qc.ca/sites/default/files/publications/registre-accidents-incidents-et-premiers-secours.pdf> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-salaire-heures-supplementaires (new) | <https://www.cnesst.gouv.qc.ca/fr/conditions-travail/salaire-paye/salaire/heures-supplementaires> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-salaire-pourboires-convention-partage (new) | <https://www.cnesst.gouv.qc.ca/fr/conditions-travail/salaire-paye/salaire/pourboires-convention-partage> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-salaire-salaire-minimum (new) | <https://www.cnesst.gouv.qc.ca/fr/conditions-travail/salaire-paye/salaire/salaire-minimum> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-secourisme-en-milieu-travail-formation-secourisme-en-milieu-travail (new) | <https://www.cnesst.gouv.qc.ca/fr/prevention-securite/secourisme-en-milieu-travail/formation-secourisme-en-milieu-travail> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-secourisme-en-milieu-travail-materiel-premiers-secours (new) | <https://www.cnesst.gouv.qc.ca/fr/prevention-securite/secourisme-en-milieu-travail/materiel-premiers-secours> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-section-i-salaire-art-391-511-article-46 (new) | <https://www.cnesst.gouv.qc.ca/fr/organisation/documentation/acces-linformation/documents-servant-prise-decision/normes-travail/loi-sur-normes-travail/chapitre-iv-normes-travail-art-391-97/section-i-salaire-art-391-511/article-46> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-section-i-salaire-art-391-511-article-49 (new) | <https://www.cnesst.gouv.qc.ca/fr/organisation/documentation/acces-linformation/documents-servant-prise-decision/normes-travail/loi-sur-normes-travail/chapitre-iv-normes-travail-art-391-97/section-i-salaire-art-391-511/article-49> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-section-v-repos-art-78-79-article-78 (new) | <https://www.cnesst.gouv.qc.ca/fr/organisation/documentation/acces-linformation/documents-servant-prise-decision/normes-travail/loi-sur-normes-travail/chapitre-iv-normes-travail-art-391-97/section-v-repos-art-78-79/article-78> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-section-v-repos-art-78-79-article-79 (new) | <https://www.cnesst.gouv.qc.ca/fr/organisation/documentation/acces-linformation/documents-servant-prise-decision/normes-travail/loi-sur-normes-travail/chapitre-iv-normes-travail-art-391-97/section-v-repos-art-78-79/article-79> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-section-vii-diverses-autres-normes-travail-art-85-article-85 (new) | <https://www.cnesst.gouv.qc.ca/fr/organisation/documentation/acces-linformation/documents-servant-prise-decision/normes-travail/loi-sur-normes-travail/chapitre-iv-normes-travail-art-391-97/section-vii-diverses-autres-normes-travail-art-85/article-85> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-section-vii-diverses-autres-normes-travail-art-85-article-851 (new) | <https://www.cnesst.gouv.qc.ca/fr/organisation/documentation/acces-linformation/documents-servant-prise-decision/normes-travail/loi-sur-normes-travail/chapitre-iv-normes-travail-art-391-97/section-vii-diverses-autres-normes-travail-art-85/article-851> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-statuts-particuliers-proches-aidants (new) | <https://www.cnesst.gouv.qc.ca/fr/conditions-travail/statuts-particuliers/proches-aidants> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-termination-employment-collective-dismissal (new) | <https://www.cnesst.gouv.qc.ca/en/working-conditions/termination-employment/collective-dismissal> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-travaux-equite-salariale-declaration-employeur-en-matiere-equite-salar (new) | <https://www.cnesst.gouv.qc.ca/fr/demarches-formulaires/employeurs/travaux-equite-salariale/declaration-employeur-en-matiere-equite-salariale> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-wages-wages-employees-receiving-tips (new) | <https://www.cnesst.gouv.qc.ca/fr/conditions-travail/salaire-paye/salaire/salaire-au-pourboire> | 403 | HTTP 403 | 2026-12-21 |
| qc-cnesst-working-conditions (new) | <https://www.cnesst.gouv.qc.ca/en/working-conditions> | 403 | HTTP 403 | 2026-12-21 |
| qc-publications-msss-2019-19-534-03w-pdf (new) | <https://publications.msss.gouv.qc.ca/msss/fichiers/2019/19-534-03W.pdf> | 403 | HTTP 403 | 2026-12-21 |
| qc-publications-msss-sujets-loi-concernant-la-lutte-contre-le-tabagisme (new) | <https://publications.msss.gouv.qc.ca/msss/sujets/loi-concernant-la-lutte-contre-le-tabagisme/?type=affiche> | 403 | HTTP 403 | 2026-12-21 |
| qc-quebec-details-demarche-de-francisation-les-entreprises-employant-de-25-a-49 (new) | <https://www.quebec.ca/nouvelles/actualites/details/demarche-de-francisation-les-entreprises-employant-de-25-a-49-personnes-sont-invitees-a-sinscrire-a-loffice-quebecois-de-la-langue-francaise-sans-attendre-55609> | 200 | almost no text extracted (0 characters): blocked or layout changed | 2026-12-21 |
| qc-quebec-details-hausse-du-salaire-minimum-des-aujourdhui-le-taux-general-du-sa (new) | <https://www.quebec.ca/nouvelles/actualites/details/hausse-du-salaire-minimum-des-aujourdhui-le-taux-general-du-salaire-minimum-setablit-a-1660-lheure-70097> | 200 | almost no text extracted (0 characters): blocked or layout changed | 2026-12-21 |
| qc-quebec-details-le-taux-general-du-salaire-minimum-passera-a-1660-lheure-le-1e (new) | <https://www.quebec.ca/nouvelles/actualites/details/le-taux-general-du-salaire-minimum-passera-a-1660-lheure-le-1er-mai-2026-68123> | 200 | almost no text extracted (0 characters): blocked or layout changed | 2026-12-21 |
| qc-quebec-details-loi-modernisant-le-regime-de-sante-et-de-securite-du-travail-u (new) | <https://www.quebec.ca/nouvelles/actualites/details/loi-modernisant-le-regime-de-sante-et-de-securite-du-travail-un-nouveau-reglement-favorisant-la-prevention-des-le-1er-octobre-2025-66137> | 200 | almost no text extracted (0 characters): blocked or layout changed | 2026-12-21 |
| qc-revenuquebec-calcul-des-retenues-et-des-cotisations-fonds-de-developpement-et (new) | <https://www.revenuquebec.ca/fr/entreprises/retenues-a-la-source-et-cotisations-de-lemployeur/calcul-des-retenues-et-des-cotisations/fonds-de-developpement-et-de-reconnaissance-des-competences-de-la-main-doeuvre/> | 403 | HTTP 403 | 2026-12-21 |
| qc-revenuquebec-contrats-autorisation-et-permis-necessitant-lattestation-contrat (new) | <https://www.revenuquebec.ca/fr/entreprises/mesures-particulieres/attestation-de-revenu-quebec/contrats-autorisation-et-permis-necessitant-lattestation/contrats-de-construction/> | 403 | HTTP 403 | 2026-12-21 |
| qc-revenuquebec-demandes-du-particulier-pouvant-modifier-sa-retenue-dimpot-decla (new) | <https://www.revenuquebec.ca/fr/entreprises/retenues-a-la-source-et-cotisations-de-lemployeur/calcul-des-retenues-et-des-cotisations/retenue-dimpot-du-quebec/demandes-du-particulier-pouvant-modifier-sa-retenue-dimpot/declaration-pour-la-retenue-dimpot/> | 403 | HTTP 403 | 2026-12-21 |
| qc-revenuquebec-mesures-particulieres-attestation-de-revenu-quebec (new) | <https://www.revenuquebec.ca/fr/entreprises/mesures-particulieres/attestation-de-revenu-quebec/> | 403 | HTTP 403 | 2026-12-21 |
| qc-revenuquebec-outils-webras-calculer-les-retenues-a-la-source (new) | <https://www.revenuquebec.ca/fr/services-en-ligne/outils/webras-calculer-les-retenues-a-la-source/> | 403 | HTTP 403 | 2026-12-21 |
| qc-revenuquebec-retenues-a-la-source-et-cotisations-de-lemployeur-embauche-dun-e (new) | <https://www.revenuquebec.ca/fr/entreprises/retenues-a-la-source-et-cotisations-de-lemployeur/embauche-dun-employe/> | 403 | HTTP 403 | 2026-12-21 |
| qc-revenuquebec-retenues-a-la-source-et-cotisations-de-lemployeur-employeur-prin (new) | <https://www.revenuquebec.ca/fr/entreprises/retenues-a-la-source-et-cotisations-de-lemployeur/employeur-principaux-changements-2027/> | 403 | HTTP 403 | 2026-12-21 |
| qc-revenuquebec-retenues-a-la-source-et-cotisations-de-lemployeur-inscription-au (new) | <https://www.revenuquebec.ca/fr/entreprises/retenues-a-la-source-et-cotisations-de-lemployeur/inscription-au-fichier-des-retenues-a-la-source/> | 403 | HTTP 403 | 2026-12-21 |
| qc-revenuquebec-sector-specific-measures-attestation-de-revenu-quebec (new) | <https://www.revenuquebec.ca/en/businesses/sector-specific-measures/attestation-de-revenu-quebec/> | 403 | HTTP 403 | 2026-12-21 |
| qc-revenuquebec-verser-les-retenues-a-la-source-et-vos-cotisations-demployeur-fr (new) | <https://www.revenuquebec.ca/fr/entreprises/retenues-a-la-source-et-cotisations-de-lemployeur/verser-les-retenues-a-la-source-et-vos-cotisations-demployeur/frequence-de-paiement/> | 403 | HTTP 403 | 2026-12-21 |
| qc-revenuquebec-verser-les-retenues-a-la-source-et-vos-cotisations-demployeur-re (new) | <https://www.revenuquebec.ca/fr/entreprises/retenues-a-la-source-et-cotisations-de-lemployeur/verser-les-retenues-a-la-source-et-vos-cotisations-demployeur/responsabilite-de-paiement/> | 403 | HTTP 403 | 2026-12-21 |
| qc-legisquebec-lc-a-3-001 | <https://www.legisquebec.gouv.qc.ca/fr/document/lc/A-3.001> | 403 | HTTP 403 | 2026-12-14 |
| qc-legisquebec-lc-b-1 (new) | <https://www.legisquebec.gouv.qc.ca/fr/document/lc/B-1> | 403 | HTTP 403 | 2026-12-21 |
| qc-legisquebec-lc-c-1-1 (new) | <https://www.legisquebec.gouv.qc.ca/fr/document/lc/C-1.1> | 403 | HTTP 403 | 2026-12-21 |
| qc-legisquebec-lc-c-11 | <https://www.legisquebec.gouv.qc.ca/fr/document/lc/C-11> | 403 | HTTP 403 | 2026-12-14 |
| qc-legisquebec-lc-c-27 (new) | <https://www.legisquebec.gouv.qc.ca/fr/document/lc/C-27> | 403 | HTTP 403 | 2026-12-21 |
| qc-legisquebec-lc-ccq-1991 (new) | <https://www.legisquebec.gouv.qc.ca/fr/document/lc/CCQ-1991> | 403 | HTTP 403 | 2026-12-21 |
| qc-legisquebec-lc-d-8-3 | <https://www.legisquebec.gouv.qc.ca/fr/document/lc/D-8.3> | 403 | HTTP 403 | 2026-12-14 |
| qc-legisquebec-lc-e-12-001 | <https://www.legisquebec.gouv.qc.ca/fr/document/lc/E-12.001> | 403 | HTTP 403 | 2026-12-14 |
| qc-legisquebec-lc-f-1-1 (new) | <https://www.legisquebec.gouv.qc.ca/fr/document/lc/F-1.1> | 403 | HTTP 403 | 2026-12-21 |
| qc-legisquebec-lc-l-6-2 (new) | <https://www.legisquebec.gouv.qc.ca/fr/document/lc/L-6.2> | 403 | HTTP 403 | 2026-12-21 |
| qc-legisquebec-lc-n-1-1 | <https://www.legisquebec.gouv.qc.ca/fr/document/lc/N-1.1> | 403 | HTTP 403 | 2026-12-14 |
| qc-legisquebec-lc-n-3 (new) | <https://www.legisquebec.gouv.qc.ca/fr/document/lc/N-3> | 403 | HTTP 403 | 2026-12-21 |
| qc-legisquebec-lc-p-39-1 | <https://www.legisquebec.gouv.qc.ca/fr/document/lc/P-39.1> | 403 | HTTP 403 | 2026-12-14 |
| qc-legisquebec-lc-s-2-1 | <https://www.legisquebec.gouv.qc.ca/fr/document/lc/S-2.1> | 403 | HTTP 403 | 2026-12-14 |
| qc-legisquebec-rc-a-3-001-r-10 | <https://www.legisquebec.gouv.qc.ca/fr/document/rc/A-3.001,%20r.%2010> | 403 | HTTP 403 | 2026-12-14 |
| qc-legisquebec-rc-p-29-r-1 (new) | <https://www.legisquebec.gouv.qc.ca/fr/document/rc/P-29,%20r.%201> | 403 | HTTP 403 | 2026-12-21 |
| qc-legisquebec-rc-s-2-1-r-8-3 (new) | <https://www.legisquebec.gouv.qc.ca/fr/document/rc/S-2.1,%20r.%208.3> | 403 | HTTP 403 | 2026-12-21 |

A failed source is not checked this week: look at it by hand (docs/law-watch/README.md, "When a source fails").

## Moved pages (redirected)

The page still answers, at a new address: update the link in our content, then rebuild the list (build-sources.mjs).

- on-ontario-your-guide-employment-standards-act-0-mandatory-poster-and-informatio: <https://www.ontario.ca/document/your-guide-employment-standards-act-0/mandatory-poster-and-information-sheets> now <https://www.ontario.ca/document/your-guide-employment-standards-act-0/mandatory-information-employees?redirect_id=document%2Fyour-guide-employment-standards-act-0%2Fmandatory-poster-and-information-sheets&redirect_year=2025>
- on-ontario-your-guide-employment-standards-act-0-tips-and-other-gratuities: <https://www.ontario.ca/document/your-guide-employment-standards-act-0/tips-and-other-gratuities> now <https://www.ontario.ca/document/your-guide-employment-standards-act-0/tips-or-other-gratuities?redirect_id=document%2Fyour-guide-employment-standards-act-0%2Ftips-and-other-gratuities&redirect_year=2023>
- qc-oqlf-entreprises-plus-demarche-html: <https://www.oqlf.gouv.qc.ca/francisation/entreprises/entreprises_plus/demarche.html> now <https://www.oqlf.gouv.qc.ca/francisation/entreprises/>

## First snapshot taken

`on-files-ontario-mltsd-2-mltsd-prevention-poster-en-2020-07-22-pdf`, `on-files-ontario-moh-sfo-signs-pdfs-2020-moh-sfo-tobacco-and-electronic-cigarett`, `on-forms-mgcs-dataset-on00897`, `on-forms-mgcs-download-on00897e-pdf`, `on-ontario-2024-11-mlitsd-employment-standards-poster-en-2023-08-28-pdf`, `on-ontario-employment-standard-act-policy-and-interpretation-manual-part-ii-post`, `on-ontario-food-handler-training-and-certification`, `on-ontario-guide-occupational-health-and-safety-act-part-vi-reprisals-employer-p`, `on-ontario-maintaining-clean-washroom-facilities-workers`, `on-ontario-no-smoking-no-vaping-signs-businesses`, `on-ontario-public-health-unit-locations`, `on-ontario-your-guide-employment-standards-act-0-bereavement-leave`, `on-ontario-your-guide-employment-standards-act-0-family-responsibility-leave`, `on-ontario-your-guide-employment-standards-act-0-filing-claim`, `on-ontario-your-guide-employment-standards-act-0-minimum-wage`, `on-ontario-your-guide-employment-standards-act-0-payment-wages`, `on-ontario-your-guide-employment-standards-act-0-pregnancy-and-parental-leave`, `on-ontario-your-guide-employment-standards-act-0-record-keeping`, `on-ontario-your-guide-employment-standards-act-0-reprisals`, `on-ontario-your-guide-employment-standards-act-0-tips-and-other-gratuities`, `on-wsib-2026-03-0082a-eng-1234poster202601-8-5x11-pdf`, `on-wsib-health-and-safety-sign-business-safety-portal`, `on-wsib-injuryposter`, `on-wsib-registration-and-coverage-questions-and-answers-registration`, `on-ontario-statute-90h07`, `on-ontario-statute-90l08`, `on-ontario-regulation-010285`, `on-ontario-regulation-010288`, `on-ontario-regulation-110191`, `on-ontario-regulation-170493`, `on-ontario-regulation-240480`, `qc-cai-information-entreprises-privees-incidents-confidentialite-mesures-securit`, `qc-publicationsduquebec-2024-2024c4a-pdf`, `qc-publicationsduquebec-2026a-108144-pdf`, `qc-quebec-assurance-parentale-informations-demande-conge`, `qc-quebec-assurance-parentale-remuneration`, `qc-quebec-autres-exigences-attestation-revenu-quebec`, `qc-quebec-formation-obligatoire-hygiene-salubrite-alimentaires-gestionnaire-etab`, `qc-quebec-formation-obligatoire-hygiene-salubrite-alimentaires-manipulateur-alim`, `qc-quebec-formation-obligatoire-hygiene-salubrite-alimentaires-types-formation-i`, `qc-quebec-mandatory-food-hygiene-safety-training-recognition-equivalents`, `qc-quebec-permis-alimentaires-permis-restauration-vente-detail`

Unchanged: 38 sources.
