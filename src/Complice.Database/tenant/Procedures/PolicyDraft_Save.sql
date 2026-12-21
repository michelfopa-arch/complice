-- Roadmap #87, slice E: saves the answers of a policy's form not adopted yet (one draft per business and template).
-- Ignored for a template code the business's province does not have.
CREATE PROCEDURE [tenant].[PolicyDraft_Save]
    @TenantId     INT,
    @UserId       INT,
    @TemplateCode VARCHAR(60),
    @ValuesJson   NVARCHAR(MAX),
    @AdoptedOn    DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ValuesJson IS NULL OR ISJSON(@ValuesJson) = 0 OR LEN(@ValuesJson) > 32000 RETURN;
    IF NOT EXISTS (SELECT 1 FROM [tenant].[Tenant] tn
                   JOIN [rules].[Template] t ON t.[JurisdictionCode] = tn.[JurisdictionCode] AND t.[TemplateCode] = @TemplateCode
                   WHERE tn.[TenantId] = @TenantId)
        RETURN;

    BEGIN TRANSACTION;
    UPDATE [tenant].[PolicyDraft] WITH (UPDLOCK, SERIALIZABLE)
    SET [ValuesJson] = @ValuesJson, [AdoptedOn] = @AdoptedOn, [UpdatedUtc] = SYSUTCDATETIME(), [UpdatedByUserId] = @UserId
    WHERE [TenantId] = @TenantId AND [TemplateCode] = @TemplateCode;
    IF @@ROWCOUNT = 0
        INSERT INTO [tenant].[PolicyDraft] ([TenantId], [TemplateCode], [ValuesJson], [AdoptedOn], [UpdatedByUserId])
        VALUES (@TenantId, @TemplateCode, @ValuesJson, @AdoptedOn, @UserId);
    COMMIT TRANSACTION;
END;
