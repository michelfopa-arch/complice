-- Roadmap #87, slice E: the draft of a policy's form, if any.
CREATE PROCEDURE [tenant].[PolicyDraft_Get]
    @TenantId     INT,
    @TemplateCode VARCHAR(60)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT [ValuesJson], [AdoptedOn], [UpdatedUtc]
    FROM [tenant].[PolicyDraft]
    WHERE [TenantId] = @TenantId AND [TemplateCode] = @TemplateCode;
END;
