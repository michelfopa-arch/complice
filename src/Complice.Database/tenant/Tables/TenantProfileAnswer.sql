-- A business's answer to one profile question. One answer per question; changing it replaces it.
-- JurisdictionCode repeats the tenant's, so the answer can point to a valid option.
CREATE TABLE [tenant].[TenantProfileAnswer]
(
    [TenantId]         INT            NOT NULL,
    [JurisdictionCode] CHAR(2)        NOT NULL,
    [QuestionCode]     VARCHAR(40)    NOT NULL,
    [OptionCode]       VARCHAR(40)    NOT NULL,
    [AnsweredUtc]      DATETIME2(0)   NOT NULL CONSTRAINT [DF_TenantProfileAnswer_AnsweredUtc] DEFAULT (SYSUTCDATETIME()),
    [AnsweredByUserId] INT            NULL,
    CONSTRAINT [PK_TenantProfileAnswer] PRIMARY KEY CLUSTERED ([TenantId], [QuestionCode]),
    CONSTRAINT [FK_TenantProfileAnswer_Tenant] FOREIGN KEY ([TenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [FK_TenantProfileAnswer_ProfileOption] FOREIGN KEY ([JurisdictionCode], [QuestionCode], [OptionCode])
        REFERENCES [rules].[ProfileOption] ([JurisdictionCode], [QuestionCode], [OptionCode]),
    CONSTRAINT [FK_TenantProfileAnswer_AppUser] FOREIGN KEY ([AnsweredByUserId]) REFERENCES [auth].[AppUser] ([UserId])
);
