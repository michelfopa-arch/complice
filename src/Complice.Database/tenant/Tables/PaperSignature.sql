-- An employee signed an adopted policy on paper, and the owner or a manager recorded it (QA-002: staff without an
-- email address). It counts as a signature (tenant.fn_SignatureEvents), but it is never shown as an electronic one:
-- the app shows "on paper, recorded by ... on ...". SignedOn: the date written on the sheet. Culture: the language of
-- the text the employee read, which decides whether the signature still counts after the policy is adopted again
-- (same rule as tenant.Acknowledgment). FileKey: the scanned or photographed signed sheet, if uploaded (AD-8).
-- Rows are never deleted. A record entered by mistake is marked removed (RemovedUtc), once; the row stays as history.
-- SheetId (roadmap #87): the rows recorded together from one combined sign-off sheet (one sheet per person, a line per
-- policy); they share the scan (FileKey). NULL for a sheet of one policy and for records made before #87.
CREATE TABLE [tenant].[PaperSignature]
(
    [PaperSignatureId] INT            IDENTITY (1, 1) NOT NULL,
    [TenantId]         INT            NOT NULL,
    [EmployeeId]       INT            NOT NULL,
    [AdoptedPolicyId]  INT            NOT NULL,
    [SignedOn]         DATE           NOT NULL,
    [Culture]          CHAR(2)        NOT NULL,
    [FileKey]          NVARCHAR(400)  NULL,
    [FileName]         NVARCHAR(200)  NULL,
    [ContentType]      VARCHAR(100)   NULL,
    [RecordedUtc]      DATETIME2(0)   NOT NULL CONSTRAINT [DF_PaperSignature_RecordedUtc] DEFAULT (SYSUTCDATETIME()),
    [RecordedByUserId] INT            NOT NULL,
    [RemovedUtc]       DATETIME2(0)   NULL,
    [RemovedByUserId]  INT            NULL,
    [SheetId]          UNIQUEIDENTIFIER NULL,
    -- Roadmap #93: SHA-256 of the scan as uploaded, so a file swapped in storage afterwards shows. NULL without a scan
    -- and for records made before #93.
    [FileHash]         BINARY(32)       NULL,
    CONSTRAINT [PK_PaperSignature] PRIMARY KEY CLUSTERED ([PaperSignatureId]),
    CONSTRAINT [FK_PaperSignature_Tenant] FOREIGN KEY ([TenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [FK_PaperSignature_Employee] FOREIGN KEY ([EmployeeId]) REFERENCES [tenant].[Employee] ([EmployeeId]),
    CONSTRAINT [FK_PaperSignature_AdoptedPolicy] FOREIGN KEY ([AdoptedPolicyId]) REFERENCES [tenant].[AdoptedPolicy] ([AdoptedPolicyId]),
    CONSTRAINT [FK_PaperSignature_RecordedBy] FOREIGN KEY ([RecordedByUserId]) REFERENCES [auth].[AppUser] ([UserId]),
    CONSTRAINT [FK_PaperSignature_RemovedBy] FOREIGN KEY ([RemovedByUserId]) REFERENCES [auth].[AppUser] ([UserId]),
    CONSTRAINT [CK_PaperSignature_Culture] CHECK ([Culture] IN ('en', 'fr')),
    CONSTRAINT [CK_PaperSignature_File] CHECK (([FileKey] IS NULL AND [FileName] IS NULL AND [ContentType] IS NULL)
                                            OR ([FileKey] IS NOT NULL AND [FileName] IS NOT NULL AND [ContentType] IS NOT NULL))
);
GO

CREATE NONCLUSTERED INDEX [IX_PaperSignature_Policy] ON [tenant].[PaperSignature] ([TenantId], [AdoptedPolicyId], [EmployeeId]);
GO

-- Deleting a row checks the foreign keys that point to it: without an index on the pointing column the check scans the
-- whole table and waits on other businesses' locked rows, which made parallel deletes deadlock (quality loop round 1).
CREATE NONCLUSTERED INDEX [IX_PaperSignature_Employee] ON [tenant].[PaperSignature] ([EmployeeId]);
GO

CREATE NONCLUSTERED INDEX [IX_PaperSignature_AdoptedPolicy] ON [tenant].[PaperSignature] ([AdoptedPolicyId]);
