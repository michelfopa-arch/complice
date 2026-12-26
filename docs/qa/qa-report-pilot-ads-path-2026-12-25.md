# QA: the January Google Ads path (Québec, French): ad → /fr/pilot?src=gads-jan → application → what happens next

Tester: QA tester, 2026-12-25. Code: main at `fa33bfa` (it includes the undeployed `?src=` label #122, the privacy update and
the Ontario job posting guide fixes). Own environment: database `Complice_Dev12`, app on http://localhost:5412 (Québec site at
`quebec.dev.localhost:5412`), Development settings, file mail folder in a temp folder, test operator `qa-admin@example.test`.
Browsers: Chrome via Playwright, iPhone 13 (390×844, fr-CA) and desktop (1366×900, en-CA). Screenshots:
[shots-pilot-ads-2026-12-25/](shots-pilot-ads-2026-12-25/). Ads read: `docs/marketing/ads/complice-pilot/ads.csv` (4 ad groups).

No blockers. 2 major, 7 minor, 5 polish.

## Major

### M1. On the phone the visitor sees no way to apply, and the form starts 3.7 screens down
- Steps: fresh phone visit to `/fr/pilot?src=gads-jan`.
- Expected: an ad landing page shows its call to action ("Proposer votre entreprise", which is also the ad's headline 15)
  in the first screen, or at least a button that jumps to `#apply`.
- Actual: the only controls in the first screen are the logo and "Menu". The form card begins at 2,460 px and its submit
  button at 3,340 px, in a 664 px high viewport (page 3,993 px). The visitor has to read the whole offer, the samples, the
  "we ask" and end-of-pilot sections, the selection and limits text before seeing any form. The desktop is the same: the form
  starts at 1,189 px in a 900 px window, no button above the fold.
- Screens: `01-phone-fr-landing-fold.png`, `02-phone-fr-landing-full.png`, `11-desktop-en-qc-pilot-fold.png`.
- Where: `src/Complice.Web/Pages/Pilot.cshtml` lines 17–18 (h1 and intro, no link to `#apply`). A button "Proposer votre
  entreprise" pointing to `#apply` under the intro, and possibly a "3 places" line next to it, would fix it without
  moving any of the agreed text.

### M2. An applicant who signs up while waiting gets "Essai gratuit : 14 jours restants", not the 4 weeks the ad promised
- Steps: apply (any src); the page says "Nous vous répondrons par courriel" and nothing else. As a curious owner would,
  tap Menu → Se connecter with the same address, accept the terms, set up the business (Québec, restaurant, Laval).
- Expected: the trial matches the ad ("Gratuit pendant 4 semaines") and the pilot page ("4 semaines, à compter de notre
  premier appel"), or the page says to wait for our email before creating an account.
- Actual: the dashboard and billing page say "Essai gratuit : 14 jours restants … jusqu'au 8 janvier 2027, sans carte".
  Nothing links the account to the application (the admin pilot list does not say whether the address already has an
  account), so the operator has to notice and extend the trial by hand (ops.TrialExtension exists). Someone who signs up on
  6 January and is called a week later has a trial ending before the pilot even starts, and sees a number that
  contradicts the ad they clicked.
- Screens: `07-phone-sent.png`, `30-phone-applicant-dashboard.png`, `31-phone-applicant-billing.png`.
- Where: `Pages/Pilot.cshtml` lines 71–73 (success box, `PilotSent` in SharedResource.fr.resx line 5555); trial length
  in the billing/trial code. Options for the Director: say in the success box "Ne créez pas encore de compte : nous vous
  écrivons d'abord", or let the operator extend the trial from the pilot list (matching by email).

## Minor

### m1. After sending: no email to the applicant, no time frame, no next step
- Steps: send a valid application.
- Actual: "Merci, votre demande est envoyée. Nous vous répondrons par courriel." No email copy is sent to the applicant
  (by design: `PilotData` summary "Nothing is emailed to the address typed in the form"), no date ("d'ici 2 jours
  ouvrables"), no link (the success card has no link at all). Our first email will arrive from an address they have never
  seen, possibly in spam, days after a click on an ad. The consent text already allows replying about the application.
- Expected (suggestion): say when we answer and from which address, and offer something to do meanwhile (the 3 sample PDFs
  or a free tool), without inviting sign-up (see M2).
- Screen: `07-phone-sent.png`. Where: `Pilot.cshtml` line 73, `PilotSent`.

### m2. Browser "Back" after sending shows the filled form again; resending creates duplicates
- Steps: send a valid application, press Back.
- Actual: the page comes back at `/fr/pilot?src=gads-jan` with every field still filled and the box ticked, and no sign it
  was sent. Pressing "Envoyer ma demande" again is accepted: the same address was saved 3 times (rows 3–5) with 3 notices to
  support, and only the 4th attempt is refused ("Vous avez déjà envoyé une demande aujourd'hui"). The double-click itself is
  fine (one row).
- Screens: `08-phone-back-after-submit.png`, `09-phone-resubmit-limited.png`, `14-admin-pilot-applications.png`
  (3 identical cards). Where: `ops.PilotApplication_Create` `@MaxPerAddressPerDay INT = 3`; a same-day duplicate could be
  answered with the success message without saving again.

### m3. The 6th send in one minute loses a valid application behind a "Trop de demandes" page
- Steps: correct mistakes several times (5 sends refused for a short text), then send the corrected form within the same minute.
- Actual: HTTP 429 page "Trop de demandes … Attendez une minute, puis réessayez." The form is gone from the screen; the person
  must think of pressing Back. The page's own offline notice ("Ce que vous avez saisi est toujours là") does not cover 429.
  Rare for real people (5 refusals first), but it is the most motivated visitor who hits it.
- Screen: `10-phone-rate-limited.png`. Where: `Program.cs` line 168–172 ("contact" policy, 5 POST/min/IP, counts refused sends too).

### m4. Two of the four ad groups promise things the landing page never mentions
- "QC - Prévention SST" headlines: Programme de prévention, Plan d'action en SST, Modèles à remplir, Formations à renouveler,
  Cahier de preuves. "QC - Logiciel RH PME": Trousse d'accueil, Signature sur cellulaire, Rappels avant l'échéance. The pilot
  page talks only about the harassment policy (the samples are harassment policy, signing certificate, binder). Nothing on the
  page about prevention programs, action plans, training reminders, onboarding kit or phone signing. campaign.md maps these
  words to the home page, but the ad sends people to /fr/pilot. Price/duration/no card/3 places/5–49/no HR/"pas un avis
  juridique" are all kept (checked each ad).
- Suggestion: one short "Ce que fait Complice" list on the pilot page (the home page lines, same words), or per-group final URLs.
- Where: `Pilot.cshtml` section "Vous recevez"; `ads.csv` rows 3 and 5.

### m5. A source label with an underscore or a space is silently dropped
- `?src=gads_jan`, `?src=gads%20jan`, a 41-char label → stored NULL, no warning anywhere. Correctly safe (see "what works"),
  but a typo in a future campaign URL (UTM habits use `_`) would lose the attribution with nothing in the logs.
- Where: `PilotData.CleanSource` (`src/Complice.Core/Support/PilotData.cs` line 73). Suggestion: map `_` to `-`, or log
  a warning when a non-empty src is dropped.

### m6. The support notice is hard to act on quickly
- No `Reply-To` header (the operator must copy the address); the band and sector are raw codes (`Employees: n5_19`,
  `Sector: food`); time not shown in the body. Content otherwise correct, HTML-encoded, Source line present (`Source:
  gads-jan`, `Source: none` when absent).
- Where: `Pages/Pilot.cshtml.cs` `Notice()` lines 90–107.

### m7. The admin list cannot count applications per source
- Each card shows a `src: gads-jan` badge (good), but the purpose stated in the table comment ("each paid or free channel
  is judged by the applications it brings") needs a count per source and a filter; with duplicates (m2) a manual count
  is wrong. No time of day either (only "December 25, 2026").
- Screen: `14-admin-pilot-applications.png`. Where: `Pages/Admin/Index.cshtml` lines 410–436.

## Polish

- p1. Headcount bands differ between the pilot form (1–4, 5–19, 20–49, 50+) and the business set-up (1–5, 6–9, 10–19, 20–24,
  25–49…). An owner of 5 people picks "5 à 19" on the pilot and "1 à 5" in set-up. `PilotData.EmployeeBands`.
- p2. The pilot page uses straight apostrophes ("l'installer", "d'un groupe") while the ads use ’ ("Aide à l’installation").
  For the Québec French editor to decide; same in `PilotSent`.
- p3. A text over 2,000 characters (only possible by bypassing the browser's `maxlength`) gets "… (au moins 10 caractères)":
  the message for too short. `TryCleanHope` returns false for both; `PilotHopeTooShort` (fr resx line 5564). Typing in a real
  browser stops at 2,000 / 200 characters, so people never see it.
- p4. Console on every page: "Error with Permissions-Policy header: Unrecognized feature: 'browsing-topics'" (Chrome warning;
  harmless). Also "Permissions policy violation: unload is not allowed" errors in the Playwright Chrome, not caused by any
  app script (no `unload` in the app's JS); not reproduced as an app issue.
- p5. The empty-form messages from the browser ("Please fill out this field.") were English in the test Chrome only because
  its UI language is English; a French phone shows French. Not a bug, noted so nobody files it.

## Source label (#122): checked in the database (`ops.PilotApplication`)

| Visit | Hidden field | Stored `Source` |
|---|---|---|
| `/fr/pilot?src=gads-jan` | gads-jan | gads-jan |
| `/fr/pilot` (none) | absent | NULL |
| `?src=facebook-groupe` (unknown, clean) | facebook-groupe | facebook-groupe (no allow-list, by design) |
| `?src=GADS-JAN` | gads-jan | gads-jan |
| `?src=` 41 × "a" | absent | NULL (dropped, not truncated) |
| `?src=<script>alert(1)</script>` | absent | NULL |
| hidden field changed to `<script>…` before sending | — | NULL |
| hidden field changed to 60 × "b" | — | NULL |
| `?src=gads%20jan` | absent | NULL |

The label is kept after a refused send (re-rendered hidden field still `gads-jan`). The raw value is reflected only in the
"English" language link, URL-encoded (`/en/pilot?src=%3Cscript%3E…`): no injection. The column also has a CHECK constraint.

## What works

- Page loads in under 1 s on the phone, no horizontal scroll, no failed request, every link on the page answers 200 (21
  links, the 3 Québec sample PDFs included); `lang="fr-CA"`, canonical `/fr/pilot` without the src.
- Every ad promise of price and terms is on the page in the same words: 4 weeks free, all paid features, help to install,
  no card, 5–49 people, no HR, 3 places, about 2 minutes; "pas des conseils juridiques" and "ne rend pas une entreprise
  conforme" are there; no "conforme/garanti" promise. No English on the French page, no French on the English one.
- Server-side errors are clear French, show at the top of the form card (the page returns to `#apply`), keep what was typed
  (consent box too) and keep the source label. Native `required`/`maxlength` stop empty and over-long input before sending.
- Double-click sends once. Reload of the success page does not resend (redirect after POST). The 4th same-day send is refused politely.
- HTML/script typed in business name, name and "hope" is shown as text on the admin page and encoded in the notice email.
  Blank-line runs in "hope" are collapsed. Accents stored and shown correctly.
- Admin page (EN and FR) shows each application with the `src:` badge; nothing shown when there is none.
- `/pilot?src=gads-jan` redirects to `/fr/pilot?src=gads-jan` on the Québec site whatever the browser language (Québec
  French first, `Cultures.ForVisitor`), and to the browser language on the Ontario site; the query string is kept.
- `/en/pilot?src=gads-jan` on desktop: full English, Québec content, label carried, sent message in English.
- Privacy policy (EN and FR, `Pages/Legal/_PrivacyEn.cshtml` / `_PrivacyFr.cshtml` line 39) describes the label exactly
  as it is stored: present only when the link has one, a channel name, nothing about the person, used only to count
  applications; 1-year retention matches the table comment.
- Applicant continuing on the phone: sign-in by code, the four-point terms page, Québec business set-up and landing
  straight on the harassment policy to fill ("Première étape : remplir et adopter cette politique") are clear and in
  natural French; the 4-step "Démarrer" checklist on the dashboard is a good guide. Only the trial length (M2) jars.

Environment note: my app instance (PID I started) is stopped; `Complice_Dev12` keeps the 14 test applications
(`qa-pilot-*`, `qa-src-*`, `qa-rate@`, `qa-admin@` and the business "Restaurant La Belle Assiette inc.").

## Status (Director, 2026-12-25)

- M1 fixed: "Proposer votre entreprise" button under the intro (ce15d98), with no card and 3 places in the intro.
- M2 fixed by wording: the message after sending says no account is needed before the first call, where the account is
  set up for the 4 free weeks (the operator extends the trial, playbook section 4, also when the person signed up alone).
- m1 fixed: the reply time (3 business days) is on the page and in the message after sending.
- m2 fixed: the same application sent again within a day is answered as sent, with no second row or notice.
- m4 fixed: the page now says what the ads sell (ce15d98).
- Kept as is: m3 (rate limit 5 a minute is for bots; rare), m5 (our own labels are clean: gads-jan), m6 (the notice has
  a mailto link; Reply-To would need a new email field), m7 (a handful of applications; count by eye), polish items.
