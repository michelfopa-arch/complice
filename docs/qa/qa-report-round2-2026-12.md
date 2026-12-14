# QA round 2: 2026-12-14

QA tester, round 2. I used the real app in a browser (Playwright with Chrome) as a visitor, as a business owner and
as employees, on both provinces' sites, in both languages, at phone widths (360 and 390 px) and on desktop (1440 px).
I read the round 1 report (docs/qa/2026-12-14-exploratory.md) first, and this report repeats none of its issues.
One exception: QA2-001 reopens QA-003 by another way in.

- **Build tested:** `e315b55` for the first half, then `0bb3e0c` (main after the employee import limits). I rebuilt
  the web app to `%TEMP%\complice-qa2-build` and checked every issue below again on `0bb3e0c`, in the app or in
  the source.
- **Database:** `Complice_Dev8` (`db-publish.ps1 -Database Complice_Dev8`, test data on).
- **App:** https://localhost:7298 (Ontario) and https://quebec.dev.localhost:7298 (Québec), the same host names as
  tools/browser/paths.mjs. Development environment, File email provider writing to a private scratch folder. The
  app on port 7180 was not touched.
- **Screenshots:** docs/qa/round2/ (small PNGs).
- **Not tested:** a real Google or Microsoft sign-in (no real accounts used; Google refuses the test port's redirect
  address, which is expected on a laptop), a real payment, real email delivery.

## Trial journey (Québec, French, phone 390 px)

Free quiz, then "Essayez Complice gratuitement pendant 14 jours", then sign-in by email code, then set-up with the quiz answers already
ticked, then "Boulangerie Côté & Fils inc." Next: one employee added by hand, 4 more imported from an Excel .xlsx file (French
headers, date cells, one dd/mm/yyyy date and one repeated email). Then the harassment policy adopted and 3 signing links sent. One
employee signed in French at 360 px, one answered the quiz wrong in English and got the right hints, one got a link
and QR code, and one signed on paper with a photo of the sheet. Then the sign-off sheet was printed, and the proof
showed on the policy page. Then a new template version (2026.3) was published in my local database: the policy update
email arrived, the update page showed only the changed passage, the new version was adopted, and the old links
said "This policy has been replaced by a newer version". The journey works from end to end. The problems found on the
way are below.

Ontario (English, desktop) got the same journey: the one-click link in the sign-in email, a set-up with 25 to 49
employees, new hires on both sides of the 30-day rule, a policy adopted and sent (an employee in French), and the sign-off sheet.

## Fixes (developer, 2026-12-14)

Every item below has a **Status** line. All 21 are handled: 20 fixed, 1 left unchanged by a product decision (QA2-015).
Tests: `dotnet test tests/Complice.Tests` and the browser paths (tools/browser/paths.mjs, with new steps for
QA2-001, 003, 005, 007, 008, 009, 010, 017 and the close-the-business download) on a separate database.
Also done with these fixes (Director decision 2026-12-14): the close-the-business section now offers the binder (PDF)
and the ZIP of all records before the "Close" button, and the closing email says when the records are deleted and
links to a copy that downloads without signing in until then (EN and FR, both provinces).

## Count by severity

| Severity | Count | Issues |
|---|---|---|
| Blocker | 0 | |
| Major | 2 | QA2-001, QA2-002 |
| Minor | 11 | QA2-003 to QA2-013 |
| Polish | 8 | QA2-014 to QA2-021 |

## Issues

### QA2-001: The "first day" is filled in with today, so every person added by hand becomes a late "new hire"
- **Status:** Fixed in 5645bc6. The add form leaves « Premier jour de travail » / "First day of work" empty and requires it (browser and server); the hint says an approximate date is fine for someone on staff for a while. Editing an employee keeps it optional, so people imported without a date can still be saved. The 30-day rule is unchanged.
- **Severity:** Major. QA-003 comes back for every owner who does not change a field that is already filled in.
- **Province / language / width:** both / both / all
- **Steps:** on `/{lang}/app/employees`, add an existing employee by name and email only. Leave "First day of
  work" / « Premier jour de travail » as it is.
- **Expected:** the date is empty, or the form asks for it. A person on staff for years is not a new hire.
- **Actual:** the field is filled in with today (`Employees.cshtml.cs`: `StartedOn = OntarioClock.Today`). The employee
  is saved as starting today. The page shows "New employee". The dashboard lists them under "New employees: steps to
  finish": Ontario at 25 or more staff gets "Written job information · due December 14, 2026", and Québec gets
  « Information en santé et en sécurité », late from tomorrow. The weekly reminder lists them too. Their real start date is lost.
  The 30-day rule itself works: 29 and 30 days before the day they were added counts as a new hire, 31 days does not, and a future start counts as a new hire.
  The .xlsx import leaves a missing date empty and is correct.
- **Screenshots:** docs/qa/round2/qa2-001-add-form-date-today-phone.png,
  docs/qa/round2/qa2-001-dashboard-new-hires-phone.png (Seán O'Brien was added without touching the date)

### QA2-002: Québec trial emails have a green-teal button, not terracotta
- **Status:** Fixed in 5645bc6. The welcome, day 7 and ending emails take the business's province: the button uses EmailBrand.ButtonStyle and the list links EmailBrand.Color (Québec #a4461f, Ontario #0f6e6a). New test: any colour written in the web app's code must be a grey (red, green and blue within 40 of each other), so a brand colour typed by hand, whatever its value, fails.
- **Severity:** Major. It breaks the rule "Québec terracotta, never the teal" (7da333d) in the first email of every
  Québec trial.
- **Province / language / width:** Québec (Ontario too: the colour is not Ontario's brand colour either) / both /
  email
- **Steps:** start a trial on quebec.dev.localhost and wait for the reminder worker (it runs every 30 minutes from
  8 am to 6 pm Toronto time).
- **Expected:** "Ouvrir Complice" in #a4461f on Québec, #0f6e6a on Ontario (EmailBrand).
- **Actual:** `TrialEmailText.cs` writes `background:#0f5c4c` by hand for the welcome, day 7 and ending emails, for both
  provinces. The test that should stop brand colours written by hand did not catch this value. The list links in these emails also
  use the mail program's default blue, not the brand colour. Every other email I received was right: sign-in code,
  signing request, weekly reminder, policy update, pilot notice (Québec #a4461f, Ontario #0f6e6a).
- **Screenshot:** docs/qa/round2/qa2-002-qc-welcome-email-teal.png

### QA2-003: A paper signature says "recorded by" and the login email, not a name
- **Status:** Fixed in 5645bc6. The line and the binder name the person only when their account has a name ("recorded by Pat Owner on …"); otherwise "recorded on …" / « consignée le … ». The sign-in email never shows.
- **Severity:** Minor (the same as QA-005, which was fixed for "adopted by")
- **Province / language / width:** both / both / all
- **Steps:** record a paper signature on `/{lang}/app/policydocument/{code}`.
- **Actual:** « Signature sur papier le 14 décembre 2026 consignée par qa2-qc-owner@example.com le 14 décembre 2026 ».
  This line goes on the page an owner shows an inspector, and into the binder.
- **Expected:** the owner's name (for example the "Adopted by" name), or no name.

### QA2-004: Counts of 0 and 1 still take the plural
- **Status:** Fixed in 5645bc6. « 1 sur 5 a signé », « 1 sur 4 terminée », « 0 sur 7 notée comme affichée », "0 of 1 policy signed" (TextFormat plural syntax).
- **Severity:** Minor (wording, follows QA-014)
- **Province / language / width:** both / both / all
- **Actual:**
  - FR policy page: « 0 sur 5 ont signé », « 1 sur 5 ont signé » (`{0} sur {1} ont signé`)
  - FR dashboard: « 1 sur 4 terminées », « 0 sur 4 notées comme affichées », « 0 sur 7 notées comme affichées »
  - EN employees list: "0 of 1 policies signed" (`SignedCountLabel`)
- **Expected:** « 1 sur 5 a signé », « 1 sur 4 terminée », "0 of 1 policy signed", or a wording with no agreement
  (« Signatures : 1 sur 5 »).
- **Screenshot:** docs/qa/round2/qa2-004-link-qr-1-sur-5-phone.png

### QA2-005: The sign-off sheet calls every document "the policy"
- **Status:** Fixed in 5645bc6. The sheet now says "the document "…"" / « le document « … » », and its footer "with the document".
- **Severity:** Minor (the employee signs this sentence)
- **Province / language / width:** both / both / print
- **Steps:** open `/{lang}/app/signoffsheet/prevention_action_plan` (Québec) or the sheet of any template.
- **Actual:** « je confirme avoir reçu et lu la politique « Plan d'action en santé et en sécurité du travail » »; EN "I
  received and read the policy "Health and safety action plan"". For a policy the name repeats: « la politique
  « Politique de prévention… » », "the policy "Workplace harassment policy"".
- **Expected:** a neutral word such as « le document « … » » / "the document "…"", or the title alone.

### QA2-006: An import date written as dd/mm/yyyy skips the person, with the wrong reason
- **Status:** Fixed in 5645bc6. A date the import cannot read gets its own reason: « la date d'embauche n'a pas pu être lue : écrivez-la sous la forme année-mois-jour, par exemple 2025-03-14 (une date comme 15/03/2024 peut se lire de deux façons) ». Product decision: the row is still skipped rather than guessed (15/03/2024 is unambiguous, 05/03/2024 is not, and the first day decides who is a new hire); the out-of-range message is now only for dates that were read.
- **Severity:** Minor
- **Province / language / width:** both / both / all
- **Steps:** import an .xlsx whose "Date d'embauche" cell holds the text `15/03/2024` (a usual way to write a date in Québec).
- **Actual:** the person is under "Ignorées": « Ligne 6, Marc Ouellet : la date d'embauche doit se situer entre 1950 et un
  an à partir d'aujourd'hui (écrivez-la sous la forme 2025-03-14). » The date is within that range. It is only written
  in a format the import does not read (`EmployeeImport.ParseDate` reads yyyy-MM-dd and yyyy/MM/dd only).
- **Expected:** a message about the format, or the person imported without a date and the date flagged for fixing.
  The other 4 rows (date cells, "Français", "F", "English", an empty email) and the repeated email were handled
  well.

### QA2-007: The import preview hides the "first day" column on a phone
- **Status:** Fixed in 5645bc6. On a phone each person to add is a card with the first day on its own line; from medium screens up the table puts the first day right after the name.
- **Severity:** Minor (the same kind of table as QA-008)
- **Province / language / width:** both / both / 360 and 390
- **Actual:** the "À ajouter" table is 577 px wide in a 390 px screen. Language, job title and first day sit past the
  right edge, with nothing to show the table scrolls. The first day decides whether the person becomes a new hire, so
  the owner should see it before "Confirmer et ajouter".
- **Screenshot:** docs/qa/round2/qa2-006-import-preview-phone.png

### QA2-008: Pricing page on a phone: the Complice column of the comparison is off-screen
- **Status:** Fixed in 5645bc6. Complice is now the first column of the comparison, in view at 360 px (browser path checks it).
- **Severity:** Minor
- **Province / language / width:** both / both / 360 and 390
- **Actual:** "Complice et les autres types d'outils" is a 6-column table (768 px) in a 328 px scroll box. Complice is
  the last column, so a visitor sees the free government models and the template sites, then has to swipe about 3
  screens sideways to see Complice. Nothing shows that the table scrolls.
- **Expected:** on a phone, one card per row of the comparison with Complice's answer first, or Complice as the
  first column.
- **Screenshot:** docs/qa/round2/qa2-007-pricing-table-360.png

### QA2-009: "Request sent" for a person who was sent nothing
- **Status:** Fixed in 5645bc6. A link shown to the owner is marked as such (auth.SigningToken.IsShownLink); the line reads « lien créé le … » / "link created on …". "Request sent" stays only for links Complice emailed.
- **Severity:** Minor
- **Province / language / width:** both / both / all
- **Steps:** for Élodie (no email), open "Autres façons de signer", then "Afficher le lien et le code QR".
- **Actual:** her line reads « À signer · demande envoyée le 14 décembre 2026 ». Complice sent nothing. The owner only
  saw a link. An owner who shows a QR code later, or never sends the link, is told the request went out.
- **Expected:** « lien créé le … » / "link created on …", or no date.

### QA2-010: The pilot page does not match the pilot terms
- **Status:** Fixed in 5645bc6. The page now uses the words of docs/marketing/pilot-terms.md (version 2026-12-14): reports and suggestions read first, 4 weeks counted from the first call with every paid feature, quotes without the name (by name only with a separate written OK), the steps we look at, and a new "At the end of the 4 weeks" section (no automatic charge, the 3 choices, either side can end it). The testimonial line is gone. A test compares the page's texts with the terms file.
- **Severity:** Minor (the page is the offer people apply to; the terms are what they agree to)
- **Province / language / width:** both / both / all (`/{lang}/pilot`, compared with docs/marketing/pilot-terms.md,
  version 2026-12-14)
- **Actual:**
  - Page: « Vos suggestions passent en premier » / "Your suggestions go first". Terms: « Vos signalements et vos
    suggestions sont lus en premier » / "Your reports and suggestions are read first". The page reads as a promise to
    build what pilots ask.
  - Page: « nous vous demanderons peut-être un court témoignage, sans obligation » / "we may ask for a short testimonial". The terms
    also let us quote people **without their name** without asking, and say we look at which steps the business
    finished and when. The page mentions neither.
  - The page leaves out the strongest reassurances in the terms: 4 weeks counted from the first call, no card and
    no automatic charge, and the 3 choices at the end (subscribe, free plan, leave).
  - The rest matches (4 weeks, every paid feature, help at the first call, 2 calls of 20 minutes, 3 questions a week,
    "Report a problem", not legal advice).

### QA2-011: The pricing, billing and employees pages still say signatures are by email only
- **Status:** Fixed in 5645bc6. Pricing, billing, the comparison row, the employees page and the user guide now say: a link sent by email or text message, a QR code, or paper.
- **Severity:** Minor
- **Province / language / width:** both / both / all
- **Actual:** pricing and billing: « Signatures du personnel au moyen d'un lien envoyé par courriel » / "Employee
  signatures by email link". The comparison row reads « Oui : au moyen d'un lien envoyé par courriel ». Employees page: « Elles signent vos politiques
  au moyen d'un lien envoyé par courriel ». Text message, QR code and paper now work for staff with no email (the
  restaurant and seasonal staff the pilot targets). The pages undersell this, and they seem to exclude people without email.

### QA2-012: The welcome email asks for steps already done, in the same minute as the first weekly reminder
- **Status:** Fixed in 5645bc6. The welcome email lists only the steps left (or says the business is set up). The weekly reminder is not sent on the day the business was set up; the first one comes from day 2.
- **Severity:** Minor
- **Province / language / width:** both / both / email
- **Actual:** the reminder worker sends the welcome email, not the sign-up. Here it came 15 minutes after the owner had adopted a policy,
  added staff and sent links. It still listed all 3 steps to do (`TrialEmailText`, "welcome": every step, done or
  not). Outside 8 am to 6 pm Toronto time it waits for the next morning. It arrived in the same minute as the first weekly
  reminder ("ce qui demande votre attention"), so a new owner gets 2 or 3 emails at once on day one.
- **Expected:** list only the steps left (as the day 7 email does). Send the first weekly reminder from day 2 or later.

### QA2-013: The Ontario site names a Québec requirement on the incident register page
- **Status:** Fixed in 5645bc6. On Ontario the intro says only that it is good practice. Product decision: no Ontario legal reason is given (it would need an official source; noted in docs/legal-review.md).
- **Severity:** Minor (rule: each province's content stays on its own site)
- **Province / language / width:** Ontario / both / all (`/{lang}/app/incidents`)
- **Actual:** "It is good practice, and it is required of businesses in Québec." / « … c'est obligatoire pour les
  entreprises du Québec. » An Ontario owner reads about another province's law and may think it applies to them.
- **Expected:** on Ontario, the good-practice line only (or the Ontario reason).

### QA2-014: Straight and curly apostrophes mixed on the same French page
- **Status:** Fixed in 5645bc6. Every curly apostrophe in the interface texts (both resource files) and the complaint forms is now the straight one used by the guides and policies; a test keeps it so.
- **Severity:** Polish
- **Province / language / width:** both / French / all
- **Actual:** sign-in: « M'envoyer un code » next to « Rien d’autre de ce compte… ». Footer: « Conditions
  d'utilisation » next to « organismes d’aide ». Employee page: « Trousse d’accueil » next to « Pas d'adresse courriel ».
  Billing: « À l’année » next to « l'information ». Choose one (the guides and the policies mostly use ').

### QA2-015: The pilot form's staff sizes differ from the app's
- **Status:** Not changed (product decision). The pilot form asks about the pilot's eligibility (5 to 49 people) and its bands follow it; the set-up and quiz bands follow the legal thresholds (5, 20, 25, 50). Both are accurate for what they ask, and a 5-person business can answer both truthfully. Revisit if the pilot form ever pre-fills the set-up.
- **Severity:** Polish
- **Actual:** pilot form: 1 à 4, 5 à 19, 20 à 49, 50 ou plus. Set-up and quiz: 1 à 5, 6 à 9, 10 à 19, 20 à 24, 25 à 49,
  50 à 99. The eligibility says 5 to 49, but a 5-person business is "1 à 5" in the app.

### QA2-016: The policy title differs between the signing email and the document
- **Status:** Fixed in 5645bc6. The Québec harassment template's title is now the document's own heading: « Politique de prévention et de prise en charge des situations de harcèlement psychologique » / "Psychological harassment prevention and complaint processing policy" (the seed updates existing databases). The other Québec titles already matched. The video scripts that show this title were updated.
- **Severity:** Polish
- **Province / language / width:** Québec / both / email
- **Actual:** FR subject « À lire et signer : Politique de prévention et de prise en charge du harcèlement
  psychologique », document « …de prise en charge **des situations** de harcèlement psychologique ». EN subject
  "Psychological and sexual harassment prevention policy", document "Psychological Harassment Prevention and Complaint
  Processing Policy". An employee who searches the email for the document title will not find it.

### QA2-017: The employee page's policy links land on a closed "Autres façons de signer"
- **Status:** Fixed in 5645bc6. A link to #employee-N opens that person's « Autres façons de signer » (page.js, at load and on an anchor change).
- **Severity:** Polish
- **Province / language / width:** both / both / all
- **Steps:** on a no-email employee's page, follow « ouvrez chaque politique ci-dessous… ».
- **Actual:** the page scrolls to `#employee-125`, but the section stays closed. The owner has to find it and open it.
- **Expected:** open the section named in the link.

### QA2-018: Language names differ between two forms
- **Status:** Fixed in 5645bc6. The paper form uses the same names as the employee form (« Anglais / Français », "English / French").
- **Severity:** Polish
- **Actual:** paper signature, « Langue du texte lu »: "English / Français". The employee form: « Anglais / Français ». Use the
  same words on a French page.

### QA2-019: Microsoft sign-in opens in the browser's language, not the site's
- **Status:** Fixed in 5645bc6. The request to Microsoft carries ui_locales (fr-CA or en-CA, the page's language); Google gets ui_locales and hl. Not tried against the real providers (no test accounts).
- **Severity:** Polish
- **Province / language / width:** both / French / all
- **Actual:** the request to login.microsoftonline.com carries no `ui_locales` (and no `hl` for Google). On a French page
  with an English browser, Microsoft's page shows in English. The buttons and the line « Google ou Microsoft nous
  confirme seulement votre adresse courriel » are correct. The redirect address is the right site
  (quebec.dev.localhost or localhost), and `prompt=select_account` is set.

### QA2-020: Pricing: two plans with identical lists, and "la" after "toutes les politiques"
- **Status:** Fixed in 5645bc6. Plus says "The same features as Essentials, for a larger team." (pricing and billing pages); FR « vous les remplissez, les adoptez et les imprimez, et vous recevez leurs nouvelles versions ».
- **Severity:** Polish
- **Province / language / width:** both / both / all
- **Actual:** Essentiel and Plus show the same 5 lines, and only the size line differs. A sentence such as "Same features; for
  larger teams" would help. FR: « Achetez une politique une seule fois pour 49 $, ou toutes les politiques pour 99 $ :
  vous **la** remplissez, l'adoptez et l'imprimez » (EN "you fill **it** in"). After "toutes les politiques" it should
  read « vous les remplissez » or name one policy only.

### QA2-021: "(0)" after "each policy not signed yet" when no policy is adopted
- **Status:** Fixed in 5645bc6. With no policy to sign: « … Aucune politique à signer pour l'instant : adoptez-en une d'abord. » / "No policy to sign yet: adopt one first."
- **Severity:** Polish
- **Province / language / width:** both / both / all (`/{lang}/app/employee/{id}`, "Trousse d'accueil")
- **Actual:** « …un lien pour signer chaque politique qu'elle n'a pas encore signée (0). » / "(0)" in English, before any
  policy is adopted. Better: "No policy to sign yet: adopt one first."

## Security

I tried uploading a file that is not an image as the "signed sheet", opening another business's employee, sign-off
sheet and sheet file, and asking for another business's signing link. Everything was refused. I found no weakness, so
I wrote nothing to docs/private/.

## What works well

- **Paper signatures:** the link and QR code show for one person. "Copier" puts the exact link on the clipboard and
  says so to screen readers (`aria-live`). Showing a link again makes a new link, and the earlier one, already sent by
  text, still works. An email link stays valid after a link is shown for the same person. A paper signature with a photo of the sheet is
  stored, and its "Feuille signée" link opens the file. It is never shown as an electronic signature, and it can be
  removed if entered by mistake. The sign-off sheet lists only the people who have not signed, plus blank lines, and
  prints cleanly. The one-person sheet (`?employee=`) works.
- **Policy update:** one email for the business, in French from the Québec address, in terracotta. It says what changed, why, and who must sign
  again. The update page shows only the changed passage with the owner's answers. After adoption, old links say
  "replaced by a newer version".
- **Employee signing** at 360 px: no sideways scrolling, the right language, clear hints for wrong answers, and a clean
  "Merci" page.
- **New-hire rule:** existing staff (start date more than 30 days before being added, including the .xlsx import of a
  2019 employee) are not new hires. 29 and 30 days count as new hires, 31 does not, and a future start counts. Québec and Ontario steps are each
  their own.
- **Excel import:** French headers (« Prénom », « Nom », « Courriel », « Poste », « Date d'embauche », « Langue »), date
  cells, "Français", "F" and "English", a row with no email, and a repeated email are all handled. Nothing is saved
  before "Confirmer".
- **Guides and quiz:** every guide leads to the quiz. On Québec guides the video makes no YouTube request until it is
  clicked, then plays from youtube-nocookie.com. The quiz answers carry into the set-up. The Québec newsletter box
  now names Québec.
- **Typography scan** of every public page and guide on both sites and in both languages: no "(s)", no plain space before
  : ; ? ! », and no Ontario content on the Québec site except a fair comparison ("no severance pay like Ontario's").
  The only hits were the known placeholders "[à compléter…]" and "Development only: set Newsletter:MailingAddress"
  (go-live checklist).
- **Layout:** no page wider than the screen on any app or public page at 360, 390 or 1440 px, for both businesses in both
  languages. No 5xx errors and no console errors.
