# 08 Course images

Size: M. Depends on: 04.

**Story.** As an employee, I want simple illustrations in a course section, so that the rules are easier to understand;
as the business, I want the proof to cover exactly the images shown.

## Acceptance criteria

- [ ] `CourseContent` accepts `media.kind = "image"` with `key`, `sha256`, `alt` (required, same language as the
      document) and optional `caption`; videos are still refused until story 09.
- [ ] Media keys are global, never under `tenants/`, and match `courses/{on|qc}/{course}/{version}/...` for the
      version that names them (checked by `CourseContent.Check`).
- [ ] `scripts/course-media.ps1 -Root <folder>` copies every media file named in `content/courses/**.json` into the
      file store (`StorageOptions.LocalRoot` locally) at its key; refuses a file whose SHA-256 differs from the JSON;
      skips a file already present with the same hash; `-Check` reports missing or different files.
- [ ] `/course-media/{**key}` (minimal API in `Program.cs`, no sign-in, rate-limited `"signing"`) serves a key only if
      it is named in a version whose `PublishedOn <= rules.fn_Today()` (a new procedure
      `rules.CourseMedia_Find @Key` returning content type and hash) and returns 404 otherwise; long cache headers
      (the key includes the version, so it never changes).
- [ ] The course page shows the image with its `alt`; images are lazy-loaded and capped in width for phones.
- [ ] Binary media are not committed (design): the JSON's key and hash are the only reference; the files live in a
      folder given to the script.

## Changes

- `src/Complice.Core/Training/CourseContent.cs` (image media, key rule).
- New `scripts/course-media.ps1`.
- New `src/Complice.Database/rules/Procedures/CourseMedia_Find.sql` (`OPENJSON` over `ContentEn`/`ContentFr`
  `$.sections`, current or past versions only).
- `src/Complice.Web/Program.cs`: `MapGet("/course-media/{**key}", ...)` using `IFileStore.OpenReadAsync`.
- `src/Complice.Web/Pages/Course.cshtml`: image rendering.

## RLS, export, purge, AccountData

None: media are global, not under `tenants/`, so `DeleteFolderAsync("tenants/...")` on purge never touches them.
Export unchanged (the content hash already covers media hashes).

## Tests

- Unit: image without `alt` refused; key outside the version folder refused.
- Database: `CourseMedia_Find` finds a key of a current version, not of a 2099 version, not an arbitrary key.
- Web: `/course-media/` returns 404 for `tenants/...` keys and for path traversal (`..`), 200 with the right content
  type for a seeded test image (the `sample` course gets one image in `TestData.sql`, file placed by the test).
- Browser path: the course step checks the sample section image loads (natural width > 0).

## Legal review note (docs/legal-review.md)

Add to "Courses": images are part of the reviewed version (the lawyer reviews them with the text); accessibility
(alt text in both languages) relies on AODA/WCAG expectations from memory.
