-- The owner records the answer to a request about personal information, with a note (roadmap #92). The date and the answer
-- go together; both NULL keeps the request open, or opens it again when they were entered by mistake. The note can be
-- kept before the answer. Returns the PrivacyRequestId.
-- Errors: 50080 OWNER_REQUIRED, 50220 REQUEST_DATES_INVALID (answered before it was received, or in the future),
-- 50222 REQUEST_ANSWER_INCOMPLETE (only one of the two), 50223 REQUEST_NOT_FOUND.
CREATE PROCEDURE [tenant].[PrivacyRequest_Answer]
    @TenantId         INT,
    @ActorUserId      INT,
    @PrivacyRequestId INT,
    @AnsweredOn       DATE           = NULL,
    @Answer           VARCHAR(10)    = NULL,
    @Notes            NVARCHAR(1000) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM [auth].[fn_SignedInUser](@ActorUserId) WHERE [TenantId] = @TenantId AND [Role] = 'owner')
        THROW 50080, N'OWNER_REQUIRED', 1;

    DECLARE @ReceivedOn DATE = (SELECT [ReceivedOn] FROM [tenant].[PrivacyRequest] WHERE [PrivacyRequestId] = @PrivacyRequestId AND [TenantId] = @TenantId);
    IF @ReceivedOn IS NULL
        THROW 50223, N'REQUEST_NOT_FOUND', 1;
    IF @Answer NOT IN ('granted', 'partly', 'refused') SET @Answer = NULL;
    IF (@AnsweredOn IS NULL AND @Answer IS NOT NULL) OR (@AnsweredOn IS NOT NULL AND @Answer IS NULL)
        THROW 50222, N'REQUEST_ANSWER_INCOMPLETE', 1;
    IF @AnsweredOn < @ReceivedOn OR @AnsweredOn > [rules].[fn_Today]()
        THROW 50220, N'REQUEST_DATES_INVALID', 1;

    UPDATE [tenant].[PrivacyRequest]
    SET [AnsweredOn] = @AnsweredOn, [Answer] = @Answer, [Notes] = NULLIF(LTRIM(RTRIM(@Notes)), N''), [UpdatedUtc] = SYSUTCDATETIME()
    WHERE [PrivacyRequestId] = @PrivacyRequestId AND [TenantId] = @TenantId;
    SELECT @PrivacyRequestId AS [PrivacyRequestId];
END;
