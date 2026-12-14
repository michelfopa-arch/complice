# 01 Document types and rules seed

Size: S. Depends on: nothing (can run beside 02). Ships dark (rule data only).

**Story.** As the team, we want the documents a business may need from a contractor stored as rule data per
province, each with its official source, so that the checklist, the pages and the reminders read one place and a rule
correction fixes every business at once.

## Acceptance criteria

- [ ] `rules.ContractorDocumentType` exists with `PK (JurisdictionCode, DocTypeCode)`, FK to `rules.Jurisdiction`,
      `Scope VARCHAR(10)` with `CK_ContractorDocumentType_Scope CHECK (Scope IN ('contract','contractor'))`,
      `NameEn/NameFr NVARCHAR(200)`, `HelpEn/HelpFr NVARCHAR(MAX)` ("## / -" format like guide text), `RuleJson`
      with `CK_ContractorDocumentType_Rule CHECK (ISJSON(RuleJson) = 1)`, `SourceUrl NVARCHAR(400) NOT NULL`,
      `CheckUrl NVARCHAR(400) NULL`, `SortOrder INT`.
- [ ] Seed `Seed/ContractorDocumentsQuebec.sql` (MERGE, like `TrainingQuebec.sql`) with three rows:
      - `cnesst_attestation`, scope `contract`, rule
        `{"appliesWhen":{"worksAlone":false},"due":{"from":"contract_end","days":0},"lateAfterDays":30}`;
        source the CNESST leaflet DC100-2037-4; check URL MonEspace CNESST. Help says: request it in MonEspace at the
        end of each contract; the contractor has 14 days to answer; only this document releases your business from the
        contractor's unpaid premiums (CNESST, quoted with the source); the Validation de conformité at the start does
        not release you; a self-employed person working alone is not an employer, and LATMP s. 9 may make them your
        worker (link to the CNESST worker vs self-employed page).
      - `arq`, scope `contract`, rule
        `{"appliesWhen":{"construction":true,"valueAtLeast25k":true},"due":{"from":"contract_start","days":10}}`;
        source the Revenu Québec construction contracts page; check URL the Revenu Québec "vérification obligatoire"
        page. Help says "where it applies", the 7th/10th day deadlines, validity to the end of the month of issue plus
        3 months, and that once $25,000 is reached between the same parties in a calendar year the obligation stays.
      - `rbq_licence`, scope `contractor`, rule
        `{"appliesWhen":{"construction":true},"due":{"from":"contract_start","days":0},"renewBeforeDays":30}`;
        source the RBQ "vérifier la licence" page; check URL the RBQ register.
- [ ] Seed `Seed/ContractorDocumentsOntario.sql` with `wsib_clearance`, scope `contractor`, rule
      `{"due":{"from":"contract_start","days":0},"requiredWhen":{"construction":true},"renewBeforeDays":14,
      "expires":{"kind":"quarterly_20th","months":[2,5,8,11],"maxDays":90}}`; source and check URL
      wsib.ca clearance FAQ and Quick access clearances. Help says what the principal risks without one (labour part of
      the contract, WSIB), that it is free, and that in construction it must be in place before work starts and for the
      whole job.
- [ ] Both seeds are included from `Seed/Script.PostDeployment.sql` next to the training seeds. Each seed starts with
      a comment: who read the official pages, on which date, and which statements came from a third party or memory
      (Revenu Québec pages refuse automated readers: a person reads them by hand before merge).
- [ ] `rules.ContractorDocumentType_List @JurisdictionCode` returns the rows of one province by `SortOrder`.
- [ ] `Complice.Core/Contractors/ContractorRule.cs`: `ContractorDocumentType` record and `ContractorRule.Parse(json)`
      into a typed record (`AppliesWhen`, `RequiredWhen`, `Due`, `LateAfterDays`, `RenewBeforeDays`, `Expires`);
      unknown properties are refused (a typo fails the test, not production).
- [ ] `Complice.Core/Contractors/ContractorData.cs`: `TypesAsync(jurisdictionCode)`; registered in
      `ServiceCollectionExtensions.cs`.
- [ ] French texts gender-neutral (epic decision A11); every legal sentence of the help ends with or sits under its
      source.

## Data and procedures

- New `rules/Tables/ContractorDocumentType.sql`, `rules/Procedures/ContractorDocumentType_List.sql` (granted through
  `Security/AppExecutor.sql` like the other rules procedures).
- New `Seed/ContractorDocumentsQuebec.sql`, `Seed/ContractorDocumentsOntario.sql`; changed
  `Seed/Script.PostDeployment.sql`.
- No tenant table, no RLS change (rules are global).

## Pages

None.

## Tests

- New `tests/Complice.Tests/ContractorRuleTests.cs`:
  - database: every row's `RuleJson` parses with `ContractorRule.Parse`; every `SourceUrl` is https and on an official
    domain for its province (QC: `cnesst.gouv.qc.ca`, `revenuquebec.ca`, `rbq.gouv.qc.ca`, `quebec.ca`; ON:
    `wsib.ca`, `ontario.ca`); every `Scope` matches its rule (a `contract_end` due date only on `contract` scope);
  - no Québec row cites an Ontario source and the reverse (CLAUDE.md: each province its own domain);
  - unit: `Parse` refuses unknown properties and missing `due`.
- `GenderNeutralFrenchTests`: a new fact reads `NameFr` and `HelpFr` of `rules.ContractorDocumentType` and runs the
  same word list as the guides test.
- Browser path: none (no page).

## Legal review note (docs/legal-review.md)

Add "Contractors": for each seeded type, the statement shown, its source, and what came from a third party or memory:
ARQ thresholds and deadlines (Mallette, CFIB; Revenu Québec read by hand), whether ARQ binds a non-construction client,
the CNESST prescription (how long to keep the attestation), WSIB non-construction liability (policy 14-02-04).
