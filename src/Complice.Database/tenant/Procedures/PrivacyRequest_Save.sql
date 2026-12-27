-- The owner records a request about personal information (@PrivacyRequestId NULL) or corrects it (roadmap #92). The answer
-- is recorded apart (tenant.PrivacyRequest_Answer). Québec businesses only; free on every plan, like the incident register.
-- Received: not in the future, nor after the answer already recorded. Returns the PrivacyRequestId.
-- Errors: 50080 OWNER_REQUIRED, 50102 REFERENCE_REQUIRED, 50220 REQUEST_DATES_INVALID, 50221 REQUEST_KIND_REQUIRED (who asks
-- or what for is missing), 50223 REQUEST_NOT_FOUND, 50224 QUEBEC_ONLY.
CREATE PROCEDURE [tenant].[PrivacyRequest_Save]
    @TenantId         INT,
    @ActorUserId      INT,
    @PrivacyRequestId INT          = NULL,
    @Reference        NVARCHAR(40),
    @RequesterKind    VARCHAR(20),
    @RequestKind      VARCHAR(10),
    @ReceivedOn       DATE
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM [auth].[fn_SignedInUser](@ActorUserId) WHERE [TenantId] = @TenantId AND [Role] = 'owner')
        THROW 50080, N'OWNER_REQUIRED', 1;
    IF NOT EXISTS (SELECT 1 FROM [tenant].[Tenant] WHERE [TenantId] = @TenantId AND [JurisdictionCode] = 'QC')
        THROW 50224, N'QUEBEC_ONLY', 1;

    SET @Reference = NULLIF(LTRIM(RTRIM(@Reference)), N'');
    IF @Reference IS NULL
        THROW 50102, N'REFERENCE_REQUIRED', 1;
    IF @RequesterKind IS NULL OR @RequesterKind NOT IN ('staff', 'former_staff', 'applicant', 'customer', 'other')
       OR @RequestKind IS NULL OR @RequestKind NOT IN ('see', 'copy', 'correct')
        THROW 50221, N'REQUEST_KIND_REQUIRED', 1;
    IF @ReceivedOn IS NULL OR @ReceivedOn > [rules].[fn_Today]() OR @ReceivedOn < '2000-01-01'
       OR EXISTS (SELECT 1 FROM [tenant].[PrivacyRequest]
                  WHERE [PrivacyRequestId] = @PrivacyRequestId AND [TenantId] = @TenantId AND [AnsweredOn] < @ReceivedOn)
        THROW 50220, N'REQUEST_DATES_INVALID', 1;

    IF @PrivacyRequestId IS NULL
    BEGIN
        INSERT INTO [tenant].[PrivacyRequest] ([TenantId], [Reference], [RequesterKind], [RequestKind], [ReceivedOn], [CreatedByUserId])
        VALUES (@TenantId, @Reference, @RequesterKind, @RequestKind, @ReceivedOn, @ActorUserId);
        SET @PrivacyRequestId = SCOPE_IDENTITY();
    END
    ELSE
    BEGIN
        UPDATE [tenant].[PrivacyRequest]
        SET [Reference] = @Reference, [RequesterKind] = @RequesterKind, [RequestKind] = @RequestKind, [ReceivedOn] = @ReceivedOn,
            [UpdatedUtc] = SYSUTCDATETIME()
        WHERE [PrivacyRequestId] = @PrivacyRequestId AND [TenantId] = @TenantId;
        IF @@ROWCOUNT = 0
            THROW 50223, N'REQUEST_NOT_FOUND', 1;
    END;
    SELECT @PrivacyRequestId AS [PrivacyRequestId];
END;
