-- A short bilingual list of positions an owner can pick for a key person (roadmap #87, tenant.KeyPerson). Stable
-- reference data, seeded by Seed/Positions.sql; the Québec French editor has the last word on the French.
-- JurisdictionCode NULL: offered in both provinces; 'QC' or 'ON': only there (for example the privacy officer).
-- A position is never deleted: a withdrawn one gets IsListed = 0, so a code that was saved keeps its meaning.
CREATE TABLE [rules].[Position]
(
    [PositionCode]     VARCHAR(40)   NOT NULL,
    [JurisdictionCode] CHAR(2)       NULL,
    [SortOrder]        INT           NOT NULL,
    [NameEn]           NVARCHAR(100) NOT NULL,
    [NameFr]           NVARCHAR(100) NOT NULL,   -- gender-neutral, no point médian (CLAUDE.md)
    [IsListed]         BIT           NOT NULL CONSTRAINT [DF_Position_IsListed] DEFAULT (1),
    CONSTRAINT [PK_Position] PRIMARY KEY CLUSTERED ([PositionCode]),
    CONSTRAINT [FK_Position_Jurisdiction] FOREIGN KEY ([JurisdictionCode]) REFERENCES [rules].[Jurisdiction] ([JurisdictionCode])
);
