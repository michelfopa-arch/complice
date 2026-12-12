-- An accountant's practice (roadmap #24): one sign-in works on up to 25 client businesses. One practice per user.
-- Not under Row-Level Security: it belongs to a user, not to a business; procedures filter by the owner.
CREATE TABLE [auth].[Practice]
(
    [PracticeId]  INT            IDENTITY (1, 1) NOT NULL,
    [OwnerUserId] INT            NOT NULL,
    [Name]        NVARCHAR(200)  NOT NULL,
    [CreatedUtc]  DATETIME2(0)   NOT NULL CONSTRAINT [DF_Practice_CreatedUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_Practice] PRIMARY KEY CLUSTERED ([PracticeId]),
    CONSTRAINT [UQ_Practice_Owner] UNIQUE ([OwnerUserId]),
    CONSTRAINT [FK_Practice_Owner] FOREIGN KEY ([OwnerUserId]) REFERENCES [auth].[AppUser] ([UserId])
);
