-- Saves a job posting written with the Ontario job posting builder (@JobPostingId NULL) or updates one (roadmap #121).
-- Free on every plan. Ontario businesses only: the rules it lists are Ontario's. Returns the JobPostingId.
-- Errors: 50210 JOB_POSTING_MEMBER_REQUIRED (not a person of this business), 50211 JOB_POSTING_ONTARIO_ONLY,
-- 50212 JOB_POSTING_TITLE_REQUIRED (title or duties empty), 50213 JOB_POSTING_PAY_INVALID, 50214 JOB_POSTING_NOT_FOUND.
CREATE PROCEDURE [tenant].[JobPosting_Save]
    @TenantId        INT,
    @ActorUserId     INT,
    @JobPostingId    INT            = NULL,
    @Title           NVARCHAR(150),
    @Duties          NVARCHAR(4000),
    @Qualifications  NVARCHAR(2000) = NULL,
    @PayMin          DECIMAL(12, 2) = NULL,
    @PayMax          DECIMAL(12, 2) = NULL,
    @PayPeriod       VARCHAR(5)     = 'hour',
    @HoursPerWeek    DECIMAL(5, 2)  = NULL,
    @ExistingVacancy BIT            = NULL,
    @UsesAi          BIT            = NULL,
    @EmployeeCount   INT            = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM [auth].[fn_SignedInUser](@ActorUserId) WHERE [TenantId] = @TenantId)
        THROW 50210, N'JOB_POSTING_MEMBER_REQUIRED', 1;
    IF NOT EXISTS (SELECT 1 FROM [tenant].[Tenant] WHERE [TenantId] = @TenantId AND [JurisdictionCode] = 'ON' AND [IsArchived] = 0)
        THROW 50211, N'JOB_POSTING_ONTARIO_ONLY', 1;

    SET @Title = NULLIF(LTRIM(RTRIM(@Title)), N'');
    SET @Duties = NULLIF(LTRIM(RTRIM(@Duties)), N'');
    SET @Qualifications = NULLIF(LTRIM(RTRIM(@Qualifications)), N'');
    IF @Title IS NULL OR @Duties IS NULL
        THROW 50212, N'JOB_POSTING_TITLE_REQUIRED', 1;
    IF @PayPeriod IS NULL OR @PayPeriod NOT IN ('hour', 'month', 'year')
       OR @PayMin <= 0 OR @PayMax <= 0 OR @PayMax < @PayMin
       OR @HoursPerWeek <= 0 OR @HoursPerWeek > 80 OR @EmployeeCount < 0
        THROW 50213, N'JOB_POSTING_PAY_INVALID', 1;
    IF @PayPeriod <> 'hour' SET @HoursPerWeek = NULL;

    IF @JobPostingId IS NULL
    BEGIN
        INSERT INTO [tenant].[JobPosting] ([TenantId], [Title], [Duties], [Qualifications], [PayMin], [PayMax], [PayPeriod],
            [HoursPerWeek], [ExistingVacancy], [UsesAi], [EmployeeCount], [CreatedByUserId])
        VALUES (@TenantId, @Title, @Duties, @Qualifications, @PayMin, @PayMax, @PayPeriod,
            @HoursPerWeek, @ExistingVacancy, @UsesAi, @EmployeeCount, @ActorUserId);
        SET @JobPostingId = SCOPE_IDENTITY();
    END
    ELSE
    BEGIN
        UPDATE [tenant].[JobPosting]
        SET [Title] = @Title, [Duties] = @Duties, [Qualifications] = @Qualifications, [PayMin] = @PayMin, [PayMax] = @PayMax,
            [PayPeriod] = @PayPeriod, [HoursPerWeek] = @HoursPerWeek, [ExistingVacancy] = @ExistingVacancy, [UsesAi] = @UsesAi,
            [EmployeeCount] = @EmployeeCount, [UpdatedUtc] = SYSUTCDATETIME()
        WHERE [JobPostingId] = @JobPostingId AND [TenantId] = @TenantId;
        IF @@ROWCOUNT = 0
            THROW 50214, N'JOB_POSTING_NOT_FOUND', 1;
    END;
    SELECT @JobPostingId AS [JobPostingId];
END;
