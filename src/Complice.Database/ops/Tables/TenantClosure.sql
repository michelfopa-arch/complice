-- A business its owner closed (roadmap #13). Access ends at once; RetentionWorker deletes the business's rows and
-- files once PurgeAfterUtc has passed (30 days, inside the 90 days the terms promise). Not under Row-Level Security:
-- the worker reads it without a tenant. Holds no personal information.
CREATE TABLE [ops].[TenantClosure]
(
    [TenantId]       INT              NOT NULL,
    [TenantPublicId] UNIQUEIDENTIFIER NOT NULL,
    [ClosedUtc]      DATETIME2(0)     NOT NULL CONSTRAINT [DF_TenantClosure_ClosedUtc] DEFAULT (SYSUTCDATETIME()),
    [PurgeAfterUtc]  DATETIME2(0)     NOT NULL,
    [PurgedUtc]      DATETIME2(0)     NULL,
    -- The SHA-256 of the secret in the closing email's download link (ops.TenantClosure_FindDownload): until
    -- PurgeAfterUtc the owner can download the copy of the records saved when the business was closed.
    [DownloadTokenHash] BINARY(32)    NULL,
    CONSTRAINT [PK_TenantClosure] PRIMARY KEY CLUSTERED ([TenantId])
);
GO

CREATE UNIQUE NONCLUSTERED INDEX [UX_TenantClosure_DownloadTokenHash]
    ON [ops].[TenantClosure] ([DownloadTokenHash]) WHERE [DownloadTokenHash] IS NOT NULL;
