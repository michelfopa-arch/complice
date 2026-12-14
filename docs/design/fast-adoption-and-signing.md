# #87 Fast adoption and signing: technical design

Status: design ready, build in the order A to H. Author: Winston (architect), 2026-12-14.
Input: Sally's [friction audit](friction-audit-2026-12.md) and the Director's decisions of 2026-12-14 (listed below).
Based on the repo at b430dd4. Anything marked "from memory" was not checked against an official text.

## The short version

- **One link per person** signs every pending policy, one after another with "2 of 3" progress. Each policy is still
  its own act of signing and its own `tenant.Acknowledgment` row, with the hash of the exact text shown. The link
  is the existing `auth.SigningToken` with `AdoptedPolicyId` NULL ("every policy this person has to sign").
- **Key people** (who signs, who receives complaints, the second person, the privacy officer) are a new tenant
  table with ordinary columns. Positions come from a new `rules.Position` list (English and Québec French,
  gender-neutral) or free text. Template fields say which key person they take (`rules.TemplateField.KeyPersonRole`),
  so every policy form fills itself. The adopted text still keeps its own snapshot in `ValuesJson`, as today.
- **One box per language is shown; the other is folded.** Form only, no data change.
- **"Send all unsigned policies"** sends one email per person through a new page, *Signatures by person*, which is
  also where reminders, QR codes and paper sheets are handled.
- **Drafts** go in a new `tenant.PolicyDraft` table, saved as the owner types, and deleted when the policy is adopted.
- **Staff without email**: one QR code or link per person for all their policies, and one combined sign-off sheet
  per person, recorded in one action as one `tenant.PaperSignature` row per policy.
- **Reminders**: the weekly email is grouped by person; staff get automatic reminders 3 and 7 days after a link was
  emailed; an expired link offers "Ask for a new link".
- **Guided pass** after setup: key people, then each required policy with a preview and an explicit adopt click,
  then send. Timing is measured from new columns on `tenant.AdoptedPolicy`.
- **The proof stays as strong as today, or gets stronger:** one record per policy version with its hash, time, typed
  name, language, IP address, user agent and quiz. In addition we record which link was used, how it was delivered
  and the address it was sent to, and the page refuses a signature if the text changed while the person was reading.
- 8 slices: A M, B M, C S, D S, E M, F M, G M, H M. About 6 to 7 weeks of one developer's time. Every slice can be
  deployed on its own.

## Director decisions this design follows

1. Build in this order: A sign-all link, B key people, C one box per language, D send all, E drafts, F per person for
   staff without email, G reminders, H guided pass.
2. Employees do not draw their signature now. The owner's drawn signature on adopted policies and the binder comes
   later (roadmap #35) and is not part of this design.
3. The proof stays at least as strong as today. Nothing takes effect without the owner's explicit adopt click.

## What exists today and is reused

| Piece | Where | Reused for |
|---|---|---|
| Single-use signing link, only its SHA-256 stored, outside Row-Level Security, looked up before the business is known | `auth.SigningToken`, `auth.SigningToken_Find` | the per-person link (A), the QR code (F), reminders (G) |
| Signing page: language, logo, quiz, typed name, rate limit `"signing"` | `Pages/Sign.cshtml(.cs)` | the per-person page (A) |
| Insert-only signature with the hash of the exact text in the language read, IP address, user agent and quiz | `tenant.Acknowledgment`, `tenant.Acknowledgment_Sign` (AD-7) | unchanged; one row per policy |
| Which signatures count after a new adoption (same wording in the same language) | `tenant.fn_SignaturesInForce`, `fn_SignatureEvents` | how A works out what is pending |
| New-hire pack: one email per person listing the policies to sign | `tenant.NewHirePack_Send`, `Signing/NewHirePackEmail.cs` | the template for every per-person email (A, D, G) |
| Paper signatures recorded by the owner, with an optional scan | `tenant.PaperSignature`, `SignOffSheet` page | the combined sheet (F) |
| Answers per language (`field:en`, `field:fr`), one language is enough | `PolicyValues`, `_PolicyField.cshtml`, `Policy_Adopt` | key people prefill (B), folding (C) |
| Weekly digest | `ReminderService`, `ReminderDigest`, `ops.Reminder_ListDue`, `ReminderWorker` (every 30 min) | grouping by person (G), staff reminders (G) |
| Usage counts with no person or business | `ops.UsageDaily`, `ops.Usage_Count` | measuring H |

## Data model

All changes are in the database project and deploy through the DACPAC (AD-14). Every new column is either NULL or has
a default, so existing rows need no script. New tables that hold `TenantId` are added to
`Security/TenantIsolation.sql` with a filter predicate and both block predicates (`TenantIsolationTests` fails otherwise).
Every new table and column gets a header comment in the same style as the existing ones.

### New tables

```sql
-- rules.Position: a short bilingual list of positions an owner can pick for a key person (roadmap #87). Stable
-- reference data, seeded by Seed/Positions.sql; the Québec French editor has the last word on the French.
-- JurisdictionCode NULL: offered in both provinces; 'QC' or 'ON': only there (for example the privacy officer).
CREATE TABLE [rules].[Position]
(
    [PositionCode]     VARCHAR(40)   NOT NULL,
    [JurisdictionCode] CHAR(2)       NULL,
    [SortOrder]        INT           NOT NULL,
    [NameEn]           NVARCHAR(100) NOT NULL,
    [NameFr]           NVARCHAR(100) NOT NULL,   -- gender-neutral, no point médian (CLAUDE.md)
    [IsListed]         BIT           NOT NULL CONSTRAINT [DF_Position_IsListed] DEFAULT (1),
    CONSTRAINT [PK_Position] PRIMARY KEY CLUSTERED ([PositionCode]),
    CONSTRAINT [FK_Position_Jurisdiction] FOREIGN KEY ([JurisdictionCode]) REFERENCES [rules].[Jurisdiction] ([JurisdictionCode])
);
```

A position is never deleted: if one is withdrawn, `IsListed` is set to 0, so a code that was saved keeps its meaning.
The first list is the one in the audit ("A first list for the content writer and the Québec French editor"). It goes to
the editor before slice B is merged. `GenderNeutralFrenchTests` is extended to read `NameFr` from the seed.

```sql
-- tenant.KeyPerson: the people a business names once and every policy form prefills from (roadmap #87).
-- One row per role. Current settings, updated in place: the proof is the snapshot in tenant.AdoptedPolicy.ValuesJson,
-- not this table. RoleCode: 'signer' (adopts and signs the policies), 'complaints' (receives reports and complaints;
-- also answers questions about the Ontario disconnecting and monitoring policies), 'alternate' (second person, if
-- the first is involved), 'privacy_officer' (Québec, person in charge of the protection of personal information).
-- SameAsRole: 'complaints' or 'privacy_officer' may say "same person as the signer"; the other columns are then NULL.
-- Position: a code from rules.Position, whose names are copied into PositionEn/Fr when saved, or free text in one or
-- both languages.
CREATE TABLE [tenant].[KeyPerson]
(
    [TenantId]        INT            NOT NULL,
    [RoleCode]        VARCHAR(20)    NOT NULL,
    [SameAsRole]      VARCHAR(20)    NULL,
    [FullName]        NVARCHAR(100)  NULL,
    [PositionCode]    VARCHAR(40)    NULL,
    [PositionEn]      NVARCHAR(100)  NULL,
    [PositionFr]      NVARCHAR(100)  NULL,
    [Contact]         NVARCHAR(200)  NULL,          -- privacy officer only: published email address or phone number
    [UpdatedUtc]      DATETIME2(0)   NOT NULL CONSTRAINT [DF_KeyPerson_UpdatedUtc] DEFAULT (SYSUTCDATETIME()),
    [UpdatedByUserId] INT            NOT NULL,
    CONSTRAINT [PK_KeyPerson] PRIMARY KEY CLUSTERED ([TenantId], [RoleCode]),
    CONSTRAINT [FK_KeyPerson_Tenant] FOREIGN KEY ([TenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [FK_KeyPerson_Position] FOREIGN KEY ([PositionCode]) REFERENCES [rules].[Position] ([PositionCode]),
    CONSTRAINT [FK_KeyPerson_UpdatedBy] FOREIGN KEY ([UpdatedByUserId]) REFERENCES [auth].[AppUser] ([UserId]),
    CONSTRAINT [CK_KeyPerson_Role] CHECK ([RoleCode] IN ('signer', 'complaints', 'alternate', 'privacy_officer')),
    CONSTRAINT [CK_KeyPerson_SameAs] CHECK (
        ([SameAsRole] IS NULL AND [FullName] IS NOT NULL)
        OR ([SameAsRole] = 'signer' AND [RoleCode] IN ('complaints', 'privacy_officer')
            AND [FullName] IS NULL AND [PositionCode] IS NULL AND [PositionEn] IS NULL AND [PositionFr] IS NULL))
);
```

```sql
-- tenant.PolicyDraft: the answers of a policy form not adopted yet (roadmap #87), saved as the owner types.
-- One per business and template; deleted when the template is adopted (tenant.Policy_Adopt) or discarded. Not
-- evidence: it is updated in place. ValuesJson has the same keys as tenant.AdoptedPolicy.ValuesJson.
-- StartedUtc: when the owner first opened this form for this draft (it measures the time to adopt).
-- Answered/Required: counts for the "Draft, 5 of 8 answered" badge, worked out by the app when saving.
CREATE TABLE [tenant].[PolicyDraft]
(
    [TenantId]          INT            NOT NULL,
    [TemplateId]        INT            NOT NULL,
    [TemplateVersionId] INT            NOT NULL,     -- the version the form showed; answers carry over by field code
    [ValuesJson]        NVARCHAR(MAX)  NOT NULL,
    [Answered]          INT            NOT NULL,
    [Required]          INT            NOT NULL,
    [StartedUtc]        DATETIME2(0)   NOT NULL,
    [UpdatedUtc]        DATETIME2(0)   NOT NULL CONSTRAINT [DF_PolicyDraft_UpdatedUtc] DEFAULT (SYSUTCDATETIME()),
    [UpdatedByUserId]   INT            NOT NULL,
    [RowVersion]        ROWVERSION     NOT NULL,
    CONSTRAINT [PK_PolicyDraft] PRIMARY KEY CLUSTERED ([TenantId], [TemplateId]),
    CONSTRAINT [FK_PolicyDraft_Tenant] FOREIGN KEY ([TenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [FK_PolicyDraft_Template] FOREIGN KEY ([TemplateId]) REFERENCES [rules].[Template] ([TemplateId]),
    CONSTRAINT [FK_PolicyDraft_TemplateVersion] FOREIGN KEY ([TemplateVersionId]) REFERENCES [rules].[TemplateVersion] ([TemplateVersionId]),
    CONSTRAINT [FK_PolicyDraft_UpdatedBy] FOREIGN KEY ([UpdatedByUserId]) REFERENCES [auth].[AppUser] ([UserId]),
    CONSTRAINT [CK_PolicyDraft_ValuesJson] CHECK (ISJSON([ValuesJson]) = 1 AND LEN([ValuesJson]) <= 65536)
);
```

### Changed tables

| Table | Change | Why | Slice |
|---|---|---|---|
| `auth.SigningToken` | `AdoptedPolicyId` becomes NULL-able. NULL: the link covers every policy this employee has to sign when it is opened. | one link per person | A |
| `auth.SigningToken` | `+ Channel VARCHAR(10) NULL` ('email', 'shown', 'reminder', 'renew'; NULL for links made before #87) and `+ SentTo NVARCHAR(256) NULL` (the address the email went to, copied when it was sent) | proof of how the link reached the person, even if their address changes later | A |
| `auth.SigningToken` | `+ ReminderOfTokenId INT NULL` FK to itself: an automatic reminder points to the link it follows up | the 3-day and 7-day schedule | G |
| `auth.SigningToken` | index `IX_SigningToken_Employee (TenantId, EmployeeId, CreatedUtc) INCLUDE (Channel, UsedUtc, ExpiresUtc, ReminderOfTokenId)` | sends, reminders, renewals | A |
| `tenant.Acknowledgment` | `+ SigningTokenId INT NULL` FK to `auth.SigningToken`. NULL for signatures made before #87 (not backfilled: the table is insert-only, AD-7) | links each signature to the link used, its channel and address | A |
| `tenant.PaperSignature` | `+ SheetId UNIQUEIDENTIFIER NULL`: the rows recorded together from one combined sheet. They share the scan (`FileKey`) | one record action for several policies | F |
| `rules.TemplateField` | `+ KeyPersonRole VARCHAR(20) NULL`, `+ KeyPersonPart VARCHAR(10) NULL` ('name', 'position', 'contact'), with a CHECK on the values | which key person fills the field | B |
| `tenant.Tenant` | `+ StaffRemindersEnabled BIT NOT NULL DEFAULT (1)` | automatic reminders to staff, switch on the business page | G |
| `tenant.AdoptedPolicy` | `+ FormOpenedUtc DATETIME2(0) NULL` (when the form was first opened for this adoption: the draft's `StartedUtc`, else the time the page was shown), `+ AdoptedVia VARCHAR(10) NULL` ('form', 'guided') | measuring #87 | B (column and capture), H ('guided') |

`KeyPersonRole`/`KeyPersonPart`, like `IsTranslatable`, are form-only metadata: they do not change the published
text, so the seed sets them on every version of the matching field codes with an `UPDATE` (same pattern as
`@Translatable` in `TemplatesOntario.sql` and `TemplatesQuebec.sql`). The mapping:

| Field codes | Role | Part |
|---|---|---|
| `signed_by_name` / `signed_by_title` | signer | name / position |
| `report_to_name` / `report_to_title` | complaints | name / position |
| `alternate_name` / `alternate_title` | alternate | name / position |
| `contact_name` / `contact_title` (Ontario disconnecting, monitoring) | complaints | name / position |
| `officer_name` / `officer_title` / `officer_contact` (Québec privacy) | privacy_officer | name / position / contact |
| `liaison_name` (Québec action plan) | none: the workers name that person | |

A future law-change version that adds a field gets its role from the same `UPDATE`, since it goes by field code.
`scripts/law-change.ps1` needs no change.

### New function

```sql
-- tenant.fn_PendingSignatures: every (employee, policy in force) that still needs a signature: active employees,
-- policies in force, no signature that counts (tenant.fn_SignaturesInForce, so paper and earlier wording count).
-- The one definition used by the per-person link, sending, reminders, the weekly email and the combined sheet.
CREATE FUNCTION [tenant].[fn_PendingSignatures] (@TenantId INT) RETURNS TABLE AS RETURN
    SELECT e.[EmployeeId], f.[AdoptedPolicyId]
    FROM [tenant].[Employee] e
    CROSS JOIN [tenant].[fn_PoliciesInForce](@TenantId) f
    WHERE e.[TenantId] = @TenantId AND e.[IsArchived] = 0
      AND NOT EXISTS (SELECT 1 FROM [tenant].[fn_SignaturesInForce](@TenantId) s
                      WHERE s.[EmployeeId] = e.[EmployeeId] AND s.[AdoptedPolicyId] = f.[AdoptedPolicyId]);
```

Policies whose template has a newer version are included, as in the new-hire pack today: signing the version in
force is still useful. Only the reminders leave them out, as the weekly digest does today (`ReminderDigest.Build`).

### Procedures

New:

| Procedure | Does | Slice |
|---|---|---|
| `tenant.SigningBundle_Get @TenantId, @EmployeeId, @SigningTokenId` | the employee, the business and logo, the pending policies in order (template `SortOrder`, then own policies), and how many were signed through this link | A |
| `tenant.SigningBundle_Send @TenantId, @ActorUserId, @AdoptedPolicyId NULL, @RequestsJson, @ValidDays = 30` | one email and one link per person (`[{employeeId, tokenHash, subject, html, text}]`). Skips people who are archived, have no email or have nothing pending (for @AdoptedPolicyId: nothing pending for that policy). Ends earlier unused **email** links of the same people (shown links stay, as today). `Channel = 'email'`, `SentTo` = the address. Returns the number queued. Replaces `SignatureRequest_Create` (removed in the same slice) | A, used by D |
| `tenant.PendingSignature_ByPerson @TenantId` | one row per active employee with something pending: name, email or none, language, count, policy titles, last link emailed (time, channel), number of reminders since | D, G |
| `rules.Position_List @JurisdictionCode` | listed positions for the province | B |
| `tenant.KeyPeople_Get @TenantId` | the four roles resolved ("same as the signer" filled in). When the business has not saved any yet, **suggestions** from its latest adoptions (`signed_by_*`, `report_to_*`, `alternate_*`, `officer_*`), flagged `IsSuggestion = 1`. Nothing is written | B |
| `tenant.KeyPeople_Save @TenantId, @ActorUserId, @PeopleJson` | upsert the rows of the roles given; checks roles, position codes and lengths. Error 50122 KEY_PEOPLE_INVALID | B |
| `tenant.PolicyDraft_Get / _Save / _Discard` | read; upsert with an optimistic check on `RowVersion` (error 50123 DRAFT_CHANGED); delete | E |
| `tenant.PaperSignature_RecordSheet @TenantId, @ActorUserId, @EmployeeId, @SignedOn, @Culture, @AdoptedPolicyIdsJson, @FileKey…` | same checks as `PaperSignature_Record` for each policy, all or nothing, one `SheetId`. Error 50056 ALREADY_SIGNED names no policy; the page reloads the list | F |
| `ops.StaffReminder_ListDue @Now` | from `auth.SigningToken` only (no tenant rows needed, like `ops.Reminder_ListDue`): the latest email link per (tenant, employee), unused and unexpired, created 3 or more days ago with no reminder yet, or 7 or more days ago with one reminder. Returns tenant id, employee id, token id, reminder number | G |
| `tenant.StaffReminder_Send @TenantId, @RemindersJson` | on a tenant connection: rechecks that reminders are on, the plan has paid features, the employee is active with an email and still has pending policies; inserts the new link (`Channel = 'reminder'`, `ReminderOfTokenId`), queues the email. Earlier links keep working | G |
| `tenant.SigningLink_Renew @TenantId, @OldTokenHash, @NewTokenHash, @Subject, @Html, @Text` | "Ask for a new link": only for an expired link of an active employee with an email and pending policies; at most 1 an hour and 3 a day per employee (error 50124 RENEW_LIMIT). New link `Channel = 'renew'` to the address on file. Without an email: queues a short note to the business's owners instead (at most 1 a day per employee) | G |
| `tenant.Tenant_SetStaffReminders @TenantId, @Enabled` | the switch | G |
| `ops.Admin_AdoptionTimes @Months` | median and 75th percentile of minutes from `FormOpenedUtc` to `AdoptedUtc`, per template and per `AdoptedVia`; the guided pass per business (first required form opened to last required adopted) | H |

Changed:

| Procedure | Change | Slice |
|---|---|---|
| `tenant.Acknowledgment_Sign` | `+ @AdoptedPolicyId INT = NULL`, `+ @ShownHash BINARY(32) = NULL`. A per-person link (token `AdoptedPolicyId` NULL) requires `@AdoptedPolicyId`, which must be in `fn_PendingSignatures` for the token's employee. A per-policy link (old ones) works as today. Saves `SigningTokenId`. Sets the link's `UsedUtc` only when nothing is left pending for that employee. Lock: `UPDLOCK` on the token row, as today, so two tabs cannot sign the same policy twice. When the employee has already signed this policy (another tab), it returns `AlreadySigned` and the page moves on; no second row | A |
| `auth.SigningToken_Find` | also returns `AdoptedPolicyId` NULL, `Channel`; status 'used' for a per-person link means "all signed" | A |
| `tenant.SigningLink_Create` | `@AdoptedPolicyId` may be NULL (per person), `Channel = 'shown'`. ALREADY_SIGNED becomes "nothing pending" for a per-person link | A (accepted), F (used by the page) |
| `tenant.NewHirePack_Send` | `@LinksJson` replaced by `@TokenHash`: one per-person link in the pack (`Channel = 'email'`, `SentTo`). Returns the number of policies pending | A |
| `tenant.Policy_Adopt` | `+ @FormOpenedUtc`, `+ @AdoptedVia`; deletes the business's draft of that template in the same transaction | B, E, H |
| `tenant.Tenant_Export` | adds `KeyPerson`, `PolicyDraft`, the new columns of `Acknowledgment` and `PaperSignature` | B, E, A, F |
| `tenant.Tenant_Purge` | deletes `PolicyDraft` and `KeyPerson`; **deletes `Acknowledgment` before `auth.SigningToken`** (new FK). The self-reference of `ReminderOfTokenId` is fine within one `DELETE` statement | A, B, E |
| `ops.Retention_Purge` | deletes drafts not updated for 365 days (they hold names) | E |
| `ops.Admin_Funnel` | `+ Sent`: businesses that emailed a first signing link before their trial ended | H |
| `ops.UsageDaily` header | new events: `sign.link_done` (a per-person link with nothing left to sign; detail = number signed through it, 1 to 9+), `remind.staff` (detail '3d', '7d'), `link.renewed`, `adopt.guided` (detail template code) | A, G, H |

## How existing data and links carry over

- **Links already sent (one per policy)** keep working until they expire (30 days at most). The page sees
  `AdoptedPolicyId IS NOT NULL` and runs as today, except that after the signature it offers "You have 2 more
  policies to sign: continue", which makes a per-person link (`Channel = 'shown'`, 30 days) for that same person and
  goes to it. That is safe: holding a valid personal link already proves you are that person for that business, as
  it does today. From slice A on, no code writes a per-policy link any more. The per-policy branch can be removed in a
  cleanup after 2027-02-01, when every old link has expired.
- **Signatures already made** keep `SigningTokenId` NULL. The binder shows them as today. Nothing is backfilled
  (AD-7).
- **Key people**: nothing is copied. Until the owner saves the step, `KeyPeople_Get` *suggests* the names and
  positions from the latest adoptions, so an existing business sees its own people filled in. Saving makes them real
  rows. No post-deployment script has to read across businesses, so Row-Level Security does not need to be bypassed.
- **Adopted policies** are not touched. Prefill rule for a form (B, then E): the draft if there is one; else, for a
  field with a key person, the key person if they were saved after the latest adoption of this template, else the
  latest adoption's answer; else the latest adoption; else the field's default. So changing a key person shows up
  the next time a policy is re-adopted, and an answer the owner changed in one policy is kept until then.
- **Paper signatures** already recorded keep `SheetId` NULL.
- **Weekly email settings** are unchanged. `StaffRemindersEnabled` starts at 1 for every business, but only links
  emailed after slice G is deployed (`Channel` not NULL) get automatic reminders, so no employee gets a reminder
  for a link sent before the feature existed.

## Tenant isolation

- `tenant.KeyPerson` and `tenant.PolicyDraft` join the security policy (filter and both block predicates).
  `rules.Position` is shared reference data with no `TenantId`.
- `auth.SigningToken` stays outside Row-Level Security, as today: it is looked up by token hash before the business
  is known (`auth.SigningToken_Find`), and everything after that runs on a connection for the token's business.
  The per-person page passes only the token's `TenantId` and `EmployeeId`. The policy posted by the form
  (`@AdoptedPolicyId`) is checked against `fn_PendingSignatures(@TenantId)` for **that** employee, so a
  modified form cannot sign another person's policy or another business's policy.
- Every JSON list sent to a procedure (`@RequestsJson`, `@AdoptedPolicyIdsJson`, `@PeopleJson`, `@RemindersJson`) is
  joined to tenant tables filtered on `@TenantId`. Ids from another business are dropped, never inserted.
- `ops.StaffReminder_ListDue` reads only `auth.SigningToken` (it holds no names or addresses). The worker then opens one
  tenant connection per business and `tenant.StaffReminder_Send` rechecks everything there.
- "Ask for a new link" never shows a link on screen and never says whether an address is on file. The same message
  appears in every case: "If we have your email address, a new link is on its way. Otherwise we told {business}."
  The new link goes only to the address on file.
- Tests: extend `TenantIsolationTests` (new tables are covered automatically). Add cases in `SignatureTests`: a
  per-person link of business 1 posted with an `AdoptedPolicyId` of business 2; another employee's policy;
  `SigningBundle_Send` and `PaperSignature_RecordSheet` with an employee id from another business; drafts read on
  another business's connection return nothing.
- New public addresses `/{culture}/sign/{token}/renew` are masked in error logs: `TokenPaths` and
  `MaskTokenPaths.sql` already mask everything after `/sign/`; `TokenPathTests` gets the new address.

## The signing flow and its proof

### Flow on the employee's phone (A)

1. The email (one per person, built from the new-hire pack email without the poster section) says:
   "{Business} asks you to read and sign 3 policies (about 9 minutes)" and has one button. The minutes are worked out
   from the words (200 a minute) plus 20 s a quiz question.
2. `/{culture}/sign/{token}` shows a header "Policy 1 of 3" with a progress bar, the list of the 3 titles
   (folded on a phone), then the first pending policy: its text, its quiz, the confirmation box, the typed name
   (filled in with the name typed for the previous policy, or the employee's name on the first one, as today) and
   **"Sign and continue"**.
3. After each signature the same address shows the next policy with "Signed: Workplace harassment policy" at the top.
   The person can open any title in the list; the order is only a suggestion.
4. When nothing is left: "All 3 policies are signed. Thank you." with the list, the time of each signature and
   "You can close this page". The link is then used up.
5. Stopping halfway keeps what was signed. The link reopens on the next pending policy until it expires.
6. A policy adopted after the email was sent shows up in the same link, because the link covers "what is pending
   now". The progress counts it.

**Why each policy is signed on its own, and not with one name at the end** (the audit suggested one typed name for
all): a separate act per policy keeps each `Acknowledgment` exactly as it is today: one document, one hash, one
quiz, one confirmation, one time. A person who stops after two policies keeps two valid signatures instead of none.
The extra cost is one click a policy, since the name is already filled in. The Director can choose otherwise; see
[Decisions for the Director](#decisions-for-the-director).

### Proof, before and after

| Recorded for each signature | Today | After #87 |
|---|---|---|
| Employee, adopted policy (exact version and answers) | yes | yes |
| SHA-256 of the exact text shown, in the language read | yes | yes; and the page sends the hash it showed (`@ShownHash`). If the text changed while the person was reading (a new adoption), the signature is refused and the new text is shown with a notice |
| Time (UTC), typed name, language, IP address, user agent | yes | yes, one row per policy, each with its own time |
| Quiz questions and answers given | yes | yes, per policy |
| Explicit confirmation ("I have read and understood") | checkbox | unchanged (see the decisions for a possible merge) |
| Which link was used, how it was delivered, and the address | only implied | `SigningTokenId` → `Channel` ('email', 'shown', 'reminder', 'renew'), `SentTo`, `CreatedByUserId`, `CreatedUtc` |
| Paper | one record per policy, optional scan | the same, plus `SheetId` linking the records made from one combined sheet and its single scan |

The binder line becomes, for example: "Signed electronically by Dana Côté on 14 December 2026 at 10:42, through the
link emailed to d…@example.com on 12 December 2026 · text fingerprint 3f9a…". For a link the owner showed: "through
a link shown by Alex Tremblay (QR code or text message)". The address is partly hidden in the binder; the full one
is in the export. The owner's adopt click is unchanged: `Policy_Adopt` is the only way a policy takes effect, and
none of A to H calls it without a click on "Adopt" for that policy.

## Email changes

All emails are built in the employee's own language (`PreferredCulture`) with the province's branding, and every
email with a link is `IsSensitive = 1` (the body is cleared once sent), as today.

| Email | To | Change |
|---|---|---|
| Request to sign (`SignatureEmail` → `SigningBundleEmail`) | employee | one per person, lists the pending titles, one button, minutes estimate, link valid 30 days |
| New-hire pack | employee | same as today, but section 2 has one button for all pending policies instead of one link a policy |
| Reminder to sign (new) | employee | days 3 and 7 after a link was emailed, if something is still pending: "You still have 2 policies to sign for {business}". Says that {business} asked Complice to send it. Sent between 9:00 and 17:00, Monday to Friday, Toronto time. No unsubscribe link (see the legal notes); the owner can turn these reminders off |
| New link (new) | employee | after "Ask for a new link", to the address on file only |
| "Dana asked for a new link" (new) | business owners | when the employee has no email address; at most one a day per employee; links to *Signatures by person* |
| Weekly digest | owners and managers | the unsigned section groups people: "Dana Côté: 3 policies to sign (link sent 10 Dec, reminded 13 Dec)", up to 10 people then "and 4 more", one link "See and remind them" to *Signatures by person*. The email never acts by itself: the page has the confirm button |

## Slices, in build order

Sizes: S = 1 to 2 days, M = about a week (the audit's scale). Each slice ends with tests, a step in
`scripts/e2e-check.ps1` when it adds a page, the resource keys in both languages (`ResourceParityTests`), and a
check by the Québec French editor of every new French string.

### A. One signing link per person (M)

As an employee, I open one link and sign every policy I have to sign, one after another, with progress.

Acceptance:
- `auth.SigningToken.AdoptedPolicyId` NULL-able; `Channel`, `SentTo`; `Acknowledgment.SigningTokenId`; `fn_PendingSignatures`;
  `SigningBundle_Get`; `SigningBundle_Send` replaces `SignatureRequest_Create`; `Acknowledgment_Sign`, `SigningToken_Find`,
  `SigningLink_Create`, `NewHirePack_Send`, `Tenant_Purge` and `Tenant_Export` changed as above.
- Every send in the app (the policy page's button, the new-hire pack) writes per-person links. The policy page's
  button emails the people who have not signed *that* policy, and their link covers everything they have pending.
- The signing page handles both kinds of link. A per-person link shows "Policy N of M", the list, "Sign and continue",
  and the final summary. An old per-policy link signs as today, then offers to continue.
- The form sends the hash it showed. A mismatch shows the new text and the notice "This policy was updated while you
  were reading. Please read the new version."
- The link is used up only when nothing is left pending. A link with nothing pending (signed on paper meanwhile)
  shows "Nothing left to sign".
- The binder shows the channel line for signatures with a `SigningTokenId`.
- Usage: `ack.signed` per policy as today; `sign.link_done` when a link is finished.

Tests: `SignatureTests`: three pending policies signed in turn give three rows with three different hashes, the same
`SigningTokenId`, and the link used up after the third; a link with one policy signed on paper meanwhile; a new
adoption between showing and signing (hash mismatch, nothing inserted); a policy adopted after sending shows up;
two posts of the same policy (one row); another employee's or business's `AdoptedPolicyId` refused; an old
per-policy link still signs; `NewHirePack_Send` writes one link. Browser path: owner sends, employee signs 3 of 3
on a 390 px phone in French.

### B. Key people, asked once (M)

As an owner, I name the people once, pick their positions from a list in both languages, and every policy form is
filled in from them.

Acceptance:
- `rules.Position` seeded from the audit's list, checked by the Québec French editor; `tenant.KeyPerson`;
  `TemplateField.KeyPersonRole/Part` set by the seed; `Position_List`, `KeyPeople_Get`, `KeyPeople_Save`.
- A *Key people* page (`/app/key-people`), also linked from the business page: the signer (name, position), the person
  who receives complaints ("Same as above" checked by default), the second person (with the hint that they must
  not report to the first; a warning if it is the same name), and in Québec the privacy officer (same as above by
  default; contact prefilled with the account's email and editable, with the note "This is published in your
  privacy policy").
- The position box is an accessible combobox showing "Owner · Personne propriétaire". Picking one stores the code and
  both names. Free text is allowed; it then asks for the other language, with "Same in both languages" as a
  one-click answer.
- Policy forms fill in the mapped fields by the prefill rule above, with the small note "From key people · change".
  A change in one policy does not change the key people.
- `Policy_Adopt` saves `FormOpenedUtc` (hidden field with the time the page was first shown, as this slice has no
  drafts yet) and `AdoptedVia = 'form'`, so H has a baseline from the first day.
- After saving key people, policies adopted with other names show "Names changed: review" in the list. Nothing is
  re-adopted by itself.

Tests: `KeyPeopleTests` (new): suggestions from earlier adoptions; save and read back; "same as the signer" resolved;
CHECK refusals; prefill rule (key people newer vs older than the latest adoption); a position fills
`signed_by_title:en` and `:fr`; `GenderNeutralFrenchTests` over `rules.Position`; isolation. Browser path: key people,
then the Ontario harassment policy opens with all six fields filled.

### C. One box in the page's language, the other folded (S)

Acceptance:
- `_PolicyField.cshtml` shows the page's language box; the other one is in a `<details>` "+ Add the English wording"
  / "+ Ajouter le texte en français", open when it already has a value or an error.
- A position picked from the list fills both languages and shows no second box.
- The rule "one language is enough" and the `.one-of` check stay as they are.
- On the Québec action plan the visible boxes drop from 12 to 6 (count it in the browser path).

Tests: the page renders one visible box per translatable field; a value in the folded language is kept on preview
and adopt; the folded box opens on error. Accessibility check (`scripts/a11y-check.ps1`) on the form.

### D. Send all unsigned policies (S)

Acceptance:
- New page *Signatures by person* (`/app/signatures`): one row per person with something pending: the count, the titles
  (folded), last link sent, reminders sent, and for people without email the F actions (until F, a link to the
  policy pages as today).
- "Send all unsigned policies to your staff (N people)" on the policies list, at the **top** of an adopted policy's
  page (moved above the text), and on the employees list. It opens that page with everyone with an email
  checked, except people emailed in the last 24 hours (unchecked, with the date shown). One confirm button calls
  `SigningBundle_Send`.
- After sending: "Sent to 7 people. 2 people have no email address: give them a QR code or a sheet." The checklist
  step "Send a policy to sign" counts the people reached.

Tests: send to a mix (archived, no email, nothing pending, emailed yesterday) gives the expected count and one email a
person; a second click within the same minute sends nothing new for unchecked people; isolation of `@RequestsJson`.
Browser path: adopt three policies, send all, three employees each get one email.

### E. Drafts saved as the owner types (M)

Acceptance:
- `tenant.PolicyDraft` and its procedures; `Policy_Adopt` deletes the draft and copies `StartedUtc` into
  `FormOpenedUtc`.
- The form saves 1.5 s after the last change, when the page is hidden, and with "Finish later", through a POST handler
  with the antiforgery token. It shows "Saved 10:42" quietly (an `aria-live="polite"` region). Without JavaScript,
  "Preview" also saves.
- The policies list shows "Draft, 5 of 8 answered"; "Discard draft" asks to confirm.
- If someone else saved the draft in another window (`RowVersion`), the page says so and offers to reload. It never
  overwrites silently.
- A draft made on an older version carries over by field code when a new version is published. Fields that no longer
  exist are dropped.
- Drafts untouched for 365 days are deleted by `Retention_Purge`.

Tests: save, read back, conflict (50123), adopt deletes the draft, version change carries the answers, purge after
365 days, isolation. Browser path: type half the Québec action plan, reload, the answers are there.

### F. Staff without email, per person (M)

Acceptance:
- On *Signatures by person* and the employee's page: "Show a link and QR code (all 3 policies)" makes one per-person
  link (`Channel = 'shown'`) and shows it with its QR code, with `Cache-Control: no-store` as today.
- "Print the policies and a sign-off sheet" (`/app/signoffsheet/person/{employeeId}`): the text of every pending
  policy in the employee's language (or the language chosen), then one sheet with a row per policy (title, version,
  adopted on, the first 8 characters of the text fingerprint in that language, a box for initials), the statement
  (wording in the legal notes) and one signature and date line.
- "Record the signed sheet": the date on the sheet, the language, the policies initialled (all ticked by default,
  each showing its version and fingerprint so it can be compared with the sheet), optional scan → one
  `PaperSignature` row per policy with the same `SheetId` and file. "Remove" still works per row, and offers to remove
  the whole sheet.
- The per-policy sheet and the per-policy QR code stay on the policy page.

Tests: record a sheet of 3 → 3 rows, same `SheetId` and `FileKey`, all counted; one policy re-adopted with a new
wording between printing and recording is refused, nothing inserted; an already signed policy (50056) inserts
nothing; date checks as `PaperSignature_Record`; isolation. Browser path: an employee without email, QR shown, sheet
printed to PDF, sheet recorded.

### G. Reminders by person, automatic staff reminders, a new link (M)

Acceptance:
- Weekly digest grouped by person as described in [Email changes](#email-changes); `ReminderDigest` gets
  `UnsignedPeople` (from `PendingSignature_ByPerson`) in place of `Unsigned`; outdated policies stay out.
- `ReminderWorker` also runs the staff reminders on each pass: `ops.StaffReminder_ListDue`, then per business
  `tenant.StaffReminder_Send`. Only within 9:00 to 17:00, Monday to Friday, Toronto time; at most 2 reminders a link; a
  new email link restarts the count; nothing for a business that turned them off, is on the free plan, or for a
  person who has finished.
- Business page: "Remind my staff automatically (3 and 7 days after a request)", on by default.
- The page of an expired link: "This link has expired. Ask for a new link" (POST, rate limit `"signing"`, plus the
  limits in `SigningLink_Renew`). A used per-person link says "Everything is signed" instead.
- *Signatures by person* shows "reminded 13 Dec" and has "Remind" per person (one confirm click, same as D).

Tests: `ReminderTests`: digest grouping and the 10-person cap; staff reminder at 3 days, at 7 days, not a third; not
outside the hours; stops when signed, archived, switched off, or free plan; only links with `Channel` set. Renew: new
link to the address on file, limits (50124), no email → one owner note a day, identical message in every case, a
valid link cannot be "renewed". `TokenPathTests` for `/sign/{token}/renew`.

### H. Guided one-pass adoption (M)

Acceptance:
- `/app/start`, opened after business setup (first time only) and from the dashboard checklist
  ("2 of 3 required policies adopted", which now opens the guided pass, not the list).
- A stepper: *Key people · {each required policy not adopted, in template order} · Send to staff*. Optional policies
  are listed after it, folded; in Québec, below 20 people, the prevention program is under "Also available" (folded).
  The steps are worked out from the data (key people saved, policies adopted, a link emailed), so there is nothing to
  store and the pass resumes where the owner stopped.
- Each policy step reuses the policy form in a guided layout: answered fields are a short summary ("From key people ·
  change"); only what is left is open; the preview is beside the form on a desktop and in a "Preview" tab on a phone;
  **"Looks right, adopt"** calls `Policy_Adopt` with `AdoptedVia = 'guided'`; "Skip for now" moves on and adopts
  nothing. "Date these policies today · change" once at the top.
- The last step lists the staff (or offers to add them: import, or by hand) and sends with D.
- `ops.Admin_AdoptionTimes` and the admin page show, per template and per way (form or guided): the median and 75th
  percentile of minutes from opening to adopting, and the time of the whole pass per business; `Admin_Funnel` shows
  the share of trials that emailed a first signing link before the trial ended.
- Measured as #87 says, before and after: the baseline comes from slice B onward (`AdoptedVia = 'form'`), and Sally's
  Playwright counts are run again on the same three test businesses.

Tests: steps worked out from data (nothing adopted, some adopted, all adopted); "Skip" adopts nothing; adopt from the
guided layout stores `AdoptedVia = 'guided'` and `FormOpenedUtc`; `Admin_AdoptionTimes` on seeded times; funnel
`Sent`. Browser path: new Ontario business, quiz, setup, guided pass through three policies, send to two staff.

## Risks

| Risk | Mitigation |
|---|---|
| A per-person link is worth more than a per-policy link if it leaks (it can sign several documents, including ones adopted later) | It only signs for that person, as today; 30 days; used up when finished; email links end when a new one is emailed; the address is masked in logs; no link is ever shown after "Ask for a new link" |
| The owner shows the QR code on their own phone and signs for the employee | Possible today too. The binder now says "through a link shown by {owner}", which makes it visible; the IP address and user agent are kept |
| Text changes while the employee reads | `@ShownHash` check; nothing is inserted, the new text is shown |
| Staff reminders feel like spam or go to the wrong person | Only after the owner emailed a request; 2 at most; weekday working hours; owner switch; they stop as soon as the person finishes |
| Key people prefill puts an old name into a re-adopted policy, or hides a change | Prefill rule by date; "From key people · change" is visible on every field; nothing is adopted without the click; "Names changed: review" on the list |
| Folding the other language leaves English answers in the French policy (or the reverse) | As today (one language is enough); positions from the list fill both; the preview button for the other language stays |
| Drafts hold personal information (names) | Tenant-isolated, exported, purged with the business and after 365 days unused |
| Removing `SignatureRequest_Create` and changing `NewHirePack_Send` in the same deploy as the pages | One slice, one commit: the DACPAC and the app deploy together (`deploy.yml`); the release check covers both |
| `Tenant_Purge` fails on the new foreign key | Order changed in slice A, tested by the existing purge test |
| Slices land while CI auto-deploys to Azure | Each slice is complete on its own; A keeps old links working; G only reminds for links made after it ships |
| French wording (positions, emails, page texts) not natural Québec French or not gender-neutral | The editor reviews every slice's strings before merge; `GenderNeutralFrenchTests` |

## For docs/legal-review.md

The Director adds these to docs/legal-review.md (the architect writes only under docs/design/). Every reference is
**from memory**; no official text was opened for this note.

1. **Several policies signed from one link.** Each policy is a separate electronic act (its own text, hash,
   confirmation, typed name and time), from one link emailed to the person. To check: that this meets the electronic
   signature rules as the single-policy link does: Ontario, Electronic Commerce Act, 2000, S.O. 2000, c. 17, s. 11;
   Evidence Act, R.S.O. 1990, c. E.23, s. 34.1. Québec, Act to establish a legal framework for information technology,
   CQLR c. C-1.1, s. 39 (signature), s. 5 and 6 (integrity); Civil Code of Québec, art. 2827. Also: whether
   prefilling the typed name with the name typed for the previous policy (and with the employee's name, as today)
   weakens it as an act of signing.
2. **Combined sign-off sheet** (one sheet per person, a box for initials per policy, one signature). Proposed wording:
   EN "By initialling each policy above and signing below, I confirm that I received and read each policy I
   initialled, in the version shown, and that I can ask questions about them." FR « En inscrivant mes initiales à
   côté de chaque politique ci-dessus et en signant ci-dessous, je confirme avoir reçu et lu chacune des politiques
   où figurent mes initiales, dans la version indiquée, et pouvoir poser des questions à leur sujet. » To check:
   initials per policy and one signature, against a signature per policy; one scan backing several records; the
   printed fingerprint as the link between the paper and the exact text. The editor checks the French.
3. **Automatic reminders to staff.** Sent by Complice on the employer's behalf, about a task of their job, with no
   unsubscribe link. To check: that they are not commercial electronic messages under Canada's anti-spam legislation
   (S.C. 2010, c. 23, s. 1(2)), or fall under the exemption for messages within an organization (Electronic Commerce
   Protection Regulations, SOR/2013-221, s. 3(a)); and that using the employee's work email this way fits the purpose
   it was collected for (PIPEDA for Ontario employers where it applies; Québec private-sector act, CQLR c. P-39.1, s. 12).
4. **Key people.** Names and positions of the people named in the policies are stored once and reused, and the
   privacy officer's contact is published. To check: the Québec requirement to publish the title and contact details
   of the person in charge of personal information (CQLR c. P-39.1, s. 3.2), and whether the named people should be
   told that they are named.
5. **Drafts** of policy forms are kept until adopted, discarded, or 365 days without a change. The privacy policy's
   retention list should mention them.
6. **If the Director merges the checkbox into the signature** (decision 2 below): the wording "I have read and
   understood this policy. Type your full name to sign." / « J'ai lu et compris cette politique. Tapez votre nom
   complet pour signer. » as the single act of consent.

## Decisions for the Director

1. **One act per policy, or one name for all at the end?** This design signs each policy on its own ("Sign and
   continue", the name already filled in): proof as strong as today, and nothing lost if the person stops halfway.
   The audit's version (read all, then one name signs all) saves about one click a policy but makes N records from
   one act. Recommendation: one act per policy.
2. **Merge the confirmation checkbox into the typed name?** (audit, "smaller cuts"). Not part of A: the checkbox stays,
   only the two error messages become one at the top. Recommendation: decide after adding legal note 6; it is an S
   change at any time.
3. **Not in A to H**, from the audit's ranked cuts, for the Director to place in the roadmap: sector starter lists for
   the long Québec answers and the monitoring choices (cut 5, content writer plus an S form change); starting the
   Québec program from the action plan's answers (the rest of cut 6; H only folds the program away); "already working
   here / new hire" when adding staff, and pasting a list of people; the positions list for the employee's job title.
