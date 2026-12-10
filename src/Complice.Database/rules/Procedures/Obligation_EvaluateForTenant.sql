-- Obligations that apply to a business today, from its saved setup answers.
-- Result 1: obligations. Result 2: their sources. Reads tenant rows, so Row-Level Security applies.
CREATE PROCEDURE [rules].[Obligation_EvaluateForTenant]
    @TenantId INT,
    @AsOf     DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @JurisdictionCode CHAR(2) =
        (SELECT [JurisdictionCode] FROM [tenant].[Tenant] WHERE [TenantId] = @TenantId AND [IsArchived] = 0);
    IF @JurisdictionCode IS NULL
        THROW 50024, N'TENANT_NOT_FOUND', 1;

    DECLARE @AnswersJson NVARCHAR(MAX) =
        (SELECT [QuestionCode] AS [q], [OptionCode] AS [o]
         FROM [tenant].[TenantProfileAnswer]
         WHERE [TenantId] = @TenantId
         FOR JSON PATH);

    EXEC [rules].[Obligation_EvaluateForAnswers] @JurisdictionCode, @AnswersJson, @AsOf;
END;
