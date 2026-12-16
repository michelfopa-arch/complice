# Subcontractor documents: official sources (roadmap #101)

By the developer building #101, for the legal checker (not a lawyer, no legal opinion). Every quote below was read
on the official page or PDF on 2026-12-16 unless marked otherwise. Earlier work: docs/research/subcontractor-documents-2026-12.md
(Mary, 2026-12-13) and the two guides `quebec-hiring-subcontractors` and `wsib-clearance-certificate`
(docs/legal-review.md). Rule for the app: a fact that could not be confirmed on an official page is left out.

## Québec

### CNESST: attestation de conformité

Sources (French only; the CNESST publishes no English version of these pages):

- Leaflet "Conformité du dossier de l'employeur en matière de prime d'assurance", DC100-2037-4 (2026-09),
  https://www.cnesst.gouv.qc.ca/sites/default/files/documents/feuillet-conformite-employeur.pdf. **Verified 2026-12-16** (PDF read, 4 pages).
- Page "Services de vérification de conformité",
  https://www.cnesst.gouv.qc.ca/fr/demarches-formulaires/employeurs/assurance-sante-securite-travail/gestion-dossier-dassurance/conformite/services-verification-conformite.
  **Verified 2026-12-16.**

| Point | Quote | Where |
|---|---|---|
| Why it matters | « En tant qu'employeur qui retient les services d'un autre employeur pour un contrat, si ce dernier ne paie pas ses cotisations dues à la CNESST, vous pourriez être tenu responsable du paiement de ses cotisations. » (footnote: art. 316 LATMP) | leaflet p. 1 |
| What it is for | « Le service Attestation de conformité sert à libérer l'employeur donneur d'ouvrage d'une éventuelle responsabilité de payer la cotisation due par l'entrepreneur à la fin de chaque contrat. » | leaflet p. 2; same wording on the page |
| How often | « Une Attestation de conformité doit être demandée pour chaque contrat. Seul ce document dégage l'employeur donneur d'ouvrage de sa responsabilité quant au paiement de la cotisation due par l'entrepreneur. » | leaflet p. 3 |
| Who asks | « L'employeur et l'entrepreneur peuvent utiliser ce service. » If the client asks, the contractor « a 14 jours pour approuver les détails du contrat ou s'y opposer ». | leaflet p. 2 |
| Where | « Ces services sont accessibles à partir de MonEspace CNESST pour les employeurs. » | leaflet p. 1, page |
| Validity / expiry | **None stated.** It is one document per contract, requested at the end of the contract. The "validation de conformité" (before the contract, contractor only) shows compliance « à la date de la demande » and does not release the client. | leaflet p. 3, page |

App consequence: document "CNESST attestation de conformité", **no expiry prefilled**, expiry field left empty
(the owner may type one). Status: present or missing. Link: the "Services de vérification de conformité" page (FR;
the English site shows the same French URL, marked "in French").

### Revenu Québec: attestation de Revenu Québec

- Revenu Québec's own pages (construction contracts, mandatory verification) answer **HTTP 403** to automated
  reading on 2026-12-16, as on 2026-12-13 and 2026-12-15. **Not read.**
  https://www.revenuquebec.ca/fr/entreprises/mesures-particulieres/attestation-de-revenu-quebec/ ,
  https://www.revenuquebec.ca/en/businesses/sector-specific-measures/attestation-de-revenu-quebec/
- LégisQuébec (Loi sur l'administration fiscale) also answers 403. **Not read.**
- Legal checker, second try 2026-12-16 (afternoon): the French and English Revenu Québec pages above answered HTTP 403
  again. **Still not read**: who must ask, the threshold and the validity stay unconfirmed. A person must open the page
  in a browser.
- Québec government page "Attestation de Revenu Québec" (gestion contractuelle), French,
  https://www.quebec.ca/gouvernement/faire-affaire-gouvernement/gestion-contrats-gouvernementaux/gestion-contractuelle/autres-exigences/attestation-revenu-quebec.
  **Verified 2026-12-16.**

| Point | Quote | Where |
|---|---|---|
| What it is | « Cette attestation est un document officiel délivré par Revenu Québec » confirming that a business has filed the returns required by Québec tax laws, has no overdue account with the Minister of Revenue, or, if it has one, has concluded a payment agreement and respects it. | quebec.ca |
| Public contracts | « exigée pour tous les contrats d'approvisionnement, de services et de travaux de construction d'une valeur de 25 000 $ ou plus » (public bodies) | quebec.ca |
| Private construction subcontracts, $25,000 threshold, who verifies | **Not confirmed on an official page this run** (search-engine summary of Revenu Québec's page and third-party sources only; see Mary's study). Already worded in the Québec guide as one note sending the reader to Revenu Québec. | — |
| Validity | **Not confirmed on an official page.** Third-party sources (Mallette, CFIB) and a search summary of a Revenu Québec press release say "valid to the end of the month of issue and the three following months"; the expiry date is printed on the attestation. | — |

App consequence: **the attestation de Revenu Québec is left out of the app for now** (Director, 2026-12-16): the
publisher's own page could not be read, so neither its purpose for private contracts nor its validity is confirmed.
**Legal checker: please open the Revenu Québec page above in a browser; once read, it can be added as a Québec
document kind (code `rq_attestation`), with an expiry prefill only if the publisher states a validity.**

Update the same day (roadmap #104, round 3): the owner copied the Revenu Québec page « Attestation de Revenu Québec »
from a browser. The app now offers `rq_attestation` in Québec as a document the owner chooses to keep, quoting only
« L'attestation de Revenu Québec est requise pour certains contrats dans certains secteurs d'activité, comme le
secteur de la construction et celui de l'entretien d'édifices publics. » with the French page's link (from both
languages: the English address is not confirmed), and "Check it with the link inside the attestation". No validity is
stated on that page: no expiry is prefilled. Exact wording: docs/legal-review.md.

## Ontario

### WSIB clearance certificate

Sources:

- WSIB "Clearances", https://www.wsib.ca/en/businesses/premiums-and-payment/clearances ;
  FR "Certificats de décharge", https://www.wsib.ca/fr/entreprises/primes-et-paiement/certificats-decharge . **Both verified 2026-12-16.**
- WSIB "Questions and answers about clearances", https://www.wsib.ca/en/clearancefaqs . **Verified 2026-12-16.**
  (The French URL /fr/clearancefaqs answers 404; the French clearances page above is used instead.)
- WSIB quick access clearances (no login), https://clearances.wsib.ca/Clearances/eclearance/start?lang=en ,
  FR `?lang=fr`. **Verified 2026-12-16** (EN page: "Get a clearance certificate", "Search by certificate number",
  search by business name; no login).

| Point | Quote | Where |
|---|---|---|
| What it is | "A clearance is a unique number issued by the WSIB to registered businesses, which shows that a business, contractor or subcontractor is registered and up-to-date with us" / « Un certificat de décharge est un numéro unique émis par la WSIB aux entreprises inscrites » | Clearances EN / FR |
| Validity | "This clearance number is valid for all your contracts and is valid for up to 90 days." / « Ce numéro de certificat de décharge est valide pour tous vos contrats pendant une période maximale de 90 jours. » | Clearances EN / FR |
| Usual expiry | "Clearances are valid for up to 90 days from the date of issue." "Most clearances expire on the 20th of February, May, August and November each year." | FAQ |
| Renewal | "We will automatically issue a new clearance if your account is still in good standing." | FAQ |
| How to check | Quick access: "no log-in required", "find, view and download your clearances"; "You can verify clearance certificate numbers through our online services." / « Aucune ouverture de session n'est requise. » | Clearances, FAQ |
| Longer work | "If the work being done lasts longer than the period the clearance is valid for, you can get a new one." | FAQ |

App consequence: document "WSIB clearance certificate", expiry **prefilled** and editable: the earlier of (date
obtained + 90 days) and the next 20th of February, May, August or November after the date obtained. Both numbers
come from the WSIB; choosing the earlier one is our product choice so that a reminder never comes late. The form
says to copy the date printed on the clearance. Link: the quick access page (EN/FR).

## Wording used in the app (for the legal checker)

Tools only: the app says what the official page says each document is for, links to it, and tracks dates. It never
says the business is protected, released, covered or compliant. See docs/legal-review.md, entry "Subcontractor
documents (roadmap #101)".
