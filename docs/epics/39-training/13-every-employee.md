# 13 Harassment instruction expected of every employee

Size: S. Depends on: 02 published (lawyer's answer), 04, 11 released at least one release earlier; 06 for Québec.

**Story.** As an owner, I want the Training page and reminders to show which employees have not yet received
harassment instruction, so that nobody is forgotten.

## Acceptance criteria

- [ ] Only after the lawyer confirms instruction is owed to every worker (story 02's legal entry): Ontario
      `harassment_instruction` gets `EveryEmployee = 1` in `Seed/TrainingOntario.sql`; Québec likewise in
      `Seed/TrainingQuebec.sql` only after story 06's entry is answered.
- [ ] Released at least one release after story 04 (and 11), with a news/changelog line telling owners first, so the
      dashboard turning "missing" is expected (design risk "Training page change").
- [ ] Hint text says how to clear it: send the course, or record an in-person session with the existing form (a
      manual record satisfies the training as today).
- [ ] `TrainingStatus.Applicable` and the dashboard count unchanged in code; only the seed flag changes.
- [ ] `ReminderDigest` lists the missing count for this training like other `EveryEmployee` trainings.

## Changes

- `src/Complice.Database/Seed/TrainingOntario.sql` (and `TrainingQuebec.sql`), hints EN/FR.
- Optional: news entry through the existing news tooling (`src/Complice.Database/news`), if that is how owners are told.

## RLS, export, purge, AccountData

None.

## Tests

- Unit (`TrainingStatusTests`): an `EveryEmployee` course with no records lists every active employee as missing
  (already covered generically; add the `harassment_instruction` case by code).
- Database: an Ontario test business with two employees and one course completion shows one missing.
- Browser path: the course step checks the Training page shows the not-yet-instructed employee as missing.

## Legal review note (docs/legal-review.md)

Record the lawyer's answer (who must receive instruction, when, and whether it must be repeated) with the source, and
the date the flag was switched.
