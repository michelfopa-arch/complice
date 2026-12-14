# 12 Received documents to review (next version)

Size: S. Depends on: 11.

**Story.** As an owner, I want documents sent through the link to show as "received, to review" until I record my
own check, so that a file from a contractor never counts as checked by itself.

## Acceptance criteria

- [ ] `ContractorChecklist` (story 04): a document with `Source = 'link'` and no `CheckedOn` gives a new status
      `Received` (not `Done`); it becomes `Done` when the owner records a check on that item (a new owner row with
      `CheckedOn`, which may reference the received file: `tenant.ContractorDocument_Add` gains `@FromDocumentId NULL`,
      copying its file columns, same tenant and contractor enforced).
- [ ] The contractor page shows "Received on <date> from <Sent by>, to review" with download, "Check it on the
      official service" and the "I checked it" form prefilled with the received dates.
- [ ] `ReminderDigest`: `Received` items appear once in the next weekly email as "<contractor> sent <document>: check
      it and record your check"; the Contractors list counts them as needing attention.
- [ ] The token's open link list shows "received N of M".

## Data and procedures

Changed `tenant/Procedures/ContractorDocument_Add.sql` (`@FromDocumentId`); no new table.

## Pages

Changed `Pages/App/Contractor.cshtml(.cs)`, `_ContractorItem.cshtml`; resx EN/FR.

## Tests

- Unit: link document without check → `Received`; plus owner check → `Done`.
- Database: `@FromDocumentId` of another contractor or tenant refused (50135).
- Reminder unit test for the received line.
- Browser path: after story 11's upload, the owner sees "to review", records the check, the item turns done.

## Legal review note

None new.
