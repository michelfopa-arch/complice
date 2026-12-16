-- A link that lets one employee sign, without an account. Only the SHA-256 of the token is stored. Not under
-- Row-Level Security: the token is looked up before the business is known (auth.SigningToken_Find); everything else
-- then runs for that business only.
-- AdoptedPolicyId NULL (roadmap #87): a per-person link, covering every policy the employee has to sign when it is
-- opened (tenant.fn_PendingSignatures); it is used up when nothing is left. Set: a link for one policy, made before
-- #87; those still work until they expire, and no code makes new ones.
CREATE TABLE [auth].[SigningToken]
(
    [SigningTokenId]   INT            IDENTITY (1, 1) NOT NULL,
    [TokenHash]        BINARY(32)     NOT NULL,
    [TenantId]         INT            NOT NULL,
    [EmployeeId]       INT            NOT NULL,
    [AdoptedPolicyId]  INT            NULL,
    [CreatedUtc]       DATETIME2(0)   NOT NULL CONSTRAINT [DF_SigningToken_CreatedUtc] DEFAULT (SYSUTCDATETIME()),
    [ExpiresUtc]       DATETIME2(0)   NOT NULL,
    [UsedUtc]          DATETIME2(0)   NULL,
    [CreatedByUserId]  INT            NOT NULL,
    -- 1: made by "Show the link and QR code" (the owner passes it on); 0: sent by Complice in an email (QA2-009).
    [IsShownLink]      BIT            NOT NULL CONSTRAINT [DF_SigningToken_IsShownLink] DEFAULT (0),
    -- How the link reached the person (roadmap #87), kept as proof with each signature made through it:
    -- 'email' (emailed by Complice), 'shown' (shown to the owner as a link or QR code), 'continue' (made by the signing
    -- page after a signature through a one-policy link, to sign the rest), 'reminder' and 'renew' (later slices).
    -- NULL for links made before #87.
    [Channel]          VARCHAR(10)    NULL,
    -- The address the email went to, copied when it was sent: the proof stays right if the address changes later.
    [SentTo]           NVARCHAR(256)  NULL,
    -- Set on an automatic reminder (roadmap #87, slice G): the emailed link it follows up. Reminders go 3 and 7 days
    -- after a link was emailed, 2 at most a link (ops.StaffReminder_ListDue); earlier links keep working.
    [ReminderOfTokenId] INT           NULL,
    CONSTRAINT [PK_SigningToken] PRIMARY KEY CLUSTERED ([SigningTokenId]),
    CONSTRAINT [UQ_SigningToken_Hash] UNIQUE ([TokenHash]),
    CONSTRAINT [FK_SigningToken_Tenant] FOREIGN KEY ([TenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [FK_SigningToken_Employee] FOREIGN KEY ([EmployeeId]) REFERENCES [tenant].[Employee] ([EmployeeId]),
    CONSTRAINT [FK_SigningToken_AdoptedPolicy] FOREIGN KEY ([AdoptedPolicyId]) REFERENCES [tenant].[AdoptedPolicy] ([AdoptedPolicyId]),
    CONSTRAINT [FK_SigningToken_ReminderOf] FOREIGN KEY ([ReminderOfTokenId]) REFERENCES [auth].[SigningToken] ([SigningTokenId]),
    CONSTRAINT [FK_SigningToken_AppUser] FOREIGN KEY ([CreatedByUserId]) REFERENCES [auth].[AppUser] ([UserId]),
    CONSTRAINT [CK_SigningToken_Channel] CHECK ([Channel] IS NULL OR [Channel] IN ('email', 'shown', 'continue', 'reminder', 'renew'))
);
GO

CREATE NONCLUSTERED INDEX [IX_SigningToken_Employee] ON [auth].[SigningToken] ([TenantId], [EmployeeId], [CreatedUtc])
    INCLUDE ([Channel], [UsedUtc], [ExpiresUtc], [ReminderOfTokenId]);
GO

-- The reminders of one emailed link (ops.StaffReminder_ListDue, tenant.StaffReminder_Send).
CREATE NONCLUSTERED INDEX [IX_SigningToken_ReminderOf] ON [auth].[SigningToken] ([ReminderOfTokenId])
    INCLUDE ([CreatedUtc], [UsedUtc]) WHERE [ReminderOfTokenId] IS NOT NULL;
GO

-- Deleting a row checks the foreign keys that point to it: without an index on the pointing column the check scans the
-- whole table and waits on other businesses' locked rows, which made parallel deletes deadlock (quality loop round 1).
CREATE NONCLUSTERED INDEX [IX_SigningToken_EmployeeId] ON [auth].[SigningToken] ([EmployeeId]);
GO

CREATE NONCLUSTERED INDEX [IX_SigningToken_AdoptedPolicy] ON [auth].[SigningToken] ([AdoptedPolicyId]);
