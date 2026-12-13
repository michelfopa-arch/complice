# 07 Printable QR sheet

Size: S. Depends on: 04.

**Story.** As an owner whose staff have no work email, I want to print a sheet per employee with the QR code of their
personal course link, so that each person can take the course on their own phone.

## Acceptance criteria

- [ ] On the Training page "Send a course", a second button "Print QR sheets" works for any selected active employee,
      with or without email.
- [ ] It creates the links exactly like sending (`tenant.CourseLink_Create`, earlier unused links expired, plan
      checked) but queues no email: `@RequestsJson` items without `subject/html/text` are not queued.
- [ ] The response is one PDF (QuestPDF), one page per employee: business name and logo, employee name, course title
      and minutes in the employee's language, the QR of `https://<host>/{culture}/course/{token}`, the same URL
      printed short enough to type, the expiry date, "This code is for <name> only".
- [ ] The raw token exists only in this response; nothing stores it. A reprint makes new links (epic question 7); the
      page says so before printing.
- [ ] No shared or workplace QR anywhere (design decision 6).
- [ ] QR encoder chosen and recorded in the story's commit message: QRCoder (MIT, from memory) referenced by
      `Complice.Web` or `Complice.Core`, or a small encoder; license checked on nuget.org before adding.

## Changes

- `src/Complice.Database/tenant/Procedures/CourseLink_Create.sql`: rows without `subject` are not queued.
- New `src/Complice.Core/Training/CourseQrSheet.cs` (QuestPDF + QR image).
- `src/Complice.Web/Pages/App/Training.cshtml(.cs)`: `OnPostPrintCourseAsync`, response `File(bytes,
  "application/pdf")` with `Cache-Control: no-store`.
- Package reference if a library is used; resx keys `CourseQr*`.

## RLS, export, purge, AccountData

None new. The PDF is not stored.

## Tests

- Unit: `CourseQrSheet` makes one page per employee; the QR decodes back to the URL (decode with the same library in
  the test, or check the payload passed to the encoder).
- Database: `CourseLink_Create` with no-email rows creates tokens and queues nothing.
- Browser path: in the course step, print a sheet for an employee without email and check the response is a PDF and
  that no email was queued for that employee (the URL inside the PDF is covered by the unit test).

## Legal review note (docs/legal-review.md)

Add to "Courses": that a printed sheet is a key to take the course in that person's name (same accepted risk as a
forwarded link), and the sheet wording.
