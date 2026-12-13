# 01 Course catalogue and content pipeline

Size: M. Depends on: nothing. Ships dark (no page changes besides the new training row on the Training page).

**Story.** As the Complice team, we want courses stored as immutable, hashed, bilingual JSON versions seeded from
reviewable files, so that later stories can show and prove exactly what an employee read.

## Acceptance criteria

- [ ] `rules.Course` and `rules.CourseVersion` exist exactly as in the design (PK, `UQ_CourseVersion_Label`,
      `ISJSON` checks, FK to `rules.TrainingCourse`).
- [ ] `rules.TrainingCourse` has an Ontario row `harassment_instruction` (ObligationCode `harassment_policy`,
      `EveryEmployee = 0`, `ValidMonths = NULL`), titles and hints in EN and FR, French gender-neutral.
- [ ] Layout: `content/courses/{on|qc}/{course}/{version}.{en|fr}.json`; the
      catalogue facts (TrainingCode, SortOrder, IsListed, PublishedOn, Minutes, change summaries) live in
      `content/courses/{on|qc}/{course}/course.json` so the script needs no other input.
- [ ] `scripts/course-seed.ps1` reads those files and writes `src/Complice.Database/Seed/CoursesOntario.sql` and
      `CoursesQuebec.sql`: MERGE on `rules.Course`; `INSERT ... WHERE NOT EXISTS` on `rules.CourseVersion` by
      `(JurisdictionCode, CourseCode, VersionLabel)` (never updates a published version); `ContentHashEn/Fr` =
      SHA-256 of the UTF-8 bytes of the JSON text exactly as stored (computed by the script and by
      `CourseContent.Hash`, never in SQL; say so in the generated file header). Running it twice
      gives a byte-identical file.
- [ ] Only `PublishedOn` of a version may change after it is seeded (from 2099-12-31 to the review date); the
      generated SQL updates `PublishedOn` only while the stored one is still in the future. Content never.
- [ ] `Script.PostDeployment.sql` includes `CoursesOntario.sql` and `CoursesQuebec.sql` after `TrainingQuebec.sql`.
- [ ] `Seed/TestData.sql` adds a fictional Ontario course `sample` (TrainingCode `harassment_instruction`,
      VersionLabel `0.1-test`, `PublishedOn = '2026-01-01'`, two short sections, two quiz questions, one source),
      title "Sample course (test data)" / "Cours d'exemple (données de test)". Never in a non-test seed.
- [ ] `Complice.Core/Training/CourseContent.cs` parses one language document into records (title, summary,
      sections with body and optional media, quiz with choices, sources) and `CourseContent.Check(en, fr)` returns
      the rule violations listed in the design.
- [ ] `rules.Course_List @JurisdictionCode` returns listed courses that have a current version, with
      `CourseCode`, `TrainingCode`, `CourseVersionId`, `VersionLabel`, `Minutes`, and the title from each language's
      JSON (`JSON_VALUE(ContentEn, '$.title')`), ordered by `SortOrder`.
- [ ] A course whose only version is dated 2099-12-31 is not returned by `Course_List`.

## Changes

Database (`src/Complice.Database`):
- New `rules/Tables/Course.sql`, `rules/Tables/CourseVersion.sql` (from the design).
- New `rules/Functions/fn_CurrentCourseVersion.sql` (`@AsOf DATE`), shaped like `fn_CurrentTemplateVersion`.
- New `rules/Procedures/Course_List.sql`.
- New `Seed/CoursesOntario.sql`, `Seed/CoursesQuebec.sql` (generated; Québec file empty MERGE until story 06).
- Changed `Seed/TrainingOntario.sql` (new row), `Seed/Script.PostDeployment.sql`, `Seed/TestData.sql`.
- `Security/AppExecutor.sql`: nothing if it grants per schema (check); otherwise grant `rules.Course_List`.

Core (`src/Complice.Core/Training`):
- New `CourseContent.cs` (System.Text.Json, records `CourseDocument`, `CourseSection`, `CourseMedia`,
  `CourseQuestion`, `CourseChoice`, `CourseSource`; `Parse`, `Check`, `Hash(string column)`).
- New `CourseData.cs` with `ListAsync(jurisdictionCode)` calling `rules.Course_List`; register in
  `ServiceCollectionExtensions.cs`.

Repo:
- New `content/courses/on/sample/` is **not** created (the sample lives only in TestData.sql).
- New `scripts/course-seed.ps1` (`-Check` switch: fails if the generated SQL is out of date; release-check calls it).

## RLS, export, purge, AccountData

None: `rules.*` is global, no `TenantId`. `TenantIsolationTests` needs no change.

## Tests

- Unit (`tests/Complice.Tests/CourseContentTests.cs`): parse a valid pair; each rule fails on its own (missing FR
  section id, quiz with zero or two correct choices, media without captions or transcript, empty `sources`,
  placeholder other than `{{business_name}}` / `{{policy_link}}`); `Hash` matches a known vector.
- Database: every `rules.CourseVersion` row parses, passes `Check`, and its stored hashes equal `Hash(column)`;
  `Course_List('ON')` returns `sample` (test data) and not a 2099 version; inserting a version with invalid JSON fails
  the check constraint.
- Script: `course-seed.ps1 -Check` passes on the committed files (run from the test or from release-check).
- Browser path: none (no page).

## Legal review note (docs/legal-review.md)

Add a "Courses" section: the new Training page entry "Instruction on the harassment policy" (title and hint, EN/FR),
source OHSA s. 32.0.7 as cited by `ObligationsOntario.sql`; whether instruction must be repeated (we store
`ValidMonths = NULL`; the annual review of the program, s. 32.0.8, from memory, may imply refreshing it).
