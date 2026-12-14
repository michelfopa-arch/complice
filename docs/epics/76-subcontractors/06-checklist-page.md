# 06 Checklist on the contractor page: upload, check, does not apply

Size: M. Depends on: 03, 04, 05. Ships **visible**: adds the nav link.

**Story.** As an owner, I want each contract and contractor to show the documents that apply, with what each one is,
where to get it and check it, and its status, and to record the file, my check or why it does not apply, so that I
know what is missing and keep the proof.

## Acceptance criteria

- [ ] On `Pages/App/Contractor`, each contract shows its contract-scope items and the contractor shows its
      contractor-scope items, from `ContractorOverview` / `ContractorChecklist` (story 04): name, status badge
      (Done, To request at the end of the contract, Due since <date>, Late, Expires on <date>, Expired, Does not apply),
      "Required" or "Recommended", the help text (collapsed), "Official source" link (`SourceUrl`) and "Check it on the
      official service" link (`CheckUrl`, opens in a new tab, `rel="noopener"`).
- [ ] One form per item, three choices:
      1. **Upload the document**: file (`ProofUpload.CheckAsync`, errors `CertificateTooLarge`/`CertificateWrongType`
         reused or contractor-specific keys), issued on, expires on (WSIB prefilled with
         `ContractorChecklist.SuggestedExpiry` and the hint "type the date printed on the clearance").
      2. **I checked it on the official service**: checked on (default today), reference (optional), and optionally a
         file. The checkbox text: "I checked this document myself on the official service on this date." Required to
         save a check.
      3. **Does not apply**: reason (required, 400 characters).
- [ ] Recorded items list their history (latest first): date, what was recorded, who, file download link
      (`OnGetFileAsync(id)` like `Training.OnGetCertificateAsync`, through `ContractorDocument_GetFile`, attachment);
      "Remove" for a mistake.
- [ ] Wording: never "verified", "valid", "compliant" or "protected" as Complice's statement. A done CNESST item reads
      "Attestation recorded on <date>"; the help quotes the CNESST source for what the attestation does. The windows
      of decision A9 are labelled "Complice reminds you ..." not "the law requires ...", except ARQ's 10th day which
      cites its source.
- [ ] The Contractors list shows, per contractor, a count of items needing attention and the worst status.
- [ ] Nav link "Contractors" / "Sous-traitance" in `Pages/Shared/_Layout.cshtml` after Posters, `aria-current` like
      the others, an icon available in `Icons/IconTagHelper.cs` (add one if none fits).
- [ ] Errors from 50135 to 50137, 50071 and 50060 show as field messages, never as a 500.
- [ ] Québec pages show only Québec types; Ontario pages only Ontario types (decision A1).

## Data and procedures

Uses stories 03 and 04; nothing new.

## Pages

Changed `Pages/App/Contractor.cshtml(.cs)`, `Pages/App/Contractors.cshtml(.cs)`, `Pages/Shared/_Layout.cshtml`;
new partial `Pages/App/_ContractorItem.cshtml`; resx keys EN/FR.

## Tests

- `ResourceParityTests`, `GenderNeutralFrenchTests` pass.
- A text test: no resx value under keys `Contractor*` contains "vérifié", "verified", "conforme", "compliant",
  "protégé" or "protected" unless the key is in a short allow-list of help texts that quote a source (decision 4).
- Browser path, Québec step from story 05 continued: the ended contract shows the CNESST item as due; record "Does not
  apply" then remove it; upload a small PDF as the attestation; the item shows "Attestation recorded"; download
  returns `application/pdf`.
- Browser path, new Ontario step "Contractors: WSIB clearance" after "Record a poster with a photo": add a contractor
  with an open construction contract; the WSIB item is required; record a check with an expiry 10 days ahead; the item
  shows "Expires on" with the soon badge; the page contains no Québec text.
- Accessibility scan passes on both pages (labels on every field, status not by colour alone).

## Legal review note

Add to "Contractors": the exact EN and FR wording of the status badges and the check checkbox, for the future lawyer.
