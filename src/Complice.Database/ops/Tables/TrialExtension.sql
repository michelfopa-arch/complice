-- Trials the operator extended from the admin page (roadmap #56), for example 4 weeks for a pilot business. One row
-- per extension: it is both the admin page's activity record and where billing.fn_Access reads the trial's end (the
-- latest TrialEndsUtc wins over the usual 14 days). OperatorEmail is who did it, from the admin page's sign-in.
-- Not under Row-Level Security and no foreign key, like ops.TrialEmail: the trial email worker reads it without a
-- tenant. Deleted with the business (tenant.Tenant_Purge).
CREATE TABLE [ops].[TrialExtension]
(
    [TrialExtensionId] INT            IDENTITY (1, 1) NOT NULL,
    [TenantId]         INT            NOT NULL,
    [Days]             INT            NOT NULL,
    [PreviousEndsUtc]  DATETIME2(0)   NOT NULL,
    [TrialEndsUtc]     DATETIME2(0)   NOT NULL,
    [OperatorEmail]    NVARCHAR(254)  NOT NULL,
    [CreatedUtc]       DATETIME2(0)   NOT NULL CONSTRAINT [DF_TrialExtension_CreatedUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_TrialExtension] PRIMARY KEY CLUSTERED ([TrialExtensionId]),
    CONSTRAINT [CK_TrialExtension_Days] CHECK ([Days] BETWEEN 1 AND 90)
);
GO

CREATE NONCLUSTERED INDEX [IX_TrialExtension_TenantId]
    ON [ops].[TrialExtension] ([TenantId], [TrialEndsUtc]);
