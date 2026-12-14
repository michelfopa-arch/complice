# 04 The checklist rules in code

Size: S. Depends on: 01, 03 (record types). Ships dark (pure code and its overview).

**Story.** As an owner, I want Complice to work out, for each contractor and contract, which documents apply, which
are done, due, late, expiring or expired, so that the page and the weekly email say the same thing.

## Acceptance criteria

- [ ] `Complice.Core/Contractors/ContractorChecklist.cs`, a pure static class like `Training/TrainingStatus.cs`:
      `For(types, contractors, contracts, documents, today)` returns, per active contractor, a list of
      `ChecklistItem(ContractorId, ContractId?, DocTypeCode, Requirement, Status, DueOn?, ExpiresOn?, DocumentId?)`.
      - `Requirement`: `Required`, `Recommended` (`requiredWhen` not met, e.g. WSIB outside construction).
      - `Status`: `NotYet` (due date in the future), `Due` (due date passed, within the late window), `Late`,
        `Done`, `ExpiringSoon`, `Expired`, `NotApplicable`.
- [ ] Rules (decision A9 windows; values come from `RuleJson`, not hard-coded):
      - contract scope: one item per non-removed contract whose facts match `appliesWhen`
        (`worksAlone` from the contractor; `construction`, `valueAtLeast25k` from the contract). `contract_end` with
        no `EndOn` gives `NotYet` with no due date. `Late` after `lateAfterDays` (CNESST 30).
      - contractor scope: one item per contractor while it has an **active** contract (start on or before today plus
        the renew window, and end null or on or after today) matching `appliesWhen`; due at the earliest matching
        contract start; `ExpiringSoon` within `renewBeforeDays` of the latest recorded `ExpiresOn`; `Expired` after it.
        No active contract: no item (an expired WSIB clearance of a finished job raises nothing).
      - A document counts for an item when it is not removed and has a file or a check date; a newer
        `NotApplicableReason` row makes the item `NotApplicable`. The latest `RecordedUtc` wins.
- [ ] `ContractorChecklist.SuggestedExpiry(rule, issuedOn)` for `quarterly_20th`: next 20th of Feb, May, Aug or Nov
      on or after `issuedOn`, never more than `maxDays` after it (decision A10).
- [ ] `Complice.Core/Contractors/ContractorOverview.cs` (like `TrainingOverview`): `ForTenantAsync(tenantId,
      jurisdictionCode, today)` calls `ContractorData.TypesAsync` and `OverviewAsync` once and returns a
      `ContractorSnapshot(Items)` with `NeedsAttention` (any `Due`, `Late`, `ExpiringSoon`, `Expired`). Registered in
      DI.

## Data and procedures

None new (reads `rules.ContractorDocumentType_List` and `tenant.ContractorOverview_Get`).

## Pages

None.

## Tests (`tests/Complice.Tests/ContractorChecklistTests.cs`, unit, no database)

- CNESST: contract ending in 10 days → `NotYet`; ended 5 days ago → `Due`; 31 days ago → `Late`; file recorded →
  `Done`; reason recorded → `NotApplicable`; contractor `WorksAlone` → no item; no end date → `NotYet`, no due date;
  removed contract → no item.
- ARQ: construction and at least $25,000 → item due start + 10; either fact false → no item; check recorded → `Done`.
- RBQ: only while a construction contract is active; expiry within 30 days → `ExpiringSoon`.
- WSIB: non-construction → `Recommended`; construction → `Required`; expired while a contract is active → `Expired`;
  contract ended → no item; `SuggestedExpiry`: issued 2027-01-03 → 2027-02-20; issued 2027-02-21 → 2027-05-20;
  issued 2027-03-01 with `maxDays` 90 → 2027-05-20 (within 90); a case where the 20th is beyond 90 days is capped.
- An archived contractor gives no item.
- Browser path: none.

## Legal review note

None new (the windows are product choices, labelled as such on the page, story 06).
