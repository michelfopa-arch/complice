# Quality loop, round 3: bug hunter (2026-12-16)

Feature freeze: bugs only. Own worktree and database (Complice_Dev6), app on a free port (5281), never 7180.
Focus given by the Director: what merged today and was not hunted yet, round 2's leftover (adopting twice), proof
integrity, and deploy safety (records read while code and database are briefly out of step).

## Bugs fixed (by severity)

| Id | Severity | Bug | Commit |
|---|---|---|---|
| LR3-05 | Major | "Send for signature" on a double click: two emails with the first link already ended, or "Sent to 0 people" | 2e1f46c, 00076fe |
| LR3-03 | Major (deploy safety) | 19 records read by the background workers broke when a column was added, missing or of another size during a deploy | acc06cd |
| LR3-02 | Major | "Add" on a double click: the person added twice (no address), or "address already used" hiding the send step | e160969 |
| LR3-01 | Minor (round 2 leftover) | "Adopt" on a double click: two identical adoptions, two journal entries, two usage counts | f41439e, 65fd242, 38c570e |
| LR3-04 | Minor (French) | Final expiry notice: « Attestation de Revenu Québec, expiré le … » (no agreement) | 7876ad4 |

### LR3-05 (Major): "Send for signature" clicked twice

The path round 2 shortened ends with one button: add the first person, then "Send for signature" right away. Three
faults behind its double-click guard (skip people emailed since the page was shown):

- **Race:** `tenant.SigningBundle_Send` checked "emailed since the page was shown" before taking any lock. Two clicks
  at the same time both passed: two emails, and the second link ended the first, so the first email opened on
  "link expired". Reproduced by `LR3_05` before the fix (2 sends out of 2 in the first round). The sends of a business
  now run one after the other (application lock), and the check is made under it.
- **Blind second:** the page compared from the second after it was shown (`ShownTicks` + 1 s). A link stored in that
  second, that is a click within about a second of the page appearing, was not seen: the browser path sent Jordan two
  emails for one double click. The page now gives the exact time it was shown, rounded the way the database rounds
  link times: every link emailed after the page was shown is seen. A first try (from the second before the page was
  shown) also skipped a deliberate send a second or two after an email: the path "Send the new-hire information" failed
  once in the full run ("sent anyway" to Sam got no email); with the exact time only a link emailed less than a second
  before the page was shown is seen too (00076fe).
- **Message:** the second request sends nothing and is the answer the browser shows: "Sent to 0 people". The people
  chosen who were emailed since the page was shown now count as sent.
- **Tests:** `QaLoopRound3DatabaseTests.LR3_05_two_sends_at_the_same_time_email_the_person_once` (two sends at once,
  five rounds); the browser path "Quality loop round 2: checklist, policy, first person and send in four screens" now
  sends each of its three forms twice (`doubleSubmit`: the click, then the same form, same values and same "page
  shown" time, from the page it led to) and checks one email to Jordan and « Envoyé à 1 personne ». Checked failing
  without the fix (2 emails).
- Note on real double clicks: when the second click comes within a few tens of milliseconds the browser cancels the
  first request and the server usually cancels it too (the request's cancellation token); the faults show when the
  first request finishes before the second arrives, which is the case the path now reproduces.

### LR3-03 (Major, deploy safety): records read by background workers

Dapper builds a positional record through its constructor, which needs exactly the procedure's columns, in order and
of the same types (round 2 fixed the outbox only, LR2-02). Traced from each worker (EmailOutboxWorker, ReminderWorker
and its services, RetentionWorker, SupportWorker, MonitoringWorker, NewsletterWorker) to the data calls: 19 positional
records are read there. During a deploy a column added by the database before the code (or the reverse) made every
read throw: the weekly reminders, trial emails, policy update notices, subcontractor notices, staff and contract
reminders, retention and closed business purges, and support drafts failed for every business until both sides
matched (logged and retried at the next run; a notice that was due could be a run late).

- **Fix:** each of the 19 gets a private constructor without parameters; Dapper uses the constructor when the columns
  match and otherwise falls back to setting the properties by name (an unknown column ignored, a missing one keeps the
  default given there). No call site changes.
  ReminderRecipient, ReminderRecordResult, BusinessProfile, PersonToSign, PendingPolicyTitle, PendingSignature,
  TemplateField, TrialEmailDue, Checklist, PolicyUpdateBusiness, SubcontractorReminderBusiness, DueStaffReminder,
  DueContractReminder, DueClosure, PurgeResult, SenderAccount, SupportTicketCreated, ObligationSource,
  ObligationConditionText.
- **Tests:** `QaLoopRound3DeploySafetyTests.LR3_03_...` reads each of the 19 from a row with an extra column and a number
  of another size, and from a row missing its last column (all 19 failed before the fix), and checks a value is read;
  the two pairs workers read as tuples ignore an extra column.
- **Default chosen for a missing column:** RemindersEnabled reads false for the policy update and subcontractor
  notices (no email to someone who may have turned them off; the notice is then recorded without email), true for
  BusinessProfile (its existing default).
- **Read only by pages, left as they are** (a page fails once during the deploy, nothing is left half done):
  SignedInUser (sign-in), ObligationTemplate, UsageRow, TrainingFile, SubcontractorFile, SigningLink,
  SignatureSummary, ProfileQuestion, ProfileOption, PosterFile, Position, PolicySignature, PaperSignatureFile,
  NewsletterSubscriber, LinkRow, LawChangeSource, LawChangeCondition, Jurisdiction, InvitationPreview, EvidenceEntry,
  EmailPrefs, EmailChangePreview, CurrentRule, ClosedDownload, CalendarFeedInfo, AdminOverview, AdminFailedEmail,
  AccountExport. SignedInUser is the one that matters most (sign-in fails for the minute of a deploy); the same
  constructor would fix it if the Director wants it.

### LR3-02 (Major): "Add" clicked twice

On the staff page and the quick add under an adopted policy (round 2), a double click sent the form twice: without
an address the person was added twice; with one, the second answer was "This email address is already used" (an
error page when both ran at once: the unique index, error 2601, is not mapped), and the "Send for signature" button
of the first answer never showed. Added by hand, the same person (name, address, job title, language, first day)
added within a minute is now the same form sent twice: `tenant.Employee_Save` returns their id under an application
lock (`@DoubleClickSeconds`, 60 from the form, none for an import, which keeps every row).
Test: `LR3_02_adding_the_same_person_twice_from_the_form_adds_them_once` (at once, with and without an address,
another name, the same address under another name, an import); browser path as above.

### LR3-01 (Minor, round 2 leftover): "Adopt" clicked twice

Two identical adoptions, two journal entries ("policy.adopted" then "policy.updated"), two usage counts. The latest
adoption of the template, if it is the same version with the same answers, date, person and wording fingerprints,
recorded since the form was shown (`FormOpenedUtc`; 60 seconds without it, as on the update page), is returned instead
of adding a row; the two requests run one after the other under an application lock. A changed answer, going back to
earlier answers, or the same answers from a form shown later still adopt. Test: `LR3_01_...`; two older tests that
adopted the same answers twice in a row to count an update now change an answer (38c570e).

### LR3-04 (Minor, French): final expiry notice

« {0} : {1}, expiré le {2} » did not agree with the feminine kinds (« Attestation de Revenu Québec », « Licence ou
permis ») or a name the owner typed. Now « {0} : {1}, a expiré le {2} ». Test: `LR3_04_...`.

## Checked and fine

- **Optional subcontractor documents:** Revenu Québec attestation refused for an Ontario business (procedure), labels
  required for "other" and cut to 100; grouping by name the same in SQL (case-insensitive collation, also on Azure) and
  in the page (case ignored); the latest of a kind or name sets the status and the dashboard count; removal and
  replacement keep `ops.ContractorReminder.IsCurrent` in step; the export takes every column (Label included); the
  purge deletes the reminder rows; the binder uses the owner's name for an "other" document. French texts: non-breaking
  spaces, gender-neutral, resx counts equal (2625 / 2625).
- **Final notice on the expiry day:** once only (`ExpiredSentUtc`, checked under lock in `ops.ContractorReminder_Record`);
  none when a newer document of the same kind or name exists; none for a document entered already expired; window of
  the expiry day and two days late; the expired notices go first, each group recorded on its own; nothing emailed for
  an archived business, reminders turned off or a plan without reminders (recorded all the same). At deploy, a document
  that expired in the last two days gets its final notice: intended.
- **Annexe 2 signature lines:** name matching with case, accents and extra spaces ignored; electronic first when the
  same name also signed on paper; Toronto date for an electronic signature, the sheet's date on paper; "to come" on
  screen and lines in print. The signed text and hash are unchanged (LR2-04c).
- **Proof integrity (both languages):** the signing page, the certificate, the receipt and the .txt all render through
  `ProofText` with the adoption's version, answers, business name and date in the language read; the certificate and
  receipt print the annex only when the text hashes to the recorded fingerprint; the .txt is UTF-8 without a byte order
  mark. `ProofTests` signs every template of both provinces in both languages and checks each; the binder differs from
  the signed text only where Annexe 2's pairs are drawn (LR2-04c). The full browser paths download a receipt, a
  certificate and a .txt and check the file name against its SHA-256.
- **"Nothing sent yet" notices:** after adding a person and on the dashboard (plural forms in both languages; only
  people with an address and something to sign who were never sent or shown a link).
- **Round 2 UI path:** `policies?start=true` (form before any adoption, list after), quick add, instant send (now with
  LR3-05), email-first wording, trial emails' links to `/app/policies?start=true` and `/app/signatures`.

## Seen, not fixed

- **Subcontractors page, double click:** "Add" adds the subcontractor twice; a document added twice shows the second as
  "replaced" (with its file stored twice). Minor: each can be removed; the page is being reviewed by the UI reviewer.
- **Own policy text with `{{business_name}}`:** the renderer fills it with the business's current name, which is not
  kept with an own policy's adoption (ValuesJson `{}`). After a rename, the certificate of such a signature would say
  the text no longer matches. Only if an owner types that placeholder; templates keep the name in their answers.
- **POST without a handler** to a signed-in page (for example `/fr/app/policydocument/x` with a valid antiforgery token)
  renders the page without loading it: error 500. Needs a crafted request from a signed-in user.
- **`?start=true`** looks only at adopted templates: a business whose only policy is its own still lands on the
  "Start here" template form. Harmless.
- **LR3-02's trade-off:** two different people with the same name, no address, title or first day, added by hand
  within a minute, are taken for one double click.

## Results

- Unit tests (COMPLICE_TEST_DB = Complice_Dev6): two full runs on the final code, 1413 of 1413 passed each time (an earlier full run before 00076fe also passed).
- Browser paths (`scripts/e2e-check.ps1 -Database Complice_Dev6 -Port 5281`): 74 of 74 passed on the final code. The run before 00076fe failed "Send the new-hire information" (see LR3-05), which led to that fix.
