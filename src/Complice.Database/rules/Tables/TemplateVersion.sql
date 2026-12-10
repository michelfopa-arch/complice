-- One published text of a template, in English and French. Immutable once published (AD-6):
-- a correction or a law change is a new version. The current version is the latest one published by today.
-- Body format: one block per line. "## " starts a heading, "- " a list item, anything else a paragraph.
-- {{field_code}} is replaced by the business's answer (rules.TemplateField) or by
-- {{business_name}} and {{adopted_on}}, which the app fills in.
-- ChangeSummaryEn/Fr: for every version after the first, why it was published (a law change, a
-- clarification), in plain words. Shown to businesses that adopted an earlier version.
CREATE TABLE [rules].[TemplateVersion]
(
    [TemplateVersionId] INT            IDENTITY (1, 1) NOT NULL,
    [TemplateId]        INT            NOT NULL,
    [VersionLabel]      VARCHAR(20)    NOT NULL,
    [PublishedOn]       DATE           NOT NULL,
    [BodyEn]            NVARCHAR(MAX)  NOT NULL,
    [BodyFr]            NVARCHAR(MAX)  NOT NULL,
    [ChangeSummaryEn]   NVARCHAR(1000) NULL,
    [ChangeSummaryFr]   NVARCHAR(1000) NULL,
    CONSTRAINT [PK_TemplateVersion] PRIMARY KEY CLUSTERED ([TemplateVersionId]),
    CONSTRAINT [UQ_TemplateVersion_Label] UNIQUE ([TemplateId], [VersionLabel]),
    CONSTRAINT [FK_TemplateVersion_Template] FOREIGN KEY ([TemplateId]) REFERENCES [rules].[Template] ([TemplateId])
);
