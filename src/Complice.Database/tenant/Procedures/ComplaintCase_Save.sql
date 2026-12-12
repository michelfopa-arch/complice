-- The owner opens a complaint case (@ComplaintCaseId NULL) or updates its dates (roadmap #25). A paid feature.
-- Dates follow each other: received, investigation started, investigation ended, results sent in writing; none in the future.
-- Returns the ComplaintCaseId.
-- Errors: 50080 OWNER_REQUIRED, 50060 PLAN_REQUIRED, 50101 CASE_DATES_INVALID, 50102 REFERENCE_REQUIRED, 50103 CASE_NOT_FOUND.
CREATE PROCEDURE [tenant].[ComplaintCase_Save]
    @TenantId               INT,
    @ActorUserId            INT,
    @ComplaintCaseId        INT          = NULL,
    @Reference              NVARCHAR(40),
    @ReceivedOn             DATE,
    @InvestigatorKind       VARCHAR(10)  = NULL,
    @InvestigationStartedOn DATE         = NULL,
    @InvestigationEndedOn   DATE         = NULL,
    @ResultsSentOn          DATE         = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM [auth].[fn_SignedInUser](@ActorUserId) WHERE [TenantId] = @TenantId AND [Role] = 'owner')
        THROW 50080, N'OWNER_REQUIRED', 1;
    IF EXISTS (SELECT 1 FROM [billing].[fn_Access](@TenantId, SYSUTCDATETIME()) WHERE [Access] = 'free')
        THROW 50060, N'PLAN_REQUIRED', 1;

    SET @Reference = NULLIF(LTRIM(RTRIM(@Reference)), N'');
    IF @Reference IS NULL
        THROW 50102, N'REFERENCE_REQUIRED', 1;
    IF @InvestigatorKind NOT IN ('internal', 'external') SET @InvestigatorKind = NULL;

    DECLARE @Today DATE = [rules].[fn_Today]();
    IF @ReceivedOn IS NULL OR @ReceivedOn > @Today OR @ReceivedOn < '2000-01-01'
       OR @InvestigationStartedOn > @Today OR @InvestigationEndedOn > @Today OR @ResultsSentOn > @Today
       OR @InvestigationStartedOn < @ReceivedOn
       OR (@InvestigationEndedOn IS NOT NULL AND (@InvestigationStartedOn IS NULL OR @InvestigationEndedOn < @InvestigationStartedOn))
       OR (@ResultsSentOn IS NOT NULL AND (@InvestigationEndedOn IS NULL OR @ResultsSentOn < @InvestigationEndedOn))
        THROW 50101, N'CASE_DATES_INVALID', 1;

    IF @ComplaintCaseId IS NULL
    BEGIN
        INSERT INTO [tenant].[ComplaintCase] ([TenantId], [Reference], [ReceivedOn], [InvestigatorKind],
            [InvestigationStartedOn], [InvestigationEndedOn], [ResultsSentOn], [CreatedByUserId])
        VALUES (@TenantId, @Reference, @ReceivedOn, @InvestigatorKind, @InvestigationStartedOn, @InvestigationEndedOn, @ResultsSentOn, @ActorUserId);
        SET @ComplaintCaseId = SCOPE_IDENTITY();
    END
    ELSE
    BEGIN
        UPDATE [tenant].[ComplaintCase]
        SET [Reference] = @Reference, [ReceivedOn] = @ReceivedOn, [InvestigatorKind] = @InvestigatorKind,
            [InvestigationStartedOn] = @InvestigationStartedOn, [InvestigationEndedOn] = @InvestigationEndedOn,
            [ResultsSentOn] = @ResultsSentOn, [UpdatedUtc] = SYSUTCDATETIME()
        WHERE [ComplaintCaseId] = @ComplaintCaseId AND [TenantId] = @TenantId;
        IF @@ROWCOUNT = 0
            THROW 50103, N'CASE_NOT_FOUND', 1;
    END;
    SELECT @ComplaintCaseId AS [ComplaintCaseId];
END;
