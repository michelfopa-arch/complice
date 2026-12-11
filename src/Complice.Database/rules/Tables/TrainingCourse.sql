-- A training a law asks workers to complete, such as health and safety awareness or first aid.
-- ObligationCode ties it to the obligation it proves. ValidMonths: how long a certificate stays valid
-- (NULL: it does not expire). EveryEmployee: every worker must have it, so an employee without a
-- record shows as missing; otherwise only the employees who need it (first aiders, workers at heights).
CREATE TABLE [rules].[TrainingCourse]
(
    [JurisdictionCode] CHAR(2)        NOT NULL,
    [TrainingCode]     VARCHAR(40)    NOT NULL,
    [ObligationCode]   VARCHAR(60)    NOT NULL,
    [SortOrder]        INT            NOT NULL,
    [TitleEn]          NVARCHAR(200)  NOT NULL,
    [TitleFr]          NVARCHAR(200)  NOT NULL,
    [HintEn]           NVARCHAR(400)  NULL,
    [HintFr]           NVARCHAR(400)  NULL,
    [ValidMonths]      INT            NULL,
    [EveryEmployee]    BIT            NOT NULL,
    CONSTRAINT [PK_TrainingCourse] PRIMARY KEY CLUSTERED ([JurisdictionCode], [TrainingCode]),
    CONSTRAINT [FK_TrainingCourse_Jurisdiction] FOREIGN KEY ([JurisdictionCode]) REFERENCES [rules].[Jurisdiction] ([JurisdictionCode]),
    CONSTRAINT [CK_TrainingCourse_ValidMonths] CHECK ([ValidMonths] IS NULL OR [ValidMonths] BETWEEN 1 AND 120)
);
