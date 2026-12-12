-- Shared by tenant.Tenant_Create (the accountant sets a client up) and Invitation_Accept (a business invites its
-- accountant): links the business to the practice. Call inside the caller's transaction.
-- A practice has at most @MaxClients active clients (decided 2026-12-12: a hard limit of 25), a business one accountant.
-- Errors: 50094 CLIENT_LIMIT, 50095 HAS_ACCOUNTANT.
CREATE PROCEDURE [auth].[PracticeClient_Add]
    @PracticeId INT,
    @TenantId   INT,
    @ClientName NVARCHAR(200),
    @AddedHow   VARCHAR(10),
    @MaxClients INT = 25
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    -- One addition at a time per practice, so two at once cannot both take the last place.
    DECLARE @Resource NVARCHAR(255) = CONCAT(N'practice:', @PracticeId);
    EXEC sp_getapplock @Resource = @Resource, @LockMode = 'Exclusive', @LockOwner = 'Transaction';
    IF EXISTS (SELECT 1 FROM [auth].[PracticeClient] WITH (UPDLOCK, HOLDLOCK) WHERE [TenantId] = @TenantId AND [RemovedUtc] IS NULL)
        THROW 50095, N'HAS_ACCOUNTANT', 1;
    IF (SELECT COUNT(*) FROM [auth].[PracticeClient] WHERE [PracticeId] = @PracticeId AND [RemovedUtc] IS NULL) >= @MaxClients
        THROW 50094, N'CLIENT_LIMIT', 1;
    INSERT INTO [auth].[PracticeClient] ([PracticeId], [TenantId], [ClientName], [AddedHow])
    VALUES (@PracticeId, @TenantId, @ClientName, @AddedHow);
END;
