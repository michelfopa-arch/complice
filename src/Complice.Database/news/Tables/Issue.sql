-- News items already emailed to subscribers: each one goes out once per jurisdiction (news.Issue_Queue).
CREATE TABLE [news].[Issue]
(
    [JurisdictionCode] CHAR(2)       NOT NULL,
    [Slug]             VARCHAR(100)  NOT NULL,
    [QueuedUtc]        DATETIME2(0)  NOT NULL,
    [Recipients]       INT           NOT NULL,
    CONSTRAINT [PK_Issue] PRIMARY KEY CLUSTERED ([JurisdictionCode], [Slug])
);
