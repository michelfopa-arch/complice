-- A signed-in user asks to change their sign-in email (roadmap #13). A link goes to the new address; the change
-- happens only when it is opened and confirmed, and the old address is told. Links last 1 hour.
CREATE TABLE [auth].[EmailChange]
(
    [EmailChangeId] INT           IDENTITY (1, 1) NOT NULL,
    [UserId]        INT           NOT NULL,
    [NewEmail]      NVARCHAR(256) NOT NULL,
    [TokenHash]     BINARY(32)    NOT NULL,
    [Culture]       CHAR(2)       NOT NULL,
    [CreatedUtc]    DATETIME2(0)  NOT NULL CONSTRAINT [DF_EmailChange_CreatedUtc] DEFAULT (SYSUTCDATETIME()),
    [ExpiresUtc]    DATETIME2(0)  NOT NULL,
    [ConfirmedUtc]  DATETIME2(0)  NULL,
    [CancelledUtc]  DATETIME2(0)  NULL,
    CONSTRAINT [PK_EmailChange] PRIMARY KEY CLUSTERED ([EmailChangeId]),
    CONSTRAINT [UQ_EmailChange_TokenHash] UNIQUE ([TokenHash]),
    CONSTRAINT [FK_EmailChange_AppUser] FOREIGN KEY ([UserId]) REFERENCES [auth].[AppUser] ([UserId]),
    CONSTRAINT [CK_EmailChange_Culture] CHECK ([Culture] IN ('en', 'fr'))
);
GO

CREATE INDEX [IX_EmailChange_UserId] ON [auth].[EmailChange] ([UserId], [CreatedUtc]);
