# Exploratory QA: 2026-12-14

QA tester run. I drove the real app in a browser (Playwright, Chrome) as a visitor, a business owner and employees,
on both sites and in both languages. The main pass was Québec in French; Québec EN, Ontario EN and Ontario FR were
spot-checked.

- **Build tested:** `b33bc78` (main at the start of the day), web app built to `%TEMP%\complice-qa-build`.
- **Database:** `Complice_Dev8` (`db-publish.ps1 -Database Complice_Dev8`, test data on).
- **App:** https://localhost:7290 (Ontario) and https://quebec.dev.localhost:7290 (Québec), Development environment,
  File email provider writing to a private folder, Stripe **test** keys from user secrets (they exist on this laptop).
- **Screenshots:** `%USERPROFILE%\Videos\Complice\qa\2026-12-14\` (not in Git). Phone 390x844, desktop 1440x900.
- **Not tested:** real Google or Microsoft sign-in (the buttons show), a real payment (stopped at Stripe Checkout),
  and real email delivery (the File provider only).

## Count by severity

| Severity | Count | Issues |
|---|---|---|
| Blocker | 0 | |
| Major | 3 | QA-001, QA-002, QA-003 |
| Minor | 6 | QA-004, QA-005, QA-006, QA-007, QA-008, QA-012 |
| Cosmetic | 5 | QA-009, QA-010, QA-011, QA-013, QA-019 |
| Wording | 7 | QA-014, QA-015, QA-016, QA-017, QA-018, QA-020, QA-021 |

## Top 5 a pilot customer would hit first

1. **QA-003**: existing staff added with their real start date show up as overdue "new hires", on the dashboard and
   in the weekly email.
2. **QA-002**: staff without an email address have no way to sign a policy.
3. **QA-001**: on the Québec site, the newsletter box under the quiz result says "Ontario law updates".
4. **QA-004**: after "Email me this result", the page jumps back to the top and the "Sent" message is off-screen.
5. **QA-005**: an adopted policy shows "adopted … by" the owner's login email, not the name they typed.

## Issues

### QA-001: Québec site asks for consent to "Ontario law updates"
- **Status:** Fixed in 78b7506: `ToolEmailNewsletter__QC` ("Québec law updates" / « droit québécois »). A test now fails when a text naming Ontario has no __QC version and is not on an Ontario-only page.
- **Severity:** major (consent text names the wrong province)
- **Where:** Québec FR and Québec EN, `/fr/tools/which-rules-apply` and `/en/tools/which-rules-apply` (the result's
  "Email me this result" box)
- **Steps:** on quebec.dev.localhost, answer the quiz, then look at the checkbox under "M'envoyer ce résultat par
  courriel".
- **Expected:** "M'envoyer aussi les nouveautés du droit québécois…" / "Also send me Québec law updates…".
- **Actual:** "M'envoyer aussi les nouveautés du droit ontarien…" / "Also send me Ontario law updates…". If you tick
  it, the confirmation email that follows is about Québec ("Confirm your subscription to Québec law updates"), so
  the consent text and the email don't match.
- **Cause seen:** the resource `ToolEmailNewsletter` has no `__QC` variant (the ProvinceLocalizer falls back to the
  Ontario text).
- **Screenshots:** `j1b-qc-fr-email-box-phone.png`, `j1b-qc-en-email-box-phone.png`, `j1-qc-fr-03-result-phone.png`

### QA-002: Staff without an email address cannot sign any policy
- **Status:** Fixed in 1c068bb (copy link and QR code per employee, paper signature with optional signed sheet, printable sign-off sheet).
- **Severity:** major (product gap on the core proof flow)
- **Where:** all sites, `/{lang}/app/employees` → `/{lang}/app/policydocument/{code}`
- **Steps:** add an employee and leave "Email (optional)" empty (Marc-André Gagné); open an adopted policy.
- **Expected:** some way to collect that person's signature: a link to copy and send by text message, or a way to
  record a paper signature.
- **Actual:** the person is listed as "(no email) · Not signed". The only action is "Email a signing link", with the
  note "Employees without an email address cannot receive a link." The new-hire pack says "Add an email address to
  send the pack." The email field is marked optional, so owners will leave it empty for kitchen or seasonal staff,
  and they stay unsigned forever.
- **Screenshots:** `edge2-on-en-02-after-request-desk.png`, `edge2-on-en-01-employee-noemail-desk.png`

### QA-003: Long-time employees are shown as overdue "new hires"
- **Status:** Fixed in 78b7506: someone added to Complice more than 30 days after their first day is existing staff (30 days is the longest new-hire deadline, the Ontario poster): no new-hire section, no dashboard alert, nothing in the weekly reminder. No "mark as new hire" switch: the model had none, and the start date is the only input.
- **Severity:** major (alarming false "late" flags from day one, repeated in the weekly email)
- **Where:** Québec FR (confirmed), Ontario EN (same data entered): `/{lang}/app/employee/{id}`, `/{lang}/app`
  (dashboard alert), and the weekly reminder email
- **Steps:** add an existing employee with "Premier jour de travail" = 2025-03-03 (21 months ago).
- **Expected:** someone who started long before the business joined Complice is not a "new hire". At most, ask once
  whether the onboarding steps were done.
- **Actual:** the employee page shows the heading "Nouvelle embauche" with "Information en santé et en sécurité · en
  retard depuis le 3 mars 2025". The dashboard shows a "Nouvelles embauches : étapes à terminer" alert for every
  such person, and the test reminder email lists each one under "Nouvelles embauches … en retard depuis le 3 mars
  2025". An owner who loads 10 existing staff gets 10 red items on day one.
- **Screenshots:** `spot-qc-fr-app_employee_118-phone.png`, `j3-qc-fr-04-employee-desk.png`; email
  `qa-app\mail\20261214-160622-…eml` (reminder to qa-j2-qc-fr)

### QA-004: "Email me this result": the confirmation is off-screen after sending
- **Status:** Fixed in 78b7506: the form posts to `#email-result`; the box stays below the sticky header.
- **Severity:** minor
- **Where:** all sites, `/{lang}/tools/which-rules-apply?handler=Email` (and other tools that use the same box)
- **Steps:** on a phone, get a quiz result, type an email under "M'envoyer ce résultat par courriel", tap "Envoyer".
- **Expected:** the page stays on the box and shows "Envoyé…".
- **Actual:** the page reloads at the top (scrollY = 0). The "Envoyé. Vérifiez votre boîte de réception…" message is
  about 2,200 px down (QC FR phone), 2,000 px (QC EN) and 2,500 px (ON FR). It looks as if nothing happened, so people
  will send again. The form posts to `?handler=Email` with no `#email-result` anchor.
- **Screenshot:** `j1b-qc-fr-after-email-viewport-phone.png`

### QA-005: Adopted policy says "adopted … by" the login email, not the name typed
- **Status:** Fixed in 78b7506: the line shows the name typed in "Adopted by (name)", else the account email.
- **Severity:** minor
- **Where:** all sites, `/{lang}/app/policydocument/{code}`, the line above the policy
- **Steps:** adopt a policy, filling "Adoptée par (nom)".
- **Expected:** "Version 2026.2 · adoptée le 14 décembre 2026 par Nadia Côté" (the name given), or nothing.
- **Actual:** "… adoptée le 14 décembre 2026 par qa-j2-qc-fr@example.com" / "adopted on December 14, 2026 by
  qa-j2-on-en@example.com". This is the page an owner prints or shows, and it reads like a system log.
- **Screenshots:** `j3-qc-fr-14b-signatures-viewport-desk.png` (scroll up), `edge2-on-en-02-after-request-desk.png`

### QA-006: Policy form: the "Son poste" fields are required but not marked
- **Status:** Fixed in 78b7506: the hint reads "Required in at least one language"; the first box is required while both are empty, so the browser asks before sending; a refused adoption opens at a message above the form.
- **Severity:** minor
- **Where:** Québec FR, `/fr/app/policy/harassment_policy` (the same field pattern is in the other templates)
- **Steps:** fill only the three names (designated person, second person, "Adoptée par"), then click "Adopter cette
  politique".
- **Expected:** the form shows before submitting that a job title is needed, in at least one language.
- **Actual:** the browser lets the form go; the server sends it back with "Remplissez ce champ." under each "Son
  poste" pair. Nothing marks them as required, and the hint under them reads "Une seule langue suffit pour adopter
  la politique", which reads as optional. No message at the top, and the page reloads at the top, so on a phone the
  owner has to scroll to find what is wrong.
- **Screenshot:** `minimal-qc-fr-adopt-refused-full-desk.png`

### QA-007: Most guides have no path to the quiz or the free trial
- **Status:** Already fixed by #60 (every guide shows the quiz first, then its own next step).
- **Severity:** minor (journey "visitor from search" breaks after the guide)
- **Where:** for example Québec FR `/fr/guides/jours-feries-quebec`, Québec EN `/en/guides/quebec-french-at-work`,
  Ontario EN/FR `/en/guides/ontario-job-posting-rules`, `/fr/guides/regles-offres-emploi-ontario`
- **Steps:** land on a guide and look for the next step.
- **Expected:** "Find out which rules apply to your business" (the quiz) as the next step, or next to it.
- **Actual:** the "Prochaine étape" box points to a calculator or nowhere. Only 7 guide content files link to
  `which-rules-apply`. A visitor has to find "Outils gratuits" in the menu.
- **Screenshot:** `j1-qc-fr-01-guide-phone.png`

### QA-008: Training table is cut off on a phone
- **Status:** Fixed in 78b7506: on a phone the training table is one card per person, each value with its column name.
- **Severity:** minor
- **Where:** Ontario FR (seen), `/fr/app/training`, phone 390 px
- **Steps:** with 5 employees, open Formation on a phone.
- **Expected:** a stacked list, or a table that scrolls with a visible cue.
- **Actual:** the "EXPIRE LE" column is cut to "EXP LE" and the actions column is past the right edge (the header
  cell ends at 400 px in a 390 px viewport). Names wrap one syllable per line ("Bélanger- / Saint- / Jacques").
- **Screenshot:** `spot-on-fr-app_training-phone.png`

### QA-009: Signed-in desktop menu wraps onto two rows in French
- **Status:** Fixed in 78b7506: from 1400 px the signed-in menu is text only with tighter links (French about 975 px of 1,155 px available, room for Clients and Admin); icons stay in the stacked menu.
- **Severity:** cosmetic
- **Where:** French on both sites, every signed-in page, 1440 px wide
- **Actual:** "Se déconnecter" and "English" drop to a second row under the menu, which makes the header taller and
  uneven. English fits on one row.
- **Screenshots:** `j3-qc-fr-14b-signatures-viewport-desk.png`, `j4-qc-fr-07_fr_for-business-support-desk.png`

### QA-010: Dashboard "Démarrer en 4 étapes" buttons wrap to three lines on a phone
- **Status:** Fixed in 78b7506: on a phone the button goes under the step text, full width, on one line.
- **Severity:** cosmetic
- **Where:** French on both sites, `/fr/app`, phone
- **Actual:** "Choisir / une / politique", "Ajouter / du / personnel" and "Envoyer / pour / signature" are narrow
  three-line buttons next to the step text. On a phone, put the button under the text, full width.
- **Screenshot:** `j2-qc-fr-07-checklist-viewport-phone.png`

### QA-011: Double period after a business name that ends with "."
- **Status:** Fixed in 78b7506: a name ending with a period loses its own period where the text ends the sentence after it, in every interface text (TextFormat, through ProvinceLocalizer).
- **Severity:** cosmetic
- **Where:** emails on all sites (signing request, weekly reminder)
- **Steps:** name the business "Boulangerie Côté & Fils inc." (or "Maple & Thyme Bistro Ltd."); send signing links and a
  test reminder.
- **Actual:** "Envoyé par Complice pour Boulangerie Côté & Fils inc.." and "… parce que vous vous connectez pour
  Boulangerie Côté & Fils inc..", "Sent by Complice for … inc..". Names ending in "inc." or "Ltd." are common.
- **Evidence:** `qa-app\mail\20261214-160223-…eml`, `20261214-160622-…eml`

### QA-012: The phone menu does not close with Escape
- **Status:** Fixed in 78b7506: Escape closes the open menu and puts the focus back on "Menu".
- **Severity:** minor (keyboard and accessibility)
- **Where:** all sites, phone width, header "Menu"
- **Steps:** use Tab to reach "Menu", press Enter (it opens and focus moves into the links), then press Escape.
- **Expected:** the menu closes and focus goes back to "Menu".
- **Actual:** it stays open (`.navbar-collapse.show` still present). Everything else in the keyboard path worked:
  skip link, visible focus rings, sign-in, code, set-up radios and "Continuer" are all reachable with the keyboard.
- **Screenshot:** `kb-qc-fr-menu-open-phone.png`

### QA-013: "Suggest a question" placeholder is cut off on a phone
- **Status:** Fixed in 78b7506: the box has 3 rows; the French example fits at 360 and 390 px.
- **Severity:** cosmetic
- **Where:** French on both sites, the box at the bottom of guides and tools pages, phone
- **Actual:** the placeholder "Par exemple : dois-je payer une personne que je renvoie à la maison plus tôt?" is cut
  in the middle of the third line of a two-row box.
- **Screenshot:** `j1-qc-fr-01-guide-phone.png` (bottom)

### QA-014: "(s)" plurals in English and French
- **Status:** Fixed in 78b7506: real singular and plural forms (`{0:plural:day|days}`; French singular below 2). A test fails on any "(s)" left in the texts. The French editor's rewordings (« Destinataires : {0} ») were kept where they had replaced the "(s)".
- **Severity:** wording
- **Where:** both sites and both languages: the dashboard badge "Essai gratuit : 14 jour(s) restant(s)" / "Free trial:
  14 day(s) left", "Email a signing link to 1 employee(s)", "1 signing link(s) sent.", "Rappel test mis en file pour 1
  personne(s)", "6 obligation(s) pas encore faite(s)", "3 affiche(s) non notée(s) comme affichée(s)", "5 manquante(s)"
- **Expected:** real singular and plural forms; the count is always known.
- **Screenshots:** `j2-qc-fr-07-checklist-viewport-phone.png`, `edge2-on-en-02-after-request-desk.png`

### QA-015: The result email says "you will not get other emails" right after the person subscribed
- **Status:** Fixed in 78b7506: when the box was ticked, the footer says the law updates start only after confirming with the separate email.
- **Severity:** wording
- **Where:** all sites, the "Votre résultat" email when the newsletter box was ticked
- **Actual:** the footer reads "Vous recevez ce seul courriel parce qu'il a été demandé sur notre site. Vous ne
  recevrez pas d'autres courriels sans vous abonner." It arrives at the same moment as the newsletter confirmation
  email. Suggest a footer variant for people who ticked the box ("… sauf si vous confirmez l'abonnement aux
  nouveautés").
- **Evidence:** `qa-app\mail\20261214-155002-f2a454b0…eml`

## French wording (for the French editor)

### QA-016: Ontario holiday pay calculator: source link in English on the French page
- **Severity:** wording
- **Where:** Ontario FR, `/fr/tools/public-holiday-pay-calculator`, "Sources officielles"
- **Actual:** "Your guide to the Employment Standards Act: Public holidays". The resource `HolSource` in
  `SharedResource.fr.resx` has the English text. Expected: « Guide de la Loi sur les normes d'emploi : jours fériés »
  (the pattern of `VacSource`, `TermSourceTermination`).
- **Screenshot:** `spot-on-fr-holiday-source-english-desk.png`
- **Fixed in 5c4d7b3:** `HolSource` reads « Guide de la Loi sur les normes d’emploi : jours fériés ».

### QA-017: "Programme de prévention: Non exigée…": wrong agreement
- **Severity:** wording
- **Where:** Québec FR, `/fr/app/policies` (the badge under "Programme de prévention")
- **Actual:** "Non exigée selon vos réponses, mais recommandée". "Programme" is masculine. The badge is one string for
  every template (politique, plan, programme), so it needs wording with no agreement, for example « Pas
  d'obligation selon vos réponses, mais conseillé » is still masculine; « Facultatif selon vos réponses : à
  envisager » works for all three (the editor decides). The same applies to "Non adoptée" next to "Plan d'action" and "Programme de prévention".
- **Screenshot:** `j3-qc-fr-01-policies-desk.png`
- **Fixed in 8f216be:** the badges read « Pas une obligation selon vos réponses, mais une bonne pratique » and « À adopter », with no agreement.

### QA-018: Missing space before ":" in French text emails
- **Severity:** wording
- **Where:** the plain-text part of French emails: signing request "Lire et signer: https://…", reminder "Ouvrir mon
  tableau de bord: https://…" and "Ne plus recevoir ces courriels hebdomadaires: https://…", "Choisir vos courriels:
  …". `AccountEmails.cs`, `InvitationEmail.cs` and `SignatureEmail.cs` build the line as `{button}: {link}` in both
  languages.
- **Expected:** "Lire et signer : https://…" (space before the colon in French).
- **Fixed in 99628d7:** `Cultures.Colon(language)` joins label and link in every text email (sign-in, invitation, signature, reminder, trial, policy update, newsletter, tool result): a non-breaking space before the colon in French.

### QA-019: The colon can wrap to the start of a line
- **Severity:** cosmetic
- **Where:** French policies on screen and in print, for example the Québec harassment policy, "Confidentialité": the
  line breaks as "…de façon confidentielle / : seules les personnes…"
- **Expected:** a non-breaking space (U+00A0 or U+202F) before ":", ";", "?", "!" so the sign stays with the word.
- **Screenshot:** `j3-qc-fr-15-policydoc-print-desk.png`
- **Fixed in 99628d7:** `_PolicyDocument.cshtml` draws a space before : ; ? ! » (and after «) as non-breaking. Display only: the signed text and its hash are unchanged. The interface texts, guides and seeds now carry the non-breaking spaces themselves (5c4d7b3, 3195fa6, d3be69a).

### QA-020: Masculine forms where the rule is gender-neutral
- **Severity:** wording (the editor decides where the official legal term must stay)
- **Where and what:**
  - Québec FR rules, quiz result and dashboard: "Agent de liaison en santé et en sécurité" and the category "Délégués et
    comités de santé et de sécurité". The LSST uses "agent de liaison", but the category heading could read
    « Représentation et comités en santé et en sécurité ».
  - Ontario FR quiz result and dashboard: "Délégué à la santé et à la sécurité" and "le personnel choisit en son sein un
    délégué…".
  - Ontario FR "Service à la clientèle accessible": "servir les clients handicapés" → « servir les personnes
    handicapées » or « la clientèle handicapée ».
- **Screenshots:** `j1-qc-fr-04-emailed-desk.png`, `j1-on-fr-03-result-desk.png`
- **Fixed in 5c4d7b3, 3195fa6 and d3be69a:** category « Représentation et comités de santé et de sécurité »; obligation titles and guides use « Déléguée ou délégué à la santé et à la sécurité », « Agente ou agent de liaison », « représentante ou représentant » (the legal term in full form, no parentheses); « servir les personnes handicapées … à la clientèle ». The adopted policy templates still use masculine generics: they are versioned documents, listed in docs/qa/french-review-2026-12.md for their next version.

### QA-021: Québec holiday guide: "Vendredi saint" capitalized in the middle of a list
- **Severity:** wording
- **Where:** Québec FR, `/fr/guides/jours-feries-quebec`, "Quoi faire", step 1
- **Actual:** "1er janvier; Vendredi saint ou lundi de Pâques…". Expected « vendredi saint ». Also "lundi précédant le 25
  mai" never names the holiday; the readers know it as « Journée nationale des patriotes ».
- **Screenshot:** `j1-qc-fr-01-guide-phone.png`
- **Fixed in 8f216be and 3195fa6, in part:** the lists now name « Journée nationale des patriotes (lundi précédant le 25 mai) » and « 24 juin (fête nationale du Québec) ». « Vendredi saint » keeps its capital V: the OQLF writes the day of Holy Week with a capital and *saint* in lower case (Vitrine linguistique, fiche « Vendredi saint »).

## What works well

- **The quiz carries over to sign-up.** "Essayez Complice gratuitement pendant 14 jours" goes through sign-in and lands
  on the set-up with all six answers already ticked (tested with non-default answers).
- **Sign-in is solid.** The code and the one-click link arrive from the right domain (no-reply@quebec… on Québec).
  A wrong code gets a clear message. After 5 wrong tries the code is locked ("expiré ou essayé trop de fois").
  Requesting a new code makes the old one stop working. Back and forward from the code page behave.
- **Employee signing is the strongest part.** The link opens in the person's language (fr-CA / en-CA). It is readable
  on a phone with no sideways scrolling, and the short quiz explains each wrong answer with the part of the policy to
  reread. Opening the link again after signing shows "Merci… enregistrée le…". Signing in two tabs at once gives a
  clean result in both. A link replaced by a re-adoption says "This policy has been replaced by a newer version…". The
  owner sees "2 sur 2 ont signé" with "Questionnaire réussi".
- **Unsubscribe:** the reminder email has `List-Unsubscribe` with one-click POST. The preferences page masks the
  address (q•••@example.com), confirms, and stays correct when reopened. A wrong token gets a polite message.
- **Billing:** the plan and the one-time purchase are clear. The purchase acknowledgement box is required (the browser
  refuses "M'abonner" without it). With the box ticked, the app reached Stripe Checkout in test mode (`cs_test_…`).
  Nothing was paid.
- **Each province stays separate:** Québec news, partner pages, guides and rules name only Québec, and Ontario names
  only Ontario. QA-001 is the one exception I found.
- **Layout:** no console errors and no 5xx on any page visited. No horizontal page overflow at 390 px on the main pages.
  A 110-character business name with accents and dashes wraps cleanly on the dashboard. Accented and apostrophe names
  (Élodie Bélanger-Saint-Jacques, Seán O'Brien, Zoë Nguyễn, Marc-André Gagné) show correctly everywhere, emails
  included.
- **Empty states:** every app page for a brand-new business (employees, training, posters, calendar, team, incidents,
  complaints) says plainly what to do next. The binder downloads as a PDF even when empty.

## Seen but not reported as issues

- The legal pages show "[à compléter : nom légal de l'exploitant]" and the newsletter footer shows "Development only:
  set Newsletter:MailingAddress…". These come from configuration that is not set on this laptop, and the go-live
  checklist (`docs/ops/azure-go-live.md`) already tracks them as no-go items.
- The "Mode test sur cet ordinateur : votre code est …" notice on the code page shows in Development only.
- "Imprimer ou enregistrer en PDF" uses the browser's print dialog. The print view is clean (no menu, full text).
