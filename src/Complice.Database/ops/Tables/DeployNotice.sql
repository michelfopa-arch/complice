-- "An update is in progress" (roadmap #115): one row while a deploy is about to replace the web app, none otherwise.
-- Every page shows a banner while the row is there and not expired. The deploy writes it (ops.DeployNotice_Start); the
-- newly started app deletes it once it is healthy (ops.DeployNotice_Clear). A row past ExpiresUtc counts as absent, so
-- a deploy that stops half-way never leaves the banner up. Holds no business and no personal information, so it is
-- outside Row-Level Security like the other ops tables.
CREATE TABLE [ops].[DeployNotice]
(
    [DeployNoticeId] TINYINT      NOT NULL CONSTRAINT [DF_DeployNotice_DeployNoticeId] DEFAULT (1),
    [StartedUtc]     DATETIME2(3) NOT NULL,
    [ExpiresUtc]     DATETIME2(3) NOT NULL,
    CONSTRAINT [PK_DeployNotice] PRIMARY KEY CLUSTERED ([DeployNoticeId]),
    CONSTRAINT [CK_DeployNotice_OneRow] CHECK ([DeployNoticeId] = 1),
    CONSTRAINT [CK_DeployNotice_Expires] CHECK ([ExpiresUtc] > [StartedUtc])
);
