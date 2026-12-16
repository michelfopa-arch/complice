-- An employee read and signed an adopted policy (AD-7). Insert-only: never updated or deleted.
-- DocumentHash is the SHA-256 of the exact text shown, in the language read (Culture),
-- so the binder can prove what was signed.
-- QuizJson: the quiz questions and the answers given, as shown in that language (NULL when the policy had no quiz).
-- SigningTokenId (roadmap #87): the link used, so the binder can say how it reached the person (its Channel, SentTo,
-- CreatedByUserId and CreatedUtc). NULL for signatures made before #87 (never backfilled: insert-only).
CREATE TABLE [tenant].[Acknowledgment]
(
    [AcknowledgmentId] INT            IDENTITY (1, 1) NOT NULL,
    [TenantId]         INT            NOT NULL,
    [EmployeeId]       INT            NOT NULL,
    [AdoptedPolicyId]  INT            NOT NULL,
    [SignedUtc]        DATETIME2(0)   NOT NULL CONSTRAINT [DF_Acknowledgment_SignedUtc] DEFAULT (SYSUTCDATETIME()),
    [TypedName]        NVARCHAR(200)  NOT NULL,
    [Culture]          CHAR(2)        NOT NULL,
    [DocumentHash]     BINARY(32)     NOT NULL,
    [IpAddress]        VARCHAR(45)    NULL,
    [UserAgent]        NVARCHAR(500)  NULL,
    [QuizJson]         NVARCHAR(4000) NULL,
    [SigningTokenId]   INT            NULL,
    -- NH-05: how the name was entered, from 2026-12-15: 'typed' (typed in an empty box) or 'kept' (typed on an earlier
    -- policy of the same link and kept). NULL for signatures made before, while the box was prefilled: "confirmed".
    [NameEntry]        VARCHAR(5)     NULL,
    CONSTRAINT [PK_Acknowledgment] PRIMARY KEY CLUSTERED ([AcknowledgmentId]),
    CONSTRAINT [FK_Acknowledgment_Tenant] FOREIGN KEY ([TenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [FK_Acknowledgment_Employee] FOREIGN KEY ([EmployeeId]) REFERENCES [tenant].[Employee] ([EmployeeId]),
    CONSTRAINT [FK_Acknowledgment_AdoptedPolicy] FOREIGN KEY ([AdoptedPolicyId]) REFERENCES [tenant].[AdoptedPolicy] ([AdoptedPolicyId]),
    CONSTRAINT [FK_Acknowledgment_SigningToken] FOREIGN KEY ([SigningTokenId]) REFERENCES [auth].[SigningToken] ([SigningTokenId]),
    CONSTRAINT [CK_Acknowledgment_Culture] CHECK ([Culture] IN ('en', 'fr')),
    CONSTRAINT [CK_Acknowledgment_NameEntry] CHECK ([NameEntry] IS NULL OR [NameEntry] IN ('typed', 'kept')),
    CONSTRAINT [CK_Acknowledgment_QuizJson] CHECK ([QuizJson] IS NULL OR ISJSON([QuizJson]) = 1)
);
GO

CREATE NONCLUSTERED INDEX [IX_Acknowledgment_Policy] ON [tenant].[Acknowledgment] ([TenantId], [AdoptedPolicyId], [EmployeeId]);
GO

CREATE NONCLUSTERED INDEX [IX_Acknowledgment_SigningToken] ON [tenant].[Acknowledgment] ([SigningTokenId]) WHERE [SigningTokenId] IS NOT NULL;
GO

-- Deleting a row checks the foreign keys that point to it: without an index on the pointing column the check scans the
-- whole table and waits on other businesses' locked rows, which made parallel deletes deadlock (quality loop round 1).
CREATE NONCLUSTERED INDEX [IX_Acknowledgment_Employee] ON [tenant].[Acknowledgment] ([EmployeeId]);
GO

CREATE NONCLUSTERED INDEX [IX_Acknowledgment_AdoptedPolicy] ON [tenant].[Acknowledgment] ([AdoptedPolicyId]);
