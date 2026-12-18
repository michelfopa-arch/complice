# QA timed scenarios: 2026-12-18

QA tester. The test of [2026-12-15](qa-report-timed-2026-12-15.md) again, on today's app: a new owner with no
instructions, from the home page to a first policy signed by an employee, then the inspector's visit.

1. **Québec, French, phone** (Pixel 7, 412 px): a restaurant with 6 employees.
2. **Ontario, English, desktop** (1280 x 800): a retail shop with 8 employees.

- **Build tested:** `f5f655a`, own build folder. **Database:** `Complice_Dev9`. **App:** port 5421, emails written to
  a folder. The app on port 7180 was not touched.
- **Screenshots:** docs/qa/shots-2026-12-18/ (test data only; 8 small pictures, the ones that illustrate a point).
- **Not tested:** real email delivery, Google or Microsoft sign-in, payment, signing on a real phone, the printed look
  of the PDFs (their text was read, not their layout).

## Compared with 12-15

Same scope as 12-15, run again for this table: from the sign-up page to the first policy adopted and sent to
**3 employees**. Same time formula.

| Province / device | Taps | Fields typed | Pages | Minutes (estimate) |
|---|---|---|---|---|
| Québec FR, phone | 26 → **20** | 15 → **13** | 17 → **13** | 5.4 → **4.9** |
| Québec FR, desktop | 26 → **19** | 15 → **13** | 17 → **13** | 5.3 → **4.7** |
| Ontario EN, phone | 27 → **21** | 15 → **13** | 17 → **13** | 5.3 → **4.7** |
| Ontario EN, desktop | 27 → **20** | 15 → **13** | 17 → **13** | 5.3 → **4.6** |

About 6 taps and 4 pages fewer, and 10 to 13% less time, although the terms screen (1 page, 2 taps) was added since.
The 7 wasted taps of 12-15 are gone. One new extra tap appears: the second "Send" (QT18-01).

| Inspector's question | 12-15 | 12-18 |
|---|---|---|
| Did this person sign, and when: Staff → the person | a dead end after 24 s | **answered in 23 to 28 s**, with time and method |
| Who has not signed | 30 to 32 s, 5 taps, behind a "Send" button | **21 to 25 s, 2 taps**, on a page that can be shown |
| The whole binder | 13 to 15 s, 1 tap | 13 to 15 s, 1 tap |

## What is counted and what is estimated

- **Counted by the script that drove the browser:** taps (every choice and checkbox included), fields typed,
  characters, pages, screens of scrolling, emails received, and whether the signature was recorded.
- **Counted by hand, not driven:** opening a sample PDF and coming back (2 taps, 1 page), and opening each email
  (1 tap, 1 page).
- **Estimated: every figure in minutes or seconds.** No person was timed, on 12-15 or today. The 12-15 formula: 3 s a
  tap, 4 s a field plus 0.35 s a character, 5 s a page, 3 s a scroll to a button (2 s a screen for the inspector).
  Reading the policy and hesitating are left out. The quality loop uses another formula that also counts reading every
  instruction word, so its minutes are higher. The two must not be mixed.
- **Limits of the comparison:** the Pixel 7 is 412 px wide (390 px on 12-15); the test emails are not the same length;
  how 12-15 counted opening the mailbox is not written down, so taps may differ by 1. The scripted owner never
  hesitates and knew which button to look for. Today's inspector had 1 policy per business (3 on 12-15), so lists were
  shorter.

## Scenario A: first policy signed by an employee

From the home page, with one sample document opened.

| Up to | Québec FR, phone, 6 employees | Ontario EN, desktop, 8 employees |
|---|---|---|
| Policy adopted | 16 taps, 7 fields, 9 pages, 3.0 min | 17 taps, 5 fields, 9 pages, 2.6 min |
| Sent to the first person | 17 taps, 9 fields, 10 pages, 3.6 min | 18 taps, 7 fields, 10 pages, 3.2 min |
| Employee's part (email, read, quiz, sign) | 8 taps, 1 field, 3 pages, 1.3 min | 7 taps, 1 field, 3 pages, 0.9 min |
| **First policy signed** | **25 taps, 10 fields, 13 pages, 4.9 min** | **25 taps, 8 fields, 13 pages, 4.1 min** |
| Sent to the whole staff (owner only) | 26 taps, 19 fields, 18 pages, 7.3 min | 28 taps, 21 fields, 20 pages, 7.9 min |

Minutes are estimates. Both runs succeeded: 6 of 6 and 8 of 8 signing emails arrived, and the signature showed on the
dashboard. No page was wider than the screen. The employee's policy is 12.5 phone screens long in Québec, 3.7 in
Ontario; reading it is not counted. The first policy proposed was the harassment policy in Québec, and the health and
safety policy in Ontario for 8 employees.

The path: home → sample PDF → trial → email → code → terms → questions → policy form → adopted (first person added
here, sent at once) → Signatures → menu → Staff → the other people → "Send for signature" → "Send to the people checked".

### Compared with quality-loop.md

The loop's own measure (home to the first person sent, no sample, no mailbox), recalculated on today's counts:

| | Round 3, 12-16 (390 px phone) | Today |
|---|---|---|
| Québec FR, phone | 8 screens, 7 clicks, 7 choices, 11 fields, 9.1 min | 8 screens, 7 clicks, 7 choices, **9 fields**, 9.5 min |
| Ontario EN | 8 screens, 7 clicks, 8 choices, 9 fields, 7.8 min | 8 screens, 7 clicks, 8 choices, **7 fields**, 8.1 min (desktop) |

The path has not grown. In Québec the two fields gone are the second designated person, now optional. The estimate is
0.3 to 0.4 min higher despite fewer fields, which means more words to read on the way; I did not trace which pages.

## Scenario B: the inspector is here

Québec: 6 employees, 3 signed by link, 1 on paper, 2 not signed. Ontario: 8 employees, 3 by link, 1 on paper, 4 not
signed. Each question starts on the dashboard; pages do not count the dashboard.

| Question | Province / device | Taps | Pages | Screens scrolled | Estimate | Clear enough? |
|---|---|---|---|---|---|---|
| 1. Named person signed, and when (Staff → "1 of 1 policy signed") | QC phone | 3 | 2 | 1 | 26 s | **Yes**: "18 décembre 2026, 9 h 18 · questionnaire réussi · au moyen du lien envoyé par courriel…" |
| | QC desktop | 2 | 2 | 1 | 23 s | Same |
| | ON phone | 3 | 2 | 2 | 28 s | Same |
| | ON desktop | 2 | 2 | 1 | 23 s | Same |
| 1, by the policy page, scrolling past its text | QC phone / desktop | 3 | 2 | 12 / 7 | 48 s / 38 s | Yes. The run did not use the link "4 sur 6 ont signé · Voir les signatures" at the top, which avoids the scrolling |
| | ON phone / desktop | 3 | 2 | 4 / 2 | 32 s / 28 s | Same |
| 2. Who has not signed (to the plain list) | QC phone / desktop | 2 | 2 | 2 / 0 | 25 s / 21 s | **Yes**: the page says it sends nothing and can be shown as is. See QT18-03 |
| | ON phone / desktop | 2 | 2 | 2 / 0 | 25 s / 21 s | Same |
| 3. The full binder | all 4 | 1 | 1 (PDF) | 0 or 1 | 13 to 15 s | **Yes**: PDF (QC 8 pages, ON 5) in 0.4 to 2.7 s, with who signed, when and how, and who has not |

## Findings by severity

| Severity | Count | Findings |
|---|---|---|
| Blocker | 0 | |
| Major | 1 | QT18-01 |
| Minor | 3 | QT18-02 to QT18-04 |
| Polish | 3 | QT18-05 to QT18-07 |

### Major

#### QT18-01: After adding several people, "Send for signature" sends to the last one only, and the message does not say the others got nothing
- **Where:** `/{lang}/app/employees`, then `/{lang}/app/signatures`. Both provinces, phone and desktop.
- **Steps:** adopt a policy; on the staff page add 5 people with an email address, one after the other; tap "Envoyer pour
  signature" / "Send for signature" in the green message.
- **What happens:** the button is for the last person added only, and does not say so. While it shows, "Send all unsigned
  policies to your staff (N people)" is hidden, so the page offers no way to send to everyone. The next page says
  "Envoyé à 1 personne", and names the person skipped by the 24-hour rule, but not the 4 people never emailed (6 of
  the 8 in the Ontario shop). They are ticked in the list, and a second button, lower on the page, sends to them.
- **Why major:** an owner who reads the green box and leaves believes the staff was asked to sign. The automatic
  reminders do not catch it: the page says they follow a link already emailed.
- **Expected:** after several additions, "Send to the 5 people who have not received anything"; and after a partial
  send, "4 people have not been emailed yet".
- **Screenshots:** shots-2026-12-18/01-staff-page-sends-last-person-only-qc-phone.jpg,
  02-sent-to-1-others-not-named-qc-phone.jpg, 06-staff-page-sends-last-person-only-on-desktop.jpg

### Minor

#### QT18-02: After the first person is sent their link, nothing leads to adding the others
- **Where:** `/{lang}/app/signatures`, after "Add and send to sign" on the adopted policy. Both provinces.
- **What happens:** the page has no "add more staff" link. An owner with 6 or 8 employees must think of the menu, then
  "Personnel" / "Employees" (2 taps on a phone, 1 on a desktop). The same happens after "Send for signature" on the staff page.
- **Expected:** "Add another person" in the success message.
- **Screenshot:** shots-2026-12-18/03-first-sent-no-way-to-add-staff-qc-phone.jpg

#### QT18-03: "See who has not signed" on the dashboard opens the sending form, not the plain list
- **Where:** dashboard → "Voir qui n'a pas encore signé" / "See who has not signed" → `/{lang}/app/signatures`.
- **What happens:** in front of an inspector the owner lands on a form with check boxes and a "Send" button. The plain
  page made for this (`/{lang}/app/unsigned`) is one more tap away, behind a link that says "print".
- **Expected:** the dashboard link opens the plain list, which already links to sending.
- **Screenshots:** shots-2026-12-18/04-who-has-not-signed-opens-send-form-qc-phone.jpg, 05-plain-unsigned-list-qc-phone.jpg

#### QT18-04: The Québec form asks for the same name and job title twice
- **Where:** `/fr/app/policy/harassment_policy`, first policy of a new business.
- **What happens:** in a small restaurant the person who receives complaints and the person who adopts are the same: 2 of the 4 fields typed
  are a repeat, on a phone keyboard.
- **Expected:** "Same person as above" next to "Adoptée par".

### Polish

- **QT18-05:** on the signatures page, each person already emailed has a 3-line note on a phone (« lien envoyé par courriel le… :
  rien de nouveau à signer depuis, case non cochée pour éviter un envoi en double »). The 24-hour rule is explained
  again under the button. What is left of QT-07. Screenshot: 02.
- **QT18-06:** when everyone has been emailed and no box is ticked, "Envoyer aux personnes cochées" is still the page's
  main button. A tap sends nothing and says so clearly. Screenshot: 03.
- **QT18-07:** the Québec home page offers 3 samples, the adopted policy first. Ontario offers 2 (certificate and binder),
  so an Ontario visitor cannot see what a policy looks like. Screenshot: 07-home-two-samples-on-desktop.jpg

## The 15 points of 12-15

| Point | Today |
|---|---|
| QT-01 "Add" blocked by the first day | Fixed: the date is optional |
| QT-02 no signatures on the person's page | Fixed, and the staff list links to them |
| QT-03 who has not signed, behind "Send" | Fixed in the main: dashboard link, menu entry, plain page. Rest: QT18-03 |
| QT-04 each addition leaves the staff page | Fixed: stays on the page with a message |
| QT-05 next step at the bottom after adopting | Fixed: at the top (08-adopted-next-step-qc-phone.jpg) |
| QT-06 proof at the bottom, date only | Fixed: link at the top, time and method shown |
| QT-07 list mixed with sending details | Partly: QT18-05 |
| QT-08 trial opens "Sign in" | Fixed: « Commencez votre essai gratuit de 14 jours » |
| QT-09 menu hidden on desktop | Fixed: menu shown at 1280 px, with Signatures. The binder is in the phone menu; on the desktop I did not open the Documents list |
| QT-10 "8 / 15" unclear | Fixed: "1 signature sur 6 · 5 personnes doivent encore signer" |
| QT-11 "before you buy" on the policies page | Fixed (checked in Québec, French) |
| QT-12 hint repeated under each title | Fixed: said once above the form |
| QT-13 `#form-errors` after adopting | Fixed: `#adopted` |
| QT-14 email and ISO date in the history | Fixed: long date, no email address |
| QT-15 paper date refused without a reason | A hint is now in the page's code; not tried with an earlier date |

## What worked well

- The set-up opens the first policy directly, and the first person is added and sent in one step.
- The staff page keeps its form ready: each further person is 2 fields and 1 tap.
- The inspector's three questions now have a short, readable answer on screen, not only in the binder.
