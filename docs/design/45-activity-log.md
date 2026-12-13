# #45 Activity log: technical design

Status: design ready, build after launch (roadmap phase G; E moved it there on 2026-12-13, no customers to inspect yet).
Author: Winston (architect). Grounded in the repo as of 2026-12-13; anything marked "from memory" was not checked in the repo.

Goal: who did what and when (adopted, signed, marked done, deleted, invited). The owner sees it, the binder prints it
for inspectors, and support can answer "who changed this".

## Decisions

| # | Decision | Why |
|---|----------|-----|
| 1 | One table `tenant.ActivityLog`, ordinary columns, insert-only. | It is filtered (date, employee), tenant-secured and counted: CLAUDE.md says ordinary columns. |
| 2 | Rows are written **inside the procedure that makes the change**, through `tenant.Activity_Record`, in the same transaction. | Same pattern as `ops.Usage_Count`: the log rolls back with the change, and no C# path can forget it. |
| 3 | No triggers, no SQL Server Audit / temporal tables. | Triggers cannot know the actor (the procs get `@ActorUserId`); temporal tables record rows, not intent. Boring wins. |
| 4 | Store codes, not sentences: `Action` code + short `Detail` (template code, version, obligation code, count). Text is built in C# from the resx at read time. | One row reads in EN and FR; wording can improve without touching data. |
| 5 | Actor names are not copied into the log; they are joined at read time (`auth.AppUser`, `tenant.Employee`). | A deleted user's row is already anonymised by `auth.AppUser_Erase`; copying names would undo that erasure. |
| 6 | Actor kinds: `owner`, `manager`, `accountant`, `employee`, `system`, `operator`. | Matches the real roles: `AppUser.Role` (owner/manager), accountants acting on a client (`auth.fn_SignedInUser`), employees via link, workers (Stripe, archive), Complice support. |
| 7 | Kept as long as the business exists; deleted by `tenant.Tenant_Purge`; included in the data export. Not in `ops.Retention_Purge`. | It is a business record, like signatures and evidence (see the header of `Retention_Purge`). |
| 8 | Under Row-Level Security like every tenant table (filter + both block predicates). | `TenantIsolationTests.Every_table_with_a_TenantId_...` requires it, and nothing reads it before the business is known. |
| 9 | Page is owner-only (owner and an accountant acting as owner); managers do not see it. | Same rule as team, billing and the complaint/incident registers (`OWNER_REQUIRED` 50080). |
| 10 | The binder prints the last 12 months, newest first, at most 300 rows, **without** complaint-case and privacy-incident entries. | Those registers are confidential; the inspector binder should not reveal that a harassment case exists. The full log is in the app and the export. |
| 11 | No backfill of history. | No customers yet; everything is local test data. The log starts on the day it ships. |
| 12 | No IP address or user agent in the log. | The signature already keeps them (`tenant.Acknowledgment`); the log should not become a second store of personal data. |

## Data model

```sql
-- src/Complice.Database/tenant/Tables/ActivityLog.sql
-- Who did what and when in a business (roadmap #45). Insert-only: only tenant.Activity_Record inserts, only
-- tenant.Tenant_Purge deletes. Action is a code (text comes from the resx); Detail holds codes or short values, never
-- free text a user typed into a confidential register.
CREATE TABLE [tenant].[ActivityLog]
(
    [ActivityId]      BIGINT        IDENTITY (1, 1) NOT NULL,
    [TenantId]        INT           NOT NULL,
    [OccurredUtc]     DATETIME2(0)  NOT NULL CONSTRAINT [DF_ActivityLog_OccurredUtc] DEFAULT (SYSUTCDATETIME()),
    [ActorKind]       VARCHAR(10)   NOT NULL,
    [ActorUserId]     INT           NULL,   -- owner, manager, accountant, operator
    [ActorEmployeeId] INT           NULL,   -- employee acting through a link
    [Action]          VARCHAR(40)   NOT NULL,  -- 'policy.adopted', 'policy.signed', ...
    [SubjectKind]     VARCHAR(20)   NULL,   -- 'adopted_policy', 'employee', 'obligation', 'training_record', ...
    [SubjectId]       INT           NULL,   -- id of that row, for the link in the app
    [EmployeeId]      INT           NULL,   -- the employee the action is about (filter "everything about Bea")
    [Detail]          NVARCHAR(400) NULL,   -- e.g. 'harassment_policy v2', 'first_aid', '3', an invited email
    CONSTRAINT [PK_ActivityLog] PRIMARY KEY CLUSTERED ([ActivityId]),
    CONSTRAINT [FK_ActivityLog_Tenant] FOREIGN KEY ([TenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [FK_ActivityLog_ActorUser] FOREIGN KEY ([ActorUserId]) REFERENCES [auth].[AppUser] ([UserId]),
    CONSTRAINT [FK_ActivityLog_ActorEmployee] FOREIGN KEY ([ActorEmployeeId]) REFERENCES [tenant].[Employee] ([EmployeeId]),
    CONSTRAINT [FK_ActivityLog_Employee] FOREIGN KEY ([EmployeeId]) REFERENCES [tenant].[Employee] ([EmployeeId]),
    CONSTRAINT [CK_ActivityLog_ActorKind] CHECK ([ActorKind] IN ('owner', 'manager', 'accountant', 'employee', 'system', 'operator')),
    CONSTRAINT [CK_ActivityLog_Actor] CHECK (
        ([ActorKind] IN ('owner', 'manager', 'accountant') AND [ActorUserId] IS NOT NULL AND [ActorEmployeeId] IS NULL)
        OR ([ActorKind] = 'employee' AND [ActorEmployeeId] IS NOT NULL AND [ActorUserId] IS NULL)
        OR ([ActorKind] IN ('system', 'operator') AND [ActorEmployeeId] IS NULL))
);
GO
CREATE NONCLUSTERED INDEX [IX_ActivityLog_Tenant] ON [tenant].[ActivityLog] ([TenantId], [ActivityId] DESC);
GO
CREATE NONCLUSTERED INDEX [IX_ActivityLog_Employee] ON [tenant].[ActivityLog] ([TenantId], [EmployeeId], [ActivityId] DESC) WHERE [EmployeeId] IS NOT NULL;
```

`ActivityId` order is the display order (monotonic, cheaper than sorting by time; keyset paging on it).
Size: a small business makes a few thousand rows a year; no partitioning or archiving needed.

## Procedures

### New

- `tenant.Activity_Record @TenantId, @Action, @ActorUserId = NULL, @ActorEmployeeId = NULL, @ActorKind = NULL,
  @SubjectKind = NULL, @SubjectId = NULL, @EmployeeId = NULL, @Detail = NULL`
  Called inside the writing procedures (like `ops.Usage_Count`). When `@ActorKind` is NULL it is derived:
  `@ActorEmployeeId` set → `employee`; `AppUser.TenantId = @TenantId` → `AppUser.Role` (owner/manager);
  `AppUser` of another business → `accountant`; nothing → `system`. Operator calls pass `'operator'` explicitly.
  Reads `auth.AppUser` directly, not `auth.fn_SignedInUser` (that function answers "which business is open now",
  not "who is this user to this business").
- `tenant.Activity_List @TenantId, @ActorUserId, @EmployeeId = NULL, @FromUtc = NULL, @ToUtc = NULL, @BeforeId = NULL,
  @Take = 50, @ForBinder = 0`. Owner check like `ComplaintCase_Delete` (50080 OWNER_REQUIRED). Returns rows with
  the actor display name and the employee name joined. `@ForBinder = 1` leaves out `complaint.*` and `incident.*`.
- `ops.Admin_Activity @TenantId, @BeforeId = NULL, @Take = 100`: the same list for support, run on
  `SqlConnectionFactory.OpenForOperatorAsync` (RLS filter lets `SESSION_CONTEXT('Operator') = 1` read every tenant).

### Changed: write one log row

Roadmap verbs first (slice 1), the rest in slice 4. Action codes reuse the `ops.Usage_Count` event names where one exists.

| Procedure | Action(s) | Actor | Subject / Detail |
|-----------|-----------|-------|------------------|
| `tenant.Policy_Adopt` | `policy.adopted` or `policy.updated` (same test as its `@UsageEvent`) | user | adopted_policy / `TemplateCode vX` |
| `tenant.OwnPolicy_Save` | `ownpolicy.saved` | user | adopted_policy / `own` + ObligationCode (the title stays in the policy row) |
| `tenant.OwnPolicy_Remove` | `ownpolicy.removed` | user | own_policy |
| `tenant.Acknowledgment_Sign` | `policy.signed` | employee (`@EmployeeId` from the token) | adopted_policy / template code or `own`; EmployeeId |
| `tenant.SignatureRequest_Create` | `signature.requested` (one row per call) | user | adopted_policy / number of links |
| `tenant.ObligationEvidence_Record` | `obligation.done` or `obligation.undone` | user | obligation / ObligationCode |
| `tenant.Employee_Save` | `employee.added` or `employee.updated` | user | employee; EmployeeId |
| `tenant.Employee_SetArchived` | `employee.archived` or `employee.restored` | user | employee; EmployeeId |
| `tenant.TrainingRecord_Add` | `training.recorded` | user | training_record / TrainingCode; EmployeeId |
| `tenant.TrainingRecord_Remove` | `training.removed` | user | training_record / TrainingCode; EmployeeId |
| `tenant.PosterRecord_Add` | `poster.recorded` | user | poster_record / PosterCode |
| `tenant.NewHirePack_Send` | `newhire.pack_sent` | user | employee / number of links; EmployeeId |
| `tenant.NewHireStep_Record` | `newhire.step` | user | employee / StepCode; EmployeeId |
| `tenant.ComplaintCase_Save`, `_Delete` | `complaint.saved`, `complaint.deleted` | owner | complaint_case / Reference only |
| `tenant.PrivacyIncident_Save`, `_Delete` | `incident.saved`, `incident.deleted` | owner | privacy_incident / Reference only |
| `auth.Invitation_Create` | `team.invited` | owner | invitation / invited email |
| `auth.Invitation_Revoke` | `team.invite_revoked` | owner | invitation / invited email |
| `auth.Invitation_Accept` | `team.joined` | the new member | app_user |
| `auth.TenantMember_Remove` | `team.removed` | owner | app_user |
| `tenant.Tenant_Create` | `business.created` | user | |
| `tenant.TenantProfile_Save` | `business.profile_saved` | user | |
| `tenant.TenantLogo_Save` | `business.logo_set` or `business.logo_removed` | user | |
| `tenant.Tenant_Close` | `business.closed` | owner | (visible during the 30-day wait, then purged) |
| `tenant.Tenant_Archive` | `business.archived` | system | |
| `billing.StripeEvent_Apply` | `plan.changed` (only when PlanCode or Status changes) | system | PlanCode + Status |
| `billing.PolicyPurchase_Record`, `_Refund` | `purchase.recorded`, `purchase.refunded` | system | TemplateCode or `all` |
| `auth.PracticeClient_Add`, `_Remove` | `accountant.added`, `accountant.removed` | user | practice name |

Signature changes (C# callers and tests follow):
- `tenant.Employee_Save` and `tenant.Employee_SetArchived` have no `@ActorUserId` today: add it (required).
  `EmployeeData.SaveAsync` / `SetArchivedAsync` gain `actorUserId`; callers are `Pages/App/Employee*`, the import page
  (`EmployeeImport.cshtml.cs` calls `SaveAsync` per row, so an import of 30 people gives 30 `employee.added` rows:
  fine and truthful) and the tests.
- `ComplaintCase_Delete` and `PrivacyIncident_Delete` are hard deletes without a transaction: wrap delete + log in one.
- Procedures that `THROW` after `BEGIN TRANSACTION` already roll back; the log call goes just before `COMMIT`.

Not logged (no value to an inspector or support): `Checklist_Hide`, `Tenant_SetReminders`, `CalendarFeed_Set`,
`TrialEmail_*`, `Reminder_Record`, sign-in. Sign-ins are not business activity; `AppUser.LastSignInUtc` covers support.

Operator: the operator connection is read-only today (`OpenForOperatorAsync`), so nothing writes `operator` rows yet.
The kind exists so the first support action that changes a business (for example extending a trial) logs itself.

## RLS, export, purge

- `Security/TenantIsolation.sql`: add filter + block-after-insert + block-after-update on `tenant.ActivityLog`.
  System writers (Stripe, archive worker) run without `SESSION_CONTEXT('TenantId')` and are allowed by `fn_TenantWrite`.
- `tenant.Tenant_Export`: add `SELECT * FROM [tenant].[ActivityLog] WHERE [TenantId] = @TenantId ORDER BY [ActivityId];`
  as the last result set; add `"activity-log"` at the end of `AccountData.Tables` (`AccountTests` line ~179 checks the names).
- `tenant.Tenant_Purge`: `DELETE FROM [tenant].[ActivityLog] WHERE [TenantId] = @TenantId;` **first** among tenant
  tables (it references Employee and AppUser).
- `auth.AppUser_Erase` / `AppUser_Delete`: nothing to do; the log keeps the UserId and shows the anonymised name.
- Test cleanup: every test class that deletes its test tenant row by row (see `TenantIsolationTests.DisposeAsync`)
  must delete `tenant.ActivityLog` first, or the FK fails. Grep for `DELETE FROM tenant.Employee` in tests.

## Where it shows

- App page `Pages/App/Activity` (owner): newest first, 50 per page (keyset on `ActivityId`), filters month and employee.
  Each row: date and time in Toronto time, who ("Marie (owner)", "Bea, by link", "Complice"), what (resx
  `Activity_<action>` with Detail filled in), link to the subject when it still exists.
- Employee page: the same list filtered by `EmployeeId` (last 20).
- Admin page: per business, `ops.Admin_Activity`, for support.
- Binder PDF (`Core/Binder/BinderDocument.cs`): new `BinderContent.Activity` (list of `BinderActivityRow(string When,
  string Who, string What)`) and labels in `BinderLabels`; a last section "Activity log" rendered as a 3-column table like
  the training section, with the line "Last 12 months; the complete log is in Complice and in the data export".
  `Pages/App/Binder.cshtml.cs` loads it with `Activity_List @ForBinder = 1, @FromUtc = now - 12 months, @Take = 300`.

## Tests (tests/Complice.Tests/ActivityLogTests.cs)

1. Each roadmap verb writes exactly one row with the right `Action`, `ActorKind`, `ActorUserId`/`ActorEmployeeId` and
   `EmployeeId`: adopt, sign through a link (actor `employee`), mark done/undo, remove a training record, invite, archive.
2. Owner vs manager vs accountant: the same action by each gives `owner`, `manager`, `accountant`.
3. Rollback: a failing call writes nothing (sign with a wrong quiz answer → 50054 and no `policy.signed` row; adopt a
   non-current version → 50041 and no row).
4. `Activity_List` refuses a manager (50080); `@ForBinder = 1` hides `complaint.*` and `incident.*`.
5. Guard: every procedure whose definition writes a `[tenant]` or `[auth].[Invitation]` table calls `Activity_Record`,
   or is in an allow-list with the reason (query `sys.sql_modules`, same style as `OutsidePolicy`). Also: no procedure
   other than `Tenant_Purge` contains `UPDATE`/`DELETE` on `ActivityLog`. This keeps future procedures honest.
6. Isolation: add one case to `TenantIsolationTests` (A lists its activity and sees none of B's); the RLS coverage test
   passes only once the policy lines are added.
7. Export/purge: `AccountTests` export names updated; purge test asserts no `ActivityLog` row is left.
8. Binder: a generated binder with activity rows contains the section title (same approach as the training tests).
9. Browser path step (`tools/browser/paths.mjs`): owner opens Activity after adopting a policy and sees the row.

## Risks

- **Forgotten writers.** A new procedure that changes data and does not log. Mitigation: guard test 5.
- **Erasure vs. proof.** After a member deletes their account, the log says "Deleted user". Acceptable: the business
  still sees *that* someone with that role acted. Add to docs/legal-review.md: whether an inspector-facing log may show
  an erased name (PIPEDA / Law 25 retention vs. erasure), from memory, not checked.
- **Binder confidentiality.** Hiding complaint/incident rows is a product judgment; note it in legal-review.md.
- **Test cleanup FKs.** Many test classes delete tenants table by table; each needs the new delete first (see above).
- **Deadlocks in tests.** `Tenant_Purge` already deadlocks in parallel cleanup (comment in `TenantIsolationTests`); one
  more table does not change that, but keep cleanup one statement at a time.

## Slice plan (one developer, about 3 days)

1. **Log written** (1 day): table, `Activity_Record`, RLS lines, export, purge, the roadmap-verb procedures in the table
   above (policy, signature, obligation, employee incl. the new `@ActorUserId`, training, team), tests 1-3, 5-7.
2. **Owner page and support view** (0.5-1 day): `Activity_List`, `ops.Admin_Activity`, `Pages/App/Activity`, employee
   page list, resx EN/FR for every action, browser step.
3. **Binder section** (0.5 day): `BinderContent.Activity`, labels, test 8.
4. **Remaining writers** (0.5 day): business/profile/logo/close/archive, Stripe plan changes, purchases, accountant
   practice, complaint/incident. Extend the guard allow-list to empty except the "not logged" list above.

Each slice ends with `dotnet test tests/Complice.Tests` and `.\scripts\release-check.ps1` per CLAUDE.md.
