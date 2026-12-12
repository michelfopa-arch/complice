-- An emailed invitation to a business (AD-11): a manager, its owner or its accountant. Only the SHA-256 of the token is stored.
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
    -- manager: joins the team. owner: the accountant hands a business they set up to its owner. accountant: the
    -- business invites its accountant, whose practice then works on it (roadmap #24).
    [Kind]            VARCHAR(10)    NOT NULL CONSTRAINT [DF_Invitation_Kind] DEFAULT ('manager'),
    CONSTRAINT [PK_Invitation] PRIMARY KEY CLUSTERED ([InvitationId]),
    CONSTRAINT [UQ_Invitation_Hash] UNIQUE ([TokenHash]),
    CONSTRAINT [FK_Invitation_Tenant] FOREIGN KEY ([TenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [FK_Invitation_InvitedBy] FOREIGN KEY ([InvitedByUserId]) REFERENCES [auth].[AppUser] ([UserId]),
    CONSTRAINT [FK_Invitation_AcceptedUser] FOREIGN KEY ([AcceptedUserId]) REFERENCES [auth].[AppUser] ([UserId]),
    CONSTRAINT [CK_Invitation_Culture] CHECK ([Culture] IN ('en', 'fr')),
    CONSTRAINT [CK_Invitation_Kind] CHECK ([Kind] IN ('manager', 'owner', 'accountant'))
);
GO

CREATE INDEX [IX_Invitation_Tenant] ON [auth].[Invitation] ([TenantId], [Email]);
