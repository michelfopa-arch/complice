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
    -- Roadmap #87: which key person (tenant.KeyPerson.RoleCode) fills this blank, and which part of them: 'name',
    -- 'position' or 'contact'. NULL: no key person. Form-only metadata like IsTranslatable: set by the seed on every
    -- version of the matching field codes (Seed/Positions.sql); it does not change the published text.
    [KeyPersonRole]     VARCHAR(20)    NULL,
    [KeyPersonPart]     VARCHAR(10)    NULL,
    CONSTRAINT [PK_TemplateField] PRIMARY KEY CLUSTERED ([TemplateVersionId], [FieldCode]),
    CONSTRAINT [FK_TemplateField_TemplateVersion] FOREIGN KEY ([TemplateVersionId]) REFERENCES [rules].[TemplateVersion] ([TemplateVersionId]),
    CONSTRAINT [CK_TemplateField_KeyPerson] CHECK (
        ([KeyPersonRole] IS NULL AND [KeyPersonPart] IS NULL)
        OR ([KeyPersonRole] IN ('signer', 'complaints', 'alternate', 'privacy_officer')
            AND [KeyPersonPart] IN ('name', 'position', 'contact')))
);
