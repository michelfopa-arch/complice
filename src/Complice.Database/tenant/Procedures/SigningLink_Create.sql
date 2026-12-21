-- Creates one employee's per-person signing link without emailing it (QA-002, roadmap #87): the owner copies it
-- into a text message or shows it as a QR code. The link covers every policy the person has to sign when it is
-- opened (Channel 'shown'). Only the hash is stored; it works for @ValidDays, until nothing is left to sign.
-- Earlier links keep working: one already sent by text must not stop when the owner shows the code again.
-- @AdoptedPolicyId: the policy page asking for it; that policy must be in force and not signed by this person.
-- NULL: any pending policy will do. Returns the link's ExpiresUtc.
-- Errors: 50052 POLICY_NOT_IN_FORCE, 50055 SIGNATURE_EMPLOYEE_INVALID (unknown or archived employee),
-- 50056 ALREADY_SIGNED (that policy is signed, or with no policy given, nothing is pending),
-- 50060 PLAN_REQUIRED (signing links are a paid feature).
CREATE PROCEDURE [tenant].[SigningLink_Create]
    @TenantId        INT,
    @ActorUserId     INT,
    @AdoptedPolicyId INT = NULL,
    @EmployeeId      INT,
    @TokenHash       BINARY(32),
    @ValidDays       INT = 30
AS
BEGIN
    SET NOCOUNT ON;

    IF @AdoptedPolicyId IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM [tenant].[fn_PoliciesInForce](@TenantId) WHERE [AdoptedPolicyId] = @AdoptedPolicyId)
        THROW 50052, N'POLICY_NOT_IN_FORCE', 1;

    IF NOT EXISTS (SELECT 1 FROM [tenant].[Employee] WHERE [TenantId] = @TenantId AND [EmployeeId] = @EmployeeId AND [IsArchived] = 0)
        THROW 50055, N'SIGNATURE_EMPLOYEE_INVALID', 1;

    -- Roadmap #39: with no policy given, a training to take is enough.
    IF NOT EXISTS (SELECT 1 FROM [tenant].[fn_PendingSignatures](@TenantId)
                   WHERE [EmployeeId] = @EmployeeId AND (@AdoptedPolicyId IS NULL OR [AdoptedPolicyId] = @AdoptedPolicyId))
       AND (@AdoptedPolicyId IS NOT NULL OR NOT EXISTS (SELECT 1 FROM [tenant].[fn_PendingTrainings](@TenantId) WHERE [EmployeeId] = @EmployeeId))
        THROW 50056, N'ALREADY_SIGNED', 1;

    IF EXISTS (SELECT 1 FROM [billing].[fn_Access](@TenantId, SYSUTCDATETIME()) WHERE [Access] = 'free')
        THROW 50060, N'PLAN_REQUIRED', 1;

    DECLARE @ExpiresUtc DATETIME2(0) = DATEADD(DAY, @ValidDays, SYSUTCDATETIME());

    SET XACT_ABORT ON;
    BEGIN TRANSACTION;

    -- IsShownLink: Complice sent nothing, the owner was shown the link (QA2-009: "link created", not "request sent").
    INSERT INTO [auth].[SigningToken] ([TokenHash], [TenantId], [EmployeeId], [AdoptedPolicyId], [ExpiresUtc], [CreatedByUserId], [IsShownLink], [Channel])
    VALUES (@TokenHash, @TenantId, @EmployeeId, NULL, @ExpiresUtc, @ActorUserId, 1, 'shown');

    -- Roadmap #93: the journal entry (link or QR shown to the user, who hands it over).
    EXEC [tenant].[Activity_Record] @TenantId = @TenantId, @Action = 'link.shown', @ActorUserId = @ActorUserId,
        @SubjectKind = 'employee', @SubjectId = @EmployeeId, @EmployeeId = @EmployeeId, @Detail = N'shown';

    COMMIT TRANSACTION;

    SELECT @ExpiresUtc AS [ExpiresUtc];
END;
