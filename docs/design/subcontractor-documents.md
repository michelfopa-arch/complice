# Contractor documents: design sketch

Status: sketch, not scheduled. Proposed for after launch (roadmap phase G). Author: Winston (architect), 2026-12-13.
Research: docs/research/subcontractor-documents-2026-12.md (Mary). Grounded in the repo as of 2026-12-13; anything
marked "from memory" was not checked in the repo.

Goal: a business records the contractors it hires, Complice tells it which documents protect it and when (per
province, sourced), stores the files, and reminds the owner before a document lapses or when a contract ends without
its proof. The contractor sends documents through a link, never an account.

## The finding that shapes the design

The owner's idea was "expiry checks". The research shows two different shapes of rule:

| Shape | Example | What the app tracks |
|---|---|---|
| **Per contract, at an event** | Québec CNESST Attestation de conformité: requested at the **end** of each contract; only it releases the client (CNESST leaflet DC100-2037-4, 2026-09). Revenu Québec attestation: verified by the 10th day after work starts. Agency permit: checked when the agency is retained. | A **contract** (engagement) with start and end dates; a requirement is due relative to those dates. |
| **Expiring document** | Ontario WSIB clearance (up to 90 days, most end on the 20th of Feb/May/Aug/Nov); RBQ licence (annual dues); Revenu Québec attestation (end of month of issue + 3 months); insurance certificate (policy term). | A **document** with `ExpiresOn`; due again before it lapses while a contract is active. |

So the model is contractor → contract → requirement → document, and the rule data says which shape each document
type has. An expiry-only design would get Québec, the first market, wrong.

## What already exists and is reused

- `IFileStore` with relative keys (AD-8), Local now, Azure Blob later; `ClosedBusinessPurge` deletes a closed business's
  folder; `BusinessExport` exports every `...FileKey` column with its file.
- `auth.SigningToken` pattern: only the SHA-256 of a link token, outside RLS, looked up before the business is known;
  `Pages/Sign.cshtml.cs` with rate limit `"signing"`.
- `tenant.TrainingRecord` pattern: `FileKey/FileName/ContentType` triple with a check constraint, soft removal
  (`RemovedUtc`), rows never deleted.
- Weekly reminder: `ReminderWorker` (every 30 min, 8:00 to 17:00 Ontario time) → `ReminderService` → `ReminderDigest`
  (already carries `Training`, `NewHires`, `Complaints` lists). A new list is added the same way.
- Plan check 50060 PLAN_REQUIRED in procedures (as `ComplaintCase_Save`, `Invitation_Create`).
- Binder PDF (QuestPDF) and the jurisdiction split (each province its own seed, its own domain).

## Decisions

| # | Decision | Why |
|---|---|---|
| 1 | Document types are stable rule metadata in `rules.ContractorDocumentType`, one row per jurisdiction and type; the rule (shape, trigger, validity, conditions, verify URL, source URL) is a JSON column; names and help text in EN/FR columns. | CLAUDE.md: stable metadata may be JSON. Nothing filters or totals on the inside of the rule. Québec and Ontario rows are separate seeds. |
| 2 | Everything a business owns is in ordinary columns under RLS: `tenant.Contractor`, `tenant.ContractorContract`, `tenant.ContractorDocument`. Dates (`DueOn`, `ExpiresOn`, `VerifiedOn`) are columns. | They are filtered (what is due), tenant-secured, and drive reminders. |
| 3 | The requirement list for a contract is **computed** from the rules and the contract's facts (province, construction yes/no, agency yes/no, value reaches $25,000 yes/no), not stored. Only documents and the owner's "not applicable, because..." choices are stored. | A rule correction then fixes every business at once, as `rules.Obligation` already does. |
| 4 | Verification is **the owner's statement**, never ours: "I checked on the official service on <date>", with an optional confirmation number. We link to the official service (MonEspace CNESST, Mon dossier Revenu Québec, RBQ register, WSIB Quick access clearances, ESA locator). No scraping, no automated lookups. | Revenu Québec's mandatory check requires the contractor's own login; scraping government sites is brittle and against their terms (from memory); a false "verified by Complice" is worse than none. |
| 5 | Wording never says "you are protected". It says what the source says ("only the end-of-contract attestation releases you", CNESST) and shows the source. | Information, not advice; a tracker cannot release anyone from liability. |
| 6 | The contractor uploads through a personal link: `auth.ContractorUploadToken`, one per contract (or per contractor for Ontario renewals), 30 days, reusable until the owner closes it. No account, no password, no list of other documents shown. | CLAUDE.md: outsiders use links, never accounts. A renewal needs several visits. |
| 7 | Files: PDF, JPEG, PNG only, sniffed by magic bytes (not the extension), 10 MB max, stored under `tenants/{tenantPublicId}/contractors/{contractorId}/{documentId}.{ext}`, served to signed-in users of that business only, with `Content-Disposition: attachment`. Malware scanning: Defender for Storage when on Azure (cost to check by DevOps). | Files come from outsiders; same storage path rules as AD-8. |
| 8 | Reminders: owner only, in the existing weekly email; no automatic email to the contractor in v1. The owner presses "Ask for it" to send the link (one email, transactional, on the business's behalf). | Keeps the weekly email the single habit; avoids us mailing third parties on a schedule (CASL, to check, from memory). |
| 9 | Paid plans and the trial only (50060 PLAN_REQUIRED on create). Free plan sees the guide. No new price. | Mary: plain tracking is free elsewhere; the value is retention inside the plan. |
| 10 | Retention: a document stays while the contract is open and for a period after its end set in the rule JSON (default 6 years, **from memory**, lawyer to confirm the CNESST prescription); then the file is deleted and the row keeps only dates. Removing a contractor archives it (soft). | Law 25/PIPEDA: keep personal information no longer than needed; proof must outlive the contract. |
| 11 | Scope stop: no bids, no payment holds, no prequalification questionnaires, no audits, no OCR. | That is Cognibox/Avetta territory and another buyer. |

## Data model (sketch)

```sql
-- rules.ContractorDocumentType: a document a business may need from a contractor, per jurisdiction.
CREATE TABLE [rules].[ContractorDocumentType]
(
    [JurisdictionCode] CHAR(2)        NOT NULL,     -- 'QC' or 'ON'
    [DocTypeCode]      VARCHAR(40)    NOT NULL,     -- 'cnesst_attestation', 'arq', 'rbq_licence', 'agency_permit', 'wsib_clearance', 'insurance'
    [NameEn]           NVARCHAR(200)  NOT NULL,
    [NameFr]           NVARCHAR(200)  NOT NULL,
    [HelpEn]           NVARCHAR(MAX)  NOT NULL,     -- what it is, who requests it, where; "## / -" format like templates
    [HelpFr]           NVARCHAR(MAX)  NOT NULL,
    [RuleJson]         NVARCHAR(MAX)  NOT NULL,     -- see below; ISJSON check
    [SourceUrl]        NVARCHAR(400)  NOT NULL,     -- official source, shown on the page
    [VerifyUrl]        NVARCHAR(400)  NULL,         -- official verification service
    [SortOrder]        INT            NOT NULL,
    CONSTRAINT [PK_ContractorDocumentType] PRIMARY KEY ([JurisdictionCode], [DocTypeCode]),
    CONSTRAINT [CK_ContractorDocumentType_Rule] CHECK (ISJSON([RuleJson]) = 1)
);
```

`RuleJson` examples (values from the research, all to be checked by the lawyer before seeding):

```json
{ "shape": "per_contract", "due": { "after": "contract_end", "days": 30 },
  "appliesWhen": { "contractorIsEmployer": true },
  "keepYearsAfterEnd": 6 }                                  // QC cnesst_attestation; keep period FROM MEMORY

{ "shape": "per_contract", "due": { "after": "work_start", "days": 10 },
  "appliesWhen": { "construction": true, "valueAtLeast": 25000 },
  "expires": { "kind": "end_of_month_plus_months", "months": 3 } }   // QC arq

{ "shape": "expiring", "renewBeforeDays": 14,
  "expires": { "kind": "quarterly_on_day", "day": 20, "months": [2, 5, 8, 11] },
  "appliesWhen": { "construction": true }, "recommendedOtherwise": true }   // ON wsib_clearance
```

```sql
CREATE TABLE [tenant].[Contractor]                    -- one business or self-employed person the tenant hires
(   [ContractorId] INT IDENTITY PRIMARY KEY, [TenantId] INT NOT NULL,
    [Name] NVARCHAR(200) NOT NULL, [BusinessNumber] NVARCHAR(40) NULL,   -- NEQ or BN, optional
    [IsSelfEmployed] BIT NOT NULL, [IsAgency] BIT NOT NULL,
    [ContactEmail] NVARCHAR(254) NULL, [ArchivedUtc] DATETIME2(0) NULL, ... audit columns );

CREATE TABLE [tenant].[ContractorContract]            -- one job or service agreement
(   [ContractId] INT IDENTITY PRIMARY KEY, [TenantId] INT NOT NULL, [ContractorId] INT NOT NULL,
    [JurisdictionCode] CHAR(2) NOT NULL,              -- where the work is done
    [Description] NVARCHAR(200) NOT NULL, [StartOn] DATE NOT NULL, [EndOn] DATE NULL,
    [IsConstruction] BIT NOT NULL, [ValueAtLeast25k] BIT NOT NULL,      -- a yes/no, not the amount: less to keep
    [ClosedUtc] DATETIME2(0) NULL, ... );

CREATE TABLE [tenant].[ContractorDocument]            -- a file or a recorded check; rows never deleted
(   [DocumentId] INT IDENTITY PRIMARY KEY, [TenantId] INT NOT NULL, [ContractorId] INT NOT NULL,
    [ContractId] INT NULL,                            -- null for contractor-wide documents (licence, insurance, clearance)
    [JurisdictionCode] CHAR(2) NOT NULL, [DocTypeCode] VARCHAR(40) NOT NULL,
    [IssuedOn] DATE NULL, [ExpiresOn] DATE NULL,
    [VerifiedOn] DATE NULL, [VerifiedByUserId] INT NULL, [VerificationRef] NVARCHAR(100) NULL,
    [NotApplicableReason] NVARCHAR(400) NULL,         -- the owner's "does not apply, because..."
    [FileKey] NVARCHAR(400) NULL, [FileName] NVARCHAR(200) NULL, [ContentType] VARCHAR(100) NULL,
    [Source] VARCHAR(10) NOT NULL,                    -- 'owner' or 'link'
    [FileDeletedUtc] DATETIME2(0) NULL,               -- retention purge removed the file, the dates stay
    [RecordedUtc] ..., [RemovedUtc] ..., ... ,
    -- FileKey/FileName/ContentType all null or all set, as tenant.TrainingRecord
);

-- auth.ContractorUploadToken: like auth.SigningToken (hash only, outside RLS), plus ContractId NULL,
-- the list of requested DocTypeCodes (JSON: what the page asks for), ExpiresUtc (30 days), ClosedUtc.
```

All tenant tables get the RLS predicate (`Security/TenantIsolation.sql`) and indexes on
(`TenantId`, `ContractorId`) and (`TenantId`, `ExpiresOn`).

## Reminders

- `ReminderDigest` gets `IReadOnlyList<ContractorAlert> Contractors` with kinds: `Expired`, `ExpiringSoon` (within the
  rule's `renewBeforeDays`, default 30), `DueAfterEnd` (contract ended, end-of-contract proof missing), `DueAfterStart`
  (Revenu Québec 10-day check missing), `Requested` (link sent, nothing back after 7 days). `ItemCount` and `IsEmpty`
  count them; the email lists the contractor's name, the document and the date, never file contents.
- Computed by one procedure `tenant.ContractorAlerts_List` from contracts, documents and the rule JSON
  (`OPENJSON`), so the weekly run stays one query per business.
- The calendar feed (`auth.CalendarFeed`, existing) can show expiry and due dates later (not v1).

## What the contractor sees (the link)

1. The business's name and logo, the language of the link (FR for Québec by default), the documents asked for, each
   with one line on what it is and where to get it (the official service link).
2. One upload per document, expiry date field when the type expires, a typed name "sent by", nothing else.
3. Confirmation page. The owner gets "documents received" in the app (and in the next weekly email); the owner still
   records the verification (decision 4).

Rate limit `"signing"`; the token page shows nothing already uploaded (a forwarded link leaks nothing).

## Province rules

- Québec seed: `cnesst_attestation` (per contract, end), `cnesst_validation` (optional, start), `arq` (construction,
  $25,000), `rbq_licence` (construction, expiring yearly), `ccq_letter` (construction, optional), `agency_permit` and
  `arq` for agencies, `insurance` (optional, expiring).
- Ontario seed: `wsib_clearance` (expiring, quarterly; required in construction, recommended otherwise),
  `esa_licence` (electrical work), `insurance` (optional).
- A contract's jurisdiction is where the work is done. Québec content stays on the Québec domain; each seed cites its
  own sources. The rule texts go through the lawyer before seeding (docs/legal-review.md, when scheduled).

## Privacy (Law 25 / PIPEDA)

- These are business documents, but for a self-employed contractor the name, address, NEQ and licence are personal
  information. The business is the organization responsible; Complice processes on its behalf (as for employees).
- Collect the minimum: no SIN, no amount (only "at least $25,000"), no bank data. The upload page says why the
  business asks and who sees the file.
- Retention per decision 10; the export includes the files; closing the business purges the folder (existing).
- The Law 25 policy template's list of personal information categories gets a "contractors" line (later, with the
  lawyer).

## Stories (one developer)

| # | Story | Size |
|---|---|---|
| 1 | Free guides QC and ON: "Hiring a contractor: the documents that protect you" (content from Mary's sources, lawyer-checked), with the obligation quiz question "Do you hire contractors or an agency?" | S |
| 2 | Rules seed: `rules.ContractorDocumentType` for QC and ON, JSON schema test (every row parses, every source URL set) | S |
| 3 | Contractors page: contractors and contracts, computed requirement list, owner uploads files and records checks, "not applicable" with reason; plan check | M |
| 4 | Reminders: `ContractorAlerts_List`, digest section EN/FR, tests for each alert kind and the quarterly WSIB date | S |
| 5 | Contractor upload link: token table, "Ask for it" email, public upload page with file sniffing and limits, received notice | M |
| 6 | Binder section, business export, retention purge job, Law 25 template line | S |
| 7 | Browser path step and accessibility pass for pages 3 and 5 | S |

Total: about L (2 M + 5 S), roughly two to three weeks for one developer [ESTIMATE]. Stories 1 and 2 can go first and
alone; 3 + 4 are the first useful release; 5 is the second.

## Risks

| Risk | Mitigation |
|---|---|
| A wrong rule tells an owner they are covered when they are not | Wording from decision 5; lawyer review before seeding; "Report a problem" (#43) on every rule; rules as data, fixed once for all. |
| False assurance from a stored file (a forged or expired document) | The app never says "verified"; the owner records the check on the official service; link shown next to every document. |
| Malware or illegal content uploaded by an outsider | Type sniffing, size limit, download-only serving, Azure malware scanning; links expire and can be closed. |
| Scope creep into construction contractor management | Decision 11; measure before adding anything. |
| Low use: a neighbouring topic for an HR-compliance buyer | Guide and quiz question first (Mary's demand test); build 3 + 4 only if the signal is there. |
| Revenu Québec and LégisQuébec pages unreadable by our tools; rules change | Manual reading by a person for the seed; the law watch agent (#44) gets these sources when it is built. |
| Email deliverability and consent when mailing contractors | Owner-triggered only; one email per press; unsubscribe not needed for a transactional request, to confirm with the lawyer (from memory). |

## Winston's recommendation

- **Build: yes, but after launch** (phase G). Before launch only story 1 (guides + quiz question), if the content
  calendar has room; it costs no schema and tells us whether Québec employers care.
- **Smallest first version**: stories 2, 3, 4: Québec per-contract CNESST attestation, agency permit, ARQ/RBQ for
  construction, Ontario WSIB clearance expiry; owner uploads; weekly reminders. Size M+S+S.
- **Success**: 20% of paying Québec businesses record a contractor within 60 days of release; 60% of ended Québec
  contracts get an attestation uploaded or marked not applicable within 30 days of the reminder; those businesses churn
  less than the rest after 6 months; zero rule corrections reported as "said I was covered when I was not". Below 5%
  adoption after 90 days: stop at v1 and do not build the upload link.
