-- Records that the signed-in person accepted the purchase terms before a Stripe Checkout starts. Give @TenantId for
-- a business's purchase (on a connection for that tenant), or @PracticeId for the accountant plan (a connection with
-- no tenant). The person must belong to the business (its own user, or an accountant who has it open) or own the
-- practice. Returns the new row's id.
-- Errors: 50121 NOT_ALLOWED (person not of that business or practice, or neither or both given).
CREATE PROCEDURE [billing].[PurchaseAcceptance_Record]
    @TenantId     INT = NULL,
    @PracticeId   INT = NULL,
    @UserId       INT,
    @Kind         VARCHAR(30),
    @Item         VARCHAR(100) = NULL,
    @TermsVersion VARCHAR(20),
    @Culture      CHAR(2)
AS
BEGIN
    SET NOCOUNT ON;

    IF (@TenantId IS NULL AND @PracticeId IS NULL) OR (@TenantId IS NOT NULL AND @PracticeId IS NOT NULL)
        THROW 50121, N'NOT_ALLOWED', 1;
    IF @TenantId IS NOT NULL AND NOT EXISTS (
        SELECT 1 FROM [auth].[AppUser] WHERE [UserId] = @UserId AND (@TenantId IN ([TenantId], [CurrentClientTenantId])))
        THROW 50121, N'NOT_ALLOWED', 1;
    IF @PracticeId IS NOT NULL AND NOT EXISTS (
        SELECT 1 FROM [auth].[Practice] WHERE [PracticeId] = @PracticeId AND [OwnerUserId] = @UserId)
        THROW 50121, N'NOT_ALLOWED', 1;

    INSERT INTO [billing].[PurchaseAcceptance] ([TenantId], [PracticeId], [UserId], [Kind], [Item], [TermsVersion], [Culture])
    VALUES (@TenantId, @PracticeId, @UserId, @Kind, @Item, @TermsVersion, @Culture);

    SELECT CAST(SCOPE_IDENTITY() AS INT);
END;
