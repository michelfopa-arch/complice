# 05 Certificate PDF

Size: S. Depends on: 03, 04. Ends the smallest useful slice (01 to 05).

**Story.** As an owner (or the employee who took the course), I want a one-page certificate for a completion, so that
I can hand proof to an inspector or keep it in a file.

## Acceptance criteria

- [ ] `tenant.CourseCompletion_Get @TenantId, @CourseCompletionId` returns: employee typed name, business legal name,
      logo key and content type, culture, course title in that culture (`JSON_VALUE` of `ContentEn/Fr`, `$.title`),
      `VersionLabel`, `StartedUtc`, `CompletedUtc`, `ContentHash`, `CourseCompletionId`. No row for another tenant
      (RLS).
- [ ] `Complice.Core/Training/CourseCertificate.cs` (QuestPDF, one page) prints what the design lists: business name
      and logo, typed name, course title in the language taken, version, completed date (Toronto, `OntarioClock`),
      duration (Started to Completed, "not recorded" when `StartedUtc` is null), completion number, first 12 hex
      characters of the content hash, "Information and tools, not legal advice". Labels in the culture of the
      completion.
- [ ] Owner download: `/App/Training?handler=CourseCertificate&id=<CourseCompletionId>` (epic question 3: the
      existing `handler=Certificate` serves uploaded files by `TrainingRecordId`). Course records in the Training list
      show "Certificate" linking there. 404 for another business's id.
- [ ] Employee download: the completion screen of `/{culture}/course/{token}` has "Download my certificate" while the
      token is within `ExpiresUtc`; after that the page says to ask the employer.
- [ ] The PDF is generated on each request and never written to `IFileStore`.
- [ ] Same inputs give the same text (no "printed on" timestamp), so the certificate is reproducible.

## Changes

- New `src/Complice.Database/tenant/Procedures/CourseCompletion_Get.sql`.
- New `src/Complice.Core/Training/CourseCertificate.cs`; `CourseData.GetCompletionAsync`.
- Changed `src/Complice.Web/Pages/App/Training.cshtml(.cs)` (`OnGetCourseCertificateAsync`), `Pages/Course.cshtml(.cs)`
  (`OnGetCertificateAsync` checked against the token: status `used`, not expired, completion of that token).
- Resx: `CourseCertificate*` keys EN/FR.

## RLS, export, purge, AccountData

None new: reads `tenant.CourseCompletion` through RLS. Nothing stored, so nothing to purge from the file store.

## Tests

- Unit: `CourseCertificate` builds a PDF for EN and FR (non-empty bytes; text extraction or QuestPDF document model
  contains name, version, hash prefix), like the binder tests.
- Database: `CourseCompletion_Get` from tenant B returns nothing for A's completion.
- Web: employee certificate refused once the token is expired; refused for a token that is not used.
- Browser path: extend story 04's step: the owner downloads the certificate from the Training page (PDF content type),
  and Dana downloads hers from the completion screen.

## Legal review note (docs/legal-review.md)

Add to "Courses": the certificate wording (EN/FR) and that it states only facts recorded by the app (who typed which
name, which version, when), not that the employer has met its legal duty.
