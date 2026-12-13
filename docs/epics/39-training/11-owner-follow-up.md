# 11 Owner follow-up: unfinished links and new versions

Size: M. Depends on: 04.

**Story.** As an owner, I want to see who has not finished a course I sent and when a course has a new version, so that
I can send links again without tracking it myself.

## Acceptance criteria

- [ ] The Training page lists, per course, links sent and not completed: employee, sent date, "opened" or "not
      opened" (`FirstOpenedUtc`), expiry; one "Send again" per row and one for all (calls `CourseLink_Create`, which
      expires the old link: epic question 4).
- [ ] Links not completed after 7 days appear in the owner's weekly reminder email (`ReminderDigest`) as
      "N course links not finished", with a link to the Training page. No email is sent to employees by the worker
      (the raw token is never stored, so it cannot be resent).
- [ ] When the current version of a course is newer than the version an employee completed, the Training page shows
      "Completed on version 1.0; version 1.1 is available" with the version's `ChangeSummary` in the page language and
      "Send the new version". No record turns to missing: past completions stay valid (design "Versioning").
- [ ] `ReminderDigest` adds "new course version available" once per version (not every week): tracked with the
      existing reminder log if it supports a key, otherwise shown only on the Training page.
- [ ] Expired links that were never opened are shown as "expired" for 30 days, then hidden from the list (data stays).

## Changes

- New `src/Complice.Database/tenant/Procedures/CourseLink_List.sql` (`@TenantId`: open and recently expired tokens
  with employee, course, `CreatedUtc`, `FirstOpenedUtc`, `ExpiresUtc`, and the completed version per employee and
  course for the "new version" notice).
- Changed `src/Complice.Database/ops/Procedures/Reminder_ListDue.sql` (or the procedure that feeds `ReminderDigest`)
  to count unfinished course links per tenant.
- `src/Complice.Core/Training/CourseData.cs` (`LinksAsync`), `src/Complice.Core/Reminders/ReminderDigest.cs`,
  `src/Complice.Web/Reminders/ReminderEmailText.cs`.
- `src/Complice.Web/Pages/App/Training.cshtml(.cs)`: list, "Send again" handler.
- Resx keys EN/FR.

## RLS, export, purge, AccountData

`CourseLink_List` reads `auth.CourseToken` (outside RLS) filtered by `@TenantId` and joins `tenant.Employee` through
RLS; the procedure must filter by `@TenantId` on the token table itself (test below). No new table.

## Tests

- Database: `CourseLink_List` for A never returns B's tokens even when called on a connection for A with B's id
  passed (returns nothing: the employee join is RLS-filtered and the token filter uses `@TenantId`).
- Database: a completion on 0.1-test with a newer test version published shows the "new version" row; the training
  record stays valid.
- Unit: `ReminderDigest` includes the unfinished-links line only when the count is above zero; EN/FR text.
- Browser path: in the course step, send to two employees, complete one; the Training page lists the other as
  "not opened" and "Send again" sends a new mail.

## Legal review note (docs/legal-review.md)

Add to "Courses": a new version does not invalidate past completions unless its change summary says the law changed;
who decides that (Complice, per version) and the wording shown to owners.
