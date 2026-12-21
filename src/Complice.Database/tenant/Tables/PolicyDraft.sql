-- Roadmap #87, slice E: the answers an owner typed in a policy's form and has not adopted yet, saved as they type and
-- on each preview, so they find them again when they come back. One draft per business and template. A waiting room,
-- not a record: adopting the policy deletes it (tenant.Policy_Adopt), "Start over" deletes it, and closing the
-- business deletes it with everything else. ValuesJson: the form's answers by box name, as the page posts them.
CREATE TABLE [tenant].[PolicyDraft]
(
    [TenantId]        INT            NOT NULL,
    [TemplateCode]    VARCHAR(60)    NOT NULL,
    [ValuesJson]      NVARCHAR(MAX)  NOT NULL,
    [AdoptedOn]       DATE           NULL,
    [UpdatedUtc]      DATETIME2(0)   NOT NULL CONSTRAINT [DF_PolicyDraft_UpdatedUtc] DEFAULT (SYSUTCDATETIME()),
    [UpdatedByUserId] INT            NOT NULL,
    CONSTRAINT [PK_PolicyDraft] PRIMARY KEY CLUSTERED ([TenantId], [TemplateCode]),
    CONSTRAINT [FK_PolicyDraft_Tenant] FOREIGN KEY ([TenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [FK_PolicyDraft_UpdatedBy] FOREIGN KEY ([UpdatedByUserId]) REFERENCES [auth].[AppUser] ([UserId]),
    CONSTRAINT [CK_PolicyDraft_Json] CHECK (ISJSON([ValuesJson]) = 1 AND LEN([ValuesJson]) <= 32000)
);
GO

-- Foreign key lookups (deleting a user) seek instead of scanning the table.
CREATE NONCLUSTERED INDEX [IX_PolicyDraft_UpdatedBy] ON [tenant].[PolicyDraft] ([UpdatedByUserId]);
