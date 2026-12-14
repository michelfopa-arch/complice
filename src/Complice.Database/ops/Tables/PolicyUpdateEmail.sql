-- The policy update notices (roadmap #72): one row per business and template version it was checked against, so the
-- email about a new template version goes once. IsAffected: the business had adopted an earlier version of that
-- template, so the version was in its email; EmailsQueued: how many people that email went to (0 when nobody keeps
-- reminder emails on). Versions that did not concern the business are recorded too, so it is not checked again.
-- Not under Row-Level Security and no foreign key, like ops.TrialEmail: bookkeeping that holds no business data.
CREATE TABLE [ops].[PolicyUpdateEmail]
(
    [TenantId]          INT          NOT NULL,
    [TemplateVersionId] INT          NOT NULL,
    [CheckedUtc]        DATETIME2(0) NOT NULL CONSTRAINT [DF_PolicyUpdateEmail_CheckedUtc] DEFAULT (SYSUTCDATETIME()),
    [IsAffected]        BIT          NOT NULL,
    [EmailsQueued]      INT          NOT NULL,
    CONSTRAINT [PK_PolicyUpdateEmail] PRIMARY KEY CLUSTERED ([TenantId], [TemplateVersionId])
);
