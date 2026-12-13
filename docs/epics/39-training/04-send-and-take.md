# 04 Send the course and take it by link

Size: M. Depends on: 01, 03 (02 only for the real course going live). First visible story.

**Story.** As an owner, I want to email selected employees a personal link to a course they can complete on their
phone, so that each completion lands on my Training page without me organising a session.

## Acceptance criteria

Owner side (Training page):
- [ ] When `rules.Course_List` returns at least one course for the business's jurisdiction, the Training page shows
      "Send a course" with the course title, minutes and version, a checklist of active employees with an email,
      and a send button. Employees without an email are listed greyed with "no email".
- [ ] Sending calls `tenant.CourseLink_Create` (design): one token per selected employee, emails queued in
      `ops.EmailOutbox` with `IsSensitive = 1` and the business's `JurisdictionCode`, earlier unused links of the same
      employee for the same course expired. Skips archived employees and employees without email. The page says
      "N course links sent".
- [ ] Free plan: the button leads to Billing with a course-specific message (50060 via `BillingData.IsPlanRequired`),
      as `OnPostAddAsync` does for training records. Unknown or unlisted course, or no current version: 50070
      TRAINING_INVALID, shown as a form error.
- [ ] The email (EN or FR by the employee's preferred culture, falling back to the business's) names the business,
      the course, the minutes and the 30-day validity; link `/{culture}/course/{token}`; no other personal data.

Employee side (`/{culture}/course/{token}`, public, `[EnableRateLimiting("signing")]`):
- [ ] Unknown token: "This link does not work" page (no detail). Expired, used, archived: a plain message for each;
      used shows "Completed on <date>".
- [ ] Start screen: business name and logo, course title, summary, minutes, language switch (EN/FR) that keeps the
      token; "Start".
- [ ] One section per screen, the section index in the URL (`?s=2`), Back/Next; body rendered with
      `TemplateRenderer.Render` with `{{business_name}}` and `{{policy_link}}` filled; sources listed at the end.
- [ ] Quiz screen: all questions, radio buttons; wrong answers show their `explain`; retries allowed; the page
      counts tries per question in a hidden field (page-reported).
- [ ] Name screen: typed name prefilled with the employee's name, confirmation checkbox; submit calls
      `CourseData.CompleteAsync`; 50111 reloads on the current version with a short notice; success redirects with
      `LocalRedirect` (tokens are case-sensitive, like `Pages/Sign`) to the completion screen.
- [ ] Every string in `SharedResource.resx` and `SharedResource.fr.resx`; French gender-neutral; pages pass the
      accessibility check (`scripts/a11y-check.ps1`) at 320 px width.

## Changes

Database:
- New `tenant/Procedures/CourseLink_Create.sql` (shape of `SignatureRequest_Create`: `@RequestsJson`
  `[{employeeId, tokenHash, subject, html, text}]`, plan check with `billing.fn_Access`, course must have a current
  version, returns `Queued`).

Core:
- `CourseData.SendLinksAsync(tenantId, actorUserId, courseCode, requests)` (throws `PlanRequiredException`, returns
  count; `TrainingInvalid` result for 50070).

Web:
- New `src/Complice.Web/Pages/Course.cshtml` + `.cshtml.cs` (`@page "{token}"`, model modelled on `SignModel`; logo via
  `LogoFile.DataUrlAsync`; content via `CourseContent.Parse`; hash posted = stored hash of the language read).
- New `src/Complice.Web/Signing/CourseEmail.cs` (beside `SignatureEmail.cs`), token from
  `LoginCodes.GenerateLinkToken()`.
- Changed `Pages/App/Training.cshtml` + `.cshtml.cs`: `OnPostSendCourseAsync(string courseCode, int[] employeeIds)`,
  courses from `CourseData.ListAsync`; course records in the list show "Complice course" instead of a file link.
- `Resources/SharedResource.resx`, `SharedResource.fr.resx`: `Course*` keys.

## RLS, export, purge, AccountData

No new table. `CourseLink_Create` writes `auth.CourseToken` (outside RLS, filtered by `@TenantId`) and
`ops.EmailOutbox`. Sensitive emails lose their body once sent (existing worker), and are deleted after 90 days by
`ops.Retention_Purge`. If #45 has shipped: `course.link_sent` via `Activity_Record`, or an allow-list line naming
story 12.

## Tests

- Unit: `CourseEmail` renders EN and FR with the link and no employee data beyond the first name; resx parity
  (`ResourceParityTests`) passes.
- Database (`CourseTests`): `CourseLink_Create` queues one email per eligible employee, skips archived and no-email,
  expires the earlier unused link (the old token then reports `expired`), refuses the free plan (50060), refuses a
  course with only a 2099 version (50070).
- Web: `Course` page model with a used token shows the completed state; a wrong answer re-renders with the
  explanation and writes nothing.
- Browser path (`tools/browser/paths.mjs`), new step after "Ask for signatures; the employee signs in French",
  needing "Add employees": "Send a course; the employee takes it in French": owner opens Training, sends the
  `sample` course to Dana, reads the mail with `mailTo(dana.email, before, /\/fr\/course\//)`, Dana opens the link in
  `employeeBrowser`, goes through the sections, answers one question wrong (explanation shown), then right, types
  her name, sees the completion screen; the owner's Training page lists Dana with "Complice 0.1-test".

## Legal review note (docs/legal-review.md)

Add to "Courses": the employee-facing screens and the email text (EN/FR, resx keys `Course*`), the "information, not
legal advice" line, and the accepted risk of a forwarded link (typed name, IP, user agent recorded), same as signing.
