-- The business's purchase acceptances, newest first, with the email of the person who accepted.
CREATE PROCEDURE [billing].[PurchaseAcceptance_List]
    @TenantId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT a.[PurchaseAcceptanceId], a.[UserId], u.[Email], a.[Kind], a.[Item], a.[TermsVersion], a.[Culture], a.[AcceptedUtc]
    FROM [billing].[PurchaseAcceptance] a
    JOIN [auth].[AppUser] u ON u.[UserId] = a.[UserId]
    WHERE a.[TenantId] = @TenantId
    ORDER BY a.[AcceptedUtc] DESC, a.[PurchaseAcceptanceId] DESC;
END;
