-- Creates one employee's signing link for the policy in force without emailing it (QA-002): the owner copies it
-- into a text message or shows it as a QR code. Same link as the email (auth.SigningToken: only the hash is stored,
-- it works once, for @ValidDays). Earlier links keep working: one already sent by text must not stop when the
-- owner shows the code again. Returns the link's ExpiresUtc.
-- Errors: 50052 POLICY_NOT_IN_FORCE, 50055 SIGNATURE_EMPLOYEE_INVALID (unknown or archived employee),
-- 50056 ALREADY_SIGNED, 50060 PLAN_REQUIRED (signing links are a paid feature).
CREATE PROCEDURE [tenant].[SigningLink_Create]
    @TenantId        INT,
    @ActorUserId     INT,
    @AdoptedPolicyId INT,
    @EmployeeId      INT,
    @TokenHash       BINARY(32),
    @ValidDays       INT = 30
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM [tenant].[fn_PoliciesInForce](@TenantId) WHERE [AdoptedPolicyId] = @AdoptedPolicyId)
        THROW 50052, N'POLICY_NOT_IN_FORCE', 1;

    IF NOT EXISTS (SELECT 1 FROM [tenant].[Employee] WHERE [TenantId] = @TenantId AND [EmployeeId] = @EmployeeId AND [IsArchived] = 0)
        THROW 50055, N'SIGNATURE_EMPLOYEE_INVALID', 1;

    IF EXISTS (SELECT 1 FROM [tenant].[fn_SignaturesInForce](@TenantId) WHERE [AdoptedPolicyId] = @AdoptedPolicyId AND [EmployeeId] = @EmployeeId)
        THROW 50056, N'ALREADY_SIGNED', 1;

    IF EXISTS (SELECT 1 FROM [billing].[fn_Access](@TenantId, SYSUTCDATETIME()) WHERE [Access] = 'free')
        THROW 50060, N'PLAN_REQUIRED', 1;

    DECLARE @ExpiresUtc DATETIME2(0) = DATEADD(DAY, @ValidDays, SYSUTCDATETIME());

    -- IsShownLink: Complice sent nothing, the owner was shown the link (QA2-009: "link created", not "request sent").
    INSERT INTO [auth].[SigningToken] ([TokenHash], [TenantId], [EmployeeId], [AdoptedPolicyId], [ExpiresUtc], [CreatedByUserId], [IsShownLink])
    VALUES (@TokenHash, @TenantId, @EmployeeId, @AdoptedPolicyId, @ExpiresUtc, @ActorUserId, 1);

    SELECT @ExpiresUtc AS [ExpiresUtc];
END;
