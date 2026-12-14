# Friction audit: where a new owner gives up (2026-12)

Sally (design), 2026-12-14. Goal: find where people would give up because things take too long, and propose cuts
ranked by their effect on finishing. Input for roadmap #87 ("Adopt a policy in a few minutes") and #35 (drawn
signature). The Director decides the order; Winston designs any data change.

## The short version

- **Activation is slow because the same answers are typed again and again, in two languages.** An Ontario owner
  adopting the five policies fills 36 boxes and types about 1,000 characters; about 30 of those boxes repeat a
  name or a job title already given. A Québec owner adopting the three required policies types about 2,100
  characters in 38 boxes (two languages), and if they also do the prevention program the list offers as "a
  good practice", 58 boxes and 3,800 characters: the five big answers of the action plan are asked a second time.
- **The employee signs once per policy.** Each policy is its own email, its own link, its own page, its own
  checkbox, typed name and quiz. In Ontario that is 5 emails, about 2,500 words and 13 quiz questions; after the
  first signature the page says "You can close this page", with nothing about the next four. That is where staff stop.
- **The owner sends once per policy too.** Five policy pages to open, each with the send button under the full
  policy text (on a phone in Québec it is 7 to 8 screens down).
- **Staff without email multiply the work by the number of policies:** one QR code per person per policy, one
  paper record per person per policy (about 20 actions for one person in Ontario).
- **Nothing is saved until "Adopt".** A Québec action plan is 20 minutes of writing on one page; a lost tab or an
  expired session loses it all.

Top cuts, in short (details in [Ranked cuts](#ranked-cuts)): ask the shared people once (a "key people" step with
bilingual positions), one box per language by default with the other folded, sign every pending policy from one
link, send everything in one click, sector starter lists for the long Québec answers, drafts that save
themselves, a next-step path after adoption, and the drawn signature later, optional, and for the owner first.

## How this was measured

- The app was built from main (e9850f1 plus the #87 roadmap line) to a temp folder and run on port 5277 against
  its own database `Complice_Dev2` (the owner's app on 7180 was not touched). Emails went to a file folder.
- A Playwright script played a new owner and a French-speaking employee, four times: Ontario English on desktop
  (1366 px), Ontario French on a phone (390 px), Québec French on a phone, Québec English on desktop. Business:
  a café with 10 to 19 people, no union, no AI in hiring, no vehicles. The script counted on every page: words to
  read, text boxes, radio groups, boxes already filled, buttons, and the page length in screens.
- Answers were realistic for a small café: the owner's name and title, a second person for complaints, three to
  five lines for each long answer (risks, measures), in both languages when both boxes are shown.
- **Minutes are estimates**, from the counts and these rates: reading 200 words a minute (an owner skims hints,
  reads the policy once); typing 3 characters a second on a desktop and 1.5 on a phone; 10 s to decide a short
  answer, 60 s to compose a long answer in one language; 3 s per click or choice; 45 s to fetch an emailed code on
  a desktop, 60 s on a phone (switching apps). A real session with 3 to 5 owners would calibrate them; the counts
  themselves are exact.

## The journeys

### J1. First visit, quiz, sign-up, business setup, dashboard

| Step | Ontario EN desktop | Québec FR phone |
|---|---|---|
| Home | 96 words, 1 screen | 103 words, 1.5 screens |
| Quiz "Which rules apply" | 7 questions, 311 words, 2.3 screens | 6 questions, 360 words, 3.2 screens |
| Result, then "Start" | 820 words; the call to start is at the bottom of 4.3 screens | 924 words, the call is 6.4 screens down |
| Sign in: email, then the 6-digit code from the email | 2 pages, 2 fields, one trip to the inbox | same, switching apps on the phone |
| Business setup | name + 7 questions, **already answered from the quiz** (good) + "How did you hear" | name + 6 questions prefilled, 3.9 screens |
| Dashboard | checklist "1 of 4 done" | same, 6 screens |
| **Total** | 7 pages, 6 clicks, 3 typed fields, **about 5 min** | **about 7 min** |

Where people stop:
1. **The result page buries the next step.** On a phone the "Start" button is 6 to 7 screens below the list of
   rules. Many visitors read three rules and leave. Put a short "You have N rules; start your free trial" bar at
   the top of the result, sticky on phones.
2. **The email code on a phone.** Switching to the mail app and back is the classic drop. "Continue with Google
   or Microsoft" (#75) helps; also make sure the code field has `autocomplete="one-time-code"` and
   `inputmode="numeric"` so the phone offers the code from the email or SMS bar.
3. Without the quiz (from "Start a free trial"), setup asks the 7 questions cold: about 2.5 min. Acceptable;
   the "Why we ask" lines help.

### J2. Adopt the first policy, then the rest

The first policy a typical owner opens (the checklist says "start with a required policy"):

| Policy | Fields | Boxes (bilingual) | Big boxes | Prefilled | Typed | Page (phone) | Estimate desktop / phone |
|---|---|---|---|---|---|---|---|
| ON Health and safety | 2 | 3 (2) | 0 | 0 | 40 chars | 2.9 screens | 2 / 3 min |
| ON Workplace violence | 5 | 7 (4) | 0 | 1 (911) | 80 | 4.5 | 4 / 6 min |
| ON Workplace harassment | 6 | 9 (6) | 0 | 0 | 146 | 5.0 | 5 / 7 min |
| ON Disconnecting from work (25+ only) | 4 | 6 (4) | 0 | 0 | 80 | 4.1 | 3 / 5 min |
| ON Electronic monitoring (25+ only) | 7 | 12 (10) | 6 | 0 | 674 | 4.9 | 11 / 18 min |
| QC Harassment | 6 | 9 (6) | 0 | 0 | 146 | 8.4 | 7 / 10 min |
| QC Action plan (fewer than 20) | 8 | 14 (12) | 10 | 0 | 1,044 | 6.3 | 20 / 30 min |
| QC Prevention program (20 or more; listed as "good practice" below 20) | 11 | 20 (18) | 17 | 0 | 1,714 | 8.3 | 30 / 45 min |
| QC Privacy (Law 25) | 9 | 15 (12) | 8 | 0 | 893 | 7.8 | 16 / 25 min |

Per policy the path is: policies list, policy form, (Preview, a full reload), Adopt, the adopted page, back to
the list: 3 to 4 page loads and about 4 clicks, plus the typing.

**All that apply:** Ontario (10 to 19 people, three required) about 12 min on a desktop, 25 if the owner does all
five as listed. Québec (three required) **about 45 min on a desktop, 65 or more on a phone**; with the program
as well, over an hour.

What is asked more than once (the measured repeats):

| Answer | Ontario: asked in | Québec: asked in |
|---|---|---|
| Who signs or adopts (name) | all 5 policies | all 3 or 4 |
| Their job title, **in English and in French** | 5 × 2 = 10 boxes | 4 × 2 = 8 boxes |
| Who receives reports or complaints (name + title EN + FR) | violence, harassment | harassment |
| Second person (name + title EN + FR) | harassment | harassment |
| Who answers questions (name + title EN + FR) | disconnect, monitoring (usually the same person as above) | privacy officer (often the same person) |
| Risks, measures, controls, equipment, training (each EN + FR) | none | action plan **and** program: 10 big boxes asked again |
| Policy date | every policy (prefilled with today) | every policy |

Where people stop:
1. **The second language box.** Every job title and long answer shows an FR and an EN box of the same size, the
   page's language first. The hint says one is enough, but two empty boxes read as "do it twice". On the Québec
   action plan that is 12 bilingual boxes, 10 of them big.
2. **Writing the long Québec answers from nothing.** Risks, measures, controls, equipment, training: a café owner
   does not know what to write, and stops at the first big box. The setup already knows the sector.
3. **Typing the same name and title for the fifth time.** Not a stop on its own, but it makes "adopt all the
   others" feel like a chore, so owners stop after the first policy and the checklist stays at "2 of 4".
4. **The Québec list offers both the action plan and the program** (the program as "a good practice" under 20
   people). An owner who wants to be safe does both: 25 more minutes, half of it repeating the plan.
5. **No save.** A long form is lost if the phone locks, the tab is closed or the session ends.
6. **Preview reloads the page.** On a phone the preview is below the form (4 to 8 screens down), so after
   "Preview" the owner must scroll to find it, then scroll back up.

### J3. Add staff, by hand and by import, then send for signature

| Step | Count | Estimate |
|---|---|---|
| Add one person by hand | 5 fields (name, email, job title, language, start date). The start date is **prefilled with today**, so someone who has worked there for years becomes a "new hire" with a 30-day poster deadline unless the owner changes it | 45 s desktop, 75 s phone |
| After "Add" | the app leaves the list for that person's page (new-hire pack), so adding ten people is ten round trips | +15 s each |
| 10 people by hand | 50 fields, 20 page loads | **10 min desktop, 15 min phone** |
| Import | template link, file picker, preview, confirm: 3 pages, 3 clicks (good). The spreadsheet is filled outside the app, and a phone owner has no file | 2 min in the app + the spreadsheet |
| Send for signature | **one policy at a time**: open each policy, scroll under the full text, click. Ontario 5 pages, Québec 3 to 4; on a Québec phone the button is 7 to 8 screens down | 2.5 min desktop, 5 min phone |

Where people stop:
1. **Sending policy by policy.** The checklist step "Send a policy to sign" is ticked after the first; the four
   others are easy to forget, and the weekly email then lists them.
2. **The start date.** Owners either fix it ten times or get new-hire tasks that are not real.
3. On a phone, import is not possible; there is no "type or paste a list" way.

### J4. The employee signs from the link, on a phone

| | Ontario (5 policies) | Québec (3 required) |
|---|---|---|
| Emails received | 5 | 3 (4 with the program) |
| Words to read | 349 to 626 a policy, 2,497 in all | 1,125 (harassment) + 410 to 625, about 2,050 |
| Quiz questions | 13 (2 or 3 a policy) | 4 (harassment only) |
| Per policy: open, read, quiz, tick "I have read", type the name, Sign | 3.2 to 4.5 screens | 3.5 to 7.8 screens |
| Estimate | about 3 min a policy, **16 min in 5 sittings** | harassment 6 min, about 12 min in all |

Where people stop:
1. **After the first signature.** The thank-you page ends with "You can close this page". The other links are
   in other emails, mixed with work mail. This is the main reason a policy stays at "1 of 4 signed".
2. **The checkbox and the typed name are two separate gates** with two separate error messages; a person who
   types the name but misses the box gets an error at the bottom of a long page.
3. **An expired link is a dead end** ("This link has expired"): no way to ask for a new one.

### J5. Paper, QR and staff without email

| Way | For one person, Ontario's 5 policies | Estimate |
|---|---|---|
| QR or texted link | per policy: open the policy, open "Other ways to sign", "Show the link and QR code" (reload), the person scans and signs (J4). 5 QR codes for one person | 3 min owner + 16 min the person |
| Paper | print the sheet per policy (5), then per policy: open, expand, check the date, choose the language, optionally attach the photo, "Record": about 20 actions | 6 to 8 min per person |
| 5 staff without email | 25 QR codes or 25 paper records | **30 to 40 min of the owner's time** |

Where people stop: the owner of a restaurant or a cleaning company with mostly no-email staff gives up on
electronic signatures and keeps a paper binder outside Complice. The way out is per person, not per policy.

### J6. Weekly reminder email, back into the app

Measured email (Ontario): 179 words, 20 links. Five lines read "Policy X: 3 of 4 employees have not signed",
one per policy, each opening that policy's page. Then training, new hires, posters, and "8 obligations are still
to do".

- To act, the owner opens each policy page and clicks send again: 5 pages, same as J3.
- The sign-in lasts 30 days (sliding). An owner who opens the email on a phone, in the mail app's browser, is
  asked to sign in again with a code: about 1.5 min more.
- **The email is by policy; the work is by person.** "Dana has 5 policies to sign" with one "Remind Dana" would
  be the natural action.
- Employees get no reminder of their own; only the owner can chase.

## Ranked cuts

Impact is on finishing (adopting, sending, getting signatures). Effort is rough: S = a day or two, M = about a
week, L = more.

| # | Cut | Journey | Impact | Effort | Saves |
|---|---|---|---|---|---|
| 1 | **Sign everything from one link.** One link per person lists all their pending policies ("3 policies, about 9 minutes"), one after another with a "2 of 3" progress bar, each with its quiz, then one typed name signs all of them. One signature record per policy, each with its own text fingerprint, same name and time. The new-hire pack already sends one email per person; reuse it for every request | J4, J3, J5, J6 | Very high | M | 4 of 5 emails, links and signatures per person; the main stop for staff |
| 2 | **"Key people" asked once, positions picked once in both languages.** A short step after setup (or at the top of the first policy): who runs the business and their position; who receives complaints, the second person, the privacy officer or health and safety liaison ("same as above" by default). Every policy prefills from it, still editable per policy before adoption (the adopted text keeps its snapshot as today). Positions come from a list with English and Québec French pairs, plus free text | J2 | Very high | M | Ontario: 36 boxes to about 10, about 1,000 characters to about 400; the "fifth time" fatigue |
| 3 | **One box in the page's language; the other language folded.** "+ Add the French (English) wording" opens the second box. In Québec French is shown and English folded; in Ontario the reverse. A setup question "Do your staff read English, French or both?" can show both boxes only when needed. A picked position fills both languages with no typing | J2 | Very high | S | Half the visible boxes; on the Québec action plan 12 boxes become 6 |
| 4 | **Send everything in one click.** After adopting, and on the policies list: "Send all unsigned policies to your staff (N people)". Also show the send button above the policy text on the adopted page, not under it | J3, J6 | High | S | 5 page visits to 1 |
| 5 | **Starter lists for the long Québec answers, from the sector.** Risks, measures, controls, equipment and training offered as tick boxes with bilingual wording (written once by the content writer from CNESST sources), plus free text. Same for Ontario's monitoring policy ("We do not monitor", cameras, door cards, GPS, computer logs) | J2 | High | M (content) + S (form) | QC action plan from about 20 min to about 6; monitoring from 11 to 2 |
| 6 | **Answers shared between the action plan and the program, and only the one that applies is offered.** Below 20 people, hide the program behind "Also available" (folded); at 20 or more, start the program from the plan's answers | J2 | High (QC) | S | Up to 25 min and 10 repeated big boxes |
| 7 | **Drafts that save themselves.** Answers saved on the server as the owner types (or on each "Preview" and on leaving), a "Draft, 5 of 8 answered" badge on the list, and "Finish later" | J2 | High on phones | M | Lost work; lets a 20-minute form be done in two sittings |
| 8 | **Per person, not per policy, for no-email staff.** One QR code or texted link per person for all their policies (with cut 1), one combined sign-off sheet per person listing every policy, recorded in one action. Optional "Sign on this device" for a shared tablet | J5 | High for restaurants, cleaning, construction | M | 25 QR codes or paper records for 5 people become 5 |
| 9 | **A next step after every finish.** Employee thank-you: "Next: Workplace violence policy (2 of 5)" instead of "close this page"; owner after adopting: "Next required policy" and "Send to staff" buttons at the top; quiz result: a short call to start at the top, sticky on phones | J1, J2, J4 | Medium to high | S | The dead ends where people stop |
| 10 | **Reminders by person, and staff reminders.** The weekly email groups unsigned policies by person with "Remind the 3 people" (opens a page with one confirm button, never a one-click action from the email). Automatic gentle reminders to staff after 3 and 7 days, on by default, switchable. An expired link offers "Ask for a new link", which emails a new one to the address on file or tells the owner | J6, J4 | Medium | M | Owner's chase work; the expired-link dead end |

Smaller cuts, worth doing with the above:

- **Existing staff are not new hires.** When adding by hand, ask "Already working here / New hire" (default
  already working on a first setup) instead of prefilling the start date with today; leave the new-hire pack
  for new hires. Stay on the list after "Add" with "Added. Add another" and a link to the person (S).
- **Type or paste several people at once** (one per line: name, email), for owners on a phone with no
  spreadsheet (S).
- **Merge the checkbox into the signature.** One label above the name: "I have read and understood this policy.
  Type your full name to sign." Keep the typed name as the act of signing (S; check the wording with
  docs/legal-review.md).
- **Fold the policy date** ("Dated today · change") and the optional "How did you hear" (S).
- **Live preview without reload**, or on a phone a "Preview" tab above the form so the owner does not scroll 8
  screens (M).
- **One-time code helpers** on the verify page: `autocomplete="one-time-code"`, `inputmode="numeric"` (S).

## The owner's suggestions

### Job titles and positions typed once, shown in both languages

Recommended, as part of cut 2. A position is picked once for a person and fills both the English and the
French text. Today a title is two boxes in every policy (10 boxes in Ontario, 8 in Québec), and it is the field
most likely left empty in one language, which leaves English in the French policy.

How it works:
- A searchable list (`<input list>` or a simple combobox, keyboard and screen reader friendly) shows both forms,
  for example "Owner · Personne propriétaire". Picking one stores the pair.
- Free text is allowed. When typed text is not in the list, one small box asks for the other language, with
  "Same in both languages" as a one-click answer (for names of roles like "CPA").
- The positions belong to the business (data the business owns, filtered by tenant, so ordinary columns), and
  the employee "Job title" field can use the same list so the sign-off sheet and the binder read well in both
  languages. Winston to design.

A first list for the content writer and the Québec French editor to check (gender-neutral, no point médian,
OQLF usage; the editor has the last word):

| English | Québec French |
|---|---|
| Owner | Personne propriétaire |
| Co-owner | Personne copropriétaire |
| President | Personne à la présidence |
| General manager | Personne à la direction générale |
| Manager | Gestionnaire |
| Store manager | Gestionnaire de magasin |
| Restaurant manager | Gestionnaire de restaurant |
| Office manager | Gestionnaire de bureau |
| Supervisor | Personne responsable de la supervision |
| Shift lead | Chef d'équipe |
| Kitchen manager | Chef de cuisine |
| Human resources manager | Responsable des ressources humaines |
| Health and safety coordinator | Responsable de la santé et de la sécurité |
| Health and safety liaison officer (QC) | Agent ou agente de liaison en santé et en sécurité (to confirm with the editor; the law's own term) |
| Person in charge of personal information (QC) | Personne responsable de la protection des renseignements personnels |
| Bookkeeper | Commis comptable |
| Accountant (outside the business) | Comptable externe |
| Administrative assistant | Personne adjointe à l'administration |
| HR consultant (outside) | Conseiller ou conseillère externe en ressources humaines (to confirm) |

### Other answers asked twice that could be asked once

- **The people** (cut 2): who signs, who receives complaints, the second person, who answers questions, the
  privacy officer. Ask once, prefill everywhere, allow a different answer in one policy.
- **The privacy officer's contact**: prefill with the sign-in email of the account (editable), since it is
  published.
- **The long health and safety answers** between the action plan and the program (cut 6).
- **The business name and logo** are already reused (good).
- **The policy date** is asked on every policy; one "Date these policies today" in the one-pass flow.
- **The quiz answers carry into the setup** already (good). Keep it.
- **Employee language and job title** are typed once per person (good); with positions, the title also becomes
  bilingual.

### An optional drawn signature on the employee signing page

Recommendation: **not now for employees; yes later, optional and folded, after cut 1. Do the owner's drawn
signature first.** Roadmap #35 stays "proposed"; it should not go ahead of #87.

Why:
- **It does not help finishing.** The signing page should get shorter (cut 1 and the merged checkbox). A drawing
  box adds a step, and drawing with a mouse on a desktop is poor; owners at a counter with a tablet are the
  exception.
- **It adds little proof.** Ontario's Electronic Commerce Act, 2000 and Québec's Act to establish a legal
  framework for information technology accept an electronic signature that identifies the person and shows
  their consent; the typed name, the time, the link sent to that person and the text fingerprint already do
  that. (From memory; to be listed in docs/legal-review.md by the Director with the sources.) The drawing
  mostly adds a feeling of a real signature, for the employee and for whoever reads the binder.
- **Trust matters most on paper that is posted or shown to an inspector.** That is the owner's signature on the
  adopted policy, not each employee's. The owner draws once (business page), and it prints on every adopted
  policy and the binder cover. That is one drawing for many documents, a better trade.

If it is built for employees later:
- **Optional and folded**: "Add a drawn signature (optional)" under the typed name. The typed name stays the
  signature and stays required; nobody is blocked by the drawing.
- **Accessibility**: WCAG 2.2 "Dragging movements" (2.5.7) and keyboard use are met because the typed path is
  complete on its own. The canvas gets a label, a "Clear" button, and is skipped by screen readers with a
  short note that the typed name is enough. Large enough to draw with a thumb (at least 300 × 120 px on a
  390 px phone), with no page scroll while drawing.
- **What to store**: the finished image only, a small PNG (aim under 20 KB), linked to the signature record with
  its SHA-256 in an ordinary column. **No stroke timing or pressure**: dynamic signature data can count as
  biometric information in Québec, which brings declaration duties. The image is personal information: it goes
  in the data export, follows the retention rules, and is deleted with the employee's data.
- **How it shows in the binder**: next to the existing line, never instead of it: "Signed electronically by
  Dana Côté on 14 December 2026, 10:42", the drawing in a small box beside it, and the fingerprint line as
  today. A paper signature stays labelled "signed on paper".

### Progress, drafts, defaults, and one-pass adoption (#87)

Recommended, in this shape (cuts 2, 3, 4, 7, 9):

1. **After setup, one guided pass: "Your 3 required policies, about 15 minutes".** A stepper at the top:
   *Key people · Harassment · Violence · Health and safety · Send to staff*. Optional policies are listed after,
   folded.
2. **Key people** (cut 2): 3 to 5 questions, with "Same as above" defaults.
3. **Each policy**: only what is left to answer (often nothing in Ontario; the long answers in Québec, with
   starter lists), the preview beside it on a desktop and as a tab on a phone, then **"Looks right, adopt"**.
   Nothing takes effect without this click on each policy, as #87 asks. "Skip for now" moves on.
4. **Progress**: "Policy 2 of 3" in the stepper and "4 of 7 answered" in a long form; the dashboard checklist
   counts policies ("2 of 3 required policies adopted"), not just the first one.
5. **Drafts** save as the owner types; the stepper shows where they left off.
6. **Defaults**: recommended answers selected (911, "same as above", the owner as the person who signs, today's
   date), optional fields folded, the second language folded.
7. **The last step sends everything** to the staff already added, or offers to add them (paste a list, import,
   or by hand), then sends.

Measure it as #87 says: time from opening the first policy to adopting the last required one, and the share of
trials that reach "sent for signature". Before and after, on the same three test businesses.

## Other things found on the way

- **Ontario French hints are not gender-neutral**: "La plus haute direction, par exemple le propriétaire",
  "Habituellement le propriétaire ou le gestionnaire", and the monitoring hints say "employés"
  (src/Complice.Database/Seed/TemplatesOntario.sql). For the Québec French editor.
- **The Québec program's "committee" field is not marked bilingual** although it is free text (the other long
  answers are). Small, for Amelia.
- **Existing staff get today's start date** by default (J3), which creates false new-hire tasks in the weekly
  email ("Dana Côté: Employment standards poster, due January 13, 2027").
- **The dashboard's "Adopt your first policy" opens the list**, not the first required policy: one more page.

## For the team

- **Winston**: data for key people and bilingual positions (tenant columns, prefill rules, snapshot at
  adoption), drafts, and "sign all" (one token per person covering several adopted policies, one signature row
  per policy). Also the per-person paper sheet.
- **Content writer**: sector starter lists for Québec risks, measures, controls, equipment, training, and the
  monitoring choices, each with official sources (CNESST, Ontario ESA Part XI.1).
- **Québec French editor**: the positions list and the Ontario French hints above.
- **Director**: add the drawn signature points (biometric data, the two e-signature acts) and the merged
  checkbox wording to docs/legal-review.md.

Screens (Québec French and Ontario French on a 390 px phone, test data):
[policy form with FR and EN boxes](friction/qc-fr-phone-policy-form.jpg),
[policies list offering both the plan and the program](friction/qc-fr-phone-policies-list.jpg),
[the signing form](friction/qc-fr-phone-sign-form.jpg),
[after adding a person by hand](friction/on-fr-phone-after-add-employee.jpg).
