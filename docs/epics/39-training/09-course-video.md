# 09 Course video with captions and transcript

Size: M. Depends on: 08.

**Story.** As an employee, I want a short video in my language with captions and a transcript, so that I can follow the
course however I prefer; as the business, I want proof of the exact video shown.

## Acceptance criteria

- [ ] `CourseContent` accepts `media.kind = "video"` with `key`, `sha256`, `captions` (WebVTT key), `captionsSha256`,
      `transcript` (required, same language), optional `poster` image key and hash. A video without captions or
      transcript fails `Check` (design rule).
- [ ] `scripts/course-media.ps1` handles `.mp4` and `.vtt` like images (hash check, global keys).
- [ ] `/course-media/{**key}` serves video with range requests (`File(stream, "video/mp4",
      enableRangeProcessing: true)`; `LocalFileStore` returns a seekable `FileStream`). For `AzureBlobFileStore`,
      verify the returned stream is seekable or wrap it; if not seekable, the story documents that video on Azure
      waits for a blob-direct approach (from memory: blob streams are not seekable).
- [ ] The page uses `<video controls preload="metadata">` with `<track kind="captions" srclang default>` and the
      transcript in a `<details>` below; the section can be completed without playing the video (the transcript says
      the same thing), so no "must watch" tracking (no progress table, design).
- [ ] Videos are in the language of the document only (EN video in `*.en.json`, FR video in `*.fr.json`).
- [ ] Explainer videos from `docs/marketing/videos` are used only when all three design conditions hold (frozen
      file at a `courses/...` key with its hash in the JSON; EN and FR with captions; no claim the course text does
      not source) **and** the video explains the law to employees, not the product. As of 2026-12-13 none of the three
      scripts qualifies (they address owners and show Complice; see epic question 6). Ontario courses use only videos
      written from Ontario rules; Québec courses only from Québec rules.
- [ ] A course version that adds a video is a new version (e.g. `1.1`) with a change summary; it goes through legal
      review like text.
- [ ] Size budget recorded in the script: warn above 30 MB per file (phones on mobile data).

## Changes

- `src/Complice.Core/Training/CourseContent.cs` (video media).
- `scripts/course-media.ps1` (mp4, vtt; size warning).
- `src/Complice.Web/Program.cs` course-media endpoint (range processing, content types `video/mp4`, `text/vtt`).
- `src/Complice.Web/Pages/Course.cshtml` (video, track, transcript).
- Possibly `src/Complice.Core/Storage/AzureBlobFileStore.cs` (seekable stream), only if verified necessary.

## RLS, export, purge, AccountData

None (global media; content hash covers media hashes).

## Tests

- Unit: video without captions, without transcript, or with captions outside the version folder refused.
- Web: a range request (`Range: bytes=0-99`) on a test video returns 206 with 100 bytes; `.vtt` served as `text/vtt`.
- Browser path: the sample course gets a tiny test video (generated in the test setup, not committed); the step checks
  the `<track>` is present and the transcript opens. Accessibility check passes.

## Legal review note (docs/legal-review.md)

Add to "Courses": each video and its captions and transcript are reviewed as part of the version; accessibility of
video (captions, transcript) under AODA/WCAG and Québec's accessibility standards is from memory; music or voice
licences for any video reused from #53.
