# 10 Course links in the new-hire pack

Size: S. Depends on: 04.

**Story.** As an owner, I want the new-hire email to include the course link for every listed course of my province,
so that a new person gets the policy and the training in one message.

## Acceptance criteria

- [ ] `tenant.NewHirePack_Send` takes an optional `@CourseLinksJson` (`[{courseCode, tokenHash}]`) and creates the
      course tokens in the same transaction as the signing links, skipping courses without a current version and
      courses the employee already completed on the current version; earlier unused links of that employee for that
      course expire (same rule as `CourseLink_Create`).
- [ ] The pack email (`src/Complice.Web/Signing/NewHirePackEmail.cs`) lists each course with title, minutes and link,
      after the policies to sign.
- [ ] The returned count stays the number of signing links (existing callers unchanged); a second result or output
      parameter gives the number of course links, shown in the confirmation message.
- [ ] Plan rule unchanged (the procedure already throws 50060 on the free plan).
- [ ] The new-hire checklist (`tenant.NewHireStep`) is not changed: completing the course shows on the Training page.

## Changes

- `src/Complice.Database/tenant/Procedures/NewHirePack_Send.sql`.
- `src/Complice.Core/Employees/EmployeeData.cs` (the method that calls `NewHirePack_Send`) and
  `src/Complice.Web/Signing/NewHirePackEmail.cs`; the page that sends the pack (`Pages/App/Employee.cshtml.cs` or
  `Employees.cshtml.cs`, whichever calls it today).
- Resx keys for the pack's course lines, EN/FR.

## RLS, export, purge, AccountData

None new (writes `auth.CourseToken`, already purged by story 03).

## Tests

- Database (`NewHireTests`): pack with one listed course creates one course token and one email containing both kinds
  of links; a course completed on the current version is skipped; QC business gets only QC courses.
- Browser path: extend "Send the new-hire information": the mail to Sam contains a `/en/course/` link.

## Legal review note (docs/legal-review.md)

None new beyond the email wording (add the pack's course lines to the "Courses" email texts).
