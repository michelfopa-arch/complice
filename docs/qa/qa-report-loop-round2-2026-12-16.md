# Quality loop, round 2: bug hunter (2026-12-16)

Feature freeze: bugs only. Own worktree and database (Complice_Dev6), app on free ports (5261, 5271), never 7180.
First the two problems the owner reported on the live site (Director's request), then round 2's own list: round 1's
changes again, everything the app sends or produces, edge cases, round 1 leftovers, accessibility basics.

## Bugs fixed (by severity)

| Id | Severity | Bug | Commit |
|---|---|---|---|
| LR2-04 | Major (owner report) | Québec harassment policy: Annexe 2 showed empty "Signature : ____ Date : ____" lines on every page and PDF | 6c3ba77 (c2da1be withdrawn by d8bf0f8) |
| LR2-02 | Major (live log) | The email sender failed on the claimed batch when code and database were out of step during a deploy; the emails waited 10 minutes | 61093dd |
| LR2-03 | Major (owner report) | After adding a person, nothing said that no email is sent until policies are sent for signature | 68d1e32, 7cbf703, c756f77 |
| LR2-01 | Minor | Holiday pay tools used the server's date (UTC on Azure) for "today" | e2db140 |
| LR2-05 | Minor | Data export: text starting with a tab or a carriage return was not neutralised as a spreadsheet formula | 305dd33 |
| LR1 leftover | Looks | Binder PDF: narrow gap between table columns (poster table) | 0db64eb |

### LR2-04 (Major, owner report): "the date is no longer filled in" and "an empty placeholder for the signature"

- **What the owner saw:** on the Québec site, the harassment policy (« Politique de prévention et de prise en charge
  des situations de harcèlement psychologique »), version 2026.3 published today after the CNESST model, ends with
  « Annexe 2 – Engagement des personnes désignées » and one line per designated person: « Sophie Tremblay, Directrice.
  Signature : ______________________ Date : ______________ ». The same lines show on the policy form's preview, the
  adopted policy page, the employee's signing page, the sign-off sheet and the binder, in French and in English
  ("Signature: ____ Date: ____"). Every other date is filled: « Adoptée par {nom}, {poste}, le {date} » takes the
  form's date (checked in both provinces and languages, every 2026.2 and 2026.3 version, fields adopted_on,
  prepared_on, signed_by_name, signed_by_title); no other template, Ontario or Québec, has such a line.
- **Cause:** the template copies the model's paper signature lines. They are template text, not blanks, so nothing
  fills them.
- **Fix (Director decision: the template text stays as published; display only, like the non-breaking-space rule):**
  the renderer recognises a "Signature : ____ Date : ____" pair in either language (`SignatureLines`, Core). The
  person is the line's first filled blank, matched to the staff who signed this adopted policy with case, accents and
  extra spaces ignored. (a) Signed: « Signature : signée électroniquement le 16 décembre 2026 » / "Signature: signed
  electronically on December 16, 2026" (« signée sur papier le … » for a recorded paper signature). (b) Not signed, on
  screen only, muted: « Signature : à venir (signature électronique ou copie imprimée) » / "Signature: to come
  (electronic signature or printed copy)". (c) Printed page and binder PDF: the signature date when signed, else the
  real lines to sign by hand. The policy text never names Complice (owner request). The signed text, its hash, the
  signature certificate and the receipt keep the template's exact characters: they are the evidence of what was
  signed. A first fix (a new template version 2026.4 with new wording) was withdrawn before any merge (d8bf0f8).
- **Tests:** `QaLoopRound2Tests.LR2_04a_...` (signed, FR and EN, name matching), `LR2_04b_...` (to come on screen,
  lines on paper, no "Complice" in the texts), `LR2_04c_...` (the signed text is unchanged; every "___" line of every
  template, Seed and LawChanges, is a recognised pair). Browser path "Québec: adopt the harassment policy": no
  "____" on screen, two "à venir" lines, no "Complice" in the policy, and in print media the two lines to sign.

### LR2-02 (Major, live log): claimed emails stuck after a mapping error

- **Seen:** the live app logged twice at 19:06 UTC, during a deploy, "A parameterless default constructor or one
  matching signature (EmailOutboxId, ToAddress, …) is required for Complice.Core.Email.OutboxEmail materialization".
- **Cause:** `OutboxData.ClaimAsync` let Dapper build each row through the record's constructor, which needs every
  column with exactly the constructor's type. `ops.EmailOutbox_Claim` marks the rows claimed (status C) before they are
  read, so when the reading threw, the batch stayed claimed until the 10-minute claim timeout, and threw again as long
  as code and database differed.
- **Fix:** the rows are read column by column, by name; a missing column reads as null, an unknown one is ignored, a
  number of another size is converted.
- **Test:** `QaLoopRound2Tests.LR2_02_...` reads rows with a column of another type, an extra column and four missing
  ones.

### LR2-03 (Major, owner report): "the 2 test employees never receive emails"

- **What the owner did:** on a new Québec trial business, added two people (support+emp1@ and support+emp2@
  complicequebec.ca) and waited for an email.
- **Checked:** adding a person sends nothing; only "Send for signature" (Signatures by person) or "Send all unsigned
  policies" sends, and only when a policy is adopted. A trial has the paid features (`Access` "trial" is not
  "free"), so it can send. On a fresh Québec trial business, the signing emails are queued in ops.EmailOutbox with
  JurisdictionCode QC (Québec from-address) and links to the Québec site (browser path "Québec new hire": Léa's email,
  quebec.dev.localhost, French). The dashboard checklist keeps "Envoyer une politique à signer" open until a send.
  What was missing: the message after adding said only "{name} fait maintenant partie de votre personnel."
- **Fix:** after adding a person with an email address the message adds « Aucun courriel n'est encore envoyé : {name}
  en recevra un seulement quand vous enverrez des politiques à signer. » ("Nothing is emailed yet: …") and, when
  nothing can be sent yet (no policy adopted), a "Choose a policy" link. The new-hire message says « Aucun courriel
  n'est encore envoyé : envoyez pour signature pour lui transmettre son lien. »
- **Test:** `QaLoopRound2Tests.LR2_03_...`.
- **Dashboard:** once set-up is done, the signatures tile adds « Rien n'a encore été envoyé à N personnes : envoyez
  pour signature. » / "Nothing sent yet to N people: send for signature." for people with an address who were never
  sent a link (c756f77).
- **Delivery:** the owner then received the test employees' emails on the live site (Director, same day): delivery
  works; they had added the people without sending. No delivery fault was looked for further.

### LR2-01 (Minor): holiday pay tools and the server's date

- **Steps:** on Azure (UTC), open the Ontario or Québec holiday pay tool after 7 pm (8 pm in summer) Eastern on a
  holiday, or on 31 December evening.
- **Cause:** `DateTime.Today` is the server's date: the default holiday skipped today's, and the list started at the
  next year.
- **Fix:** `OntarioClock.Today` (Eastern, as everywhere else).
- **Test:** `QaLoopRound2Tests.LR2_01_...`: no page or core class uses `DateTime.Today` or `DateTime.Now`.

### LR2-05 (Minor): CSV export

- `BusinessExport` put an apostrophe before text starting with = + - @; a tab or a carriage return can also start a
  formula in a spreadsheet (OWASP). Both added. Test: `QaLoopRound2Tests.LR2_05_...`.

### Round 1 leftover: binder column gap

- Every binder table keeps 10 points between columns instead of 6.

## Checked and fine

- Round 1's changes: set-up dashboard without tiles, policies list, signatures back link, signing page, closed
  business links (signing and contract), the size limit on all 8 file fields, "Need a lawyer?" (Québec site only:
  `_LawyerLink` renders nothing on the Ontario site): no regression (unit tests and every browser path).
- The 22 emails written by the browser paths (sign-in codes, newsletter confirmation, tool result, contact, pilot,
  operator alert, signing links, reminder, new link, new-hire welcome, contracts), both provinces and languages: subject, text and HTML parts present;
  links on the right province's site and in the right language; French non-breaking space before ":" and inside « »
  in subjects and bodies; accents intact. Unsubscribe: the trial, reminder and policy update emails take a stop link
  (code read); transactional emails (codes, signing links, contracts) need none.
- Time zones: reminders, staff reminders and due dates use the Eastern clock (OntarioClock in the app,
  rules.fn_Today in the database); daylight saving follows America/Toronto.
- Calendar feed: RFC 5545 escaping and line folding at 75 bytes without splitting a character; empty but valid
  for a closed or free business.
- Data export: every tenant table is exported (25 result sets), files copied, policies in both languages.
- Person archived while their link is pending: the link expires at once; "Ask for a new link" finds nothing to sign
  and sends nothing. Policy adopted again while a signature is pending: the new text is shown with a notice, never
  signed unread (hash check).

## Seen, not fixed

- Accessibility check (`scripts/a11y-check.ps1 -Database Complice_Dev6`, 523 page loads, axe, overflow at 360 px, print,
  skip link): no axe violation, no print problem, every skip link fine. One finding: the operator-only admin page
  (/en/admin, /fr/admin, also with ?ticketCategory=bug) is wider than a 360 px phone (a div). Not fixed: operator
  only, and likely a long unbroken value in this test database's accumulated data; to look at with the admin page.
- The signature certificate, the employee's receipt and the signed-text .txt keep Annexe 2's lines as written: they
  are the evidence of the exact text signed (LR2-04 is display only).

- Closure-time race (round 1): a link opened in the same second as the closure; not touched (the fix would change
  the archive procedure for a one-second window).
- Adopting twice (double click on Adopt) inserts two adoptions with the same text; the later one counts and the
  signatures carry over by content hash. Harmless.
- Trial welcome email: "Send a policy to sign" opens the policies list (round 1, left to the UI reviewer).

## Results

- Unit tests (COMPLICE_TEST_DB = Complice_Dev6): 1377 of 1377 in each of three full runs (one before the dashboard
  change, two on the final code), no deadlock; the runs shared SQL Express with another agent's tests and paths.
- Browser paths (`scripts/e2e-check.ps1 -Database Complice_Dev6`): all 73 steps passed on the final code, including
  the new check in "Québec: adopt the harassment policy and the prevention program".
- Accessibility (`scripts/a11y-check.ps1`, on the build before LR2-04 and the dashboard line): see above, one
  operator-only finding.
- Dev6 note: the withdrawn 2026.4 template version had been published to Complice_Dev6 and was deleted there by hand
  (no adoption used it); it was never committed to main or deployed.
