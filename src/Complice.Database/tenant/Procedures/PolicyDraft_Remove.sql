-- Roadmap #87, slice E: "Start over": the draft of a policy's form goes.
CREATE PROCEDURE [tenant].[PolicyDraft_Remove]
    @TenantId     INT,
    @TemplateCode VARCHAR(60)
AS
BEGIN
    SET NOCOUNT ON;
    DELETE FROM [tenant].[PolicyDraft] WHERE [TenantId] = @TenantId AND [TemplateCode] = @TemplateCode;
END;
