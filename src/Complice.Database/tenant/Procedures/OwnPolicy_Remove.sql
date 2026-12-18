-- Takes one of the business's own policies out of the policies in force (roadmap #40). Its adoptions and signatures
-- stay as history. Returns 1 when removed, 0 when unknown or already removed.
-- Quality round 8: when the removed policy was the reason its obligation shows as done (the obligation's latest
-- evidence is an "Own policy: ..." row) and nothing else covers it (no template of that obligation in force, no other
-- own policy for it), a "not done" row is added (insert-only, AD-7), so the obligation is back to do. An obligation
-- the owner marked done by hand, or that one of our templates covers, stays as it is.
CREATE PROCEDURE [tenant].[OwnPolicy_Remove]
    @TenantId    INT,
    @ActorUserId INT,
    @OwnPolicyId INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @ObligationCode VARCHAR(60), @Title NVARCHAR(200), @JurisdictionCode CHAR(2);
    SELECT @ObligationCode = o.[ObligationCode], @JurisdictionCode = t.[JurisdictionCode]
    FROM [tenant].[OwnPolicy] o
    JOIN [tenant].[Tenant] t ON t.[TenantId] = o.[TenantId]
    WHERE o.[TenantId] = @TenantId AND o.[OwnPolicyId] = @OwnPolicyId AND o.[RemovedUtc] IS NULL;

    SELECT TOP (1) @Title = CASE @JurisdictionCode WHEN 'QC' THEN COALESCE([TitleFr], [TitleEn]) ELSE COALESCE([TitleEn], [TitleFr]) END
    FROM [tenant].[AdoptedPolicy]
    WHERE [TenantId] = @TenantId AND [OwnPolicyId] = @OwnPolicyId
    ORDER BY [AdoptedPolicyId] DESC;

    BEGIN TRANSACTION;

    UPDATE [tenant].[OwnPolicy]
    SET [RemovedUtc] = SYSUTCDATETIME(), [RemovedByUserId] = @ActorUserId
    WHERE [TenantId] = @TenantId AND [OwnPolicyId] = @OwnPolicyId AND [RemovedUtc] IS NULL;

    DECLARE @Removed INT = @@ROWCOUNT;

    IF @Removed = 1 AND @ObligationCode IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM [tenant].[OwnPolicy]
                       WHERE [TenantId] = @TenantId AND [ObligationCode] = @ObligationCode AND [RemovedUtc] IS NULL)
       AND NOT EXISTS (SELECT 1 FROM [tenant].[fn_PoliciesInForce](@TenantId) f
                       JOIN [rules].[Template] tp ON tp.[TemplateId] = f.[TemplateId]
                       WHERE tp.[ObligationCode] = @ObligationCode)
    BEGIN
        DECLARE @ObligationId INT, @IsDone BIT, @Note NVARCHAR(500);
        SELECT TOP (1) @ObligationId = e.[ObligationId], @IsDone = e.[IsDone], @Note = e.[Note]
        FROM [tenant].[ObligationEvidence] e
        JOIN [rules].[Obligation] ob ON ob.[ObligationId] = e.[ObligationId]
        WHERE e.[TenantId] = @TenantId AND ob.[ObligationCode] = @ObligationCode
        ORDER BY e.[EvidenceId] DESC;

        IF @IsDone = 1 AND @Note LIKE N'Own policy: %'
            INSERT INTO [tenant].[ObligationEvidence] ([TenantId], [ObligationId], [IsDone], [CompletedOn], [Note], [RecordedByUserId])
            VALUES (@TenantId, @ObligationId, 0, NULL, N'Own policy removed: ' + LEFT(ISNULL(@Title, N''), 180), @ActorUserId);
    END

    COMMIT TRANSACTION;

    SELECT @Removed AS [Removed];
END;
