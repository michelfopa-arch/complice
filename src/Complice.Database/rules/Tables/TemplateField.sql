-- A blank the business fills in a template version, such as who receives harassment reports.
CREATE TABLE [rules].[TemplateField]
(
    [TemplateVersionId] INT            NOT NULL,
    [FieldCode]         VARCHAR(40)    NOT NULL,
    [SortOrder]         INT            NOT NULL,
    [LabelEn]           NVARCHAR(200)  NOT NULL,
    [LabelFr]           NVARCHAR(200)  NOT NULL,
    [HintEn]            NVARCHAR(300)  NULL,
    [HintFr]            NVARCHAR(300)  NULL,
    [IsRequired]        BIT            NOT NULL,
    [MaxLength]         INT            NOT NULL CONSTRAINT [DF_TemplateField_MaxLength] DEFAULT (100),
    [DefaultValue]      NVARCHAR(200)  NULL,
    CONSTRAINT [PK_TemplateField] PRIMARY KEY CLUSTERED ([TemplateVersionId], [FieldCode]),
    CONSTRAINT [FK_TemplateField_TemplateVersion] FOREIGN KEY ([TemplateVersionId]) REFERENCES [rules].[TemplateVersion] ([TemplateVersionId])
);
