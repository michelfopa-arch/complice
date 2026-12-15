# QA timed scenarios: 2026-12-15

QA tester. I played a busy small-business owner with no time, in a real browser (Playwright with Chrome), on the
Québec site in French and the Ontario site in English, on a phone (390 x 844, touch) and a desktop (1280 x 800).
Two timed scenarios: **A. First proof of compliance** and **B. The inspector is here**.

- **Build tested:** `3baad4f` (main), built to `%TEMP%\complice-qa-build`.
- **Database:** `Complice_Dev5` (`db-publish.ps1 -Database Complice_Dev5`). All test data is deleted again.
- **App:** https://localhost:7315 (Ontario) and https://quebec.dev.localhost:7315 (Québec), Development, File email
  provider writing to a private scratch folder. The app on port 7180 was not touched.
- **Screenshots:** docs/qa/shots-2026-12-15/ (test data only).
- **Not tested:** real email delivery, Google or Microsoft sign-in, payment.

## How the numbers were measured

Every tap, field typed, page load and needed scroll was counted by the script that drove the browser. I took the
shortest path that a first-time owner would see on screen: the dashboard checklist, then the buttons on each page.
I added no extra steps. When the app blocked a step, the run made the same mistake and recovery an owner would make.
Machine time is how long the app took to answer, which is very short. **Hands-on time** is an estimate for a person.
It counts 3 s per tap, 4 s per field plus 0.35 s per character typed, 3 s per scroll to reach a button (A) or 2 s
per screen scrolled (B), and 5 s to take in each new page. Reading the policy text is not counted, because a busy
owner skims it. Time lost to the hesitations listed below is not in the estimate. I give my own judgement of it
separately.

## Summary

### A. First proof of compliance (sign-up page to the first policy adopted and sent to 3 employees)

| Province / device | Taps | Fields typed | Page loads | Scrolls to reach a button | Machine time | Hands-on estimate |
|---|---|---|---|---|---|---|
| Québec FR, phone | 26 | 15 (243 characters) | 17 | 5 | 19 s | 5.4 min |
| Québec FR, desktop | 26 | 15 (253 characters) | 17 | 3 | 15 s | 5.3 min |
| Ontario EN, phone | 27 | 15 (219 characters) | 17 | 5 | 27 s | 5.3 min |
| Ontario EN, desktop | 27 | 15 (229 characters) | 17 | 3 | 28 s | 5.3 min |

All 4 runs succeeded: the policy was adopted, "Envoyé à 3 personnes." / "Sent to 3 people." was shown, and 3 signing
emails arrived. The page loads include switching to the mailbox for the 6-digit code. Of the 26 or 27 taps, **7 were
wasted in every run**: 2 "Add" taps that did nothing, 2 taps to switch the person back to "already working here"
(QT-01), and 3 "← Employees" taps to get back to the add form (QT-04). Without them the path is 19 or 20 taps. With the
hesitations below, I expect about **6 to 7 minutes** for a real owner. The flow is short enough. The friction is in
adding the staff.

The path: sign-in page → code page → mailbox → set-up (business name + 6 questions in Québec, 7 in Ontario) → dashboard →
"Choose a policy" → policy list → form (6 fields: 3 names, 3 job titles) → adopted policy → "Add employees" link
(at the bottom) → add person (×3, each lands on the person's edit page, then back) → "Send all unsigned policies…" →
"Send to the people checked".

### B. The inspector is here (5 employees, 3 adopted policies, 3 signed by email link, 1 on paper, 1 not signed)

Before the timed runs, the employees signed from the real links in the file email folder, on a phone. That took 1, 3
and 3 policies in turn, with the quiz. One person's harassment-policy signature was recorded on paper. Each question
starts from the dashboard.

| Question | Province / device | Taps | Pages | Screens scrolled | Hands-on estimate | Clear enough for an inspector? |
|---|---|---|---|---|---|---|
| 1. Named employee signed the harassment policy, and when | QC phone | 2 | 2 | 6 | 33 s | Yes, once found: "Léa Côté · Signature reçue le 15 décembre 2026 · Questionnaire réussi". The date only, no time or method on screen. |
| | QC desktop | 2 | 2 | 3 | 27 s | Same |
| | ON phone | 2 | 2 | 3 | 27 s | Same ("Signed on December 15, 2026 · Quiz answered") |
| | ON desktop | 2 | 2 | 2 | 25 s | Same |
| 1 (first guess: Employees → the person) | all 4 | 3 | 2 | 0 | 24 s, then a dead end | **No**: the person's page shows no signatures at all (QT-02) |
| 2. Who has not signed yet | QC phone / desktop | 5 | 2 | 1 / 0 | 32 s / 30 s | Partly: the list is right (3 people, with their policies), but it looks like a send form and is reached only through a "Send…" button (QT-03) |
| | ON phone / desktop | 5 | 2 | 1 / 0 | 32 s / 30 s | Same |
| 3. The full binder | all 4 | 1 | 1 (PDF) | 0 or 1 | 13 to 15 s | **Yes**: "Open the PDF" on the dashboard. The PDF (QC 10 pages, ON 8) is ready in under 1 s. It has the obligations, posters, training and each policy with a signatures table: time, quiz, "through the link emailed to q…@example.com", "On paper … recorded on …", and "Not signed". |

The binder is the strongest answer to all three questions. On screen, question 1 is answered but buried, and
question 2 is hard to find.

## Problems by severity

| Severity | Count | Issues |
|---|---|---|
| Blocker | 0 | |
| High | 3 | QT-01, QT-02, QT-03 |
| Medium | 4 | QT-04 to QT-07 |
| Low | 8 | QT-08 to QT-15 |

### High

#### QT-01: From the 2nd person on, "Add" does nothing because the form switches to "a new hire" and needs a first day
- **Where:** `/{lang}/app/employees`, both provinces, both languages, phone and desktop. It happened to persons 2 and
  3 in all 4 runs of scenario A.
- **What happens:** for the first person the form is set to "Already working here" / « Travaille déjà ici ». From the
  second person on it is set to "A new hire" / « Vient d'être embauchée » (Employees.cshtml.cs:
  `Hire = Employees.Count == 0 ? "existing" : "new"`), and then "First day of work" is required. An owner entering
  their current team types the name and email and taps "Add". Nothing happens except a small browser bubble on the
  date (« Veuillez renseigner ce champ. »). On a phone the bubble is easy to miss.
- **Expected:** on the first day, every person entered is someone already working there. The form should stay on
  the choice the owner made last time, or ask without blocking.
- **Screenshot:** shots-2026-12-15/01-add-person-blocked-by-date-phone.png
- **Suggested fix:** keep "Already working here" as the default until the owner picks "A new hire" (or keep the last
  choice), and show an inline message by the date field instead of relying on the browser bubble.

#### QT-02: The person's page shows nothing about what they signed
- **Where:** Employees → a person → "Edit" (`/{lang}/app/employee/{id}`), both provinces, phone and desktop.
- **What happens:** asked "show me that Léa Côté signed the harassment policy", the owner's first guess is to open Léa.
  The employees list says "Politiques signées : 3 sur 3", but that text is not a link. Her page is only "Modifier la
  fiche" / "Edit employee": name, email, job, language, first day and training. It does not list a policy, a signature
  or a date. The owner must go back and look under Policies, at the bottom of the policy text.
- **Expected:** a person's page lists each policy with its status: signed on (date, time, by link or on paper), or
  not signed yet.
- **Screenshot:** shots-2026-12-15/02-person-page-no-signatures-phone.png
- **Suggested fix:** add a "Signatures" section to the person's page, and link "3 of 3 policies signed" in the staff
  list to it.

#### QT-03: "Who has not signed yet" is only reachable through a "Send…" button
- **Where:** dashboard → card "Signatures du personnel 8 / 15" / "Employee signatures", whose link reads "Politiques" /
  "Policies" → the policy list → button "Envoyer toutes les politiques non signées à votre personnel (3 personnes)" /
  "Send all unsigned policies to your staff (3 people)" → `/{lang}/app/signatures`. Both provinces and devices.
- **What happens:** the dashboard card has no "who still has to sign" link, and the menu has no "Signatures" entry.
  The list that answers the question sits behind a button that says it **sends** emails. In front of an inspector,
  an owner will not tap a button that says "Send". Once there, the page is a send form. It has check boxes, "link
  emailed on …: not checked, so it is not sent twice" for each person, and a "Send to the people checked" button. The
  policy names are folded under "Policies to sign", one extra tap per person.
- **Expected:** one tap from the dashboard to a plain "Who still has to sign" list (person → policies missing),
  readable as is on the screen.
- **Screenshots:** shots-2026-12-15/03-dashboard-signatures-card-desktop.png,
  shots-2026-12-15/04-who-has-not-signed-desktop.png
- **Suggested fix:** link the dashboard signatures card to `/app/signatures` with "See who still has to sign". Add a
  "Signatures" menu entry. On that page, show the missing policies open and put the sending controls below the list.

### Medium

#### QT-04: Each person added lands on their edit page, with no confirmation, then needs a tap back
- **Where:** `/{lang}/app/employees` → "Add" → `/{lang}/app/employee/{id}?added=True`, both provinces and devices.
- **What happens:** after "Add" the owner is taken to "Modifier la fiche" / "Edit employee" for that person. The page
  says nothing like "Léa Côté added". For someone added as "already working here" without a first day, it shows a
  "Nouvelle embauche" / "New employee" box ("Add a first day of work below…"). That contradicts the choice just made. To
  add the next person the owner taps "← Employees". For 3 people that is 3 extra taps and 3 extra pages.
- **Expected:** stay on the Employees page, with "Léa Côté added" and an empty form for the next person.
- **Screenshot:** shots-2026-12-15/06-after-adding-existing-staff-phone.png
- **Suggested fix:** for "already working here", go back to the employees list with a success message. Only open the
  person's page for a new hire, where the new-hire steps matter. Hide the "New employee" box when the person was added as
  existing staff.

#### QT-05: After adopting, the next step is at the bottom of a 6 to 7 screen page
- **Where:** `/{lang}/app/policydocument/{code}` right after "Adopt this policy", both provinces. On the phone it is
  about 7 screens in Québec (6,042 px) and about 3 in Ontario.
- **What happens:** the success message says "Policy adopted… make sure your workers know where to find it". The two
  buttons at the top are "Update or adopt again" and "Print or save as PDF", and the second is the primary button.
  The link that moves the owner forward ("Add employees", then "Send a signing link…") comes after the whole policy
  text. A busy owner may print instead, or go back to the dashboard.
- **Expected:** the success message shows the next step: "Next: add your staff" or "Send it to your staff for
  signature (N)".
- **Screenshot:** shots-2026-12-15/05-after-adopting-phone.png
- **Suggested fix:** put the next-step button in the success message. Make it the primary button and make "Print" a
  secondary one.

#### QT-06: The signature proof is at the bottom of the full policy text, and shows the date only
- **Where:** Policies → "View the adopted policy" → the "Employee signatures" section, both provinces. It takes 6
  screens on a Québec phone, 3 on an Ontario phone and 2 or 3 on a desktop.
- **What happens:** the answer is clear once found ("Signature reçue le 15 décembre 2026 · Questionnaire réussi"). But
  the owner scrolls past the whole policy to reach it. The screen shows no time and no method (link or paper). The
  binder PDF shows both ("15 décembre 2026, 08:44 · questionnaire réussi · au moyen du lien envoyé par courriel
  à q…@example.com").
- **Expected:** the same proof on screen as in the binder, reachable without scrolling through the policy.
- **Screenshot:** shots-2026-12-15/07-policy-signatures-list-phone.png
- **Suggested fix:** put a "Signatures: 4 of 5 (see list)" link at the top of the adopted policy, and show the time
  and method in each person's row as the binder does.

#### QT-07: The "who still has to sign" list is mixed with sending details
- **Where:** `/{lang}/app/signatures`, both provinces and devices.
- **What happens:** each person shows "lien envoyé par courriel le 15 décembre 2026 : case non cochée pour éviter un
  envoi en double" / "link emailed on December 15, 2026: not checked, so it is not sent twice". Also, after "Send to
  the people checked" in scenario A, all 3 people stay listed with empty boxes. The owner cannot easily tell whether
  the send worked, apart from the small "Envoyé à 3 personnes." message.
- **Expected:** a short status per person ("Link sent Dec 15, not signed yet") and the policies missing.
- **Screenshot:** shots-2026-12-15/04-who-has-not-signed-desktop.png
- **Suggested fix:** shorten the per-person line to "Link sent on {date}". Explain the 24-hour rule once, next to the
  Send button.

### Low

#### QT-08: "Try Complice free for 14 days" opens a page titled "Sign in to Complice"
- **Where:** home page hero button → `/{lang}/account/signin`, both provinces.
- **What happens:** a first-time visitor who wants a trial lands on « Connexion à Complice » / "Sign in to Complice".
  They may think they need an existing account. The page does say "No password needed".
- **Screenshot:** shots-2026-12-15/08-trial-lands-on-sign-in-phone.png
- **Suggested fix:** title the page "Start your free trial or sign in" (or a separate heading when coming from the
  trial button).

#### QT-09: On a 1280 px desktop the navigation is hidden behind "Menu", and the menu has no Binder or Signatures
- **Where:** every app page at 1280 x 800.
- **What happens:** desktop shows the same "Menu" button as the phone. The menu lists Tableau de bord, Politiques,
  Personnel, Formation, Affiches, Calendrier, Équipe, Abonnement, Mon compte (the same in English). It has neither the inspection binder nor signatures, the two
  things an inspector asks for.
- **Screenshot:** shots-2026-12-15/09-menu-desktop.png
- **Suggested fix:** show the menu inline from about 1200 px, and add "Inspection binder" and "Signatures" entries.

#### QT-10: The dashboard's "8 / 15" signatures count is unclear to a non-lawyer
- **Where:** dashboard card "Signatures du personnel" / "Employee signatures".
- **What happens:** 15 is 5 people × 3 policies. An owner reads "8 of 15 people?" The link under it says "Policies".
- **Suggested fix:** "8 of 15 signatures · 3 people still to sign", with a link to the list (see QT-03).

#### QT-11: "Read our terms before you buy" on the policies page during the free trial
- **Where:** `/{lang}/app/policies`, both provinces.
- **What happens:** during a no-card trial, the policy list says « Lisez nos conditions avant d'acheter » / "Read our
  terms before you buy". There is nothing to buy on that page, and a hurried owner stops to wonder whether
  adopting costs money.
- **Suggested fix:** keep the disclaimer ("information and tools, not legal advice") and move the "before you buy"
  sentence to the billing page.

#### QT-12: The same 2-line hint is repeated under every job-title field
- **Where:** policy forms, for example the harassment policy (3 times on one form).
- **What happens:** "Required in at least one language. Writing it in English and in French lets each version read
  well." appears under each title field. On a phone the hints are longer than the fields.
- **Suggested fix:** say it once above the form. Keep "+ Add the French wording" under each field.

#### QT-13: The URL ends with `#form-errors` after a successful adoption
- **Where:** `/{lang}/app/policydocument/{code}#form-errors` right after "Adopt this policy", both provinces.
- **What happens:** nothing visible breaks, but a bookmarked or shared URL carries an error anchor.
- **Suggested fix:** redirect without the fragment on success.

#### QT-14: The obligation history shows the sign-in email and an ISO date
- **Where:** `/{lang}/app/obligation/{code}` → History: « Par qa15-b-qc@example.com le 2026-12-15 08:44 ».
- **What happens:** everywhere else dates are written out ("15 décembre 2026") and people are named. An inspector
  shown this page sees an email address and a technical date.
- **Suggested fix:** use the long date format and the account's name when it has one, as the paper-signature line
  does (QA2-003).

#### QT-15: The paper signature date cannot be earlier than the policy's adoption date, and nothing says why
- **Where:** policy page → "Other ways to sign" → "Date signed" (`min` and `max` are both today for a policy adopted
  today).
- **What happens:** an owner recording a sheet signed a few days ago, for a policy adopted in Complice today, picks
  that date and the browser refuses it without explanation. The rule makes sense (nobody can sign a version before it
  was adopted). It is just not stated.
- **Suggested fix:** a hint under the field: "From {adoption date} (the day this version was adopted) to today."

## What worked well

- The dashboard's "Get set up in 4 steps" checklist is clear, and the order (policy → staff → send) matches the job.
- Key people are remembered: in Ontario the 2nd and 3rd policies were completely pre-filled (5 of 5 and 2 of 2
  fields). In Québec the names were pre-filled on the next forms, and only the plan's own fields were left to type.
- Signing from the real email links on a phone, in French and in English: "Politique 1 sur 3", the quiz, "Signer et
  continuer", the summary with times. A person who stopped after 1 of 3 is shown correctly everywhere (2 left).
- The binder PDF is the best proof: it is 1 tap from the dashboard, ready in under a second, and complete.
