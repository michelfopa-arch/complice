# Epic #39: Training employees take in the app

Status: planned, after launch (roadmap phase G). Source: the accepted design `docs/design/39-training.md` (Winston).
Grounded in the repo as of 2026-12-13; anything marked "from memory" was not checked in the repo.

## Goal

An employee opens a personal link (emailed, or its QR code), reads a short course in English or French, answers a
quiz and types their name. The business gets proof: which exact course version, in which language, when, with which
answers, and a normal `tenant.TrainingRecord` so the Training page, the dashboard, the binder and the export work as
they do today. No employee account, ever.

The first useful result (stories 01 to 05): an Ontario owner proves instruction on their harassment policy without
organising a session.

## Scope

- Course catalogue in `rules` (`rules.Course`, `rules.CourseVersion`), content as JSON per language, immutable once
  published, authored in `content/courses/{on|qc}/...` and turned into seed SQL by a script.
- Personal course links (`auth.CourseToken`), sent from the Training page by email, later printed as a QR sheet and
  included in the new-hire pack.
- Public page `Pages/Course` (rate-limited, no sign-in): sections, quiz, typed name.
- Completion proof `tenant.CourseCompletion` (insert-only) feeding `tenant.TrainingRecord`.
- Certificate PDF generated on demand (QuestPDF), not stored.
- One Ontario course and one Québec course on workplace harassment; images and then video with captions.
- Owner follow-up: unfinished links, new course versions, activity log and binder entries.

## Out of scope

- Any course that replaces a regulated certificate (Ontario worker awareness program, first aid, working at heights,
  Québec first aid). The free government courses stay linked from the existing `rules.TrainingCourse` hints.
- Employee accounts, a shared workplace QR code, self-identification on a shared device.
- A progress or attempt table ("who is halfway"). Only start (`FirstOpenedUtc`) and completion are stored.
- Course authoring in the app (courses are files in the repo, reviewed by the lawyer, seeded by script).
- Rankings, grades or timed quizzes.
- Azure Blob media and CDN: media go through `IFileStore`; the blob provider is a later deploy concern.
- Courses written by a business itself (that would be a separate roadmap item, like #40 own policies).

## Decisions inherited from the design (not reopened)

1. Course content is JSON in `rules.CourseVersion` (one column per language), immutable once published; a correction
   is a new version.
2. One course per jurisdiction; Ontario and Québec courses are separate rows and separate seed files.
3. A course points to an existing `rules.TrainingCourse` (`TrainingCode`); a completion inserts a normal
   `tenant.TrainingRecord` (Provider "Complice <version>", no file).
4. Proof is `tenant.CourseCompletion`: version id, language, SHA-256 of the content shown, quiz, typed name, times,
   IP, user agent. Insert-only.
5. Personal link `auth.CourseToken`: one per employee per course, 30 days, reusable until completed, outside RLS.
6. The QR code is the personal link drawn as a QR, for one person. No shared workplace QR.
7. Certificate PDF generated on demand from the completion and the version; never stored.
8. Media are global files under `courses/{jurisdiction}/{course}/{version}/...`, named with their SHA-256 in the JSON.
9. Pass rule: every answer right, retries allowed, explanation shown for wrong answers.
10. Paid plans and the trial only, checked when a link is created (50060 PLAN_REQUIRED).
11. No course replaces a regulated certificate.
12. First course: instruction on the business's workplace harassment and violence policy (Ontario).

Also taken from the design without change: versioning rule (current = latest `PublishedOn <= rules.fn_Today()`; a
completion is accepted on the version current at first open), `PublishedOn` kept in the future until legal review,
`EveryEmployee = 0` for the new training at first (design risk "Training page change"), purge order, retention.

## Dependencies

- **Lawyer review of each course version** (docs/legal-review.md). A version is seeded with `PublishedOn = 2099-12-31`
  and gets its real date only in a later commit after review. Stories 02 and 06 cannot go live without it; the rest of
  the epic can ship dark.
- **#54 French without gender.** Course French text follows the house style ("membre du personnel", "personne
  salariée", "personne propriétaire", no point médian). If #54 ships first, its gendered-word test must also scan
  `content/courses/**/*.fr.json` and the new resx keys; if this epic ships first, #54 picks them up in its sweep.
  Note: the existing `TrainingOntario.sql` French hints ("Chaque travailleur") are #54's to fix, not this epic's.
- **#45 Activity log.** Story 12 writes `course.link_sent` and `course.completed`. If #45 ships first, its guard test
  (every procedure writing a `[tenant]` table calls `tenant.Activity_Record` or is allow-listed) forces stories 03 and
  04 to either call `Activity_Record` or add an allow-list entry with "story 12 of #39"; story 12 then removes it.
- **#53 Videos.** Explainer videos may become course media (story 09) only under the design's three conditions
  (frozen at a course version with its own key and hash; EN and FR with captions; no claim the course text does not
  source) and only if they explain *the law*, not *the product*. See question 6.
- Existing code reused: `auth.SigningToken` / `tenant.SignatureRequest_Create` / `tenant.Acknowledgment_Sign` /
  `Pages/Sign` (pattern), `TemplateRenderer`, `PolicyQuiz.Wrong` (pattern), `LoginCodes.GenerateLinkToken` /
  `HashLinkToken`, `LogoFile.DataUrlAsync`, `IFileStore`, `BinderDocument` (QuestPDF), rate limit policy `"signing"`.

## Risks

- **Legal content is the real cost.** Each course is a legal statement in two languages; whether an in-app course is
  the "instruction" OHSA s. 32.0.7 asks for, and what LNT 81.19 asks of Québec training, is from memory until the lawyer
  checks. Mitigation: future `PublishedOn` until review; every legal sentence cites an official source in `sources`.
- **Training page flips to "missing".** Adding `harassment_instruction` with `EveryEmployee = 1` marks every employee of
  every Ontario business as missing overnight. Mitigation: `EveryEmployee = 0` until story 13.
- **`TrainingRecord.RecordedByUserId` nullable.** Grep on 2026-12-13: only `TrainingRecord_Add` writes it, and no
  procedure or C# reader of `TrainingRecord` reads it (`TrainingRecord_List` does not return it; the binder does not
  print it). The export (`SELECT *`) shows an empty value for course records. Low risk; re-grep in story 03.
- **Release check cannot see a hidden course.** A version dated 2099 is invisible to the browser path. Mitigation:
  a test-only sample course in `Seed/TestData.sql` (loaded only with `SeedTestData = 1`, which is the default of
  `scripts/db-publish.ps1` and the database `e2e-check.ps1` uses). See question 5.
- **Video** (range requests, size, captions, Azure bandwidth later): not before story 09.
- **Forwarded links**: someone else can take the course under the employee's name; same accepted risk as signing
  links; typed name, IP and user agent are the mitigation.
- **QR library**: a new package (QRCoder, MIT, from memory) or a hand-written encoder; decided in story 07.

## Stories (in order)

| # | Story | Size | Ships |
|---|-------|------|-------|
| 01 | [Course catalogue and content pipeline](01-course-catalogue.md) | M | dark (tables, parser, seed script, sample course) |
| 02 | [Ontario harassment course v1.0, EN and FR](02-ontario-harassment-course.md) | M | dark until legal review; can run beside 03 |
| 03 | [Completion proof in the database](03-completion-proof.md) | M | dark (procedures, RLS, export, purge) |
| 04 | [Send the course and take it by link](04-send-and-take.md) | M | **visible**: owner sends, employee completes |
| 05 | [Certificate PDF](05-certificate.md) | S | visible; ends the smallest useful slice |
| 06 | [Québec harassment course v1.0, FR and EN](06-quebec-harassment-course.md) | M | dark until legal review |
| 07 | [Printable QR sheet](07-qr-sheet.md) | S | visible |
| 08 | [Course images](08-course-images.md) | M | visible when a version uses images |
| 09 | [Course video with captions and transcript](09-course-video.md) | M | visible when a version uses video |
| 10 | [Course links in the new-hire pack](10-new-hire-pack.md) | S | visible |
| 11 | [Owner follow-up: unfinished links and new versions](11-owner-follow-up.md) | M | visible |
| 12 | [Activity log and binder entries](12-activity-and-binder.md) | S | visible; needs #45 |
| 13 | [Harassment instruction expected of every employee](13-every-employee.md) | S | visible; needs lawyer's answer |

Smallest useful slice: 01 to 05 (4 M + 1 S, about 9 to 13 sessions). The design estimated about 4 days for this slice;
the difference is the bilingual course writing (02), the release check per story, and the test-data sample course.

Total: 8 M + 5 S, about 21 to 29 working sessions (roughly 5 to 6 weeks for one developer), not counting the lawyer.

Every story ends per CLAUDE.md: `dotnet test tests/Complice.Tests`, a browser path step when it has a page,
`.\scripts\release-check.ps1` until "Ready to release", commit and push, roadmap and artifact updated, legal points in
docs/legal-review.md with sources and what came from memory.

## Questions for the lead

1. **Score is always full.** The design stores `Score` as "right on the last try"; with the pass rule (every answer
   right) that is always `QuestionCount`. Proposal: store the number right **on the first try**, which says something.
2. **The procedure cannot check answers from a text-only `QuizJson`.** `Course_Complete` must verify "all answers
   right" against the version's JSON. Proposal: each `QuizJson` item carries ids as well as text
   (`{id, choice, question, answer, tries}`); the procedure checks `id`/`choice` with `OPENJSON` over the version's
   `$.quiz` and builds nothing from client text it cannot verify; `tries` is page-reported and documented as such.
3. **Certificate handler name collides.** `/App/Training?handler=Certificate&id=` already serves the uploaded file by
   `TrainingRecordId`. Proposal: `?handler=CourseCertificate&id=<CourseCompletionId>`.
4. **Reminder after 7 days cannot resend the same link**: only the token hash is stored. Proposal (story 11): the
   owner is reminded (weekly reminder email and Training page), and "Send again" makes a new link, which expires the
   old one as `CourseLink_Create` already does. No raw token is ever stored.
5. **Hidden course and the release check.** Proposal: a fictional `sample` course in `Seed/TestData.sql` (dev and
   release check only) so the browser path exercises the flow while v1.0 waits for the lawyer.
6. **Videos.** The three #53 scripts (`01-quebec-employer-obligations`, `02-harassment-policy-5-minutes`,
   `03-team-signatures`) are aimed at owners and show the product; none qualifies as employee course media. A course
   video needs its own script about the law for employees, Ontario's written from Ontario rules only.
7. **QR sheet holds the raw token**, so it can only be printed when the link is created; a reprint makes a new link.

## Lead decisions (2026-12-13)

All seven proposed answers above are accepted as written:

1. Store the number of answers right on the first try as the score.
2. The quiz posts question and choice ids; `Course_Complete` checks them against the version's JSON.
3. A new `CourseCertificate` handler; the existing `Certificate` handler keeps serving uploaded certificates.
4. Reminders go to the owner; "Send again" makes a new link.
5. A fictional `sample` course in `Seed/TestData.sql` for the browser test while real courses wait for the lawyer.
6. The #53 videos are not course media; courses get their own law-focused videos (story 09).
7. A QR sheet is printed when its link is created; reprinting makes a new link.

The epic stays after launch, as roadmap #39 says.
