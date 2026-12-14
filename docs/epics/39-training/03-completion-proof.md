# 03 Completion proof in the database

Size: M. Depends on: 01. Ships dark (no page yet; story 04 adds the link and the page).

**Story.** As an owner, I want each completed course stored as tamper-evident proof that also counts as a training
record, so that my Training page, binder and export show it like any other training.

## Acceptance criteria

- [ ] `auth.CourseToken` and `tenant.CourseCompletion` exist as in the design, with the FKs the design lists
      (`FK_CourseToken_Tenant`, `_Employee`, `_Course` on `(JurisdictionCode, CourseCode)`, `_AppUser`;
      `FK_CourseCompletion_Tenant`, `_Employee`, `_CourseVersion`) and `IX_CourseCompletion_Tenant`.
- [ ] `tenant.TrainingRecord` gains `CourseCompletionId INT NULL` (FK `FK_TrainingRecord_CourseCompletion`),
      `RecordedByUserId` becomes `NULL`, and `CK_TrainingRecord_RecordedBy` requires one of the two. Re-grep
      `RecordedByUserId` and `TrainingRecord` readers before changing (2026-12-13: only `TrainingRecord_Add` writes it,
      nothing reads it).
- [ ] `auth.CourseToken_Find @TokenHash` returns `TenantId, EmployeeId, JurisdictionCode, CourseCode, Status`
      (`ok`, `used`, `expired`) like `auth.SigningToken_Find`; no row for an unknown token.
- [ ] `tenant.CoursePage_Get @TenantId, @TokenHash` returns employee name and preferred culture, link status (ok,
      expired, used, archived), the version to show (current version, see design "Versioning"), its `ContentEn/Fr`,
      hashes and `VersionLabel`, the business legal name, logo key and content type, the employee's existing
      `CourseCompletionId` for this token if used; sets `FirstOpenedUtc` once (only when status is ok).
- [ ] `tenant.Course_Complete` as in the design, one transaction, `UPDLOCK, ROWLOCK` on the token:
      - (Renumber: 50110 and 50111 are taken by ops.Admin_ExtendTrial since 2026-12-13; pick free numbers, e.g. 50140 to 50149, and check the database project first. 50130 to 50139 are reserved for epic 76.)
      - 50110 COURSE_LINK_INVALID: unknown, used, expired, other tenant, archived employee;
      - 50111 COURSE_VERSION_STALE: `@CourseVersionId` is neither current nor the version current at
        `FirstOpenedUtc`, or belongs to another course;
      - 50111 also when `@ContentHash` differs from the stored hash for `@Culture`;
      - 50054 QUIZ_NOT_PASSED: verified with `OPENJSON` over the version's `$.quiz` in that language, using the ids
        posted in `@QuizJson` (see epic question 2); 50023 NAME_REQUIRED after trimming.
      - Inserts `CourseCompletion`, then `TrainingRecord` (`CompletedOn = rules.fn_Today()`, `ExpiresOn` from
        `TrainingCourse.ValidMonths`, `Provider = N'Complice ' + VersionLabel`, `CourseCompletionId`, no file,
        `RecordedByUserId = NULL`), marks the token used, `ops.Usage_Count 'course.completed'` with
        `@Detail = CourseCode`. Returns `CourseCompletionId`.
- [ ] `tenant.TrainingRecord_List` also returns `CourseCompletionId`; `TrainingRecord` (C#) gets
      `int? CourseCompletionId` and `bool IsCourse`.
- [ ] `tenant.TrainingRecord_Remove` works on a course record; the `CourseCompletion` row stays.
- [ ] RLS, export and purge as below; the export of a business with a completion contains a
      `course-completions.csv` with the typed name, quiz, IP and user agent and no hash column.

## Changes

Database:
- New `auth/Tables/CourseToken.sql`, `tenant/Tables/CourseCompletion.sql`.
- Changed `tenant/Tables/TrainingRecord.sql` (column, FK, nullable, check).
- New `auth/Procedures/CourseToken_Find.sql`, `tenant/Procedures/CoursePage_Get.sql`,
  `tenant/Procedures/Course_Complete.sql`.
- Changed `tenant/Procedures/TrainingRecord_List.sql`, `tenant/Procedures/Tenant_Export.sql`,
  `tenant/Procedures/Tenant_Purge.sql`, `Security/TenantIsolation.sql`.

Core (`src/Complice.Core/Training`):
- `CourseData.cs`: `GetPageAsync(token)` (two steps like `EmployeeData.GetSigningPageAsync`: `CourseToken_Find` on a
  plain connection, then `CoursePage_Get` on `OpenForTenantAsync`), `CompleteAsync(...)` returning a
  `CourseCompleteResult` (`Completed(id)`, `LinkInvalid`, `VersionStale`, `QuizNotPassed`, `NameRequired`), token
  hashed with `LoginCodes.HashLinkToken`.
- `TrainingData.cs`: `TrainingRecord.CourseCompletionId`.
- `Complice.Core/Account/AccountData.cs`: `"course-completions"` appended to `Tables` (after `"own-policies"`).

## RLS, export, purge, AccountData

- `Security/TenantIsolation.sql`: filter + block after insert + block after update on `tenant.CourseCompletion`.
- `auth.CourseToken`: outside RLS; add to `OutsidePolicy` in `tests/Complice.Tests/TenantIsolationTests.cs` with
  "the employee opens the link without signing in". Procedures filter by `@TenantId`.
- `Tenant_Export`: last result set `SELECT * FROM [tenant].[CourseCompletion] WHERE [TenantId] = @TenantId ORDER BY
  [CourseCompletionId];` (binary `ContentHash` dropped by the exporter). `TrainingRecord`'s new column is exported by
  the existing `SELECT *`. `CourseToken` is not exported (like `SigningToken`).
- `Tenant_Purge`: `DELETE auth.CourseToken` after `auth.SigningToken`; `DELETE tenant.CourseCompletion` right after
  `tenant.TrainingRecord` and before `tenant.Employee`.
- Test cleanups deleting tenants row by row: `TenantIsolationTests` (lines around 80-91) and any test class that
  creates course rows (new `CourseTests`) add the two deletes in the same order.
- Retention: none (business record, kept while the business exists; `ops.Retention_Purge` unchanged).

## Tests (`tests/Complice.Tests/CourseTests.cs`, database)

Setup inserts a token row directly (hash of a generated token) for the `sample` course.
- Happy path EN and FR: one `CourseCompletion` (culture, hash, typed name, quiz), one `TrainingRecord` with
  `Provider = 'Complice 0.1-test'` and `CourseCompletionId`, token used, `TrainingRecord_List` returns it.
- Each error: wrong answer (50054, nothing written), blank name (50023), used token, expired token, archived employee,
  token of business B with tenant A (50110), wrong hash (50111), version published after first open accepted, version
  neither current nor at first open refused (50111).
- `CoursePage_Get` sets `FirstOpenedUtc` once (second call keeps the first time).
- Two concurrent `Course_Complete` with the same token: exactly one succeeds.
- `TrainingRecord_Remove` on a course record: record hidden, completion still there.
- Isolation: A cannot read B's completion (RLS test); RLS coverage test passes.
- `AccountTests`: export names include `course-completions`; purge leaves no `CourseToken`/`CourseCompletion` row.
- Browser path: none yet (story 04).

## Legal review note (docs/legal-review.md)

Add to "Courses": what is kept as proof (typed name, IP, user agent, answers, times, exact text hash) and for how long
(while the business exists, deleted on purge); same basis as signatures. From memory: whether storing an employee's IP
and user agent needs mention in the customer-facing privacy text (Privacy §1 says Complice is the customer's service
provider).
