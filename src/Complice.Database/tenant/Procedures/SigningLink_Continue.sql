-- "Continue with the rest" (roadmap #87): after signing through a one-policy link made before #87, the signing page
-- makes a per-person link for the same person, so they can sign everything else they have to sign. Holding that
-- link already proves who they are for this business, as it always did. Runs on a connection for the token's
-- business. The old link must be a one-policy link of this business that has not reached its expiry date (it may be
-- used: it was just used to sign), for an active employee with something pending.
-- The new link has Channel 'continue' and the old link's author; it works for @ValidDays.
-- Returns Created: 1 when the new link was made, 0 otherwise.
CREATE PROCEDURE [tenant].[SigningLink_Continue]
    @TenantId     INT,
    @OldTokenHash BINARY(32),
    @NewTokenHash BINARY(32),
    @ValidDays    INT = 30
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Now DATETIME2(0) = SYSUTCDATETIME();
    DECLARE @EmployeeId INT, @CreatedByUserId INT;

    SELECT @EmployeeId = s.[EmployeeId], @CreatedByUserId = s.[CreatedByUserId]
    FROM [auth].[SigningToken] s
    JOIN [tenant].[Employee] e ON e.[TenantId] = @TenantId AND e.[EmployeeId] = s.[EmployeeId] AND e.[IsArchived] = 0
    WHERE s.[TokenHash] = @OldTokenHash AND s.[TenantId] = @TenantId
      AND s.[AdoptedPolicyId] IS NOT NULL AND s.[ExpiresUtc] > @Now;

    IF @EmployeeId IS NULL
       OR NOT EXISTS (SELECT 1 FROM [tenant].[fn_PendingSignatures](@TenantId) WHERE [EmployeeId] = @EmployeeId)
    BEGIN
        SELECT 0 AS [Created];
        RETURN;
    END;

    SET XACT_ABORT ON;
    BEGIN TRANSACTION;

    INSERT INTO [auth].[SigningToken] ([TokenHash], [TenantId], [EmployeeId], [AdoptedPolicyId], [ExpiresUtc], [CreatedByUserId], [IsShownLink], [Channel])
    VALUES (@NewTokenHash, @TenantId, @EmployeeId, NULL, DATEADD(DAY, @ValidDays, @Now), @CreatedByUserId, 1, 'continue');

    -- Roadmap #93: the journal entry, by the employee holding the old link.
    EXEC [tenant].[Activity_Record] @TenantId = @TenantId, @Action = 'link.shown', @ActorEmployeeId = @EmployeeId,
        @SubjectKind = 'employee', @SubjectId = @EmployeeId, @EmployeeId = @EmployeeId, @Detail = N'continue';

    COMMIT TRANSACTION;

    SELECT 1 AS [Created];
END;
