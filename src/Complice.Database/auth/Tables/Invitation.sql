-- An emailed invitation for a manager to join a business (AD-11). Only the SHA-256 of the token is stored.
-- Not under Row-Level Security: the token is looked up before the invitee is signed in; procedures filter by tenant.
CREATE TABLE [auth].[Invitation]
(
    [InvitationId]    INT            IDENTITY (1, 1) NOT NULL,
    [TenantId]        INT            NOT NULL,
    [Email]           NVARCHAR(256)  NOT NULL,
    [Culture]         CHAR(2)        NOT NULL,
    [TokenHash]       BINARY(32)     NOT NULL,
    [CreatedUtc]      DATETIME2(0)   NOT NULL CONSTRAINT [DF_Invitation_CreatedUtc] DEFAULT (SYSUTCDATETIME()),
    [ExpiresUtc]      DATETIME2(0)   NOT NULL,
    [InvitedByUserId] INT            NOT NULL,
    [AcceptedUtc]     DATETIME2(0)   NULL,
    [AcceptedUserId]  INT            NULL,
    [RevokedUtc]      DATETIME2(0)   NULL,
    CONSTRAINT [PK_Invitation] PRIMARY KEY CLUSTERED ([InvitationId]),
    CONSTRAINT [UQ_Invitation_Hash] UNIQUE ([TokenHash]),
    CONSTRAINT [FK_Invitation_Tenant] FOREIGN KEY ([TenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [FK_Invitation_InvitedBy] FOREIGN KEY ([InvitedByUserId]) REFERENCES [auth].[AppUser] ([UserId]),
    CONSTRAINT [FK_Invitation_AcceptedUser] FOREIGN KEY ([AcceptedUserId]) REFERENCES [auth].[AppUser] ([UserId]),
    CONSTRAINT [CK_Invitation_Culture] CHECK ([Culture] IN ('en', 'fr'))
);
GO

CREATE INDEX [IX_Invitation_Tenant] ON [auth].[Invitation] ([TenantId], [Email]);
