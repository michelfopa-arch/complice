-- A workplace obligation of a jurisdiction, as one version in time (AD-6).
-- A law change closes the current row (EffectiveTo) and adds a new one with the same ObligationCode.
-- Dates are the law's dates in the province, not UTC: a rule applies from that calendar day.
-- DueOn: a fixed deadline known for this version, such as a report due by December 31, 2026. Work done in
-- the year before it counts toward it; work done earlier does not (see Obligation_EvaluateForTenant).
CREATE TABLE [rules].[Obligation]
(
    [ObligationId]     INT            IDENTITY (1, 1) NOT NULL,
    [JurisdictionCode] CHAR(2)        NOT NULL,
    [ObligationCode]   VARCHAR(60)    NOT NULL,
    [Category]         VARCHAR(20)    NOT NULL,
    [SortOrder]        INT            NOT NULL,
    [EffectiveFrom]    DATE           NOT NULL,
    [EffectiveTo]      DATE           NULL,
    [ReviewMonths]     INT            NULL,
    [DueOn]            DATE           NULL,
    [TitleEn]          NVARCHAR(200)  NOT NULL,
    [TitleFr]          NVARCHAR(200)  NOT NULL,
    [SummaryEn]        NVARCHAR(1000) NOT NULL,
    [SummaryFr]        NVARCHAR(1000) NOT NULL,
    CONSTRAINT [PK_Obligation] PRIMARY KEY CLUSTERED ([ObligationId]),
    CONSTRAINT [UQ_Obligation_Version] UNIQUE ([JurisdictionCode], [ObligationCode], [EffectiveFrom]),
    CONSTRAINT [FK_Obligation_Jurisdiction] FOREIGN KEY ([JurisdictionCode]) REFERENCES [rules].[Jurisdiction] ([JurisdictionCode]),
    CONSTRAINT [CK_Obligation_Dates] CHECK ([EffectiveTo] IS NULL OR [EffectiveTo] > [EffectiveFrom]),
    CONSTRAINT [CK_Obligation_DueOn] CHECK ([DueOn] IS NULL OR ([DueOn] >= [EffectiveFrom] AND ([EffectiveTo] IS NULL OR [DueOn] < [EffectiveTo]))),
    CONSTRAINT [CK_Obligation_Category] CHECK ([Category] IN
        ('policy', 'posting', 'training', 'committee', 'safety', 'registration', 'pay', 'accessibility', 'hiring', 'language', 'privacy'))
);
