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
| 2 (bug hunter) | 2026-12-16 | - | - | - | - | 5 (3 major, 2 minor) + 1 looks | 0 | report: qa-report-loop-round2-2026-12-16.md; first the two owner reports (empty signature lines in the Québec harassment policy, drawn as signed or to come, text unchanged; nothing said that adding a person emails nothing), the outbox claim robust to a deploy, Eastern date in the holiday pay tools, CSV export guard, binder column gap |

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
