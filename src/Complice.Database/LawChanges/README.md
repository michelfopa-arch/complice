# Law changes

One folder per change to a policy template or a workplace rule, made with `scripts/law-change.ps1`.

- `new-template <code> <versionLabel> <publishedOn>` starts a new template version from the current one: `change.json`, `body.en.md`, `body.fr.md`.
- `new-rule <code> <effectiveFrom>` starts a new rule version from the one in force: `change.json`.
- `preview <folder>` shows what changes and how many businesses it reaches.
- `publish-local` checks every folder, writes `../Seed/LawChanges.sql`, publishes the local database and runs the tests.

A published version never changes. A wrong one is corrected by a newer version.
