-- Sets the business's logo (roadmap #33), or removes it (@FileKey NULL). Anyone who opens the business may do it,
-- like the business's other settings. The app has already saved the new file and checked it is a PNG or JPEG.
-- Returns the previous file's key (OldFileKey, NULL if none) so the app can delete it.
-- Errors: 50024 TENANT_NOT_FOUND (not a business the user opens, or closed).
CREATE PROCEDURE [tenant].[TenantLogo_Save]
    @TenantId    INT,
    @ActorUserId INT,
    @FileKey     NVARCHAR(200) = NULL,
    @ContentType VARCHAR(20)   = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF NOT EXISTS (SELECT 1 FROM [auth].[fn_SignedInUser](@ActorUserId) WHERE [TenantId] = @TenantId)
        THROW 50024, N'TENANT_NOT_FOUND', 1;
    DECLARE @Old TABLE ([OldFileKey] NVARCHAR(200));
    UPDATE [tenant].[Tenant]
    SET [LogoFileKey] = @FileKey, [LogoContentType] = CASE WHEN @FileKey IS NULL THEN NULL ELSE @ContentType END
    OUTPUT deleted.[LogoFileKey] INTO @Old
    WHERE [TenantId] = @TenantId AND [IsArchived] = 0;
    IF @@ROWCOUNT = 0
        THROW 50024, N'TENANT_NOT_FOUND', 1;
    SELECT [OldFileKey] FROM @Old;
END;
