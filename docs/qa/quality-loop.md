# Quality loop (from 2026-12-16)

Owner request, Director plan: rounds of exactly two agents (a UI reviewer and a bug hunter) until the pilots, each round
simpler than the one before. Each round: the agents find and fix on their own branch; the Director merges both, runs the
unit tests, pushes (a green release check deploys), and records the round here.

Measured each round (new owner, phone, first policy signed without help): minutes, screens, clicks, fields typed.

| Round | Date | Minutes (ON / QC) | Screens | Clicks | Fields | Bugs fixed | UI changes | Notes |
|---|---|---|---|---|---|---|---|---|
| 0 (Sally's review) | 2026-12-16 | 8-9 / 10 (skimming) | 13 | 14 | 10 / 14 | 9 | 17 | baseline before her changes |
| 1 (bug hunter) | 2026-12-16 | - | - | - | - | 5 (3 major, 2 minor; one of the major is the unit test deadlock) | 0 | report: qa-report-loop-round1-2026-12-16.md; 3 full unit runs clean, every browser path passed; the UI reviewer's line is separate |
