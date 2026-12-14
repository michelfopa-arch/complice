# Epic #76: Subcontractor documents and expiry reminders

Status: planned, after launch (roadmap phase G). Broken down by Winston (architect) with Sofia's slicing method,
2026-12-14. Sources: the design sketch `docs/design/subcontractor-documents.md`, Mary's research
`docs/research/subcontractor-documents-2026-12.md`, roadmap #76 and #77. Grounded in the repo as of 2026-12-14
(commit b21ca9d); anything marked "from memory" was not checked in the repo or on an official page.

## Goal

A business lists the contractors it hires and their contracts. Complice shows, per province and with the official
source, which documents protect the business and when each is due: in Québec the CNESST attestation de conformité at
the end of each contract, the Revenu Québec attestation for construction contracts of $25,000 or more where it
applies, the RBQ licence; in Ontario the WSIB clearance and its expiry. The owner uploads the files and records each
check they made on the official service. The weekly email reminds them when something is due, late or about to
lapse. Complice never says a document is verified or that the business is protected.

The first useful result (stories 01 to 07): a Québec owner whose cleaning contract ended last week gets "request the
Attestation de conformité in MonEspace CNESST" in Monday's email, uploads it, and sees the contract as done.

## Scope

First version (stories 01 to 09):
- Rule data `rules.ContractorDocumentType`, one seed per province, the rule as JSON, names and help in EN/FR columns.
- Business data under RLS: `tenant.Contractor`, `tenant.ContractorContract`, `tenant.ContractorDocument`.
- A checklist computed in C# from the rules, the contract's facts and the recorded documents (never stored).
- Pages `/App/Contractors` (list) and `/App/Contractor` (one contractor, its contracts and checklist): the owner
  uploads files, records "I checked on the official service on <date>", or marks "does not apply, because ...".
- Reminders in the existing weekly email (`ReminderDigest`), owner and team members as today.
- Binder section, business export, purge on closing.
- Adoption numbers on the Admin page, for the success metric and the stop rule.

Next version (stories 10 to 12), built only if the stop rule passes: an upload link for the contractor (a link, never
an account), sent by the owner with "Ask for it", and a "received, to review" state.

Later (no story yet; each needs its own decision):
- Québec staffing agency permit and the agency's Revenu Québec attestation (not in the Director's first version).
- Insurance certificate (contractual, no legal rule found; Mary 2.5).
- CNESST "Validation de conformité" at the start and "Suivi de l'état de conformité" as optional tips (they do not
  release the client; the help text of `cnesst_attestation` mentions them in v1).
- CCQ lettre d'état de situation, Ontario ESA licence (electrical work), TSSA.
- Retention purge of contractor files N years after the contract ends (needs the CNESST prescription answer; until
  then files stay while the business exists, as training and poster files do: `ops.Retention_Purge` header).
- Due dates in the calendar feed (`Complice.Core/Calendar/ComplianceCalendar.cs`), a dashboard tile.
- A "contractors" line in the Law 25 policy template's categories of personal information (a template version).

Out of scope (design decision 11): bids, payment holds, prequalification questionnaires, audits, OCR, automated
lookups or scraping of government services, emails sent to contractors on a schedule.

## Director decisions already recorded (not reopened)

1. After launch, inside the existing plans, no extra price. Free plan sees the guide (#77) and the upgrade prompt.
2. First version = Contractors page, Québec per-contract checklist (CNESST attestation de conformité at the end of
   each contract; Revenu Québec attestation for construction contracts of $25,000 or more where it applies; RBQ
   licence), Ontario WSIB clearance expiry, files uploaded by the business, reminders in the weekly email.
3. Next = an upload link for the subcontractor: a link, never an account.
4. The business records each check it made on the official service; Complice never claims to verify anything.
5. Québec content never on the Ontario domain; each province has its own seed and its own sources.
6. Information, not legal advice; every rule statement cites an official source.
7. Success metric and stop rule as in #76 (see "Measure" below).
8. No lawyer for now (owner decision 2026-12-14, CLAUDE.md): rules are seeded once checked against the official pages
   by a person on the team; every doubt goes to docs/legal-review.md as the future lawyer's list, with sources and what
   came from memory. No `PublishedOn` gate waits for a lawyer.

## Architect decisions for this epic (Winston, 2026-12-14)

| # | Decision | Why |
|---|---|---|
| A1 | A contract's province is the business's province (`tenant.Tenant.JurisdictionCode`); no `JurisdictionCode` column on contracts or documents. A Québec business sees only Québec types, an Ontario business only Ontario types. | One email = one account = one business, and a business is in one province (`ReminderService` already uses `profile.JurisdictionCode`). Keeps Québec content off the Ontario domain by construction. Work done in the other province: later, if asked. |
| A2 | `rules.ContractorDocumentType` keeps `Scope` (`'contract'` or `'contractor'`) as an ordinary column; the rest of the rule (applies when, due, expiry, renew before) is `RuleJson`. | The procedures filter and validate on the scope (a contract document needs a `ContractId`); CLAUDE.md: anything filtered stays in columns. |
| A3 | The checklist is computed in C# by a pure class `ContractorChecklist` (like `TrainingStatus`), fed by one procedure `tenant.ContractorOverview_Get` that returns contractors, contracts and documents in three result sets. The page and the weekly email use the same code. | One source of truth for "what is due"; one query per business for the weekly run (design asked for that); pure logic is unit-tested without a database. Replaces the design's `ContractorAlerts_List` in SQL. |
| A4 | A recorded item is a `tenant.ContractorDocument` row with at least one of: a file, a check date (`CheckedOn`), a "does not apply" reason. Rows are never deleted; mistakes are removed (`RemovedUtc`), like `tenant.TrainingRecord`. | Same pattern as training; history kept. |
| A5 | Column names say "checked", not "verified": `CheckedOn`, `CheckedByUserId`, `CheckReference`. Page text: "You checked it on the official service on <date>". | Director decision 4 in the code itself. |
| A6 | Files reuse `ProofFile` and `ProofUpload` as they are: PDF, PNG or JPEG sniffed by magic bytes, 5 MB (not the design's 10 MB), key `tenants/{publicId}/contractors/{random}.{ext}` from `ProofFile.NewKey`. Served only through an authenticated handler with the file name (attachment). | Reuse, no new upload code; 5 MB is enough for a scanned attestation. |
| A7 | A contractor that "works alone" (self-employed, no employees) is a column `WorksAlone`; the CNESST attestation does not apply to it (it is not an "employeur", CNESST leaflet DC100-2037-4), and the page says why and cites LATMP s. 9 as a point to check, with the CNESST page on worker vs self-employed. | Mary 2.1. The deemed-worker case is not decided by the app. |
| A8 | The contract stores yes/no facts, never amounts: `IsConstruction`, `ValueAtLeast25k`. | Less to keep (design); the ARQ rule needs only the threshold. |
| A9 | Our reminder windows are product choices and are labelled as such, not as law: CNESST attestation reminded from the contract end and "late" 30 days after; ARQ due 10 days after work starts (that one is the rule, Mary 2.2); expiring documents reminded 30 days before (WSIB 14). | Wording rule 5 of the design. |
| A10 | WSIB clearance: the owner types the expiry printed on the clearance; the form suggests the next 20th of February, May, August or November on or after the issue date, capped at 90 days from issue. | WSIB clearance FAQ: up to 90 days, most end on those dates. |
| A11 | French UI uses "sous-traitance", "entreprise sous-traitante", "personne travailleuse autonome", "votre entreprise (donneuse d'ouvrage)"; never "le sous-traitant" or "l'entrepreneur" for people. Nav label: "Sous-traitance" / "Contractors". | CLAUDE.md gender-neutral French without point médian. |
| A12 | Error numbers 50130 to 50139 are reserved for this epic. | Existing codes go to 50121; note: epic #39 story 03 plans 50110/50111, which already exist (`BAD_DAYS`, `BUSINESS_NOT_FOUND`); flagged to the Director, not fixed here. |
| A13 | Plan check 50060 PLAN_REQUIRED on every create (contractor, contract, document), as `TrainingRecord_Add` does with `billing.fn_Access`. | Design decision 9. |
| A14 | Usage counts with `ops.Usage_Count` inside the procedures: `contractor.created`, `contract.created`, `contractor_doc.recorded` (Detail = DocTypeCode). | Feeds the measure without a new table. |

## Data model summary

```
rules.ContractorDocumentType  (JurisdictionCode, DocTypeCode) PK; Scope 'contract'|'contractor'; NameEn/Fr; HelpEn/Fr;
                              RuleJson (ISJSON); SourceUrl; CheckUrl NULL; SortOrder
tenant.Contractor             ContractorId; TenantId; Name; BusinessNumber NULL (NEQ or BN); WorksAlone;
                              ContactName NULL; ContactEmail NULL; CreatedUtc/ByUserId; ArchivedUtc/ByUserId NULL
tenant.ContractorContract     ContractId; TenantId; ContractorId; Description; StartOn; EndOn NULL;
                              IsConstruction; ValueAtLeast25k; CreatedUtc/ByUserId; RemovedUtc/ByUserId NULL
tenant.ContractorDocument     DocumentId; TenantId; ContractorId; ContractId NULL (NULL = contractor-wide);
                              DocTypeCode; IssuedOn NULL; ExpiresOn NULL; CheckedOn NULL; CheckedByUserId NULL;
                              CheckReference NULL; NotApplicableReason NULL; FileKey/FileName/ContentType NULL (all or
                              none); Source 'owner'|'link'; RecordedUtc; RecordedByUserId NULL; RemovedUtc/ByUserId NULL
-- next version only:
auth.ContractorUploadToken    TokenHash (SHA-256 only), TenantId, ContractorId, ContractId NULL, RequestedJson,
                              CreatedUtc/ByUserId, ExpiresUtc (30 days), ClosedUtc NULL. Outside RLS like SigningToken.
```

Seed v1: Québec `cnesst_attestation` (contract), `arq` (contract), `rbq_licence` (contractor); Ontario
`wsib_clearance` (contractor).

## Existing code reused

- Data and rules pattern: `Complice.Core/Training/TrainingData.cs`, `TrainingOverview.cs`, `TrainingStatus.cs`
  (data class, overview gatherer, pure status class).
- Files: `Complice.Core/Storage/IFileStore.cs`, `ProofFile.cs`; `Complice.Web/Storage/ProofUpload.cs`; the download
  handler pattern `OnGetCertificateAsync` in `Pages/App/Training.cshtml.cs` with `TrainingRecord_GetFile`.
- Pages: `Pages/App/Employees.cshtml(.cs)` (list and add form) and `Pages/App/Employee.cshtml(.cs)` (one record and
  its items); nav in `Pages/Shared/_Layout.cshtml`; icons through `Icons/IconTagHelper.cs`; resx
  `Resources/SharedResource.resx` and `.fr.resx`.
- Reminders: `Complice.Core/Reminders/ReminderDigest.cs` (add `Contractors` like `Training`, `NewHires`),
  `Complice.Web/Reminders/ReminderService.cs` (`DigestAsync`), `ReminderEmailText.cs` (`Add(...)` sections),
  `Background/ReminderWorker.cs` unchanged.
- Export and closing: `Complice.Core/Account/AccountData.cs` (`Tables`), `tenant.Tenant_Export`,
  `tenant.Tenant_Purge`, `Complice.Web/Account/BusinessExport.cs` (exports any `...FileKey` column with its file),
  `Complice.Core/Account/ClosedBusinessPurge.cs` (deletes `tenants/{publicId}/`), `scripts/lib/TestApp.ps1`
  `Remove-TestData` (calls `Tenant_Purge`).
- Binder: `Complice.Core/Binder/BinderDocument.cs`, `Pages/App/Binder.cshtml.cs`.
- Measure: `ops.Usage_Count`, `Pages/Admin/Index.cshtml(.cs)`.
- Next version: `auth.SigningToken`, `auth.SigningToken_Find`, `tenant.SigningPage_Get`, `Pages/Sign.cshtml(.cs)`,
  rate limit `"signing"` in `Program.cs`, `LoginCodes.GenerateLinkToken` / `HashLinkToken`,
  `Signing/SignatureEmail.cs`, `LogoFile.DataUrlAsync`.
- Tests: `TenantIsolationTests` (RLS coverage, `OutsidePolicy`), `ResourceParityTests`, `GenderNeutralFrenchTests`,
  `ReminderTests`, `AccountTests`, `BinderTests`; browser path `tools/browser/paths.mjs` run by
  `scripts/e2e-check.ps1`.

## Dependencies

- **#77 (guides and quiz question)** ships first, before launch. The Contractors page links to the province's guide,
  and the free plan sees it. The quiz answers are the demand signal that justifies starting this epic.
- **#45 Activity log**, if it ships first: its guard test makes every procedure writing a `[tenant]` table call
  `tenant.Activity_Record` or be allow-listed; stories 02, 03 then add the calls (`contractor.created`,
  `contract.created`, `contractor_doc.recorded`, `contractor_doc.removed`).
- **#43 Report a problem** (exists): shown on the Contractors pages, so a wrong rule is reported against its type.
- No other epic blocks this one.

## Measure (from #76 and the design)

- Success: 20% of paying Québec businesses record a contractor within 60 days of release; 60% of ended Québec
  contracts get an attestation recorded (file, check or "does not apply") within 30 days of the contract end; those
  businesses churn less than the rest after 6 months; zero reports of "it said I was covered when I was not".
- Stop rule: under 5% of paying Québec businesses with a contractor 90 days after release: stop at the first version,
  do not build stories 10 to 12. Story 09 puts the numbers on the Admin page; the Director reads them on day 90.

## Risks

| Risk | Mitigation |
|---|---|
| A rule is wrong and an owner thinks they are covered | Wording never says "protected" or "verified"; source link next to every item; rules are data, fixed once for all; #43 report link; doubts in docs/legal-review.md. |
| ARQ rule may not bind a non-construction client (Mary 2.2, not verified) | The item shows only when the contract is construction and at least $25,000, labelled "where it applies", with "does not apply, because ..." one click away; noted for the lawyer list. |
| Revenu Québec and LégisQuébec pages refuse automated readers | A person on the team reads them by hand before story 01 is merged and writes the date read in the seed comment. |
| Files from outsiders (next version) | Magic-byte sniffing, 5 MB, attachment only, link expires and can be closed; Defender for Storage cost asked of DevOps (question 3). |
| A neighbouring topic, low use | #77 measures demand first; story 09 and the stop rule. |
| Reminder email grows long | One line per contractor and kind, capped at 10 lines with "and N more" (story 07). |

## Stories (in order)

| # | Story | Size | Ships |
|---|-------|------|-------|
| 01 | [Document types and rules seed](01-document-types.md) | S | dark |
| 02 | [Contractors and contracts in the database](02-contractors-and-contracts.md) | M | dark; can run beside 01 |
| 03 | [Recorded documents and checks in the database](03-documents.md) | M | dark |
| 04 | [The checklist rules in code](04-checklist.md) | S | dark |
| 05 | [Contractors list and contractor page](05-contractor-pages.md) | M | dark (URL only, no nav link) |
| 06 | [Checklist on the contractor page: upload, check, does not apply](06-checklist-page.md) | M | **visible**: nav link added |
| 07 | [Reminders in the weekly email](07-reminders.md) | S | visible; ends the first useful slice |
| 08 | [Binder section](08-binder.md) | S | visible |
| 09 | [Adoption numbers for the stop rule](09-adoption-numbers.md) | S | operator only |
| 10 | [Upload link and "Ask for it" (next version)](10-upload-link.md) | M | only if the stop rule passes |
| 11 | [Public upload page (next version)](11-upload-page.md) | M | only if the stop rule passes |
| 12 | [Received documents to review (next version)](12-received-review.md) | S | only if the stop rule passes |

Order: 01 and 02 in parallel (two worktrees), then 03, 04, 05, 06, 07; 08 and 09 in either order; 10 to 12 after the
day-90 reading. First version: 4 M + 5 S, about 12 to 16 working sessions (roughly 3 weeks for one developer), larger
than the design's "M+S+S" because the release check, the bilingual texts and the two browser path steps are counted.
Next version: 2 M + 1 S, about 1.5 weeks.

Every story ends per CLAUDE.md: `dotnet test tests/Complice.Tests`, a browser path step when it has a page,
the release check (CI on push, or `.\scripts\release-check.ps1` locally when risky), commit and push, roadmap and
artifact updated, doubtful legal points in docs/legal-review.md with sources and what came from memory.

## Open questions (Winston's proposed answers; the Director decides when the epic starts)

1. **Contract with no end date.** The CNESST attestation is due "at the end of each contract"; an ongoing
   maintenance contract may never end. Proposal: the page shows "request at the end of the contract" and no reminder;
   when `EndOn` is null and the contract started more than 12 months ago, the checklist suggests setting an end date
   or splitting by year (text only, no rule claimed).
2. **Same contractor, several contracts.** One attestation per contract (CNESST: "pour chaque contrat"). Proposal: no
   shortcut that copies one attestation to several contracts in v1.
3. **Malware scanning of uploaded files.** Owner uploads in v1 are the business's own files; contractor uploads
   (story 11) are outsiders'. Proposal: v1 ships without scanning (same as training certificates today); DevOps prices
   Defender for Storage before story 11, and story 11 does not ship without a decision.
4. **Managers and accountants.** Proposal: owner, manager and accountant all use the pages (as Training); archive
   and remove also allowed to all three (same as employees).
5. **RBQ licence for non-construction clients.** The client-side benefit is in the CCQ page (joint wage liability),
   relevant to construction. Proposal: `rbq_licence` applies only when the contractor has a construction contract.
6. **WSIB for non-construction Ontario contracts.** Proposal: shown as "recommended" (not "required") with the WSIB
   source on the principal's liability, as the design said; the reminder still fires when one recorded expires while a
   contract is active.
