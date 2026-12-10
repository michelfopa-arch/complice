-- Records that an obligation is done (on @CompletedOn) or not done. Always inserts (AD-7).
-- The obligation must apply to the business today.
-- Errors: 50030 OBLIGATION_NOT_APPLICABLE, 50031 COMPLETED_DATE_INVALID.
CREATE PROCEDURE [tenant].[ObligationEvidence_Record]
    @TenantId     INT,
    @ActorUserId  INT,
    @ObligationId INT,
    @IsDone       BIT,
    @CompletedOn  DATE          = NULL,
    @Note         NVARCHAR(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today DATE = [rules].[fn_Today]();

    IF @IsDone = 1 AND (@CompletedOn IS NULL OR @CompletedOn > @Today OR @CompletedOn < '2000-01-01')
        THROW 50031, N'COMPLETED_DATE_INVALID', 1;
    IF @IsDone = 0 SET @CompletedOn = NULL;

    DECLARE @JurisdictionCode CHAR(2) =
        (SELECT [JurisdictionCode] FROM [tenant].[Tenant] WHERE [TenantId] = @TenantId AND [IsArchived] = 0);
    DECLARE @AnswersJson NVARCHAR(MAX) =
        (SELECT [QuestionCode] AS [q], [OptionCode] AS [o]
         FROM [tenant].[TenantProfileAnswer]
         WHERE [TenantId] = @TenantId
         FOR JSON PATH);

    IF @JurisdictionCode IS NULL OR NOT EXISTS
        (SELECT 1 FROM [rules].[fn_ObligationsForAnswers](@JurisdictionCode, @Today, @AnswersJson) WHERE [ObligationId] = @ObligationId)
        THROW 50030, N'OBLIGATION_NOT_APPLICABLE', 1;

    INSERT INTO [tenant].[ObligationEvidence] ([TenantId], [ObligationId], [IsDone], [CompletedOn], [Note], [RecordedByUserId])
    VALUES (@TenantId, @ObligationId, @IsDone, @CompletedOn, NULLIF(LTRIM(RTRIM(@Note)), N''), @ActorUserId);
END;
