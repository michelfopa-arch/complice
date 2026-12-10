-- A policy template that helps meet an obligation, for example the workplace harassment policy.
-- ObligationCode links to every version of that obligation (rules.Obligation.ObligationCode).
CREATE TABLE [rules].[Template]
(
    [TemplateId]       INT            IDENTITY (1, 1) NOT NULL,
    [JurisdictionCode] CHAR(2)        NOT NULL,
    [TemplateCode]     VARCHAR(60)    NOT NULL,
    [ObligationCode]   VARCHAR(60)    NOT NULL,
    [SortOrder]        INT            NOT NULL,
    [TitleEn]          NVARCHAR(200)  NOT NULL,
    [TitleFr]          NVARCHAR(200)  NOT NULL,
    CONSTRAINT [PK_Template] PRIMARY KEY CLUSTERED ([TemplateId]),
    CONSTRAINT [UQ_Template_Code] UNIQUE ([JurisdictionCode], [TemplateCode]),
    CONSTRAINT [FK_Template_Jurisdiction] FOREIGN KEY ([JurisdictionCode]) REFERENCES [rules].[Jurisdiction] ([JurisdictionCode])
);
