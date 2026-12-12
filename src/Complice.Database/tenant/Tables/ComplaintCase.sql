-- A harassment complaint the business is handling (roadmap #25, decided 2026-12-12). Deliberately thin: a reference the
-- owner chooses (no names) and the dates that drive the timeline. Names, statements and findings stay in the printed
-- forms the owner keeps outside Complice. Only the owner sees cases (auth.fn_SignedInUser role 'owner').
-- InvestigatorKind: internal (someone in the business) or external (an outside investigator).
CREATE TABLE [tenant].[ComplaintCase]
(
    [ComplaintCaseId]        INT           IDENTITY (1, 1) NOT NULL,
    [TenantId]               INT           NOT NULL,
    [Reference]              NVARCHAR(40)  NOT NULL,
    [ReceivedOn]             DATE          NOT NULL,
    [InvestigatorKind]       VARCHAR(10)   NULL,
    [InvestigationStartedOn] DATE          NULL,
    [InvestigationEndedOn]   DATE          NULL,
    [ResultsSentOn]          DATE          NULL,
    [CreatedByUserId]        INT           NOT NULL,
    [CreatedUtc]             DATETIME2(0)  NOT NULL CONSTRAINT [DF_ComplaintCase_CreatedUtc] DEFAULT (SYSUTCDATETIME()),
    [UpdatedUtc]             DATETIME2(0)  NOT NULL CONSTRAINT [DF_ComplaintCase_UpdatedUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_ComplaintCase] PRIMARY KEY CLUSTERED ([ComplaintCaseId]),
    CONSTRAINT [FK_ComplaintCase_Tenant] FOREIGN KEY ([TenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [FK_ComplaintCase_CreatedBy] FOREIGN KEY ([CreatedByUserId]) REFERENCES [auth].[AppUser] ([UserId]),
    CONSTRAINT [CK_ComplaintCase_Investigator] CHECK ([InvestigatorKind] IS NULL OR [InvestigatorKind] IN ('internal', 'external')),
    CONSTRAINT [CK_ComplaintCase_Order] CHECK (
        ([InvestigationStartedOn] IS NULL OR [InvestigationStartedOn] >= [ReceivedOn])
        AND ([InvestigationEndedOn] IS NULL OR ([InvestigationStartedOn] IS NOT NULL AND [InvestigationEndedOn] >= [InvestigationStartedOn]))
        AND ([ResultsSentOn] IS NULL OR ([InvestigationEndedOn] IS NOT NULL AND [ResultsSentOn] >= [InvestigationEndedOn])))
);
GO
CREATE NONCLUSTERED INDEX [IX_ComplaintCase_Tenant] ON [tenant].[ComplaintCase] ([TenantId], [ReceivedOn]);
