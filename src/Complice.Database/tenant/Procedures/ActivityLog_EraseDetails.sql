-- Erases the details of a business's journal entries about one person or one subject (Law 25; roadmap #93,
-- docs/design/journal-erasure-2026-12-21.md) without the erasure reading as tampering. In one transaction:
--   1. picks the entries about or by @EmployeeId (EmployeeId or ActorEmployeeId), or about @SubjectKind/@SubjectId,
--      whose Detail is set and not yet erased; none: returns 0 and writes nothing;
--   2. recomputes each one's canonical form v1 and refuses if it no longer matches its PayloadHash, so an erasure never
--      hides an earlier change;
--   3. blanks Detail and sets ErasedBySeq to the number the erasure entry will get;
--   4. writes that entry, 'details.erased', whose RecordHash is SHA-256 of the erasure form:
--      v1|erasure|{SHA-256 hex of each erased entry's erased form, in Seq order}, where the erased form is
--      v1|activity_erased|Seq|TenantId|OccurredUtc|ActorKind|ActorUserId|ActorEmployeeId|Action|SubjectKind|SubjectId|
--      EmployeeId|RecordId|EmployerSignedIn|RecordHash|PayloadHash (every field but Detail, and the original payload
--      hash). Complice.Core.Proof.ProofChain.Verify rebuilds both. Detail of that entry: '{reason} {count}'.
-- @Reason: 'person_request' (a person asked to delete or anonymize what is about them) or 'retention'.
-- Returns the number of entries erased. Run on a connection for that tenant.
-- Errors: 50180 JOURNAL_NOT_INTACT, 50181 ERASURE_INVALID (unknown reason, or no person or subject given).
CREATE PROCEDURE [tenant].[ActivityLog_EraseDetails]
    @TenantId    INT,
    @Reason      VARCHAR(20),
    @EmployeeId  INT         = NULL,
    @SubjectKind VARCHAR(20) = NULL,
    @SubjectId   INT         = NULL,
    @ActorUserId INT         = NULL,
    @ActorKind   VARCHAR(10) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @Reason NOT IN ('person_request', 'retention')
       OR (@EmployeeId IS NULL AND (@SubjectKind IS NULL OR @SubjectId IS NULL))
        THROW 50181, N'ERASURE_INVALID', 1;

    BEGIN TRANSACTION;

    -- The head first: no entry can be written between choosing the erasure's number and writing it.
    DECLARE @ErasureSeq INT = 1 + ISNULL((SELECT [LastSeq] FROM [ops].[ProofChainHead] WITH (UPDLOCK, HOLDLOCK)
                                          WHERE [TenantId] = @TenantId), 0);

    DECLARE @Targets TABLE ([Seq] INT PRIMARY KEY, [Intact] BIT NOT NULL, [ErasedHash] BINARY(32) NOT NULL);

    INSERT INTO @Targets ([Seq], [Intact], [ErasedHash])
    SELECT l.[Seq],
           CASE WHEN HASHBYTES('SHA2_256', CONCAT_WS(N'|',
               [tenant].[fn_ProofField](N'v1'), [tenant].[fn_ProofField](N'activity'),
               [tenant].[fn_ProofField](CONVERT(NVARCHAR(11), l.[TenantId])),
               [tenant].[fn_ProofField](CONVERT(NVARCHAR(19), l.[OccurredUtc], 126) + N'Z'),
               [tenant].[fn_ProofField](l.[ActorKind]),
               [tenant].[fn_ProofField](CONVERT(NVARCHAR(11), l.[ActorUserId])),
               [tenant].[fn_ProofField](CONVERT(NVARCHAR(11), l.[ActorEmployeeId])),
               [tenant].[fn_ProofField](l.[Action]),
               [tenant].[fn_ProofField](l.[SubjectKind]),
               [tenant].[fn_ProofField](CONVERT(NVARCHAR(11), l.[SubjectId])),
               [tenant].[fn_ProofField](CONVERT(NVARCHAR(11), l.[EmployeeId])),
               [tenant].[fn_ProofField](l.[Detail]),
               [tenant].[fn_ProofField](CONVERT(NVARCHAR(11), l.[RecordId])),
               [tenant].[fn_ProofField](CONVERT(NVARCHAR(1), l.[EmployerSignedIn])),
               [tenant].[fn_ProofField](LOWER(CONVERT(NVARCHAR(64), l.[RecordHash], 2))))) = l.[PayloadHash]
                THEN 1 ELSE 0 END,
           HASHBYTES('SHA2_256', CONCAT_WS(N'|',
               [tenant].[fn_ProofField](N'v1'), [tenant].[fn_ProofField](N'activity_erased'),
               [tenant].[fn_ProofField](CONVERT(NVARCHAR(11), l.[Seq])),
               [tenant].[fn_ProofField](CONVERT(NVARCHAR(11), l.[TenantId])),
               [tenant].[fn_ProofField](CONVERT(NVARCHAR(19), l.[OccurredUtc], 126) + N'Z'),
               [tenant].[fn_ProofField](l.[ActorKind]),
               [tenant].[fn_ProofField](CONVERT(NVARCHAR(11), l.[ActorUserId])),
               [tenant].[fn_ProofField](CONVERT(NVARCHAR(11), l.[ActorEmployeeId])),
               [tenant].[fn_ProofField](l.[Action]),
               [tenant].[fn_ProofField](l.[SubjectKind]),
               [tenant].[fn_ProofField](CONVERT(NVARCHAR(11), l.[SubjectId])),
               [tenant].[fn_ProofField](CONVERT(NVARCHAR(11), l.[EmployeeId])),
               [tenant].[fn_ProofField](CONVERT(NVARCHAR(11), l.[RecordId])),
               [tenant].[fn_ProofField](CONVERT(NVARCHAR(1), l.[EmployerSignedIn])),
               [tenant].[fn_ProofField](LOWER(CONVERT(NVARCHAR(64), l.[RecordHash], 2))),
               [tenant].[fn_ProofField](LOWER(CONVERT(NVARCHAR(64), l.[PayloadHash], 2)))))
    FROM [tenant].[ActivityLog] l WITH (UPDLOCK)
    WHERE l.[TenantId] = @TenantId
      AND l.[Detail] IS NOT NULL
      AND l.[ErasedBySeq] IS NULL
      AND l.[Action] <> 'details.erased'   -- an erasure's reason and count stay readable
      AND ((@EmployeeId IS NOT NULL AND (l.[EmployeeId] = @EmployeeId OR l.[ActorEmployeeId] = @EmployeeId))
           OR (@SubjectKind IS NOT NULL AND l.[SubjectKind] = @SubjectKind AND l.[SubjectId] = @SubjectId));

    DECLARE @Count INT = @@ROWCOUNT;
    IF @Count = 0
    BEGIN
        COMMIT TRANSACTION;
        SELECT 0;
        RETURN;
    END;

    IF EXISTS (SELECT 1 FROM @Targets WHERE [Intact] = 0)
        THROW 50180, N'JOURNAL_NOT_INTACT', 1;

    DECLARE @ErasureHash BINARY(32) = (
        SELECT HASHBYTES('SHA2_256', CONCAT_WS(N'|', [tenant].[fn_ProofField](N'v1'), [tenant].[fn_ProofField](N'erasure'),
            STRING_AGG(CONVERT(NVARCHAR(MAX), [tenant].[fn_ProofField](LOWER(CONVERT(NVARCHAR(64), [ErasedHash], 2)))), N'|')
                WITHIN GROUP (ORDER BY [Seq])))
        FROM @Targets);

    UPDATE l SET [Detail] = NULL, [ErasedBySeq] = @ErasureSeq
    FROM [tenant].[ActivityLog] l JOIN @Targets t ON t.[Seq] = l.[Seq]
    WHERE l.[TenantId] = @TenantId;

    DECLARE @Detail NVARCHAR(400) = CONCAT(@Reason, N' ', @Count);
    DECLARE @Kind VARCHAR(20) = CASE WHEN @EmployeeId IS NOT NULL THEN 'employee' ELSE @SubjectKind END;
    DECLARE @Id INT = ISNULL(@EmployeeId, @SubjectId);
    EXEC [tenant].[Activity_Record] @TenantId = @TenantId, @Action = 'details.erased', @ActorUserId = @ActorUserId,
        @ActorKind = @ActorKind, @SubjectKind = @Kind, @SubjectId = @Id, @EmployeeId = @EmployeeId, @Detail = @Detail,
        @RecordHash = @ErasureHash;

    -- The number written must be the one the erased entries point to (the head was locked throughout).
    IF NOT EXISTS (SELECT 1 FROM [tenant].[ActivityLog] WHERE [TenantId] = @TenantId AND [Seq] = @ErasureSeq AND [Action] = 'details.erased')
        THROW 50180, N'JOURNAL_NOT_INTACT', 1;

    COMMIT TRANSACTION;
    SELECT @Count;
END;
