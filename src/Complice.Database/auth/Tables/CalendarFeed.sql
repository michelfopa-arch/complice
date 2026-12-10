-- The private address of a business's calendar feed (.ics), for Outlook, Google Calendar or Apple Calendar.
-- One per business; a new one replaces the old one, which then stops working.
-- Only the SHA-256 of the token is stored, so the address is shown once, when it is created.
-- Not under Row-Level Security: calendar apps call the address without signing in, so the token is looked up
-- before the business is known (auth.CalendarFeed_Find); everything else then runs for that business only.
CREATE TABLE [auth].[CalendarFeed]
(
    [TenantId]        INT           NOT NULL,
    [TokenHash]       BINARY(32)    NOT NULL,
    [CreatedUtc]      DATETIME2(0)  NOT NULL CONSTRAINT [DF_CalendarFeed_CreatedUtc] DEFAULT (SYSUTCDATETIME()),
    [CreatedByUserId] INT           NOT NULL,
    [LastReadUtc]     DATETIME2(0)  NULL,
    CONSTRAINT [PK_CalendarFeed] PRIMARY KEY CLUSTERED ([TenantId]),
    CONSTRAINT [UQ_CalendarFeed_Hash] UNIQUE ([TokenHash]),
    CONSTRAINT [FK_CalendarFeed_Tenant] FOREIGN KEY ([TenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [FK_CalendarFeed_AppUser] FOREIGN KEY ([CreatedByUserId]) REFERENCES [auth].[AppUser] ([UserId])
);
