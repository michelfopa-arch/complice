# 08 Binder section

Size: S. Depends on: 06. Ships visible.

**Story.** As an owner, I want my compliance binder to list my contractors' documents and checks, so that I can show
an inspector or my accountant what I collected and when.

## Acceptance criteria

- [ ] `Complice.Core/Binder/BinderDocument.cs`: new labels in `BinderLabels` (`Contractors`, `ColContractor`,
      `ColContract`, `ColDocument`, `ColRecorded`, `ColChecked`, `NoContractorRows`) and a section after Posters:
      one row per checklist item of active contractors: contractor, contract (or "all contracts"), document name in the
      binder's language, status, date recorded, "checked by the business on <date>" when a check exists, expiry.
- [ ] Files are not embedded; the binder says "files are in Complice and in the business export".
- [ ] The section is left out when the business has no contractor (no empty section).
- [ ] Wording as story 06: the business's records, not Complice's verification.
- [ ] `Pages/App/Binder.cshtml.cs` loads `ContractorOverview` and passes the rows.

## Data and procedures

None new.

## Pages

Binder PDF only.

## Tests (`tests/Complice.Tests/BinderTests.cs`)

- A Québec business with one contract and a recorded attestation: the binder text contains the contractor name and
  "Attestation de conformité"; a business without contractors has no contractor section.
- Browser path: the existing "Download the compliance binder" step still passes (Ontario business with the WSIB row
  from story 06).

## Legal review note

None new.
