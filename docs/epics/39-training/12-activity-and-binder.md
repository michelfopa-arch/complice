# 12 Activity log and binder entries

Size: S. Depends on: 04, 05, and #45 slice 1 ("Log written") shipped.

**Story.** As an owner facing an inspector, I want course links and completions in the activity log and the binder, so
that the record shows who was instructed, on which version, and when.

## Acceptance criteria

- [ ] `tenant.CourseLink_Create` calls `tenant.Activity_Record @Action = 'course.link_sent'`, actor the user,
      `@Detail` = course code and count; one row per call, not per employee.
- [ ] `tenant.Course_Complete` calls `tenant.Activity_Record @Action = 'course.completed', @ActorEmployeeId = <employee>,
      @EmployeeId = <employee>, @SubjectKind = 'course_completion', @SubjectId = <CourseCompletionId>`, `@Detail` =
      course code and version label; inside the same transaction (rolls back on any error).
- [ ] `NewHirePack_Send` (if story 10 shipped) logs the course links it created in its existing pack entry's detail
      or as one `course.link_sent` row (follow #45's rule: one row per user action).
- [ ] Any #45 guard allow-list line that named "story 12 of #39" is removed.
- [ ] Resx texts for both actions EN/FR (French gender-neutral).
- [ ] Binder training section (`BinderDocument.Training`): rows from an in-app course show provider "Complice 1.0"
      (already) plus the completion number and hash prefix, so the inspector can match the certificate.

## Changes

- `src/Complice.Database/tenant/Procedures/CourseLink_Create.sql`, `Course_Complete.sql`, maybe `NewHirePack_Send.sql`.
- `src/Complice.Core/Binder/BinderDocument.cs` (`BinderTrainingRow` gets an optional `Reference`), the binder content
  builder that fills it, `TrainingRecord_List` already returns `CourseCompletionId` (story 03); the hash prefix needs a
  join, so `TrainingRecord_List` adds `LEFT(CONVERT(VARCHAR(64), cc.ContentHash, 2), 12) AS ContentHashPrefix`.
- Resx keys `Activity_course.link_sent`, `Activity_course.completed` (naming as #45 sets it).

## RLS, export, purge, AccountData

None new: `tenant.ActivityLog` is #45's (RLS, export, purge there).

## Tests

- Database (`ActivityLogTests` or `CourseTests`): one `course.completed` row with `ActorKind = 'employee'`; a wrong
  quiz answer writes no row; one `course.link_sent` per send.
- #45 guard test passes without a #39 allow-list entry.
- Unit (`BinderTests`): a binder with a course record contains the completion reference.
- Browser path: the course step opens the Activity page and sees "completed the course" for Dana.

## Legal review note (docs/legal-review.md)

None new beyond #45's notes; mention that the binder now shows course completion references.
