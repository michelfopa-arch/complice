-- The owner records a confidentiality incident (@PrivacyIncidentId NULL) or updates it (roadmap #32). Free on every
-- plan: the register is required by law. Dates: occurred on or before discovered; notifications on or after discovered;
-- none in the future. Returns the PrivacyIncidentId.
-- Errors: 50080 OWNER_REQUIRED, 50102 REFERENCE_REQUIRED, 50104 INCIDENT_DATES_INVALID, 50105 INCIDENT_NOT_FOUND,
-- 50106 INCIDENT_DETAILS_REQUIRED (circumstances or kinds of information missing).
CREATE PROCEDURE [tenant].[PrivacyIncident_Save]
    @TenantId          INT,
    @ActorUserId       INT,
    @PrivacyIncidentId INT            = NULL,
    @Reference         NVARCHAR(40),
    @OccurredOn        DATE           = NULL,
    @DiscoveredOn      DATE,
    @Circumstances     NVARCHAR(1000),
    @InformationKinds  NVARCHAR(500),
    @PeopleCount       INT            = NULL,
    @SeriousRisk       BIT            = NULL,
    @CaiNotifiedOn     DATE           = NULL,
    @PeopleNotifiedOn  DATE           = NULL,
    @Measures          NVARCHAR(1000) = NULL,
    @RiskReasons       NVARCHAR(1000) = NULL,
    @PublicNotice      NVARCHAR(500)  = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM [auth].[fn_SignedInUser](@ActorUserId) WHERE [TenantId] = @TenantId AND [Role] = 'owner')
        THROW 50080, N'OWNER_REQUIRED', 1;

    SET @Reference = NULLIF(LTRIM(RTRIM(@Reference)), N'');
    IF @Reference IS NULL
        THROW 50102, N'REFERENCE_REQUIRED', 1;
    SET @Circumstances = NULLIF(LTRIM(RTRIM(@Circumstances)), N'');
    SET @InformationKinds = NULLIF(LTRIM(RTRIM(@InformationKinds)), N'');
    SET @Measures = NULLIF(LTRIM(RTRIM(@Measures)), N'');
    SET @RiskReasons = NULLIF(LTRIM(RTRIM(@RiskReasons)), N'');
    SET @PublicNotice = NULLIF(LTRIM(RTRIM(@PublicNotice)), N'');
    IF @Circumstances IS NULL OR @InformationKinds IS NULL
        THROW 50106, N'INCIDENT_DETAILS_REQUIRED', 1;
    IF @PeopleCount < 0 SET @PeopleCount = NULL;

    DECLARE @Today DATE = [rules].[fn_Today]();
    IF @DiscoveredOn IS NULL OR @DiscoveredOn > @Today OR @DiscoveredOn < '2000-01-01'
       OR @OccurredOn > @DiscoveredOn OR @OccurredOn < '2000-01-01'
       OR @CaiNotifiedOn < @DiscoveredOn OR @CaiNotifiedOn > @Today
       OR @PeopleNotifiedOn < @DiscoveredOn OR @PeopleNotifiedOn > @Today
        THROW 50104, N'INCIDENT_DATES_INVALID', 1;

    IF @PrivacyIncidentId IS NULL
    BEGIN
        INSERT INTO [tenant].[PrivacyIncident] ([TenantId], [Reference], [OccurredOn], [DiscoveredOn], [Circumstances], [InformationKinds],
            [PeopleCount], [SeriousRisk], [CaiNotifiedOn], [PeopleNotifiedOn], [Measures], [RiskReasons], [PublicNotice], [CreatedByUserId])
        VALUES (@TenantId, @Reference, @OccurredOn, @DiscoveredOn, @Circumstances, @InformationKinds,
            @PeopleCount, @SeriousRisk, @CaiNotifiedOn, @PeopleNotifiedOn, @Measures, @RiskReasons, @PublicNotice, @ActorUserId);
        SET @PrivacyIncidentId = SCOPE_IDENTITY();
    END
    ELSE
    BEGIN
        UPDATE [tenant].[PrivacyIncident]
        SET [Reference] = @Reference, [OccurredOn] = @OccurredOn, [DiscoveredOn] = @DiscoveredOn, [Circumstances] = @Circumstances,
            [InformationKinds] = @InformationKinds, [PeopleCount] = @PeopleCount, [SeriousRisk] = @SeriousRisk,
            [CaiNotifiedOn] = @CaiNotifiedOn, [PeopleNotifiedOn] = @PeopleNotifiedOn, [Measures] = @Measures,
            [RiskReasons] = @RiskReasons, [PublicNotice] = @PublicNotice, [UpdatedUtc] = SYSUTCDATETIME()
        WHERE [PrivacyIncidentId] = @PrivacyIncidentId AND [TenantId] = @TenantId;
        IF @@ROWCOUNT = 0
            THROW 50105, N'INCIDENT_NOT_FOUND', 1;
    END;
    SELECT @PrivacyIncidentId AS [PrivacyIncidentId];
END;
