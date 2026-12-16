-- A person who signs in (owner or manager) with an email code (AD-11).
-- Not under Row-Level Security: sign-in looks the user up by email before the tenant is known.
-- Procedures in [auth] filter explicitly.
CREATE TABLE [auth].[AppUser]
(
    [UserId]           INT              IDENTITY (1, 1) NOT NULL,
    [PublicId]         UNIQUEIDENTIFIER NOT NULL CONSTRAINT [DF_AppUser_PublicId] DEFAULT (NEWID()),
    [Email]            NVARCHAR(256)    NOT NULL,
    [DisplayName]      NVARCHAR(200)    NULL,
    [TenantId]         INT              NULL,
    [PreferredCulture] CHAR(2)          NOT NULL CONSTRAINT [DF_AppUser_PreferredCulture] DEFAULT ('en'),
    [CreatedUtc]       DATETIME2(0)     NOT NULL CONSTRAINT [DF_AppUser_CreatedUtc] DEFAULT (SYSUTCDATETIME()),
    [LastSignInUtc]    DATETIME2(0)     NULL,
    -- owner: set up the business, manages billing and users. manager: invited by the owner, does the rest.
    [Role]             VARCHAR(10)      NOT NULL CONSTRAINT [DF_AppUser_Role] DEFAULT ('owner'),
    -- Set when the user deleted their account (or the owner closed the business): the email and name are replaced, the row
    -- stays because business records point to it ("recorded by"). A deleted user cannot sign in; the address can start over.
    [DeletedUtc]       DATETIME2(0)     NULL,
    -- Email preferences (roadmap #14): the weekly reminder is on unless the user turns it off. EmailPrefsToken is the
    -- secret in the "stop these emails" link of every reminder; set the first time a reminder is prepared.
    [WeeklyReminders]  BIT              NOT NULL CONSTRAINT [DF_AppUser_WeeklyReminders] DEFAULT (1),
    [EmailPrefsToken]  VARCHAR(64)      NULL,
    -- An accountant (roadmap #24) working on one of their practice's clients: the business the app opens instead of
    -- TenantId. auth.fn_SignedInUser checks it is still an active client.
    [CurrentClientTenantId] INT         NULL,
    -- Kept in the sign-in cookie and compared at each recheck: raising it ends every session of the user (signing out,
    -- "sign out everywhere", an email change). auth.AppUser_EndSessions raises it.
    [SessionVersion]   INT              NOT NULL CONSTRAINT [DF_AppUser_SessionVersion] DEFAULT (1),
    -- The latest version of the terms of use the user accepted (auth.TermsAcceptance, Director decision 2026-12-16);
    -- NULL until the first one. The app asks before the dashboard while it is not the current version.
    [TermsVersion]     VARCHAR(20)      NULL,
    CONSTRAINT [PK_AppUser] PRIMARY KEY CLUSTERED ([UserId]),
    CONSTRAINT [UQ_AppUser_PublicId] UNIQUE ([PublicId]),
    CONSTRAINT [UQ_AppUser_Email] UNIQUE ([Email]),
    CONSTRAINT [FK_AppUser_Tenant] FOREIGN KEY ([TenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [FK_AppUser_CurrentClient] FOREIGN KEY ([CurrentClientTenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [CK_AppUser_PreferredCulture] CHECK ([PreferredCulture] IN ('en', 'fr')),
    CONSTRAINT [CK_AppUser_Role] CHECK ([Role] IN ('owner', 'manager'))
);


GO

-- The people of a business: team page, manager count, reminder recipients.
CREATE INDEX [IX_AppUser_Tenant] ON [auth].[AppUser] ([TenantId]) INCLUDE ([Role]);
GO

CREATE UNIQUE INDEX [IX_AppUser_EmailPrefsToken] ON [auth].[AppUser] ([EmailPrefsToken]) WHERE [EmailPrefsToken] IS NOT NULL;
GO
-- Closing or purging a business lets go of the accountants who had it open, without scanning every user.
CREATE INDEX [IX_AppUser_CurrentClient] ON [auth].[AppUser] ([CurrentClientTenantId]) WHERE [CurrentClientTenantId] IS NOT NULL;
