# 05 Contractors list and contractor page

Size: M. Depends on: 02. Ships dark: the pages work by URL; the nav link comes with story 06.

**Story.** As an owner, I want a Contractors page where I add a contractor, see my contractors, and open one to add
or edit its contracts, so that the business's contractors are in one place.

## Acceptance criteria

- [ ] `Pages/App/Contractors.cshtml(.cs)` (route `/{culture}/app/contractors`, pattern of `Pages/App/Employees`):
      table of active contractors (name, NEQ or BN, open contracts count), "Show archived" toggle, an "Add a
      contractor" form (name, NEQ or BN, "works alone, no employees" checkbox with a one-line explanation, contact name
      and email, all optional except the name). Saving redirects to the contractor's page.
- [ ] `Pages/App/Contractor.cshtml(.cs)` (route `/{culture}/app/contractor/{id:int}`, pattern of
      `Pages/App/Employee`): contractor details with edit and archive/restore; contracts table (description, start,
      end, construction yes/no, $25,000 or more yes/no) with add, edit and remove; 404 for another business's id.
- [ ] The page intro states, in the business's province only (decision A1), what the page is for and links to the
      province's #77 guide; one sentence: "Information, not legal advice. Complice does not check documents; you check
      them on the official services." with the disclaimer link used elsewhere.
- [ ] The contract form labels the two facts plainly: "Construction work (needs an RBQ licence in Québec)" for QC and
      "Construction work" for ON; "Worth $25,000 or more before taxes, alone or with your other contracts with this
      contractor this calendar year" shown only on the Québec domain (the ARQ fact is Québec-only; Ontario stores 0).
- [ ] Free plan (and lapsed trial): the list shows the guide link and the upgrade prompt used by Training for
      50060; no add form. Existing rows stay readable.
- [ ] Owner, manager and accountant can use both pages (epic question 4); nothing for signed-out users.
- [ ] All text in `Resources/SharedResource.resx` and `.fr.resx`, keys prefixed `Contractor`; French per decision A11
      ("Sous-traitance", "entreprise sous-traitante", "personne travailleuse autonome"); dates with the existing
      `ToLongText()` helpers.

## Data and procedures

Uses story 02's procedures through `ContractorData`; nothing new.

## Pages

New `Pages/App/Contractors.cshtml(.cs)`, `Pages/App/Contractor.cshtml(.cs)`, optional partial
`Pages/App/_ContractFields.cshtml`. No nav link yet.

## Tests

- `ResourceParityTests` and `GenderNeutralFrenchTests` (razor and resx) pass with the new keys.
- Page test (as other page tests using the test host, if present; otherwise database tests through `ContractorData`):
  an Ontario business's contractor page does not contain "CNESST", "Revenu Québec", "RBQ" or "25 000"; a Québec
  business's does not contain "WSIB".
- Browser path (`tools/browser/paths.mjs`): new step "Québec: contractors and a contract" after "Québec: posters, first
  aid training and a new hire": open `/fr/app/contractors` by URL, add "E2E check Nettoyage" (not working alone), open
  it, add a contract "Entretien ménager" that started 60 days ago and ended 7 days ago, not construction; the contract
  is listed. Cleanup is covered by `Tenant_Purge` (story 02).
- `scripts/a11y-check.ps1` / `tools/browser/scan.mjs`: add both pages to the scanned list if pages are listed there.

## Legal review note

None new.
