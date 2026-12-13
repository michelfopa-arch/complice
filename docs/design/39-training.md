# #39 Training employees take in the app: technical design

Status: design ready, after launch (roadmap phase G, size L). Author: Winston (architect).
Grounded in the repo as of 2026-12-13; anything marked "from memory" was not checked in the repo.

Goal: an employee opens a personal link (or its QR code), reads a short course in English or French, answers a quiz,
types their name, and the business gets proof: which exact course version, in which language, when, with which answers.
No employee account, ever. Everything stays local; media go through `IFileStore` (Local now, Azure Blob later).

## What already exists and is reused

- `rules.TrainingCourse` (per jurisdiction, `TrainingCode` → `ObligationCode`, `ValidMonths`, `EveryEmployee`) and
  `tenant.TrainingRecord` (completion, expiry, provider, optional file). The Training page, `TrainingStatus`,
  `TrainingOverview` and the binder's training section already read these.
- The signing flow: `auth.SigningToken` (only the SHA-256 of the token, outside RLS, looked up before the business is
  known), `Pages/Sign.cshtml.cs` (rate limit `"signing"`, language, logo, quiz), `tenant.Acknowledgment` (insert-only,
  `DocumentHash` of the exact text shown, `QuizJson` of questions and answers in the language read).
- `rules.TemplateVersion`: immutable published text in EN and FR, body format "## heading / - item / paragraph",
  rendered by `TemplateRenderer` into `DocumentBlock`s.
- `IFileStore` with relative keys (AD-8), QuestPDF for documents.

The design is "signing a policy, with sections and a quiz", and a completion feeds the existing `TrainingRecord`.

## Decisions

| # | Decision | Why |
|---|----------|-----|
| 1 | Course content is JSON in `rules.CourseVersion` (one column per language), immutable once published. | Stable metadata (CLAUDE.md); same rule as `TemplateVersion` (AD-6): a correction is a new version. |
| 2 | Each course belongs to one jurisdiction; Ontario and Québec courses are separate rows and separate seed files. | Québec content never comes from the Ontario domain. |
| 3 | A course points to an existing `rules.TrainingCourse` (`TrainingCode`). A completion inserts a normal `tenant.TrainingRecord` (Provider "Complice", no file). | Status, expiry, Training page, binder and export work unchanged. |
| 4 | Completion proof is `tenant.CourseCompletion`: version id, language, SHA-256 of the content shown, quiz questions + answers given, typed name, times, IP, user agent. Insert-only. | Same proof standard as `tenant.Acknowledgment`; "exact course version" is a foreign key plus a hash. |
| 5 | Personal link = new `auth.CourseToken`, one per employee per course, 30 days, reusable until completed, then used up. | Like `auth.SigningToken`, but a course takes longer than one sitting, so the page can be reopened. |
| 6 | The QR code is the same personal link drawn as a QR, printed or shown on screen for one person. No shared workplace QR. | A shared QR would need the employee to say who they are: that is an account in disguise. |
| 7 | Certificate PDF is generated on demand from the completion row and the version; not stored. | The inputs are immutable, so the PDF is reproducible; nothing to purge in the file store. |
| 8 | Media (images, video, captions) are global files in the store under `courses/{jurisdiction}/{course}/{version}/...`; the JSON names the key and its SHA-256. | The content hash then covers the media too: proof of exactly what was shown, even if a file is replaced later. |
| 9 | Pass rule: every quiz answer right, retries allowed, the explanation shown for wrong answers (same as the policy quiz). | Proven pattern (`PolicyQuiz`); the goal is understanding, not ranking. Score is still stored. |
| 10 | Paid plans and the trial only, checked when a link is created (50060 PLAN_REQUIRED). | Same rule as signing links (`SignatureRequest_Create`, `NewHirePack_Send`). |
| 11 | We do **not** build courses that replace a regulated certificate (Ontario worker awareness program, first aid, working at heights). | Those need an approved provider or the ministry's program (from memory: O. Reg. 297/13, WSIB first aid, CPO-approved heights). The free government course stays linked. |
| 12 | First course: instruction on the business's workplace harassment and violence policy. | Ontario requires information and instruction to workers on the harassment program (OHSA s. 32.0.7, cited in the repo's `harassment_policy` seed; the exact wording to be checked). It is the course every small employer needs and nobody gives them. |

## Data model

```sql
-- rules.Course: one course a business can send to its employees (roadmap #39). Per jurisdiction.
CREATE TABLE [rules].[Course]
(
    [JurisdictionCode] CHAR(2)      NOT NULL,
    [CourseCode]       VARCHAR(40)  NOT NULL,
    [TrainingCode]     VARCHAR(40)  NOT NULL,   -- the rules.TrainingCourse a completion proves
    [SortOrder]        INT          NOT NULL,
    [IsListed]         BIT          NOT NULL CONSTRAINT [DF_Course_IsListed] DEFAULT (1),
    CONSTRAINT [PK_Course] PRIMARY KEY CLUSTERED ([JurisdictionCode], [CourseCode]),
    CONSTRAINT [FK_Course_TrainingCourse] FOREIGN KEY ([JurisdictionCode], [TrainingCode])
        REFERENCES [rules].[TrainingCourse] ([JurisdictionCode], [TrainingCode])
);

-- rules.CourseVersion: one published text of a course. Immutable once published; the current version is the latest
-- PublishedOn <= today (rules.fn_Today), like rules.fn_CurrentTemplateVersion.
CREATE TABLE [rules].[CourseVersion]
(
    [CourseVersionId]  INT            IDENTITY (1, 1) NOT NULL,
    [JurisdictionCode] CHAR(2)        NOT NULL,
    [CourseCode]       VARCHAR(40)    NOT NULL,
    [VersionLabel]     VARCHAR(20)    NOT NULL,
    [PublishedOn]      DATE           NOT NULL,
    [Minutes]          INT            NOT NULL,           -- estimate shown to the employee
    [ContentEn]        NVARCHAR(MAX)  NOT NULL,           -- JSON, see "Content JSON"
    [ContentFr]        NVARCHAR(MAX)  NOT NULL,
    [ContentHashEn]    BINARY(32)     NOT NULL,           -- SHA-256 of ContentEn as stored (includes media hashes)
    [ContentHashFr]    BINARY(32)     NOT NULL,
    [ChangeSummaryEn]  NVARCHAR(1000) NULL,
    [ChangeSummaryFr]  NVARCHAR(1000) NULL,
    CONSTRAINT [PK_CourseVersion] PRIMARY KEY CLUSTERED ([CourseVersionId]),
    CONSTRAINT [UQ_CourseVersion_Label] UNIQUE ([JurisdictionCode], [CourseCode], [VersionLabel]),
    CONSTRAINT [FK_CourseVersion_Course] FOREIGN KEY ([JurisdictionCode], [CourseCode]) REFERENCES [rules].[Course] ([JurisdictionCode], [CourseCode]),
    CONSTRAINT [CK_CourseVersion_ContentEn] CHECK (ISJSON([ContentEn]) = 1),
    CONSTRAINT [CK_CourseVersion_ContentFr] CHECK (ISJSON([ContentFr]) = 1)
);

-- auth.CourseToken: a personal link to one course for one employee. Only the SHA-256 is stored. Outside RLS, like
-- auth.SigningToken: looked up before the business is known. Reusable until the course is completed (UsedUtc).
CREATE TABLE [auth].[CourseToken]
(
    [CourseTokenId]    INT           IDENTITY (1, 1) NOT NULL,
    [TokenHash]        BINARY(32)    NOT NULL,
    [TenantId]         INT           NOT NULL,
    [EmployeeId]       INT           NOT NULL,
    [JurisdictionCode] CHAR(2)       NOT NULL,
    [CourseCode]       VARCHAR(40)   NOT NULL,
    [CreatedUtc]       DATETIME2(0)  NOT NULL CONSTRAINT [DF_CourseToken_CreatedUtc] DEFAULT (SYSUTCDATETIME()),
    [ExpiresUtc]       DATETIME2(0)  NOT NULL,
    [FirstOpenedUtc]   DATETIME2(0)  NULL,               -- "started"; the only update besides UsedUtc
    [UsedUtc]          DATETIME2(0)  NULL,
    [CreatedByUserId]  INT           NOT NULL,
    CONSTRAINT [PK_CourseToken] PRIMARY KEY CLUSTERED ([CourseTokenId]),
    CONSTRAINT [UQ_CourseToken_Hash] UNIQUE ([TokenHash]),
    -- FKs to tenant.Tenant, tenant.Employee, rules.Course, auth.AppUser as in SigningToken
);

-- tenant.CourseCompletion: proof an employee completed one course version. Insert-only, never updated or deleted
-- (except by tenant.Tenant_Purge).
CREATE TABLE [tenant].[CourseCompletion]
(
    [CourseCompletionId] INT            IDENTITY (1, 1) NOT NULL,
    [TenantId]           INT            NOT NULL,
    [EmployeeId]         INT            NOT NULL,
    [CourseVersionId]    INT            NOT NULL,
    [Culture]            CHAR(2)        NOT NULL,          -- 'en' | 'fr'
    [ContentHash]        BINARY(32)     NOT NULL,          -- must equal CourseVersion.ContentHashEn/Fr for Culture
    [StartedUtc]         DATETIME2(0)   NULL,              -- CourseToken.FirstOpenedUtc
    [CompletedUtc]       DATETIME2(0)   NOT NULL CONSTRAINT [DF_CourseCompletion_CompletedUtc] DEFAULT (SYSUTCDATETIME()),
    [TypedName]          NVARCHAR(200)  NOT NULL,
    [QuizJson]           NVARCHAR(4000) NOT NULL,          -- [{question, answer, tries}] in the language read
    [Score]              TINYINT        NOT NULL,          -- right on the last try, out of QuestionCount
    [QuestionCount]      TINYINT        NOT NULL,
    [IpAddress]          VARCHAR(45)    NULL,
    [UserAgent]          NVARCHAR(500)  NULL,
    CONSTRAINT [PK_CourseCompletion] PRIMARY KEY CLUSTERED ([CourseCompletionId]),
    CONSTRAINT [CK_CourseCompletion_Culture] CHECK ([Culture] IN ('en', 'fr')),
    CONSTRAINT [CK_CourseCompletion_QuizJson] CHECK (ISJSON([QuizJson]) = 1)
    -- FKs to tenant.Tenant, tenant.Employee, rules.CourseVersion
);
CREATE INDEX [IX_CourseCompletion_Tenant] ON [tenant].[CourseCompletion] ([TenantId], [EmployeeId], [CourseVersionId]);
```

Change to `tenant.TrainingRecord`:
- add `[CourseCompletionId] INT NULL` with FK to `tenant.CourseCompletion`;
- make `[RecordedByUserId]` nullable, with `CHECK ([RecordedByUserId] IS NOT NULL OR [CourseCompletionId] IS NOT NULL)`
  (an employee is not an `AppUser`). Check every reader that assumes it is set (`TrainingRecord_List`, binder, export).

Why no attempt/progress table: progress is not proof. The page keeps the current section in the URL; the database
only learns about the start (`FirstOpenedUtc`) and the completion. Add one later only if owners ask "who is halfway".

### Content JSON (one document per language)

```json
{
  "title": "Workplace harassment and violence: our policy",
  "summary": "10 minutes. What harassment is, how to report it, what happens next.",
  "sections": [
    { "id": "what", "heading": "What counts as harassment",
      "body": "## ...\n- ...\nParagraph",                     // TemplateVersion body format, rendered by TemplateRenderer
      "media": { "kind": "video", "key": "courses/on/harassment/1.0/what.en.mp4", "sha256": "…",
                 "captions": "courses/on/harassment/1.0/what.en.vtt", "captionsSha256": "…",
                 "transcript": "Plain text of what is said" } }
  ],
  "quiz": [
    { "id": "report", "prompt": "…", "explain": "…",
      "choices": [ { "id": "a", "text": "…", "correct": true }, { "id": "b", "text": "…" } ] }
  ],
  "sources": [ { "title": "Occupational Health and Safety Act, s. 32.0.7", "url": "https://www.ontario.ca/laws/statute/90o01" } ]
}
```

Rules checked by a C# `CourseContent` parser and a test over every seeded version: EN and FR have the same section
ids, quiz ids and choice ids; every quiz has exactly one correct choice; every media item has captions and a
transcript (accessibility; AODA requirements from memory); `sources` is not empty (CLAUDE.md: every legal statement
cites an official source); the stored hash equals the SHA-256 of the column. The section body may use
`{{business_name}}` and a link to the business's own adopted harassment policy, filled by the app at display time;
the hash covers the stored JSON (placeholders unfilled), and the filled-in values can be rebuilt from the business's
own rows, so the shown text stays provable.

### Authoring and seeding

Course JSON lives in the repo as `content/courses/{on|qc}/{course}/{version}.{en|fr}.json` (readable by the lawyer,
diffable). `scripts/course-seed.ps1` turns them into `src/Complice.Database/Seed/CoursesOntario.sql` /
`CoursesQuebec.sql` (MERGE that **inserts new versions only**, never updates a published one), computing hashes and
media hashes. Both the JSON and the generated SQL are committed; the post-deploy script includes the SQL like
`TrainingOntario.sql`.

Media: binary files are not committed while they are drafts. `scripts/course-media.ps1 -Root <folder>` copies them
into the file store (`StorageOptions.LocalRoot` locally; the same script with the blob provider later) at the keys
named in the JSON and refuses a file whose SHA-256 differs from the JSON. Global keys, not under `tenants/`, so
`DeleteFolderAsync("tenants/...")` on purge never touches them.

**Marketing videos (docs/marketing/videos, written in parallel) as course media.** Yes, with three conditions:
the rendered file for the course is frozen at a course version (its own key under `courses/...` and its hash in the
JSON, so a later marketing edit does not change what a past employee "saw"); it exists in EN and FR with captions;
and its script makes no claim the course text does not source. A marketing explainer about *the product* does not
belong in a course; one about *the law* (what harassment is, how to report) can.

## Procedures

New:
- `rules.Course_List @JurisdictionCode`: listed courses with current version label and minutes (Training page).
- `tenant.CourseLink_Create @TenantId, @ActorUserId, @CourseCode, @RequestsJson, @ValidDays = 30` — like
  `SignatureRequest_Create`: `[{employeeId, tokenHash}]`, queues the emails (`ops.EmailOutbox`, `IsSensitive = 1`),
  expires the employee's earlier unused links to the same course. Errors: 50060 PLAN_REQUIRED, 50070 TRAINING_INVALID.
  Returns the count. Logs `course.link_sent` (#45).
- `auth.CourseToken_Find @TokenHash`: TenantId for the token (no RLS), like `auth.SigningToken_Find`.
- `tenant.CoursePage_Get @TenantId, @TokenHash`: employee name, preferred culture, link status (ok, expired, used,
  archived employee), the version to show (see versioning), business name and logo key; sets `FirstOpenedUtc` once.
- `tenant.Course_Complete @TenantId, @TokenHash, @CourseVersionId, @Culture, @ContentHash, @TypedName, @QuizJson,
  @Score, @QuestionCount, @IpAddress, @UserAgent` — one transaction, `UPDLOCK` on the token like
  `Acknowledgment_Sign`: checks the token, the version (see below), `@ContentHash` equals the stored hash for that
  language, all answers right; inserts `CourseCompletion`, inserts `TrainingRecord` (`CompletedOn` = `rules.fn_Today()`,
  `ExpiresOn` from `TrainingCourse.ValidMonths`, `Provider` = `N'Complice ' + VersionLabel`, `CourseCompletionId`),
  marks the token used, `ops.Usage_Count 'course.completed'`, `tenant.Activity_Record 'course.completed'` (actor
  employee) once #45 exists. Errors: 50110 COURSE_LINK_INVALID, 50111 COURSE_VERSION_STALE, 50054 QUIZ_NOT_PASSED,
  50023 NAME_REQUIRED. Returns `CourseCompletionId`.
- `tenant.CourseCompletion_Get @TenantId, @CourseCompletionId`: data for the certificate.

Changed:
- `tenant.TrainingRecord_List`: return `CourseCompletionId` so the Training page shows "Certificate" for in-app courses.
- `tenant.TrainingRecord_Remove`: allowed on a course record (the owner may void it); the completion row stays as history.
- `tenant.Tenant_Export`, `tenant.Tenant_Purge`, `Security/TenantIsolation.sql`: see below.

### Versioning

- Current version = latest `PublishedOn <= rules.fn_Today()` for the course.
- The page shows the current version and posts its `CourseVersionId`. `Course_Complete` accepts it if it is current,
  **or** it was current when the token was first opened (a new version published mid-course does not throw away
  the employee's work). Otherwise 50111 and the page reloads on the new version.
- A new version does not invalidate past completions. The owner sees "completed on version 1.0; version 1.1 is
  available (what changed: ChangeSummary)" and may send new links; no forced retraining unless the law changed, which
  is decided per version in the change summary (same spirit as `TemplateVersion`).

### Certificate

QuestPDF, one page, `Core/Training/CourseCertificate.cs`: business name and logo, employee name as typed, course title
in the language taken, version label, completed date (Toronto), duration (Started → Completed), completion number,
first 12 hex characters of the content hash, and "Information and tools, not legal advice". Downloaded by the owner
from the Training page (`/App/Training?handler=Certificate&id=`), and by the employee from the completion page
while their link is still within its 30 days. Not stored, so nothing to add to the file purge.

## RLS, export, purge

- `tenant.CourseCompletion`: add to `TenantIsolation.sql` (filter + both block predicates).
- `auth.CourseToken`: outside RLS; add to `OutsidePolicy` in `TenantIsolationTests` with the reason "the employee opens
  the link without signing in". Procedures filter by `@TenantId` themselves, like `SigningToken`.
- `rules.*`: global, no TenantId.
- Export: `SELECT * FROM [tenant].[CourseCompletion] ...` as a new result set; `"course-completions"` in
  `AccountData.Tables` (binary hash columns are already dropped by the exporter).
- Purge, in this order: `auth.CourseToken`, then `tenant.TrainingRecord` (already there, it references the completion),
  then `tenant.CourseCompletion`, before `tenant.Employee`. Test cleanups that delete tenants row by row need the same.
- Retention: completions stay while the business exists, like signatures and training records.

## Risks

- **Legal content is the real cost.** Each course is a legal statement in two languages that a lawyer must review
  (docs/legal-review.md). Which provinces' rules a course satisfies, and whether an in-app course counts as the
  "instruction" the law asks for, is from memory until checked. Ship only reviewed versions (`PublishedOn` in the future
  until review is done keeps it hidden).
- **Training page change.** Adding a `rules.TrainingCourse` row for harassment instruction with `EveryEmployee = 1`
  makes every employee of every Ontario business show "missing" overnight. Check `TrainingStatus.Applicable` and the
  dashboard; consider `EveryEmployee = 0` in slice 1 and switch once owners have had a release to send links.
- **`TrainingRecord.RecordedByUserId` becoming nullable** touches every reader and the binder ("recorded by"). Grep
  before changing.
- **Video.** Large files, range requests (`File(stream, type, enableRangeProcessing: true)` needs a seekable stream:
  `LocalFileStore` returns a `FileStream`, fine; the blob stream is from memory), captions in both languages,
  bandwidth on Azure later. Hence video is not in slice 1.
- **Link sharing.** A forwarded link lets someone else take the course under the employee's name; same accepted risk
  as signing links. The typed name, IP and user agent are the mitigation.
- **QR library.** Needs a small dependency (QRCoder, MIT, from memory) or a hand-written encoder; pick in slice 2.

## Slice plan (one developer)

1. **Smallest slice worth shipping (about 4 days): one Ontario course, text and quiz, by emailed link.**
   Tables, Ontario seed for `harassment_instruction` v1.0 (EN+FR, `PublishedOn` set only after legal review), content
   parser + seed test, `CourseLink_Create` from the Training page ("Send the course" to selected employees),
   `Pages/Course` (public, rate-limited, sections then quiz then typed name, like `Pages/Sign`), `Course_Complete`
   writing `CourseCompletion` + `TrainingRecord`, certificate PDF, RLS/export/purge, tests, browser path step.
   Value: the owner proves harassment instruction without organising a session.
2. **Québec course and QR code (2 days).** Québec harassment course (French first, LNT 81.19 policy content; from
   memory), `content/courses/qc/...`, a printable sheet per employee with the QR of their link.
3. **Media (2-3 days).** Images first, then video with captions and transcript; `course-media.ps1`; streaming endpoint
   `/course-media/{key}` that only serves keys named in a published version. Bring in the explainer videos that pass
   the conditions above.
4. **Into the routine (2 days).** Course links in the new-hire pack (`NewHirePack_Send`), reminder for links not
   completed after 7 days, "new version available" notice, `course.*` entries in the activity log and binder.

Each slice ends with `dotnet test tests/Complice.Tests` and `.\scripts\release-check.ps1` per CLAUDE.md, and the legal
points go to docs/legal-review.md with sources.
