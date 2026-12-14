# 02 Contractors and contracts in the database

Size: M. Depends on: nothing (can run beside 01). Ships dark (procedures, RLS, export, purge).

**Story.** As an owner, I want to record the contractors my business hires and each contract with its dates and
facts (construction or not, $25,000 or more or not), so that Complice can tell me which documents are due.

## Acceptance criteria

- [ ] `tenant.Contractor`: `ContractorId` identity PK, `TenantId` (FK), `Name NVARCHAR(200) NOT NULL`,
      `BusinessNumber NVARCHAR(40) NULL` (NEQ or BN), `WorksAlone BIT NOT NULL DEFAULT 0`,
      `ContactName NVARCHAR(200) NULL`, `ContactEmail NVARCHAR(254) NULL`, `CreatedUtc`, `CreatedByUserId` (FK
      `auth.AppUser`), `ArchivedUtc NULL`, `ArchivedByUserId NULL`; index `IX_Contractor_Tenant (TenantId, ArchivedUtc)`.
      No SIN, no address, no bank data (design "Privacy").
- [ ] `tenant.ContractorContract`: `ContractId` identity PK, `TenantId`, `ContractorId` (FK), `Description
      NVARCHAR(200) NOT NULL`, `StartOn DATE NOT NULL`, `EndOn DATE NULL`, `IsConstruction BIT NOT NULL`,
      `ValueAtLeast25k BIT NOT NULL`, `CreatedUtc`, `CreatedByUserId`, `RemovedUtc NULL`, `RemovedByUserId NULL`;
      `CK_ContractorContract_Dates CHECK (EndOn IS NULL OR EndOn >= StartOn)`; index `(TenantId, ContractorId)` and
      `(TenantId, EndOn)`.
- [ ] `tenant.Contractor_Save @TenantId, @ActorUserId, @ContractorId NULL, @Name, @BusinessNumber, @WorksAlone,
      @ContactName, @ContactEmail`: inserts when `@ContractorId` is null, else updates a non-archived row of the
      tenant. Trims; empty strings become NULL. Errors: 50130 CONTRACTOR_NAME_REQUIRED, 50131 CONTRACTOR_NOT_FOUND
      (unknown, other tenant, archived), 50132 EMAIL_INVALID (no `@`, over 254), 50060 PLAN_REQUIRED on insert
      (`billing.fn_Access` = 'free'). Insert calls `ops.Usage_Count 'contractor.created'` with the tenant's province.
      Returns `ContractorId`.
- [ ] `tenant.Contractor_SetArchived @TenantId, @ActorUserId, @ContractorId, @Archived` (like
      `Employee_SetArchived`): archive or restore; archived contractors drop out of reminders.
- [ ] `tenant.ContractorContract_Save @TenantId, @ActorUserId, @ContractId NULL, @ContractorId, @Description,
      @StartOn, @EndOn, @IsConstruction, @ValueAtLeast25k`: insert or update. Errors: 50131 (contractor unknown or
      archived), 50133 CONTRACT_DESCRIPTION_REQUIRED, 50134 CONTRACT_DATES_INVALID (end before start, start before
      2000-01-01 or more than 1 year ahead), 50060 on insert. Insert counts `contract.created`. Returns `ContractId`.
- [ ] `tenant.ContractorContract_Remove @TenantId, @ActorUserId, @ContractId`: sets `RemovedUtc` once; returns 1 or 0.
- [ ] `tenant.ContractorOverview_Get @TenantId, @ContractorId NULL, @IncludeArchived BIT = 0`: three result sets,
      (1) contractors, (2) their non-removed contracts, (3) their non-removed documents (empty until story 03 adds the
      table; story 03 adds the third set). With `@ContractorId` it returns one contractor only.
- [ ] `Complice.Core/Contractors/ContractorData.cs` (from 01, or created here if 01 is not merged): `SaveAsync`,
      `SetArchivedAsync`, `SaveContractAsync`, `RemoveContractAsync`, `OverviewAsync`, results as records
      `Contractor`, `ContractorContract`; SQL errors mapped to a `ContractorSaveResult` enum the way
      `Pages/App/Training.cshtml.cs` maps 50060 and 50070.

## RLS, export, purge, AccountData

- `Security/TenantIsolation.sql`: filter + block after insert + block after update on both tables
  (the coverage test in `TenantIsolationTests` fails otherwise).
- `tenant.Tenant_Export`: two result sets after the last current one, `SELECT * ... ORDER BY` id;
  `AccountData.Tables` gets `"contractors"`, `"contractor-contracts"` in the same order.
- `tenant.Tenant_Purge`: `DELETE tenant.ContractorContract`, then `tenant.Contractor`, before `tenant.Employee`
  (story 03 inserts `ContractorDocument` before them).
- Test classes that delete tenants row by row (`TenantIsolationTests` cleanup) add the deletes in the same order.
- Retention: none (business record, kept while the business exists, deleted on purge).

## Pages

None (story 05).

## Tests (`tests/Complice.Tests/ContractorTests.cs`, database)

- Save, update, archive, restore a contractor; each error code; plan check: a free-plan tenant gets 50060 on insert,
  an update of an existing row on a lapsed plan still works (as other paid features).
- Contract save and update, each error, remove hides it from `ContractorOverview_Get`.
- Isolation: business A cannot read, update, archive or attach a contract to B's contractor (50131, and RLS test);
  RLS coverage test passes.
- `AccountTests`: export names include `contractors`, `contractor-contracts`; purge leaves no row.
- Usage: one `contractor.created` and one `contract.created` row in `ops.UsageDaily` for the province.
- Browser path: none yet.

## Legal review note

Add to "Contractors": what is kept about a contractor (name, NEQ or BN, contact name and email, a yes/no for
"works alone", construction and $25,000), why, and that for a self-employed person this is personal information the
business is responsible for (Law 25, PIPEDA; Complice processes it for the business, as for employees).
