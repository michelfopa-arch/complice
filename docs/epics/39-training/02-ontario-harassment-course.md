# 02 Ontario harassment course v1.0, EN and FR

Size: M. Depends on: 01. Can be written beside 03. Ships dark: `PublishedOn = 2099-12-31` until the lawyer has
reviewed it; a later one-line commit sets the real date.

**Story.** As an Ontario owner, I want a short course that instructs my employees on our harassment and violence policy,
so that I can prove the instruction OHSA asks for without organising a session.

## Acceptance criteria

- [ ] `content/courses/on/harassment/course.json`: `CourseCode = harassment`, `TrainingCode = harassment_instruction`,
      `SortOrder = 10`, `IsListed = true`, version `1.0`, `PublishedOn = 2099-12-31`, `Minutes` about 10.
- [ ] `content/courses/on/harassment/1.0.en.json` and `1.0.fr.json` pass `CourseContent.Check`: same section ids,
      quiz ids and choice ids; one correct choice per question; text only (no `media`).
- [ ] Sections (ids fixed): `what` (what workplace harassment, sexual harassment and violence are), `report` (how to
      report, to whom; uses `{{policy_link}}` and the business's own policy), `next` (what happens after a report:
      investigation, results in writing, no reprisal), `rights` (refusing unsafe work for violence; who else to
      contact: Ministry of Labour). Each legal sentence is covered by an entry in `sources`.
- [ ] Quiz: 4 to 6 questions, one per section at least, each with an `explain` that cites the section.
- [ ] Sources are official Ontario pages only: OHSA (`https://www.ontario.ca/laws/statute/90o01`, sections the text
      uses), "Code of practice to address workplace harassment", "Understand the law on workplace violence and
      harassment" (the URLs already in `Seed/ObligationsOntario.sql`).
- [ ] The text comes from the Ontario rules only (no wording from the Québec templates or courses).
- [ ] French: Ontario French terms (as in the OHSA French version), gender-neutral without point médian
      ("membre du personnel", "personne qui supervise"), checked against #54's word list if it exists.
- [ ] Wording is plain: one idea per sentence, about grade 8 reading level, no legal advice ("information, not
      legal advice" line in the summary or last section).
- [ ] `scripts/course-seed.ps1` regenerated `Seed/CoursesOntario.sql`; the seed test from story 01 passes.
- [ ] docs/legal-review.md has the course entry (below) before the commit.

## Changes

- New `content/courses/on/harassment/course.json`, `1.0.en.json`, `1.0.fr.json`.
- Regenerated `src/Complice.Database/Seed/CoursesOntario.sql`.
- No code change. If the text needs a placeholder other than `{{business_name}}` and `{{policy_link}}`, stop and add
  it in `CourseContent` with a test first (it must be rebuildable from the business's own rows).

## RLS, export, purge, AccountData

None (`rules` data).

## Tests

- Database: the story-01 seed test now covers `ON/harassment/1.0` (parity, hashes, sources not empty).
- Database: `Course_List('ON')` does **not** return `harassment` while `PublishedOn` is 2099-12-31.
- Browser path: none (hidden until review).

## Legal review note (docs/legal-review.md)

New entry "Course: Ontario harassment instruction 1.0" with: the files to read (`content/courses/on/harassment/1.0.*`),
each source used with its URL, and what came from memory:
- whether an online course read alone satisfies "information and instruction" under OHSA s. 32.0.7 (from memory; the
  code of practice may expect it to be specific to the workplace program, which `{{policy_link}}` addresses);
- whether violence (s. 32.0.5) and harassment instruction can be one course;
- the refusal-to-work wording for violence (s. 43, from memory);
- that the French terms match the official French version of the Act.
Publishing: the lawyer's sign-off date becomes `PublishedOn` in `course.json`, regenerated, released.
