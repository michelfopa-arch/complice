# 03 Recorded documents and checks in the database

Size: M. Depends on: 01, 02. Ships dark.

**Story.** As an owner, I want each document I get from a contractor, each check I make on the official service, and
each "does not apply, because ..." stored with its dates and file, so that I have the proof and the history.

## Acceptance criteria

- [ ] `tenant.ContractorDocument`: `DocumentId` identity PK, `TenantId`, `ContractorId` (FK), `ContractId NULL` (FK
      `tenant.ContractorContract`), `DocTypeCode VARCHAR(40) NOT NULL`, `IssuedOn DATE NULL`, `ExpiresOn DATE NULL`,
      `CheckedOn DATE NULL`, `CheckedByUserId INT NULL`, `CheckReference NVARCHAR(100) NULL`,
      `NotApplicableReason NVARCHAR(400) NULL`, `FileKey NVARCHAR(400) NULL`, `FileName NVARCHAR(200) NULL`,
      `ContentType VARCHAR(100) NULL`, `Source VARCHAR(10) NOT NULL DEFAULT 'owner'`
      (`CK ... IN ('owner','link')`), `RecordedUtc`, `RecordedByUserId NULL`, `RemovedUtc NULL`, `RemovedByUserId NULL`.
      Checks: file triple all null or all set (as `CK_TrainingRecord_File`); `CK_ContractorDocument_Something`: at
      least one of `FileKey`, `CheckedOn`, `NotApplicableReason`; `ExpiresOn > IssuedOn` when both set;
      `Source = 'owner'` requires `RecordedByUserId`. Indexes `(TenantId, ContractorId)`, `(TenantId, ExpiresOn)`.
- [ ] `tenant.ContractorDocument_Add @TenantId, @ActorUserId, @ContractorId, @ContractId NULL, @DocTypeCode,
      @IssuedOn, @ExpiresOn, @CheckedOn, @CheckReference, @NotApplicableReason, @FileKey, @FileName, @ContentType`:
      - 50135 DOCUMENT_INVALID: type not in the tenant's province (join `tenant.Tenant.JurisdictionCode`, decision
        A1), scope `contract` without a contract of that contractor, scope `contractor` with a contract, contractor
        archived or of another tenant, contract removed;
      - 50136 DOCUMENT_EMPTY: no file, no check date and no reason (after trimming);
      - 50137 CHECK_DATE_INVALID: `@CheckedOn` in the future or before 2000-01-01;
      - 50071 EXPIRY_INVALID (reused): `@ExpiresOn <= @IssuedOn`;
      - 50060 PLAN_REQUIRED;
      - inserts; `CheckedByUserId = @ActorUserId` when `@CheckedOn` is set; `ops.Usage_Count
        'contractor_doc.recorded'` with `@Detail = DocTypeCode`; returns `DocumentId`.
- [ ] `tenant.ContractorDocument_Remove @TenantId, @ActorUserId, @DocumentId` (once, like `TrainingRecord_Remove`).
      The file stays in storage (history; deleted with the business folder on purge).
- [ ] `tenant.ContractorDocument_GetFile @TenantId, @DocumentId` returns `FileKey, FileName, ContentType` for a
      non-removed row of the tenant (like `TrainingRecord_GetFile`).
- [ ] `tenant.ContractorOverview_Get` returns its third result set from this table.
- [ ] `ContractorData`: `AddDocumentAsync(...)` returning `ContractorDocumentResult` (`Added(id)`, `Invalid`,
      `Empty`, `CheckDateInvalid`, `ExpiryInvalid`, `PlanRequired`), `RemoveDocumentAsync`, `GetFileAsync`;
      record `ContractorDocument`.
- [ ] File keys come from `ProofUpload.SaveAsync(upload, files, tenantPublicId, "contractors", ct)` (decision A6);
      no new storage code.

## RLS, export, purge, AccountData

- `Security/TenantIsolation.sql`: the three predicates on `tenant.ContractorDocument`.
- `Tenant_Export`: result set `contractor-documents` after the two from story 02; `AccountData.Tables` appended.
  `BusinessExport` already copies every `...FileKey` column's file; its readme text (EN and FR, around lines 125 and
  134 of `Complice.Web/Account/BusinessExport.cs`) adds `contractor-documents.csv` to the list.
- `Tenant_Purge`: `DELETE tenant.ContractorDocument` before `ContractorContract` and `Contractor`. Files go with the
  business folder (`ClosedBusinessPurge`).

## Pages

None (story 06).

## Tests (`ContractorTests.cs`, database)

- Add with a file only, a check only, a reason only; each error; scope rules both ways; an Ontario business cannot add
  `cnesst_attestation` and a Québec business cannot add `wsib_clearance` (50135).
- Remove hides it from the overview and from `GetFile`.
- Isolation: A cannot add a document to B's contractor or read B's file (`GetFile` returns nothing); RLS coverage.
- Export of a business with a document whose file exists contains `contractor-documents.csv` and the file in the
  zip (extend the existing `AccountTests` export case).
- Usage row `contractor_doc.recorded` with the type as detail.
- Browser path: none yet.

## Legal review note

Add to "Contractors": that a recorded check is the business's own statement ("checked on the official service on
<date>", with an optional reference), stored with who recorded it; Complice checks nothing.
