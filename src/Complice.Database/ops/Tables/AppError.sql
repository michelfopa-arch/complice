-- Errors the web app logged (roadmap #19), one row per kind of error: same source, exception type and message
-- template. Read by the operator on the admin page; new kinds and errors that come back after being marked fixed
-- are emailed to Operator:Emails (ErrorAlertWorker). Not under Row-Level Security: no TenantId.
-- Rows not seen for 30 days are deleted by ops.Retention_Purge, as the privacy policy says for error logs.
CREATE TABLE [ops].[AppError]
(
    [AppErrorId]     INT            IDENTITY (1, 1) NOT NULL,
    [Fingerprint]    BINARY(32)     NOT NULL,
    [Source]         NVARCHAR(200)  NOT NULL,
    [ExceptionType]  NVARCHAR(200)  NULL,
    [Message]        NVARCHAR(1000) NOT NULL,
    [Detail]         NVARCHAR(4000) NULL,     -- the latest stack trace
    [RequestPath]    NVARCHAR(400)  NULL,     -- the latest page, without its query string
    [Count]          INT            NOT NULL,
    [FirstSeenUtc]   DATETIME2(0)   NOT NULL,
    [LastSeenUtc]    DATETIME2(0)   NOT NULL,
    -- Set when the operator marks it fixed; an occurrence after that reopens it.
    [ResolvedUtc]    DATETIME2(0)   NULL,
    -- The last time an alert email was queued for it.
    [AlertedUtc]     DATETIME2(0)   NULL,
    -- The short code the error page shows ("E-" and 6 hex digits, from the exception type and the method that threw,
    -- roadmap #43): a person reporting the problem quotes it, and the admin page finds the error by it.
    [Reference]      CHAR(8)        NULL,
    CONSTRAINT [PK_AppError] PRIMARY KEY CLUSTERED ([AppErrorId])
);
GO

CREATE UNIQUE INDEX [UX_AppError_Fingerprint] ON [ops].[AppError] ([Fingerprint]);
GO

CREATE INDEX [IX_AppError_LastSeenUtc] ON [ops].[AppError] ([LastSeenUtc]);
GO

CREATE INDEX [IX_AppError_Reference] ON [ops].[AppError] ([Reference]) WHERE [Reference] IS NOT NULL;
