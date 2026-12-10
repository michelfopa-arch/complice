-- A workplace obligation of a jurisdiction, as one version in time (AD-6).
-- A law change closes the current row (EffectiveTo) and adds a new one with the same ObligationCode.
-- Dates are the law's dates in the province, not UTC: a rule applies from that calendar day.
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
    [TitleEn]          NVARCHAR(200)  NOT NULL,
    [TitleFr]          NVARCHAR(200)  NOT NULL,
    [SummaryEn]        NVARCHAR(1000) NOT NULL,
    [SummaryFr]        NVARCHAR(1000) NOT NULL,
    CONSTRAINT [PK_Obligation] PRIMARY KEY CLUSTERED ([ObligationId]),
    CONSTRAINT [UQ_Obligation_Version] UNIQUE ([JurisdictionCode], [ObligationCode], [EffectiveFrom]),
    CONSTRAINT [FK_Obligation_Jurisdiction] FOREIGN KEY ([JurisdictionCode]) REFERENCES [rules].[Jurisdiction] ([JurisdictionCode]),
    CONSTRAINT [CK_Obligation_Dates] CHECK ([EffectiveTo] IS NULL OR [EffectiveTo] > [EffectiveFrom]),
    CONSTRAINT [CK_Obligation_Category] CHECK ([Category] IN
        ('policy', 'posting', 'training', 'committee', 'safety', 'registration', 'pay', 'accessibility', 'hiring'))
);
