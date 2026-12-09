-- A province or territory whose rules Complice covers. Reference data, shared by all tenants.
CREATE TABLE [rules].[Jurisdiction]
(
    [JurisdictionCode] CHAR(2)        NOT NULL,
    [NameEn]           NVARCHAR(100)  NOT NULL,
    [NameFr]           NVARCHAR(100)  NOT NULL,
    [IsActive]         BIT            NOT NULL CONSTRAINT [DF_Jurisdiction_IsActive] DEFAULT (0),
    CONSTRAINT [PK_Jurisdiction] PRIMARY KEY CLUSTERED ([JurisdictionCode])
);
