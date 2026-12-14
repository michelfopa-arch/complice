# 07 Reminders in the weekly email

Size: S. Depends on: 04 (06 for the links to land on a visible page). Ships visible; ends the first useful slice.

**Story.** As an owner, I want my weekly email to tell me which contractor documents are due, late, expiring or
expired, so that I request the CNESST attestation when a contract ends and renew a WSIB clearance before it lapses,
without opening the app.

## Acceptance criteria

- [ ] `Complice.Core/Reminders/ReminderDigest.cs`: new record
      `ContractorAlert(int ContractorId, string ContractorName, string? ContractDescription, string DocTypeCode,
      string NameEn, string NameFr, ChecklistStatus Status, DateOnly? Date)` and property
      `IReadOnlyList<ContractorAlert> Contractors { get; init; } = []`, counted in `ItemCount`, like `NewHires`.
      Only `Due`, `Late`, `ExpiringSoon`, `Expired` become alerts; `NotYet` never does.
- [ ] `ReminderDigest.Build` gains an optional `IEnumerable<ChecklistItem>? contractors` parameter (existing callers
      unchanged); alerts sorted Late, Expired, Due, ExpiringSoon, then by date.
- [ ] `Complice.Web/Reminders/ReminderService.cs`: `ContractorOverview` injected; `DigestAsync` adds
      `ForTenantAsync(tenantId, jurisdictionCode, OntarioClock.Today)`. One extra query per business.
- [ ] `ReminderEmailText.Build`: section `ReminderContractors` with item keys `ReminderContractorDue_<status>`
      (e.g. "Nettoyage ABC, Entretien ménager: contract ended on 3 March; request the Attestation de conformité in
      MonEspace CNESST" / "WSIB clearance of Toitures XYZ expires on 20 May"), link `{app}/contractor/{id}`. At most 10
      lines, then "and N more" linking to `{app}/contractors`.
- [ ] Managers and accountants get the section like the owner (unlike complaints); the email never includes file
      names or file contents.
- [ ] Nothing is emailed to contractors (design decision 8).

## Data and procedures

None new.

## Pages

None (email only; links go to the pages of stories 05 and 06).

## Tests (`tests/Complice.Tests/ReminderTests.cs`)

- Unit: `Build` with checklist items of each status; only the four attention statuses become alerts; order; `IsEmpty`
  false with one alert; existing tests unchanged.
- Unit: `ReminderEmailText` EN and FR for a Québec CNESST late item and an Ontario WSIB expiring item; the "and N more"
  line at 11 items; the French text passes the gender-neutral word list.
- Database: a Québec business with an ended contract and no document gets a queued reminder containing "Attestation
  de conformité"; after a document is recorded, the next test run has no contractor section.
- Browser path: the existing "Reminder email and email preferences" step (Ontario business) asserts the WSIB line from
  story 06's step appears in the test reminder.

## Legal review note

None new (the email repeats the page's wording).
