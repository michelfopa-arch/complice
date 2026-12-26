# #93 Proof that holds up: technical design

> **Director decisions (2026-12-15):** approved as written, with one change: the locked immutability policy on the nightly sealed copies is **7 years**, the same as the long-term database backups (P7Y); the copies hold fingerprints only, no personal data. Hash chain instead of SQL ledger tables: approved. Receipts as email attachments and the paper record notice: approved. Order: slice 4 (activity log and chain) starts now; slices 1 and 2 start after the inspector-speed fixes are merged, since they touch the same pages.

> **Director addition (2026-12-15), staff without email:** slice 2 also lets the owner print the receipt (or show it to photograph) to hand to the employee, and the paper sheet flow tells the owner to give the employee a copy of the signed sheet. The activity log records the channel (QR on the person's own phone vs owner's device vs paper) so the proof says which it was. SMS links are not built now: during the pilots we count employees without email; if the share is high, SMS is designed then (cost, Canadian number registration, anti-spam rules).

Status: design ready, build in the order of [Slices](#slices-in-build-order). Author: Winston (architect), 2026-12-15.
Input: Director decision 2026-12-15 (roadmap #93), with the addition of the same day (signature certificate).
Builds on [#87](fast-adoption-and-signing.md) and [#45 activity log](45-activity-log.md), based on the repo at b3f0de6.
Anything marked **from memory** was not checked against an official text or a running server today.

## The short version

1. **Signature certificate (owner).** A one-page PDF per signature, printed by the owner from the employee page and the
   policy page, with the exact text signed as an annex and as a `.txt` file whose SHA-256 is the fingerprint. The
   owner can prove a signature without calling us.
2. **Receipt (employee).** After an online signature, the employee gets one email per signing session, in their own
   language, from the business's province domain, with **attachments**: a receipt PDF (details and exact text) and the
   exact text as `.txt` per policy. No durable link. The same receipt can be downloaded on the signing page's last
   screen (the only copy for staff with no email). Paper signatures with an email on file get a short **record notice**
   with the same attachments, so the employee can object to a record they did not make.
3. **Tamper evidence: our own hash chain, not SQL ledger tables.** The activity log is the business's journal; each
   entry holds the fingerprint of the proof row it records and of the entry before it. Once a day, the last fingerprint
   of every business is written to an Azure blob container with a locked immutability policy. Ledger tables keep
   deleted rows forever, which breaks our closing purge (Law 25 and our terms), and existing tables cannot be converted.
4. **Activity log (#45, moved up)** as designed in 45-activity-log.md, plus the chain columns and the signing events
   listed below. Kept exactly as long as the proof: while the business exists, purged with it.
5. Seven slices, smallest first: certificate, receipt download, receipt email, chained log, owner page and binder,
   daily digest, remaining log writers. About 3 to 4 weeks of one developer.

## 1. Signature certificate and receipt (one PDF builder, two audiences)

### What exists

- `tenant.Acknowledgment.DocumentHash` = SHA-256 of `TemplateRenderer.ToPlainText(document)` encoded in UTF-8
  (`EmployeeData.HashDocument`, `Pages/Sign.cshtml.cs:165`). So the plain text, saved as a UTF-8 file with no BOM, hashes
  to the fingerprint with any standard tool (`certutil -hashfile x.txt SHA256`, `shasum -a 256 x.txt`). This is the
  whole verification story, and a court can follow it: "run this common tool on this file, you get the number in
  the record".
- QuestPDF in `Complice.Core/Binder/BinderDocument.cs`; province branding in `EmailBrand`.
- `ops.EmailOutbox` has **no attachments**; `IEmailSender`/`EmailMessage` neither (ACS, SMTP, File senders).

### New code: `Complice.Core/Proof/`

- `ProofText.Build(adoptedPolicy, culture)`: the exact plain text (the same call the signing page hashes). A test
  asserts `SHA256(UTF8(ProofText)) == DocumentHash` for every template in both languages, so the annex can never drift
  from what was signed. If a renderer change ever alters the text of an old adoption, this test catches it; the
  certificate also refuses to print an annex whose hash does not match and says so (it never prints a wrong text).
- `ProofDocument` (QuestPDF, reusing the binder's styles): page 1 = the facts, page 2+ = annex "Exact text signed".
  Two modes:

| Shown | Certificate (owner) | Receipt (employee) |
|---|---|---|
| Business, employee name on file, typed name | yes | yes |
| Policy title, template code and version (or "own policy"), adoption date | yes | yes |
| Signed date and time (Toronto time and UTC), language | yes | yes |
| How: emailed link to `d…@example.com` on date / reminder / renewed link / link or QR shown by {user} / paper sheet dated {SignedOn}, recorded by {user} on {date}, scan attached yes or no and its SHA-256 | yes (address masked) | yes (own address in full) |
| Quiz: questions and answers given | yes | yes |
| IP address and browser (user agent) | yes | no (not useful to the employee; less personal data in mailboxes) |
| SHA-256 fingerprint, full 64 hex | yes | yes |
| Journal entry number and fingerprint (from slice 4 on) | yes | yes |
| "How to check": save the annex text file, run the tool, compare | yes | yes |
| Footer: "Information, not legal advice"; generated on {date} by Complice | yes | yes |

- File name `signature-{employee}-{policy}-{yyyyMMdd}.pdf` and `signed-text-{first 8 hex}.txt`; the certificate page
  offers both (a zip is not needed).

### Receipt email: decision and why

**Attachments (PDF + `.txt`), not a durable link.**

| Criterion | Attachment | Durable link |
|---|---|---|
| Employee keeps it after leaving | yes, it is in their mailbox and can be forwarded | no: it dies when the business closes (purged 30 days after closing) or the record is removed |
| Independent copy outside Complice (proof value) | yes: a copy we cannot change afterwards | no: the link shows what the database says today |
| Privacy | the email holds the policy text (not secret) and the person's own data; no IP | a bearer link to personal data that lives for years |
| Size | 50 to 200 KB a policy (text-only PDF), well under provider limits (ACS about 10 MB, **from memory**) | tiny |
| Deliverability | small PDF and text attachments in a transactional email from an SPF/DKIM/DMARC domain are normal; slight spam-score cost | best |

Deliverability mitigations: no tracking, plain and HTML body, one link only (the province site), From the province
address (`EmailOutbox.JurisdictionCode`), attachments only `application/pdf` and `text/plain`. Watch
`ops.Admin_FailedEmails` after the first week.

Work email risk: if the address on file is a work mailbox, the employee loses it on leaving. The email and the last
signing screen say "Save this receipt or forward it to a personal address." We do not ask for a personal address
(simple sign-in rule; less data).

When: **one email per signing session**, not per policy. A per-person link often signs 3 policies in a row.
`ops.ReceiptDue (SigningTokenId PK, TenantId, DueUtc)` (no personal data, outside RLS like `auth.SigningToken`) is
upserted at each signature with `DueUtc = now + 20 min`, and set to now when the link is finished. The
`ReminderWorker` pass (every 30 min) picks due rows, opens a tenant connection, builds one email with one receipt PDF
covering every unreceipted signature through that link and one `.txt` per policy, queues it, and deletes the due row.

To whom: the employee's current email; none → no email (the download on the last screen remains). Language: the
email in `Employee.PreferredCulture`; each annex in the language signed (`Acknowledgment.Culture`).

Paper signatures: **yes, a record notice** when the employee has an email: "{Business} recorded in Complice that you
signed {policy} on paper on {date}. If this is not right, tell {business}." Same attachments (fingerprint of the text in
the language recorded). Why: the employer, not the employee, makes a paper record; telling the employee is the
cheapest guard against a record made up after the fact. Queued directly by `PaperSignature_Record` /
`_RecordSheet` (one notice per sheet). No notice for a removal.

Data:
- `ops.EmailAttachment (EmailAttachmentId, EmailOutboxId FK, FileName, ContentType, Content VARBINARY(MAX))`;
  content deleted once the email is sent or failed (regenerable), rows deleted with the email by `Retention_Purge`.
  `EmailMessage` gains `IReadOnlyList<EmailAttachmentData>? Attachments`; ACS, SMTP and File senders attach them.
- `tenant.SignatureReceipt (TenantId, AcknowledgmentId NULL, PaperSignatureId NULL, SentTo, QueuedUtc, EmailOutboxId)`,
  under RLS (filter and both block predicates), exported, purged with the business: proof that a copy was given, and
  shown on the certificate ("receipt emailed to … on …").

## 2. Tamper evidence

### Option A: SQL Server ledger tables (evaluated, not recommended)

Checked today on Microsoft Learn (ledger overview, limits, updatable and append-only pages, updated 2026-10-19):
- Supported on SQL Server 2022 and later, Azure SQL Database and Managed Instance; Linux listed. No edition limit is
  stated; **Express support is from memory** (believed yes: ledger is in all 2022 editions).
- Append-only ledger tables block UPDATE and DELETE. Updatable ledger tables allow them but keep every earlier
  version in a history table. A dropped ledger table is renamed and **kept** in the database. TRUNCATE and partition
  switching are not supported.
- Existing tables **cannot be converted**; data must be copied to a new ledger table, and a ledger table can never go
  back.
- Automatic digest storage: Azure SQL and SQL Server 2022, to immutable Azure blob storage, Azure Confidential Ledger
  or on-premises WORM.

Why it does not fit:
- **Purge.** `Tenant_Purge` deletes a closed business's signatures 30 days after closing, as our terms promise. With
  an updatable ledger table the deleted rows (typed names, IP addresses) stay in the history table for good, and the
  "dropped table" path keeps them too. Append-only cannot delete at all. That contradicts Law 25 and our own terms.
- **PaperSignature is updated** (`RemovedUtc`), so it would need an updatable table with the same problem.
- **DACPAC.** Converting means a copy migration of live proof tables; DacFx rebuilds a table on some column changes,
  which a ledger table refuses. Every later schema change of these tables becomes risky. SSDT/Microsoft.Build.Sql
  support of `LEDGER = ON` is **from memory** (believed supported since DacFx 161).
- **Explaining it.** "Microsoft's ledger" is harder to show a judge than a file and a common hash tool.
- Cost: no licence cost; history tables grow with every update.

If the Director ever wants it, verify before deciding:
1. On `.\SQLEXPRESS` and in the CI container (`mcr.microsoft.com/mssql/server:2022-latest`):
   `CREATE TABLE dbo.L (Id INT) WITH (SYSTEM_VERSIONING = ON, LEDGER = ON);` then delete a row and read the ledger view.
2. In a scratch copy of `Complice.Database.sqlproj`: declare that table, `dotnet build`, publish to a scratch database
   with `db-publish.ps1 -Database Complice_Scratch`, then change a column and publish again.
3. `EXEC sys.sp_verify_database_ledger_from_digest_storage` on Azure (**from memory**; the verification page was not read).

### Option B: our own hash chain on the activity log, plus a daily sealed digest (recommended)

How it reads in court: "Every event in the business's journal is numbered and carries the fingerprint of the event
before it, like the numbered pages of a bound register. Every night the last fingerprint of each register is copied
into storage that nobody, Complice included, can change or delete for 7 years. Changing an old entry changes every
fingerprint after it and no longer matches the sealed copy. The employee also holds an emailed copy of each receipt."

Design:
- `ops.ProofChainHead (TenantId PK, LastSeq INT, LastHash BINARY(32), UpdatedUtc)`: outside RLS (only ids and hashes, no
  personal data), so the nightly digest can read every business without a tenant session. Row created by
  `Tenant_Create`; a post-deployment script adds missing rows for existing businesses.
- `tenant.ActivityLog` (45-activity-log.md) gains `Seq INT NOT NULL` (unique with `TenantId`), `RecordHash BINARY(32) NULL`
  (fingerprint of the proof row the entry records), `PayloadHash BINARY(32) NOT NULL`, `PrevHash BINARY(32) NOT NULL`,
  `EntryHash BINARY(32) NOT NULL`.
- `tenant.Activity_Record`, in the caller's transaction, just before COMMIT: `UPDLOCK` on the head row; `Seq = LastSeq + 1`;
  `PayloadHash = SHA-256` of the canonical payload; `EntryHash = SHA-256(PrevHash || Seq || PayloadHash)`; update the head.
  Separating the payload hash means a later Law 25 erasure of `Detail` (for example an invited person's email) can
  blank the text and keep the chain valid. (2026-12-21: that alone was not enough, the payload hash includes `Detail`;
  see [journal-erasure-2026-12-21.md](journal-erasure-2026-12-21.md) for the erasure entry that solves it.)
- Canonical form (version `v1`, written once in this document and in `ProofChain.cs`): fields in a fixed order, each
  written as `{length}:{value}`, joined by `|`; NULL is `-`; dates `yyyy-MM-ddTHH:mm:ssZ`; binary as lowercase hex;
  hashed with `HASHBYTES('SHA2_256', @s)` on NVARCHAR, so **UTF-16LE** bytes (C# `Encoding.Unicode`). Genesis `PrevHash`
  is 32 zero bytes. Length prefixes make the form unambiguous whatever a value contains.
- `RecordHash` of an `Acknowledgment`: the canonical form of all its columns. Of a `PaperSignature` record: all its
  columns at insert plus the new column `FileHash BINARY(32) NULL` (SHA-256 of the scan, computed when uploaded; a
  swapped blob file is then visible). Of a removal: id, `RemovedUtc`, `RemovedByUserId`.
- `ProofChain.Verify(entries, proofRows)` in C# (about 60 lines, readable by an expert witness): recomputes every
  payload, entry and record hash and reports the first break.
- Nightly `ProofDigestWorker` (in `RetentionWorker`'s daily pass): reads `ops.ProofChainHead`, writes
  `digests/yyyy/MM/dd.json` = `{ version, generatedUtc, previousDigestSha256, heads: [{tenantId, seq, hash}] }` to the
  container `proof-digests`, and stores the date, blob name and SHA-256 in `ops.ProofDigest`. Each digest names the one
  before it, so the digests form their own chain.
- Azure: `azure-provision.ps1` (DevOps) creates `proof-digests` with version-level immutability and a **locked**
  time-based retention policy of 7 years (account is Standard_GRS; immutability on GRS is fine, **from memory**; a
  locked policy cannot be shortened, so test it on a scratch container first). The app's identity gets write-only
  use (Storage Blob Data Contributor scoped to that container; it cannot delete while the policy holds). Locally and in
  CI the digest goes to a folder (no immutability), tested with a fake store.
- Purge: `Tenant_Purge` deletes the business's `ActivityLog` rows and its `ProofChainHead`. Digests keep only the tenant
  number, a count and a hash: no personal data, so keeping them 7 years is fine.
- Restores: a point-in-time restore rewinds chains behind the latest digest. The verifier reports "entries after N not
  present, last digest {date}" as a **gap**, not as tampering; the restore drill (docs/ops/) records each restore in
  `ops.ProofDigest` with a note.

Cost: a few KB of blob a day (under one cent a month); one extra locked row update per logged action (the busiest
business makes a few thousand a year). Works the same on Express, the CI Linux container and Azure SQL: plain T-SQL.

## 3. Activity log (#45, moved up)

Built as 45-activity-log.md says (table, `Activity_Record` in the same transaction, codes not sentences, actor kinds,
RLS, export, owner-only page, binder section of 12 months without complaint and incident rows, no backfill), with
the chain columns above and these signing events, all in slice 4:

| Action | Written by | Actor | Subject / Detail; RecordHash |
|---|---|---|---|
| `link.sent` | `SigningBundle_Send`, `NewHirePack_Send` (one row per person) | user | employee / channel `email`, number of policies |
| `link.reminded` | `StaffReminder_Send` | system | employee / `3d` or `7d` |
| `link.renewed` | `SigningLink_Renew` | employee | employee |
| `link.shown` | `SigningLink_Create` (link or QR), `SigningLink_Continue` | user (employee for continue) | employee |
| `policy.signed` | `Acknowledgment_Sign` | employee | adopted_policy / code vX, language; Acknowledgment hash |
| `paper.recorded` | `PaperSignature_Record`, `_RecordSheet` (one row per policy) | user | adopted_policy / code vX; PaperSignature hash |
| `paper.removed` | `PaperSignature_Remove` | user | paper_signature; removal hash |
| `receipt.sent` | `SignatureReceipt` queueing | system | employee / number of policies |
| `policy.adopted`, `policy.updated` | `Policy_Adopt` | user | adopted_policy / code vX; hash of the AdoptedPolicy row (text values) |
| `employee.archived`, `employee.restored` | `Employee_SetArchived` | user | employee |
| `employee.deleted` | reserved: no employee deletion exists today; the code is reserved so the first such feature logs itself | | |

Retention: identical to the proof (kept while the business exists, in the export, purged by `Tenant_Purge`; never in
`Retention_Purge`). Shown to the owner (page `/app/activity`, employee page) and in the binder, whose section ends with
"Journal checked on {date}: {n} entries, intact; last sealed copy {date}".

## Slices, in build order

Each slice: tests in `tests/Complice.Tests`, a browser path step when it adds a page, resx keys in both languages, the
Québec French editor checks new French, and `docs/legal-review.md` notes added by the Director.

| # | Slice | Size | Content | Key tests |
|---|---|---|---|---|
| 1 | **Signature certificate** | S | `Complice.Core/Proof/ProofText`, `ProofDocument` (certificate mode), page handler on the employee page and the policy page (owner and manager, tenant connection), `.txt` download. No database change: reads `Acknowledgment`, `PaperSignature`, `SigningToken` | hash of `ProofText` equals `DocumentHash` for every template EN/FR; a mismatch prints no annex; PDF contains fingerprint, masked address, IP; another business's signature id returns 404 |
| 2 | **Receipt on the last signing screen** | S | receipt mode of `ProofDocument`; "Download your receipt" on the "All signed" screen and after each signature, while the link is valid | download only through the link's own signatures; no IP in the receipt |
| 3 | **Receipt and paper notice by email** | M | `ops.EmailAttachment`, `EmailMessage.Attachments` in the 3 senders, `ops.ReceiptDue`, `tenant.SignatureReceipt` (RLS, export, purge), worker step, paper notice from `PaperSignature_Record(Sheet)`, certificate line "receipt emailed" | one email per session of 3 signatures; FR employee gets FR email from the QC domain; no email address → nothing queued; attachment content cleared after send; isolation |
| 4 | **Activity log written, chained** | M | #45 slice 1 limited to the events above, chain columns, `ops.ProofChainHead`, `PaperSignature.FileHash`, `ProofChain.Verify`, journal entry shown on certificate and receipt | chain verifies after mixed events; editing one row in SQL is detected at that row; two parallel signatures give consecutive Seq; rollback writes no entry and leaves the head; purge removes log and head |
| 5 | **Owner page, binder section, check** | S | #45 slices 2 and 3, plus a "Check the journal" result on the page and in the binder | manager refused (50080); binder hides complaint/incident; tampered row shows "not intact" |
| 6 | **Daily sealed digest** | S | `ProofDigestWorker`, `ops.ProofDigest`, folder store locally, blob store in Azure; DevOps adds the container and locked policy to `azure-provision.ps1`; check compares with the latest digest | digest names the previous one; restored-database gap reported as a gap |
| 7 | **Remaining log writers** | S | #45 slice 4 (business, billing, team, complaint/incident) and the guard test that every writing procedure logs | guard test |

Why this order: 1 and 2 give owners and employees usable proof in days with no schema risk; 3 puts an independent
copy in the employee's hands (the strongest evidence we can add); 4 to 6 protect the records against us and against
errors; 7 completes #45. Slice 4 depends on nothing in 1 to 3 and can run in parallel in another worktree.

## Risks

| Risk | Mitigation |
|---|---|
| The plain text of an old adoption renders differently after a renderer change, so the annex no longer matches the stored hash | slice 1 test on every template; the certificate refuses a mismatched annex; renderer changes must keep the test green |
| Receipts land in spam or bounce | small attachments, province domain with SPF/DKIM/DMARC, watch failed emails the first week |
| Work email lost when the employee leaves | "save or forward" line; download on the last screen |
| Receipts to the wrong person (wrong address on file) | same address the link went to; it holds only that person's own signature and a non-secret policy |
| Chain lock serialises writes per business | one row update just before COMMIT; volumes are tiny |
| Restore looks like tampering | gap reported as such; restore noted in `ops.ProofDigest` |
| Locked immutability policy set wrong (cannot be shortened or removed) | test on a scratch container; Director approves the 7 years before locking |
| Complice insiders could rewrite a chain within the day before the digest | accepted; the window is under 24 hours and the receipts held by employees are outside our reach |
| Hash canonical form changes by mistake | versioned (`v1`), one golden test vector in the tests and in this document's companion `ProofChain.cs` comments |

## For docs/legal-review.md

The Director adds this to docs/legal-review.md. **All references are from memory**: no official text was opened
today (Légis Québec and ontario.ca refused automated reading on 2026-12-14; not retried).

- **Proof that holds up (roadmap #93, 2026-12-15).** What Complice now gives: (1) a signature certificate the owner
  prints (who, policy and version, date and time, how the link reached the person, language, quiz, IP address and
  browser, SHA-256 fingerprint, the exact text as an annex and as a text file whose SHA-256 equals the fingerprint);
  (2) a receipt emailed to the employee after each signing session, with the exact text attached, and a notice to the
  employee when the employer records a paper signature; (3) a journal of events where each entry carries the
  fingerprint of the one before, sealed nightly in storage that cannot be changed for 7 years. **Questions for the
  lawyer or notary:**
  1. Does the typed-name signature through a personal emailed link, with the records above, meet: Québec, Act to
     establish a legal framework for information technology, CQLR c. C-1.1, s. 5 and 6 (integrity of a document), s. 39
     (signature of a technology-based document); Civil Code of Québec, art. 2827 (what a signature is) and art. 2860
     (best evidence, the original); Ontario, Electronic Commerce Act, 2000, S.O. 2000, c. 17, s. 11 (electronic
     signatures); Evidence Act, R.S.O. 1990, c. E.23, s. 34.1 (electronic records, integrity of the system)?
  2. Do the hash chain and the sealed nightly copy help show integrity under C-1.1 s. 6 and 7 and Civil Code art. 2840
     (from memory: integrity presumed unless contested) and Evidence Act s. 34.1(5)-(6) (from memory: presumption of
     integrity of the electronic records system)? Is the certificate, printed from Complice, acceptable as a copy or
     a transfer of the record (C-1.1 s. 12 to 17), or should the owner also keep the export?
  3. Paper signature recorded by the employer: does the notice emailed to the employee strengthen it, and should
     the scan be required?
  4. The receipt goes to the address on file, often a work address the employee loses on leaving. Is that enough as
     "giving a copy", or should we ask whether to also send it to a personal address?
  5. Retention: signatures and the journal are deleted 30 days after a business closes its account (the owner gets the
     full export). Do employers' own retention duties (for example the 2 years after a harassment case in Québec,
     records under the Ontario OHSA) mean the closing email should say more about keeping the export? The nightly
     sealed copies keep only a business number, a count and a fingerprint for 7 years: confirm this is not personal
     information under CQLR c. P-39.1 and PIPEDA.
  6. Receipts and paper notices are transactional messages about a job task, with no unsubscribe link: confirm they
     are not commercial electronic messages under Canada's anti-spam legislation (S.C. 2010, c. 23).
