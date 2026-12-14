# 09 Adoption numbers for the stop rule

Size: S. Depends on: 03. Ships for the operator only (Admin page).

**Story.** As the Director, I want the Admin page to show how many paying Québec businesses use Contractors and how
many ended contracts got their attestation, so that on day 90 I apply the stop rule from numbers, not impressions.

## Acceptance criteria

- [ ] `ops.ContractorAdoption_Get @Since DATE` (operator session, as other admin procedures; reads across tenants):
      one row per province with
      - `PayingBusinesses`: tenants with paid access (`billing.fn_Access` not 'free'; trial excluded) today;
      - `WithContractor`: of those, how many created at least one contractor on or after `@Since`;
      - `EndedContracts`: non-removed contracts with `EndOn` between `@Since` and today minus 30 days;
      - `EndedWithAttestation`: of those, how many have a non-removed `cnesst_attestation` document (file, check or
        reason) recorded no later than `EndOn` plus 30 days (Québec only; NULL for Ontario);
      - `WsibExpiredWhileActive` (Ontario): items expired while a contract was active, for information.
      No business names, no personal data, only counts.
- [ ] `Pages/Admin/Index.cshtml(.cs)`: a "Contractors (#76)" box with the numbers, the two percentages, and the
      thresholds from the epic (20% at 60 days, 60% of ended contracts, stop under 5% at 90 days). `@Since` defaults
      to the first day with a `contractor.created` row in `ops.UsageDaily`; editable in the query string.
- [ ] Churn comparison is not automated in v1: the box says "compare churn by hand at 6 months" (the Director's
      reading, roadmap note).

## Data and procedures

New `ops/Procedures/ContractorAdoption_Get.sql`; changed `Security/AppExecutor.sql` if grants are listed there.

## Pages

Changed `Pages/Admin/Index.cshtml(.cs)`; resx keys EN/FR (the admin page is bilingual like the rest).

## Tests (`tests/Complice.Tests/AdminTests.cs`)

- Two paying Québec tenants, one with a contractor: `WithContractor` 1 of 2; an ended contract with an attestation at
  end + 20 days counts, one at end + 40 days does not; a trial tenant is not counted as paying; a non-operator
  session gets nothing (as other `ops` admin procedures).
- Browser path: the existing "Admin page for an operator" step asserts the box is present.

## Legal review note

None (counts only, no personal data).
