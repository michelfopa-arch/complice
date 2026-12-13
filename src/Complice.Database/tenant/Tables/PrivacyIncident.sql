-- A confidentiality incident in the business's register (Québec Law 25, roadmap #32): every access, use or
-- communication of personal information that the law does not allow, and every loss of it. Deliberately without
-- names: a reference the owner chooses, what kind of information, how many people, the circumstances in general terms.
-- Only the owner, by default the person in charge of personal information, sees the register.
-- SeriousRisk: the owner's assessment of a risk of serious injury (NULL: not assessed yet). When there is one, the
-- Commission d'accès à l'information and the people concerned must be notified (CaiNotifiedOn, PeopleNotifiedOn).
CREATE TABLE [tenant].[PrivacyIncident]
(
    [PrivacyIncidentId] INT            IDENTITY (1, 1) NOT NULL,
    [TenantId]          INT            NOT NULL,
    [Reference]         NVARCHAR(40)   NOT NULL,
    [OccurredOn]        DATE           NULL,
    [DiscoveredOn]      DATE           NOT NULL,
    [Circumstances]     NVARCHAR(1000) NOT NULL,
    [InformationKinds]  NVARCHAR(500)  NOT NULL,
    [PeopleCount]       INT            NULL,
    [SeriousRisk]       BIT            NULL,
    [CaiNotifiedOn]     DATE           NULL,
    [PeopleNotifiedOn]  DATE           NULL,
    [Measures]          NVARCHAR(1000) NULL,
    [CreatedByUserId]   INT            NOT NULL,
    [CreatedUtc]        DATETIME2(0)   NOT NULL CONSTRAINT [DF_PrivacyIncident_CreatedUtc] DEFAULT (SYSUTCDATETIME()),
    [UpdatedUtc]        DATETIME2(0)   NOT NULL CONSTRAINT [DF_PrivacyIncident_UpdatedUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_PrivacyIncident] PRIMARY KEY CLUSTERED ([PrivacyIncidentId]),
    CONSTRAINT [FK_PrivacyIncident_Tenant] FOREIGN KEY ([TenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [FK_PrivacyIncident_CreatedBy] FOREIGN KEY ([CreatedByUserId]) REFERENCES [auth].[AppUser] ([UserId]),
    CONSTRAINT [CK_PrivacyIncident_People] CHECK ([PeopleCount] IS NULL OR [PeopleCount] >= 0),
    CONSTRAINT [CK_PrivacyIncident_Order] CHECK (
        ([OccurredOn] IS NULL OR [OccurredOn] <= [DiscoveredOn])
        AND ([CaiNotifiedOn] IS NULL OR [CaiNotifiedOn] >= [DiscoveredOn])
        AND ([PeopleNotifiedOn] IS NULL OR [PeopleNotifiedOn] >= [DiscoveredOn]))
);
GO
CREATE NONCLUSTERED INDEX [IX_PrivacyIncident_Tenant] ON [tenant].[PrivacyIncident] ([TenantId], [DiscoveredOn]);
