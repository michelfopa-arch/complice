# Quality loop (from 2026-12-16)

Owner request, Director plan: rounds of exactly two agents (a UI reviewer and a bug hunter) until the pilots, each round
simpler than the one before. Each round: the agents find and fix on their own branch; the Director merges both, runs the
unit tests, pushes (a green release check deploys), and records the round here.

Measured each round (new owner, phone, first policy signed without help): minutes, screens, clicks, fields typed.

| Round | Date | Minutes (ON / QC) | Screens | Clicks | Fields | Bugs fixed | UI changes | Notes |
|---|---|---|---|---|---|---|---|---|
| 0 (Sally's review) | 2026-12-16 | 8-9 / 10 (skimming) | 13 | 14 | 10 / 14 | 9 | 17 | baseline before her changes |
| 1 (UI reviewer) | 2026-12-16 | 10.1 / 11.5 before, 9.9 / 11.4 after (every instruction word read) | 13 | 12 | 9 / 11 | 2 (layout) | 5 + lawyer link | same path; shorter screens, see below |
| 1 (bug hunter) | 2026-12-16 | - | - | - | - | 5 (3 major, 2 minor; one of the major is the unit test deadlock) | 0 | report: qa-report-loop-round1-2026-12-16.md; 3 full unit runs clean, every browser path passed; the UI reviewer's line is separate |
| 2 (UI reviewer) | 2026-12-16 | 10.7 / 12.3 before, 9.4 / 10.8 after (policy text left out, see below) | 13 → 10 | 12 → 9 | 9 / 11 | 0 | 5 (email first, welcome email link, 3 path cuts) | the path itself is shorter; same measure in all four province-language pairs |
| 2 (bug hunter) | 2026-12-16 | - | - | - | - | 5 (3 major, 2 minor) + 1 looks | 0 | report: qa-report-loop-round2-2026-12-16.md; first the two owner reports (empty signature lines in the Québec harassment policy, drawn as signed or to come, text unchanged; nothing said that adding a person emails nothing), the outbox claim robust to a deploy, Eastern date in the holiday pay tools, CSV export guard, binder column gap |
| 3 (bug hunter) | 2026-12-16 | - | - | - | - | 5 (3 major, 2 minor) | 0 | report: qa-report-loop-round3-2026-12-16.md; double clicks on Send for signature (two emails, first link ended, or "Sent to 0 people"), Add (person twice) and Adopt (two adoptions, round 2 leftover); 19 worker records robust to a deploy; « a expiré le » in the final subcontractor notice; 2 full unit runs and 74 browser paths passed |

### Round 1, UI reviewer (2026-12-16)

Measured with `tools/browser/ui-measure.mjs` on `Complice_Dev5` (390 px phone, Playwright, no real person timed): home →
trial → email → code → terms → questions → dashboard → policies → first policy form → adopt → employees → add one
person → signatures → send; the employee signs on the phone. Owner: 13 screens, 12 clicks, 9 fields (ON) / 11 (QC),
8 / 7 choices, in all four province-language pairs, before and after. Estimate model: every instruction word at 200 words
a minute (the policy text excluded), 7 s a field, 2 s a click or choice, 45 s for the email code: ON EN 10.1 → 9.9 min,
ON FR 11.3 → 11.1, QC FR 11.5 → 11.4, QC EN 10.8 → 10.6. Employee: 2 screens, 1 tap, 4-5 answers, 1 box, 1 name
(the Québec policy alone is 14.8 phone screens). The gains are in screen length, not in the path: the set-up dashboard
2.9 → 2.1 phone screens (ON EN), the dashboard after set-up 830 → 554 words and 5.8 → 4.7 phone screens (ON FR),
846 → 528 words and 5.7 → 4.6 (QC FR). The adopted policy page no longer overflows the phone (it did in all four).

Changes made:
1. Dashboard during set-up: no poster warning and no three tiles (obligations, next review, signatures) under the
   checklist; they repeated its steps. Shown once the checklist is done.
2. Dashboard obligation list: no summary paragraph per obligation (it is the first line of the obligation's page);
   status, dates and "why it is listed" with its official source stay.
3. Policies list: no grey "Not adopted" badge on each card; the button already says "Fill in and adopt".
4. Signatures: the back link always goes to the dashboard (it said "← Policies" from anywhere), and after a send the
   message says "Each signature will show here and on the dashboard." / « Chaque signature s'affichera ici et au
   tableau de bord. »
5. Signing page (employee): the filled-in blanks are no longer tinted; the person reads a finished document.
Layout fixes: the optional "How did you hear about Complice?" list made the adopted policy page wider than a 390 px
phone; each checklist step's mark sat alone on a line above its text on a phone.
Lawyer link: Québec site only, « Besoin d'une avocate ou d'un avocat? » / "Need a lawyer?" to the Barreau du Québec
referral services (read 2026-12-16), in the footer, next to the "not a law firm" notice on the home and pricing pages,
and under "When to see a lawyer" on the help page. Ontario: the Law Society of Ontario page refused automated reading
(403), so no new link (docs/legal-review.md).
Signed-in desktop menu with icons: no. At 1280 px in French the icons push the row to two lines (Segoe UI and the
wider DejaVu Sans alike); text only stays on one row; the icons stay in the phone menu and the drop-down lists.
Kept: every required notice (no guarantee, not a law firm, information not advice, official sources).

### Round 2, UI reviewer (2026-12-16)

Same measure (`tools/browser/ui-measure.mjs`, `Complice_Dev5`, 390 px phone), now also counting the words of the policy
text itself so the estimate leaves them out (the policy is read once, whatever the path). Estimate: instruction words at
200 a minute, 7 s a field, 2 s a click or choice, 45 s for the email code. Before → after: ON EN 10.7 → 9.4 min, ON FR
12.0 → 10.5, QC FR 12.3 → 10.8, QC EN 11.4 → 10.2. Owner: 13 → 10 screens and 12 → 9 clicks in all four pairs; fields
9 (ON) / 11 (QC) and choices 8 / 7 unchanged; phone screens ON EN 25.8 → 21.8, QC FR 37.0 → 32.5. Employee unchanged:
2 screens, 1 tap. The new path: home → trial → email → code → terms → questions → dashboard → first policy form →
adopted (add the first person here) → added (Send for signature) → sent. (Round 1's minutes were counted a little
differently; compare within a round.)

Changes made:
1. Email first (Director decision 2026-12-16). The email box says "Email" / « Courriel » (not "optional") with "Their
   signing link is sent here. No email? Leave it blank: they can sign with a QR code or on paper." The staff page intro
   says the link comes by email, then "No email? A QR code or paper works too." Paper is a small secondary path:
   "No email? Sign by text message, QR code or paper" under each name, "No email? Print one sign-off sheet for everyone
   who has not signed" as a grey link; the long note about it is gone. Someone without an address: their page and
   "Signatures by person" first offer to add one (the name opens their page). The paper path works as before. Nothing
   asks for a personal address.
2. Trial welcome and day-7 emails (both languages): "Send a policy to sign" opens "Signatures by person" (it opened the
   policies list); "Adopt your first policy" opens that policy's form.
3. The checklist's "Choose a policy" opens the "Start here" policy's form directly (`/app/policies?start=true`; once a
   policy is adopted the same address is the list). One screen and one click less.
4. After adopting with no staff, the first person is added right on the policy page (name, email, language), with a
   link to the staff page for more people, a new hire or a list. Two screens and two clicks less.
5. Right after adding someone with an email address and something to sign, "Send for signature" sends to them at once
   (the same send as "Signatures by person", one person, with its double-click guard), instead of opening that page
   to send from. One screen and one click less. Also for a new hire (their pack).
Looked at, left as is: the employee's signing email (short, both languages) and the QC policy form's six
required blanks (legal content, not the reviewer's call).
Tests: `QualityRound2Tests` (6); browser path "Quality loop round 2: checklist, policy, first person and send in four
screens" (Québec, French) and the existing paths updated (adopted page, new hire send, Léa's pack).
