-- An official document of a subcontractor (roadmap #101): when the owner got it, until when it is valid (NULL when the
-- source gives no expiry, such as the CNESST attestation, one per contract) and the file, if uploaded (FileKey: a
-- relative key in the file store, AD-8, folder "subcontractors").
-- DocTypeCode: 'cnesst_attestation' (Québec), 'wsib_clearance' (Ontario), the official kinds; and the kinds the owner
-- chooses to keep (roadmap #104): 'rq_attestation' (Québec), 'liability_insurance', 'licence', 'other' (both provinces).
-- The procedures check it against the business's province. Label: the short name the owner typed, for 'other' only
-- (required there); an 'other' document is grouped with the others of the same name. Every document is kept: the latest one of a kind (ObtainedOn, then the id) sets
-- the status; earlier ones stay as history (an attestation per contract, the clearance of an earlier quarter).
-- A document entered by mistake is marked removed (RemovedUtc), once; the row stays.
CREATE TABLE [tenant].[ContractorDocument]
(
    [ContractorDocumentId] INT            IDENTITY (1, 1) NOT NULL,
    [TenantId]                INT            NOT NULL,
    [ContractorId]         INT            NOT NULL,
    [DocTypeCode]            VARCHAR(30)    NOT NULL,
    [ObtainedOn]              DATE           NOT NULL,
    [ExpiresOn]               DATE           NULL,
    [FileKey]                 NVARCHAR(400)  NULL,
    [FileName]                NVARCHAR(200)  NULL,
    [ContentType]             VARCHAR(100)   NULL,
    [RecordedUtc]             DATETIME2(0)   NOT NULL CONSTRAINT [DF_ContractorDocument_RecordedUtc] DEFAULT (SYSUTCDATETIME()),
    [RecordedByUserId]        INT            NOT NULL,
    [RemovedUtc]              DATETIME2(0)   NULL,
    [RemovedByUserId]         INT            NULL,
    [Label]                   NVARCHAR(100)  NULL,
    CONSTRAINT [PK_ContractorDocument] PRIMARY KEY CLUSTERED ([ContractorDocumentId]),
    CONSTRAINT [FK_ContractorDocument_Tenant] FOREIGN KEY ([TenantId]) REFERENCES [tenant].[Tenant] ([TenantId]),
    CONSTRAINT [FK_ContractorDocument_Contractor] FOREIGN KEY ([ContractorId]) REFERENCES [tenant].[Contractor] ([ContractorId]),
    CONSTRAINT [FK_ContractorDocument_RecordedBy] FOREIGN KEY ([RecordedByUserId]) REFERENCES [auth].[AppUser] ([UserId]),
    CONSTRAINT [FK_ContractorDocument_RemovedBy] FOREIGN KEY ([RemovedByUserId]) REFERENCES [auth].[AppUser] ([UserId]),
    CONSTRAINT [CK_ContractorDocument_Code] CHECK ([DocTypeCode] IN ('cnesst_attestation', 'wsib_clearance', 'rq_attestation', 'liability_insurance', 'licence', 'other')),
    CONSTRAINT [CK_ContractorDocument_Label] CHECK (([DocTypeCode] = 'other' AND [Label] IS NOT NULL AND LEN([Label]) > 0)
                                                   OR ([DocTypeCode] <> 'other' AND [Label] IS NULL)),
    CONSTRAINT [CK_ContractorDocument_ExpiresOn] CHECK ([ExpiresOn] IS NULL OR [ExpiresOn] > [ObtainedOn]),
    CONSTRAINT [CK_ContractorDocument_File] CHECK (([FileKey] IS NULL AND [FileName] IS NULL AND [ContentType] IS NULL)
                                                  OR ([FileKey] IS NOT NULL AND [FileName] IS NOT NULL AND [ContentType] IS NOT NULL))
);
GO

CREATE NONCLUSTERED INDEX [IX_ContractorDocument_Tenant] ON [tenant].[ContractorDocument] ([TenantId], [ContractorId], [DocTypeCode]);
GO

-- Deleting a row checks the foreign keys that point to it: without an index on the pointing column the check scans the
-- whole table and waits on other businesses' locked rows, which made parallel deletes deadlock (quality loop round 1).
CREATE NONCLUSTERED INDEX [IX_ContractorDocument_Contractor] ON [tenant].[ContractorDocument] ([ContractorId]);
