-- Extends a business's free trial by @Days (roadmap #56), from the admin page on the operator connection (AD-23).
-- The new end counts from the current end, or from now when the trial is already over (the business is back on its
-- trial at once). Records who did it in ops.TrialExtension, the admin page's activity, and lets the "trial ending"
-- email go again before the new end. Returns the new TrialEndsUtc.
-- Errors: 50110 BAD_DAYS (1 to 90), 50111 BUSINESS_NOT_FOUND (also a closed or a test business), 50112 ALREADY_PAID.
CREATE PROCEDURE [ops].[Admin_ExtendTrial]
    @TenantId      INT,
    @Days          INT,
    @OperatorEmail NVARCHAR(254)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @Days IS NULL OR @Days NOT BETWEEN 1 AND 90
        THROW 50110, N'BAD_DAYS', 1;

    DECLARE @Now DATETIME2(0) = SYSUTCDATETIME();

    BEGIN TRANSACTION;

    DECLARE @Access VARCHAR(10), @EndsUtc DATETIME2(0);
    SELECT @Access = a.[Access], @EndsUtc = a.[TrialEndsUtc]
    FROM [tenant].[Tenant] t WITH (UPDLOCK, HOLDLOCK)
    CROSS APPLY [billing].[fn_Access](t.[TenantId], @Now) a
    WHERE t.[TenantId] = @TenantId AND t.[IsTest] = 0
      AND NOT EXISTS (SELECT 1 FROM [ops].[TenantClosure] c WHERE c.[TenantId] = t.[TenantId]);

    IF @Access IS NULL
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 50111, N'BUSINESS_NOT_FOUND', 1;
    END;
    IF @Access = 'paid'
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 50112, N'ALREADY_PAID', 1;
    END;

    DECLARE @NewEndsUtc DATETIME2(0) = DATEADD(DAY, @Days, CASE WHEN @EndsUtc > @Now THEN @EndsUtc ELSE @Now END);

    INSERT INTO [ops].[TrialExtension] ([TenantId], [Days], [PreviousEndsUtc], [TrialEndsUtc], [OperatorEmail])
    VALUES (@TenantId, @Days, @EndsUtc, @NewEndsUtc, @OperatorEmail);

    DELETE FROM [ops].[TrialEmail] WHERE [TenantId] = @TenantId AND [EmailCode] = 'ending';

    COMMIT TRANSACTION;

    SELECT @NewEndsUtc AS [TrialEndsUtc];
END;
