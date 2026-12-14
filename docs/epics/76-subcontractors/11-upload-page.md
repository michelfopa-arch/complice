# 11 Public upload page (next version)

Size: M. Depends on: 10. Ships visible with 10. Needs the Director's answer on malware scanning (epic question 3).

**Story.** As a contractor, I want to open the link I received, see which documents the business asks for and where to
get each one, and upload them, so that I send them in one visit without creating an account.

## Acceptance criteria

- [ ] `Pages/Upload.cshtml(.cs)` at `/{culture}/upload/{token}` (pattern of `Pages/Sign.cshtml.cs`), rate limit
      `"signing"`, no sign-in, `noindex`, no third-party content.
- [ ] Two-step lookup like `EmployeeData.GetSigningPageAsync`: `auth.ContractorUploadToken_Find @TokenHash` on a plain
      connection (status `ok`, `expired`, `closed`), then `tenant.ContractorUploadPage_Get @TenantId, @TokenHash` on a
      tenant connection: business legal name and logo (`LogoFile.DataUrlAsync`), contractor name, requested types with
      name and help in the page language, `CheckUrl` and `SourceUrl`. It shows **nothing already uploaded** (a
      forwarded link leaks nothing).
- [ ] Per requested document: file (`ProofUpload.CheckAsync`: PDF, PNG, JPEG, 5 MB), issued on, expires on when the
      type expires, plus one typed "Sent by" name for the whole form. A short privacy line: who sees the files (the
      business and its team), why the business asks, link to the privacy page.
- [ ] `tenant.ContractorDocument_AddFromLink @TenantId, @TokenHash, @DocTypeCode, @IssuedOn, @ExpiresOn, @FileKey,
      @FileName, @ContentType, @SentByName`: token open and the code in its `RequestedJson`; inserts with
      `Source = 'link'`, `RecordedByUserId = NULL`, no `CheckedOn` (the owner checks, decision 4); `UPDLOCK` on the
      token; the link stays reusable until closed or expired (renewals need several visits, design decision 6). Errors:
      50138 on a bad or closed token, 50136 without file. Adds column `SentByName NVARCHAR(200) NULL` to
      `tenant.ContractorDocument` (exported).
- [ ] Files saved with `ProofUpload.SaveAsync(..., "contractors", ...)`; the business's `PublicId` comes from the
      page lookup, never from the request.
- [ ] Confirmation page in the page language; language switch keeps the token; the Québec link is served only on the
      Québec domain and the Ontario one on the Ontario domain (the token's tenant province must match
      `RequestJurisdiction`, otherwise redirect to the right domain).
- [ ] If the Director chose scanning: files go to a quarantine prefix and become downloadable only once the scan result
      is clean (DevOps story outside this epic); if not, the decision and its date are written in the story's commit.

## RLS, export, purge

`ContractorUploadToken_Find` reads outside RLS by hash; everything else on the tenant connection.

## Pages

New `Pages/Upload.cshtml(.cs)`; resx EN/FR (French gender-neutral).

## Tests

- Database: expired, closed, unknown token refused; a code not requested refused; upload with a token of B never
  writes to A; two uploads on the same link both stored; `SentByName` exported.
- Unit/page: a PNG renamed `.pdf` is stored as PNG; a 6 MB file refused; an EXE refused.
- Browser path: continue the Québec step: open the emailed link in a fresh context, upload a PDF for the CNESST
  attestation with "E2E check Sender"; the confirmation shows; reopening the link shows no uploaded file name.
- Accessibility scan on the upload page (fresh context, no sign-in).

## Legal review note

Add to "Contractors": the upload page's privacy line, that IP and user agent are not stored (or, if the team decides
to store them as for signatures, that they are), and the retention of contractor files.
