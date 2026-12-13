# 06 Québec harassment course v1.0, FR and EN

Size: M. Depends on: 01, 03, 04, 05 (the flow is the same for both provinces). Ships dark until legal review.

**Story.** As a Québec owner, I want a course on our psychological and sexual harassment policy that my staff take by
link, so that I can show the training my policy promises.

## Acceptance criteria

- [ ] `Seed/TrainingQuebec.sql` gains `harassment_instruction` (ObligationCode `harassment_policy` as in
      `Seed/ObligationsQuebec.sql`, `EveryEmployee = 0`, `ValidMonths = NULL`), titles and hints FR and EN, written
      from Québec sources.
- [ ] `content/courses/qc/harassment/course.json`, `1.0.fr.json` (written first), `1.0.en.json`; `PublishedOn =
      2099-12-31`; text only.
- [ ] Content written from Québec sources only (LNT ss. 81.18 to 81.20 and 81.19 policy content, CNESST policy page
      already in `ObligationsQuebec.sql`); no sentence, structure or quiz copied from the Ontario course.
- [ ] Sections follow the policy content the Québec obligation lists (what psychological and sexual harassment are,
      how to complain and to whom, investigation and confidentiality, protection from reprisal, the CNESST recourse and
      its delay), each legal sentence sourced.
- [ ] Québec French, gender-neutral without point médian ("personne salariée", "membre du personnel"); English
      follows the French.
- [ ] `CoursesQuebec.sql` regenerated; seed test passes; `Course_List('QC')` hides it while dated 2099.
- [ ] Québec businesses see "Send a course" only when a Québec course is current (no Ontario course ever listed for a
      QC business: `Course_List` filters by the business's `JurisdictionCode`).

## Changes

- `src/Complice.Database/Seed/TrainingQuebec.sql`, `Seed/CoursesQuebec.sql` (generated).
- New `content/courses/qc/harassment/...`.
- `Seed/TestData.sql`: if a Québec test business exists in test data, add a `sample` QC course (FR first) so the
  Québec browser path can run; otherwise the step creates its business like "Québec site: French first..." does.

## RLS, export, purge, AccountData

None (`rules` data; the tenant tables are from story 03).

## Tests

- Database: seed test covers `QC/harassment/1.0`; a QC business's `Course_List` never returns an `ON` course and the
  reverse.
- Browser path: new step after "Québec: posters, first aid training and a new hire": the Québec owner sends the QC
  `sample` course to Léa, who completes it in French on `quebec.dev.localhost`.

## Legal review note (docs/legal-review.md)

New entry "Course: Québec harassment 1.0": files, sources with URLs (LNT on legisquebec.gouv.qc.ca, CNESST pages), and
from memory: whether the 2024 amendments (Bill 42, from memory) make training an explicit employer duty or only a
policy content item; the CNESST complaint delay (2 years for harassment of a sexual nature, from memory); that
"formation" in the policy can be met by an online course.
