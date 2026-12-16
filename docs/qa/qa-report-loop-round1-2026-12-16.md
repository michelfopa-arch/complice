# Quality loop, round 1: bug hunter (2026-12-16)

Feature freeze: bugs only. Own worktree and database (Complice_Dev6), app on a free port (never 7180).
Covered: both provinces and languages, 390 px and desktop, owner, employee and subcontractor sides (sign-up and
terms, province redirect, setup, policies, staff and import, new-hire checklist, signatures, reminders, paper
signatures, contracts, subcontractor documents, training, posters, calendar feed, binder PDF, export, account closure,
outbox emails, error pages, back and double submit, long names and accents, empty states, free plan after the trial).

## Bugs fixed (by severity)

| Id | Severity | Bug | Commit |
|---|---|---|---|
| LR1-00 | Major | Unit tests failed now and then with a SQL deadlock; the same locking hits parallel account purges | f3e7833 |
| LR1-02 | Major | Signing link of a closed business: "Ask for a new link" crashed (error 500) | f7049c0 |
| LR1-03 | Major | Contract links still worked after the business closed | 05f61bf |
| LR1-01 | Minor | A file over about 28 MB gave "Something went wrong" instead of the size message | b946325 |
| LR1-04 | Minor | French tool result email, text version: the non-breaking spaces before ":" and inside « » were lost | 936c434 |

### LR1-00 (Major): deadlocks in the unit tests and in parallel purges

- **Steps:** run `dotnet test tests/Complice.Tests` on SQL Express a few times. About one run in three failed, for
  example in `ProofTests.DisposeAsync`, with "Transaction (Process ID n) was deadlocked".
- **Cause** (deadlock graphs from `system_health`): `tenant.Tenant_Purge` and the test cleanups scanned whole tables.
  `DELETE FROM tenant.Employee WHERE TenantId = ...` had no TenantId index and scanned the primary key with update
  locks; each delete of a parent row checked its foreign keys by scanning the child tables (Acknowledgment,
  SigningToken, NewHireStep, PaperSignature, TrainingRecord, ContractorDocument, ContractToken, AdoptedPolicy) with
  shared locks; and the tests deleted `auth.AppUser` and `ops.EmailOutbox` with `Email LIKE '%...'`, a full scan.
  Two such deletes in parallel took the same rows in opposite order.
- **Fix:** an index on every column a purge or a foreign key check searches (11 tables, see the commit). The test
  cleanups first collect the ids, then delete by id (22 test files).
- **Test:** `DatabaseTests.Every_purged_row_is_found_by_an_index_so_parallel_purges_do_not_deadlock` reads the
  purge procedure and requires, for every table it deletes from, an index on TenantId and on every foreign key to
  another purged table (it failed before the indexes). Then 4 full runs in a row clean, and 3 more at the end of the
  round (1361 of 1361 each), also with browser paths using the same database at the same time.

### LR1-02 (Major): closed business, signing link

- **Steps:** send a policy to sign, close the business (Account, Close), open the employee's link, click "Ask for a
  new link".
- **Cause:** the closure expires the links, so the page offered "Ask for a new link"; the request then ran against an
  archived business and the database refused it (TENANT_NOT_FOUND, error 500).
- **Fix:** `SigningBundle_Get` returns `BusinessClosed`; the page then says only "This link from {business} no longer
  works: {business} closed its Complice account. For a copy of what you signed, ask {business}." (English and
  Québec French), with no form, and the renew request is refused.
- **Tests:** `QaLoopRound1Tests.LR1_02_...` and `QaLoopRound1DataTests` (a real closure); browser path "Close the
  business" now opens the last signing link and expects the message and no form.

### LR1-03 (Major): contract links after closure

- **Steps:** send a contract for signature, close the business, open the contract link: it could still be signed.
- **Cause:** `tenant.Tenant_Archive` expired signing tokens but not contract tokens.
- **Fix:** the closure also expires unused contract links (except the "copy" links, which let a party download the
  final copy).
- **Test:** `QaLoopRound1DataTests.LR1_03_...` creates a contract and its link, closes the business and expects no
  open link (it failed before the fix).

### LR1-01 (Minor): very large file upload

- **Steps:** on Training, Subcontractors, Posters, Signatures (paper), Policy document, Business logo, Contracts or
  Import employees, choose a file over about 28 MB and send.
- **Cause:** the server refuses a request body over its limit before the page code runs; the anti-forgery check then
  fails and the error page says "Something went wrong" instead of the size message.
- **Fix:** every file field carries its limit and its message (`data-max-bytes`, `data-too-large`); the page script
  shows the message under the field and does not send the form.
- **Tests:** `QaLoopRound1Tests.LR1_01_...` (every file field has both attributes); browser path "Contracts: upload
  refusals" chooses a 10 MB + 1 byte file and expects the message on the same page.

### LR1-04 (Minor): French spaces in the tool result email

- **Steps:** on the Québec site, a free tool (for example "Quelles règles s'appliquent"), email the result; read the
  text version: "Source officielle : ..." and « 6 à 9 » had ordinary spaces, which can break a line before ":".
- **Cause:** `ToolResultEmailer.ToText` collapsed white space with `\s+`, which in .NET also matches U+00A0.
- **Fix:** collapse every white space except U+00A0 and U+202F.
- **Test:** `QaLoopRound1Tests.LR1_04_...` applies the method's pattern to a French line.

## Seen, not fixed (not bugs, or left to others)

- Trial welcome email: "Envoyer une politique à signer" opens the policies list, not the send screen (wording or link
  choice; for the UI reviewer).
- Proof binder, poster table: narrow gap between columns (looks only).
- A link opened in the same second as the closure can still read as valid once: the closure time is stored to the
  second. Negligible.
- Checked and fine: every app page EN/FR, ON/QC, 390 px and 1440 px (no overflow, no console error, no Ontario link
  on the Québec site); error pages in the right language; employee form validation; double tap on Add makes one row;
  province redirect; binder PDF with accents and long names; free plan actions lead to billing without errors; email
  links point to the right site.

## Results

- Unit tests (COMPLICE_TEST_DB = Complice_Dev6): 3 full runs at the end, 1361 of 1361 each, no deadlock.
- Browser paths (`scripts/e2e-check.ps1 -Database Complice_Dev6`): every path passed, with the two new steps.
