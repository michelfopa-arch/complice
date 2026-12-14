-- A link that lets one employee sign one adopted policy, without an account.
-- Only the SHA-256 of the token is stored. Not under Row-Level Security: the token is looked up
-- before the business is known (auth.SigningToken_Find); everything else then runs for that business only.
CREATE TABLE [auth].[SigningToken]
(
    [SigningTokenId]   INT            IDENTITY (1, 1) NOT NULL,
    [TokenHash]        BINARY(32)     NOT NULL,
    [TenantId]         INT            NOT NULL,
    [EmployeeId]       INT            NOT NULL,
    [AdoptedPolicyId]  INT            NOT NULL,
    [CreatedUtc]       DATETIME2(0)   NOT NULL CONSTRAINT [DF_SigningToken_CreatedUtc] DEFAULT (SYSUTCDATETIME()),
    [ExpiresUtc]       DATETIME2(0)   NOT NULL,
    [UsedUtc]          DATETIME2(0)   NULL,
    [CreatedByUserId]  INT            NOT NULL,
    -- 1: made by "Show the link and QR code" (the owner passes it on); 0: sent by Complice in an email (QA2-009).
    [IsShownLink]      BIT            NOT NULL CONSTRAINT [DF_SigningToken_IsShownLink] DEFAULT (0),
    CONSTRAINT [PK_SigningToken] PRIMARY KEY CLUSTERED ([SigningTokenId]),
    CONSTRAINT [UQ_SigningToken_Hash] UNIQUE ([TokenHash]),
    CONSTRAINT [FK_SigningToken_Tenant] FOREIGN KEY ([TenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [FK_SigningToken_Employee] FOREIGN KEY ([EmployeeId]) REFERENCES [tenant].[Employee] ([EmployeeId]),
    CONSTRAINT [FK_SigningToken_AdoptedPolicy] FOREIGN KEY ([AdoptedPolicyId]) REFERENCES [tenant].[AdoptedPolicy] ([AdoptedPolicyId]),
    CONSTRAINT [FK_SigningToken_AppUser] FOREIGN KEY ([CreatedByUserId]) REFERENCES [auth].[AppUser] ([UserId])
);
