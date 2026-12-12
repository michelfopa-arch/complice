-- An accountant stops working on a client (roadmap #24). A business with an owner keeps everything and simply no longer
-- opens for the accountant. A business with no owner yet would have no one left, so it is closed like Tenant_Close:
-- typing its name confirms. Runs on a connection for @TenantId. Returns Closed = 1 when the business was closed.
-- Errors: 50096 PRACTICE_REQUIRED (not a client of the user's practice), 50091 NAME_MISMATCH.
CREATE PROCEDURE [auth].[PracticeClient_Remove]
    @UserId      INT,
    @TenantId    INT,
    @ConfirmName NVARCHAR(200) = NULL,
    @KeepDays    INT = 30
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @Now DATETIME2(0) = SYSUTCDATETIME();
    DECLARE @PracticeClientId INT, @ClientName NVARCHAR(200);

    BEGIN TRANSACTION;
    SELECT @PracticeClientId = pc.[PracticeClientId], @ClientName = pc.[ClientName]
    FROM [auth].[Practice] p
    JOIN [auth].[PracticeClient] pc WITH (UPDLOCK) ON pc.[PracticeId] = p.[PracticeId] AND pc.[RemovedUtc] IS NULL
    WHERE p.[OwnerUserId] = @UserId AND pc.[TenantId] = @TenantId;
    IF @PracticeClientId IS NULL
        THROW 50096, N'PRACTICE_REQUIRED', 1;

    DECLARE @Closed BIT = 0;
    IF EXISTS (SELECT 1 FROM [auth].[AppUser] WHERE [TenantId] = @TenantId AND [Role] = 'owner' AND [DeletedUtc] IS NULL)
    BEGIN
        UPDATE [auth].[PracticeClient] SET [RemovedUtc] = @Now WHERE [PracticeClientId] = @PracticeClientId;
        UPDATE [auth].[AppUser] SET [CurrentClientTenantId] = NULL WHERE [UserId] = @UserId AND [CurrentClientTenantId] = @TenantId;
    END
    ELSE
    BEGIN
        IF LTRIM(RTRIM(@ClientName)) <> LTRIM(RTRIM(ISNULL(@ConfirmName, N'')))
            THROW 50091, N'NAME_MISMATCH', 1;
        EXEC [tenant].[Tenant_Archive] @TenantId = @TenantId, @Now = @Now, @KeepDays = @KeepDays;
        SET @Closed = 1;
    END;
    COMMIT TRANSACTION;
    SELECT @Closed AS [Closed];
END;
