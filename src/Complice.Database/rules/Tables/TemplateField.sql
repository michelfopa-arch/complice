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
    -- 1: the answer is words to translate (a job title, a description), so the business can give it in
    -- English and in French. 0: the same in both languages (a name, a phone number).
    [IsTranslatable]    BIT            NOT NULL CONSTRAINT [DF_TemplateField_IsTranslatable] DEFAULT (0),
    CONSTRAINT [PK_TemplateField] PRIMARY KEY CLUSTERED ([TemplateVersionId], [FieldCode]),
    CONSTRAINT [FK_TemplateField_TemplateVersion] FOREIGN KEY ([TemplateVersionId]) REFERENCES [rules].[TemplateVersion] ([TemplateVersionId])
);
