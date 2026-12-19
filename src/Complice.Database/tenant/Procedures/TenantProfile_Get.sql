-- The business and its setup answers.
-- Result 1: the business (no row if it is not this session's tenant). Result 2: its answers.
CREATE PROCEDURE [tenant].[TenantProfile_Get]
    @TenantId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT t.[TenantId], t.[JurisdictionCode], j.[NameEn] AS [JurisdictionNameEn], j.[NameFr] AS [JurisdictionNameFr],
           t.[LegalName], t.[PreferredCulture], t.[RemindersEnabled], t.[PublicId], t.[LogoFileKey], t.[LogoContentType], t.[CreatedUtc],
           t.[StaffRemindersEnabled], t.[IsTest]
    FROM [tenant].[Tenant] t
    JOIN [rules].[Jurisdiction] j ON j.[JurisdictionCode] = t.[JurisdictionCode]
    WHERE t.[TenantId] = @TenantId AND t.[IsArchived] = 0;

    SELECT a.[QuestionCode], a.[OptionCode]
    FROM [tenant].[TenantProfileAnswer] a
    WHERE a.[TenantId] = @TenantId;
END;
