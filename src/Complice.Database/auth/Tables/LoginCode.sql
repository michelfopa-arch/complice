-- A sign-in code sent by email (AD-11). Only hashes are stored: the code itself is never in this table.
CREATE TABLE [auth].[LoginCode]
(
    [LoginCodeId]    INT          IDENTITY (1, 1) NOT NULL,
    [Email]          NVARCHAR(256) NOT NULL,
    [CodeHash]       BINARY(32)   NOT NULL,   -- SHA-256 of "email|code"
    [LinkTokenHash]  BINARY(32)   NOT NULL,   -- SHA-256 of the link token
    [Culture]        CHAR(2)      NOT NULL,
    [CreatedUtc]     DATETIME2(0) NOT NULL CONSTRAINT [DF_LoginCode_CreatedUtc] DEFAULT (SYSUTCDATETIME()),
    [ExpiresUtc]     DATETIME2(0) NOT NULL,
    [ConsumedUtc]    DATETIME2(0) NULL,
    [FailedAttempts] TINYINT      NOT NULL CONSTRAINT [DF_LoginCode_FailedAttempts] DEFAULT (0),
    CONSTRAINT [PK_LoginCode] PRIMARY KEY CLUSTERED ([LoginCodeId]),
    CONSTRAINT [UQ_LoginCode_LinkTokenHash] UNIQUE ([LinkTokenHash]),
    CONSTRAINT [CK_LoginCode_Culture] CHECK ([Culture] IN ('en', 'fr'))
);
GO

CREATE NONCLUSTERED INDEX [IX_LoginCode_Email_CreatedUtc]
    ON [auth].[LoginCode] ([Email], [CreatedUtc] DESC);
