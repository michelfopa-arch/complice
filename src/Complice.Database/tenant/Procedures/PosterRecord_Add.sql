-- Records that a poster is up (@IsPosted = 1, with the date and optionally where and a photo) or was taken
-- down (@IsPosted = 0). Returns the new PosterRecordId.
-- Errors: 50031 POSTED_DATE_INVALID, 50072 POSTER_INVALID (unknown poster), 50060 PLAN_REQUIRED (a paid feature).
CREATE PROCEDURE [tenant].[PosterRecord_Add]
    @TenantId    INT,
    @ActorUserId INT,
    @PosterCode  VARCHAR(40),
    @IsPosted    BIT,
    @PostedOn    DATE          = NULL,
    @Location    NVARCHAR(200) = NULL,
    @FileKey     NVARCHAR(400) = NULL,
    @FileName    NVARCHAR(200) = NULL,
    @ContentType VARCHAR(100)  = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF @IsPosted = 1 AND (@PostedOn IS NULL OR @PostedOn > [rules].[fn_Today]() OR @PostedOn < '1980-01-01')
        THROW 50031, N'POSTED_DATE_INVALID', 1;

    IF NOT EXISTS (SELECT 1 FROM [tenant].[Tenant] t
                   JOIN [rules].[Poster] p ON p.[JurisdictionCode] = t.[JurisdictionCode] AND p.[PosterCode] = @PosterCode
                   WHERE t.[TenantId] = @TenantId AND t.[IsArchived] = 0)
        THROW 50072, N'POSTER_INVALID', 1;

    IF EXISTS (SELECT 1 FROM [billing].[fn_Access](@TenantId, SYSUTCDATETIME()) WHERE [Access] = 'free')
        THROW 50060, N'PLAN_REQUIRED', 1;

    IF @IsPosted = 0
        SELECT @PostedOn = NULL, @Location = NULL, @FileKey = NULL;

    INSERT INTO [tenant].[PosterRecord] ([TenantId], [PosterCode], [IsPosted], [PostedOn], [Location], [FileKey], [FileName], [ContentType], [RecordedByUserId])
    VALUES (@TenantId, @PosterCode, @IsPosted, @PostedOn, NULLIF(LTRIM(RTRIM(@Location)), N''),
            @FileKey, CASE WHEN @FileKey IS NULL THEN NULL ELSE @FileName END, CASE WHEN @FileKey IS NULL THEN NULL ELSE @ContentType END,
            @ActorUserId);

    SELECT CAST(SCOPE_IDENTITY() AS INT) AS [PosterRecordId];
END;
