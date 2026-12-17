# QA report: last full pass before the pilots (2026-12-17)

QA tester, own worktree and database (`Complice_Dev8`, dropped and published fresh), app built to
`%TEMP%\complice-dev8-build` and run on https://localhost:5308 (Québec site: `quebec.dev.localhost:5308`), File email
provider in a private mail folder, Playwright with Chrome. Port 7180 untouched. Code at `b90af35`.

Played as two brand-new owners, from the home page to the proof binder:

- **Québec**: "Café Belle-Rive inc." (10-19 people, restaurant, subcontractors), owner on a **phone (390x844)** in
  French, then a look in English; 4 employees (Alex, French, email; Béatrice, English, email; Chloé, no email; Dominic,
  new hire), all signing on a phone. Accountant "Fortin CPA inc." on a **desktop (1280x800)**, client created and handed over.
- **Ontario**: "Maple Hardware Ltd." (25-49 people, retail, subcontractors), owner on a **desktop** in English, then a look
  in French on a phone; 4 employees (Jordan, English; Marie, French; Kevin, no email; Sam, new hire), signing on a phone.

Covered: home, quiz, a guide, pricing, trial, emailed code, terms, set-up, adopting (QC harassment policy and action
plan; ON health and safety, violence, harassment, disconnecting, electronic monitoring), adding staff with and without
email, sending, signing from the email on a phone (wrong quiz answer first), QR/link path and paper sheet for the person
without email, new hire pack (rights step, then policies), training with certificate, a poster with photo, subcontractor
with an expiring document (double clicks), own policy as PDF and as text, binder, export ZIP, calendar (.ics and feed),
test reminder, email preferences link, business rename, accountant client and handover, employee receipts.

**Not a product bug, but worth knowing:** the existing `Complice_Dev8` (left by an earlier agent) contained a test
template version ("Ligne ajoutée QA2.", "QA test: a clarification of the complaint steps") that showed up inside a
policy sent to sign. `db-publish.ps1` keeps a database's rows, so a reused developer database can show leftovers to
anyone testing on it. I dropped and republished the database before the pass; nothing below comes from it.

## Summary

| Severity | Count |
|---|---|
| Blocker | 0 |
| Major | 2 |
| Minor | 10 |
| Polish | 15 |

Round 5 fixes hold (see the end). No Ontario content found on the Québec site's pages (29 pages in both languages
scanned for Ontario, WSIB, ESA, OHSA, AODA), except the "Toronto time" wording in English proof PDFs (m-07). No
Québec words on the Ontario site's app pages. No horizontal overflow on any page at 390 px (about 45 pages checked). No
broken internal links (90 on the Québec site, 106 on the Ontario site). Every page states "information, not legal
advice" and "no guarantee of compliance" where expected.

### Main path, home to first signed policy (as measured, both sites)

| | Québec, FR, phone | Ontario, EN, desktop |
|---|---|---|
| Route | home → quiz → result → trial → code → terms → set-up (answers carried) → policy form → adopted (add + send) → signatures | same |
| Owner screens | 10 | 10 |
| Owner clicks (with quiz answers) | 16 (6 of them quiz answers) | 17 (7 quiz answers) |
| Fields typed | 11 (email, code, business name, 6 policy blanks, name, email) | 7 (email, code, name, 2 policy blanks, name, email) |
| Employee | 1 email link, 1 screen, 4 quiz answers, 1 box, 1 name | same, 3 quiz answers |

Wall-clock times from a script are not a human measure (26 s for Ontario); with the quality loop's model (instruction
words at 200 a minute, 7 s a field, 2 s a click, 45 s for the email code) the path is in line with round 3's
7.8 min (ON EN) / 9.1 min (QC FR); I did not see a step added since. Going through the quiz first adds 2 screens and
the answer clicks but saves them at set-up (answers are carried, see PP-01).

---

## Major

### M-01. A policy adopted the same day cannot be sent to the staff who already got a link that day (both provinces)
- **Province / language / device:** Québec FR phone; Ontario EN desktop (same behaviour).
- **Steps:** adopt the first policy, add Alex and "Add and send to sign" (round 3 path). Later the same day adopt a
  second policy (QC: action plan; ON: the four other required policies, or an own PDF policy). Click the green "Send
  all unsigned policies to your staff (N people)" offered on the adopted page, the policies list and the staff page.
- **What happened:** it opens Signatures by person with **every** person unchecked ("link emailed on …: unchecked to
  avoid a duplicate send"), because of the 24-hour duplicate guard. The main button "Send to the people checked" then
  answers in green « Envoyé à 0 personne. » / "Sent to 0 people." The only way is each person's small "Remind" link,
  one by one, which sends an email worded as a reminder (« Nous vous rappelons qu'il vous reste 1 politique à lire… »)
  for a policy the person has never been sent.
- **Expected:** a new policy (or a new version) that the person has not been emailed about is a new send: people who
  have something new to sign since their last email start checked (or the guard compares the policies, not only the
  time), and the email says "new policy to sign", not "reminder". "Sent to 0 people" should not be a success message.
- **Why major:** this is the normal first day of a pilot: adopt one, send, then adopt the rest (Ontario has 5 required
  policies, Québec 2 plus own policies). The owner believes it was sent; nobody gets it until the 3-day automatic
  reminder, which only covers people "emailed a link" (does it include the new policy? not verified).
- **Screenshot:** `shots-prepilot-2026-12-17/qc-fr-phone-send-new-policy-same-day.png`

### M-02. Business name ending with "." gives a double period inside the signed policy text and in emails (QA-011 is back in new places)
- **Province / language / device:** Ontario EN (policy text, all devices); Québec FR (emails).
- **Steps:** name the business "Maple Hardware Ltd." / "Café Belle-Rive inc." (very common), adopt the Ontario health
  and safety policy, send it; send a new-hire pack and a reminder on the Québec site.
- **What happened:**
  - Ontario health and safety policy, signed text: "Health and safety are part of every activity at Maple Hardware
    Ltd.." (template line in `Seed/LawChanges.sql` line 769; `{{business_name}}.` also appears 4 times in
    LawChanges.sql and 2 times in TemplatesQuebec.sql). The template renderer does not apply the fix of QA-011.
  - New-hire pack email (QC FR): « Communiquez directement avec Café Belle-Rive inc.. Complice envoie ce courriel… »
    (resource `{0}.` in the middle of the string, `SharedResource.fr.resx` line 2521).
  - Reminder email (QC FR): « …à lire et à signer pour Café Belle-Rive inc.. Cela prend environ 1 minute… » (line 6945).
- **Expected:** one period, as QA-011 fixed for names at the end of a text.
- **Why major (for timing, not for harm):** the policy text is hashed and signed. Fixing the template after the
  pilots start changes the text every pilot employee signed, so they would be asked to sign again. Cheap to fix now.
- **Screenshot:** `shots-prepilot-2026-12-17/f-on-en-double-period.png`

## Minor

### m-01. A one-line answer that starts with "- " shows the dash in the adopted policy (QC action plan)
- **Province / language / device:** Québec FR, all devices (the renderer is shared, so also Ontario fields with lists).
- **Steps:** on the action plan form, follow the hint « Un risque par ligne; commencez par « - » pour une puce » and
  its examples, which are single lines (« Par exemple : - Plancher glissant en cuisine : … »). Type one line in
  "Mesures", "Qui vérifie", "Équipements", "Formation".
- **What happened:** "- Coupures : gants, priorité haute, d'ici le 31 mars" printed with the dash as a paragraph; the
  same in the signed text, binder and certificate. Fields with two or more lines become bullets.
  `TemplateRenderer.Render` makes list items only when the answer contains a line break.
- **Expected:** a single line starting with "- " is a list item too (or the dash is dropped).
- **Screenshot:** `shots-prepilot-2026-12-17/f-qc-fr-literal-dash.png`

### m-02. Feminine agreement for the "Plan d'action" (masculine) in several places
- **Province / language / device:** Québec FR, phone (employee and owner).
- **What happened:** after adopting the plan: « Politique adoptée. Affichez-la… »; employee done page: « Plan d'action
  en santé et en sécurité du travail (signée le 17 décembre 2026 à 15:55) »; new-hire pack: « Plan d'action … ·
  Signée le … »; paper sheet record form: « Plan d'action … · version 2026.3 · adoptée le … »; the button
  « Adopter cette politique » on the plan's form. Same for the « Programme de prévention » (masculine).
- **Expected:** « Plan adopté », « signé », « adopté », or a neutral wording (« Document adopté », « signature le … »).
- **Screenshots:** `qc-fr-phone-action-plan-adopted.png`, `qc-fr-phone-chloe-done.png`

### m-03. The source note inside the policy reads as the employer's words ("Notre texte…", "Our text…")
- **Province / language / device:** both provinces, both languages, signing page, binder, printed policy.
- **What happened:** the first paragraph of the QC action plan and the ON disconnecting and monitoring policies is
  « Notre texte, rédigé à partir des sources officielles indiquées; aucun modèle gouvernemental n'existe en date du
  16 décembre 2026. Sources : … https://… » (EN "Our text, written from the official sources listed; no government
  model exists as of December 16, 2026…"). The other templates start with « Texte fondé sur la structure du modèle
  officiel : … https://www.cnesst… ». It is part of what the employee signs and what the business posts. "Notre" in a
  policy signed by "Café Belle-Rive inc." says the business wrote it from the sources, and a dated note about
  government models is odd in a posted workplace policy.
- **Expected:** a decision for the legal checker and the Director: keep the provenance note (a cited source is the
  rule), but outside the signed policy body, or worded as a source line ("Sources: …") without "our".
- **Screenshot:** `qc-en-phone-employee-policy2.png`

### m-04. A title typed only in English shows inside the French text ("À titre de Owner de …")
- **Province / language / device:** Ontario FR (signed by Marie in French), also Québec EN with French-only titles
  ("Adopted by Mélanie Roy, Présidente").
- **Steps:** on a policy form type the job title in English only (the form says « Français et anglais : une langue
  suffit » / "one is enough"), send it to a French-speaking employee.
- **What happened:** « À titre de Owner de Maple Hardware Ltd., je m'engage personnellement… », « Signé par Priya Shah,
  Owner », « prévenez Priya Shah, Owner ». Grammatically broken in French ("de Owner").
- **Expected:** either ask for the title in the language of each staff member who reads it, or say on the form that
  the other language shows the typed word as is (and use a construction that works with any word).
- **Screenshot:** `f-on-fr-owner-in-french.png`

### m-05. "Send for signature" on a new hire's page is a link, not a send
- **Province / language / device:** Québec FR desktop (same component in Ontario).
- **Steps:** add Dominic with a first day, open his page.
- **What happened:** the box says « « Envoyer pour signature » lui envoie un seul lien : d'abord ses droits, puis
  chaque politique à signer (2). », but the button opens Signatures by person (`/fr/app/signatures#person-8`), where the
  owner must find him and click "Send to the people checked". On the staff page right after adding, the same button
  sends at once (round 2, change 5). One screen and one click more, and the text says it sends.
- **Screenshot:** `f-qc-fr-newhire-send-link.png`

### m-06. Subcontractor document expiry is missing from the calendar and the weekly reminder
- **Province / language / device:** Québec FR phone (Ontario calendar checked too: same).
- **Steps:** add an Attestation de Revenu Québec expiring 2027-01-05 (19 days); open Calendrier; send a test weekly
  reminder.
- **What happened:** the dashboard says « Des documents de sous-traitance demandent votre attention · Expirent d'ici 30
  jours : 1 », but the calendar (page and .ics) lists the training expiry and policy reviews only, and the weekly email
  lists signatures, training, new hire and posters, not the document. (A separate subcontractor notice may exist; the
  home page promises documents "are reminded before they expire".)
- **Expected:** the expiry date in the calendar and feed, and a line in the weekly email.
- **Screenshot:** `qc-fr-phone-calendar.png`

### m-07. "Toronto time" on Québec proof documents in English
- **Province / language / device:** Québec EN, employee receipt PDF on a phone (and the certificate and "Initials
  put on" in English).
- **What happened:** Béatrice's receipt for the Québec business says "December 17, 2026, 15:54 (Toronto time)" 9
  times. The French version says « heure de l'Est ». Resources `SharedResource.resx` lines 811, 886, 7509.
- **Expected:** "Eastern time" (the same clock, without naming Ontario on a Québec document).

### m-08. After a rename, adopted policies keep the old name and nothing says so
- **Province / language / device:** both, desktop and phone.
- **Steps:** rename the business in the business profile ("Café Belle-Rive inc." → "Bistro Belle-Rive inc."; ON "Maple
  Hardware Ltd." → "Maple Hardware & Supply Ltd.").
- **What happened:** correct for proof (round 5: signed text and certificates keep the name signed; the certificate
  header shows the new name, the annex the old one, no mismatch warning). But the adopted policies, the printed copies
  and what new hires sign still show the old legal name, and the profile page, the save message and the policies list
  say nothing.
- **Expected:** after a name change, one line: "Your adopted policies still show 'Café Belle-Rive inc.'. Adopt them
  again to use the new name (staff will be asked to sign again)."
- **Screenshot:** `qc-fr-phone-after-rename.png`

### m-09. Own PDF policy: "(1 pages)", "the exact text (.txt)" opens the PDF, and adopted "by" an email address
- **Province / language / device:** Québec FR phone (employee and owner).
- **What happened:** signing page « Ouvrir Politique cellulaire.pdf (1 pages) »; done page link « le texte exact
  (.txt) » downloads the PDF; binder, policies page and export: « adoptée le 17 décembre 2026 par
  qa-qc-owner@example.com » (the login email, where templates show "Mélanie Roy"); the binder holds only the PDF's
  fingerprint, not its pages, so the printed binder does not contain the policy itself.
- **Expected:** « (1 page) », « le fichier signé (PDF) », the owner's name (Key people) and either the PDF's pages in the
  binder or a line saying where the PDF is.
- **Screenshot:** `qc-fr-phone-alex-pdf-sign.png`

### m-10. Accountant handover email names the accountant by login email and leans on "comply"
- **Province / language / device:** Québec FR (owner opens it on a phone).
- **What happened:** « qa-qc-cpa@example.com, votre comptable, a créé Garage Tremblay inc. sur Complice pour l'aider à
  respecter les règles du travail du Québec. » The practice name "Fortin CPA inc." is known. "pour l'aider à respecter
  les règles" is close to a compliance promise.
- **Expected:** "Fortin CPA inc. (qa-qc-cpa@…), votre comptable, …" and a neutral purpose ("pour garder le fil de vos
  obligations RH", the home page wording). For the legal checker.
- **Screenshot:** `qc-fr-phone-handover-accept.png`

## Polish

| Id | Prov. / lang. / device | What | Expected |
|---|---|---|---|
| PP-01 | QC FR phone | Quiz result says « Vos réponses vous suivent : pas besoin de répondre de nouveau. » Only true from the result's own button; going result → guide → pricing → trial loses them (set-up empty). | Keep them in the session, or say "Start the trial from here to keep your answers." |
| PP-02 | QC FR phone | Dashboard on a phone shows the business name twice (muted header line, then the h1). | One of them on the dashboard. `qc-fr-phone-dashboard-top.png` |
| PP-03 | QC FR phone | Posters: once posted, the button reads « Retirée » (an adjective; EN probably "Taken down"). | « Noter comme retirée » / "Record as taken down". |
| PP-04 | QC FR phone | Poster "posted on" date is required but empty: the first submit does nothing visible except the browser bubble. | Default to today. |
| PP-05 | QC FR | « Expirent bientôt : 1 » (dashboard, training, weekly email). EN reads "1 expiring soon". | « 1 expire bientôt » / plural forms. |
| PP-06 | QC FR phone | Subcontractor: « Obtenu le 1er octobre 2026 » for an attestation (feminine). | « Obtenue le » or « Date d'obtention : ». `qc-fr-phone-sub-doc.png` |
| PP-07 | QC FR | Times on employee pages: « 15:55 » on the plain signing done page, « 15 h 57 » on the new-hire pack done page. | One Québec form (« 15 h 55 »). |
| PP-08 | QC FR | New-hire pack: « Vos droits au travail · Faite le … » (droits is masculine plural). | « Fait le » or « Étape faite le ». |
| PP-09 | QC FR | Binder file name is `binder-2026-12-17.pdf` in French; certificates are `certificat-…`. | `cahier-de-preuves-2026-12-17.pdf` in French. |
| PP-10 | ON EN desktop | Binder obligations table splits a row over a page break: "Written job information for new employees" loses its category "Hiring", which starts page 3. | Keep a row on one page. |
| PP-11 | ON EN | Harassment policy form: "Their job title" of the person who receives reports is optional, the second person's title required. | Same rule for both. |
| PP-12 | QC FR desktop | Accountant creating a client: set-up questions say « Toutes les personnes que vous employez… », « votre entreprise ». | « …que l'entreprise cliente emploie… » when `?client=true`. |
| PP-13 | QC FR | Terms acceptance page says « Complice n'est pas un cabinet juridique »; everywhere else « cabinet d'avocats ». | One term. |
| PP-14 | QC/ON | New-hire dashboard line says "3 of 5 done" while the person's page says "Trousse d'accueil 0 sur 3 faite" (owner steps counted in one, not the other). | Same count, or label which is which. |
| PP-15 | ON EN | New-hire email: "Here is what the law asks us to give you when you start." It also lists the 5 policies (health and safety, violence, harassment, disconnecting, monitoring); some are given because the business chose them. For the legal checker. | "Here is what we give you when you start." |

## Wording that reads like advice or a promise (for the legal checker)

- m-03 (source note "Notre texte…" inside signed policies), m-10 (« pour l'aider à respecter les règles du travail »),
  PP-15 ("what the law asks us to give you").
- QC harassment policy form, second designated person: « Une personne qui ne relève pas de la première, ou une personne
  externe, par exemple votre comptable. » Suggesting the accountant receive harassment complaints is a judgement on the
  owner's situation; the CNESST model speaks of a person outside the business. Low.
- Nothing found promising compliance on the home, pricing, billing, trial or terms pages; the checked pages carry the
  "no guarantee" notice.

## French: gender-neutral and spacing

- Scanned 26 French pages (both sites) for a colon without a space before it, a space before ? ! ; (Québec style), and
  masculine generics (employé, travailleur, propriétaire): nothing found in the interface. The one "employés" is the
  title of an official Ontario source.
- Agreement problems: m-02, PP-05, PP-06, PP-08. Mixed language: m-04.

## Recent fixes checked (round 5 and earlier)

| Fix | Result |
|---|---|
| Rename keeps signed text (template and own policy with `{{business_name}}`) | Holds: the adopted harassment policy and an own policy with `{{business_name}}` keep "Café Belle-Rive inc." / "Bistro Belle-Rive inc." after the renames; the certificate annex keeps the signed name, no mismatch warning. |
| Subcontractor double click (add and document) | Holds: a real double click (`dblclick`) on "Ajouter l'entreprise" adds one; on "Enregistrer le document" stores one ("Tous les documents de ce type (1)"). |
| Accountant French menu at 1280 px | Holds: one row (all items at the same top), also with DejaVu Sans/Verdana forced, client open. `qc-fr-desktop-cpa-header-widefont.png` |
| Owner header names the business at 1280 px (round 3) | Holds in French with the wide font: "Bistro Belle-Rive…" with ellipsis, one row. `qc-fr-desktop-dashboard.png` |
| Quiz answers carried to set-up | Holds from the result's button (see PP-01). |
| QA-011 double period | Holds for names at the end of a text; not inside texts (M-02). |
| Signing quiz errors and screen reader groups, paper sheet, QR link, receipts, export ZIP (UTF-8 BOM, README in both languages, files present), .ics, email preferences link, test reminder | Work. |

## Screenshots

`docs/qa/shots-prepilot-2026-12-17/` (32 PNGs, cropped to the top 1400 px, desktop ones scaled to 60%): the main
path on both sites (`qc-fr-phone-home`, `qc-fr-phone-quiz-result`, `qc-fr-phone-signatures-after-send`,
`qc-fr-phone-employee-wrong-answer`, `qc-fr-phone-employee-signed`, `on-en-desktop-home`, `on-en-desktop-sent`,
`on-en-phone-employee-signed`, `on-fr-phone-marie-done`), the no-email paths (`qc-fr-phone-qr-shown`,
`qc-fr-phone-paper-recorded`), the new hire, training, subcontractor, own PDF policy, dashboards, and one per finding
as named above.
