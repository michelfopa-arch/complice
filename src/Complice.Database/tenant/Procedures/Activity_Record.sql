-- Writes one entry of a business's journal (roadmaps #45 and #93), called by the procedure that makes the change, in
-- its transaction, just before COMMIT: the entry rolls back with the change, and no C# path can forget it.
-- Chains the entry (canonical form v1, see tenant.ActivityLog): locks the business's ops.ProofChainHead row (created
-- here if missing), numbers the entry LastSeq + 1, hashes it with the previous entry's hash, and moves the head.
-- @ActorKind NULL is derived: @ActorEmployeeId set -> 'employee'; @ActorUserId of this business -> its Role (owner or
-- manager); a user of another business (an accountant acting on a client) -> 'accountant'; nobody -> 'system'.
-- @RecordId/@RecordKind: the proof row recorded ('acknowledgment', 'paper', 'paper_removal', 'adopted_policy'); its
-- hash is read from tenant.fn_ProofRecord. @RecordHash without @RecordId: a ready fingerprint (the erasure form of a
-- 'details.erased' entry, written by tenant.ActivityLog_EraseDetails).
CREATE PROCEDURE [tenant].[Activity_Record]
    @TenantId         INT,
    @Action           VARCHAR(40),
    @ActorUserId      INT           = NULL,
    @ActorEmployeeId  INT           = NULL,
    @ActorKind        VARCHAR(10)   = NULL,
    @SubjectKind      VARCHAR(20)   = NULL,
    @SubjectId        INT           = NULL,
    @EmployeeId       INT           = NULL,
    @Detail           NVARCHAR(400) = NULL,
    @RecordKind       VARCHAR(20)   = NULL,
    @RecordId         INT           = NULL,
    @EmployerSignedIn BIT           = NULL,
    @RecordHash       BINARY(32)    = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActorKind IS NULL
        SET @ActorKind = CASE
            WHEN @ActorEmployeeId IS NOT NULL THEN 'employee'
            ELSE (SELECT CASE WHEN u.[TenantId] = @TenantId THEN u.[Role] ELSE 'accountant' END
                  FROM [auth].[AppUser] u WHERE u.[UserId] = @ActorUserId) END;
    SET @ActorKind = ISNULL(@ActorKind, 'system');
    IF @ActorKind = 'employee' SET @ActorUserId = NULL;

    IF @RecordId IS NOT NULL
        SELECT @RecordHash = NULL, @RecordHash = [RecordHash] FROM [tenant].[fn_ProofRecord](@TenantId)
        WHERE [RecordKind] = @RecordKind AND [RecordId] = @RecordId;

    DECLARE @Now DATETIME2(0) = SYSUTCDATETIME();
    DECLARE @Seq INT, @PrevHash BINARY(32);

    BEGIN TRANSACTION;

    -- One entry at a time per business: the head row is locked until the caller commits.
    SELECT @Seq = [LastSeq], @PrevHash = [LastHash]
    FROM [ops].[ProofChainHead] WITH (UPDLOCK, HOLDLOCK)
    WHERE [TenantId] = @TenantId;

    IF @Seq IS NULL
    BEGIN
        SELECT @Seq = 0, @PrevHash = CONVERT(BINARY(32), 0x00);
        INSERT INTO [ops].[ProofChainHead] ([TenantId], [LastSeq], [LastHash], [UpdatedUtc]) VALUES (@TenantId, 0, @PrevHash, @Now);
    END;

    SET @Seq = @Seq + 1;

    DECLARE @PayloadHash BINARY(32) = HASHBYTES('SHA2_256', CONCAT_WS(N'|',
        [tenant].[fn_ProofField](N'v1'), [tenant].[fn_ProofField](N'activity'),
        [tenant].[fn_ProofField](CONVERT(NVARCHAR(11), @TenantId)),
        [tenant].[fn_ProofField](CONVERT(NVARCHAR(19), @Now, 126) + N'Z'),
        [tenant].[fn_ProofField](@ActorKind),
        [tenant].[fn_ProofField](CONVERT(NVARCHAR(11), @ActorUserId)),
        [tenant].[fn_ProofField](CONVERT(NVARCHAR(11), @ActorEmployeeId)),
        [tenant].[fn_ProofField](@Action),
        [tenant].[fn_ProofField](@SubjectKind),
        [tenant].[fn_ProofField](CONVERT(NVARCHAR(11), @SubjectId)),
        [tenant].[fn_ProofField](CONVERT(NVARCHAR(11), @EmployeeId)),
        [tenant].[fn_ProofField](@Detail),
        [tenant].[fn_ProofField](CONVERT(NVARCHAR(11), @RecordId)),
        [tenant].[fn_ProofField](CONVERT(NVARCHAR(1), @EmployerSignedIn)),
        [tenant].[fn_ProofField](LOWER(CONVERT(NVARCHAR(64), @RecordHash, 2)))));

    DECLARE @EntryHash BINARY(32) = HASHBYTES('SHA2_256', @PrevHash + CAST(@Seq AS BINARY(4)) + @PayloadHash);

    INSERT INTO [tenant].[ActivityLog]
        ([TenantId], [OccurredUtc], [ActorKind], [ActorUserId], [ActorEmployeeId], [Action], [SubjectKind], [SubjectId],
         [EmployeeId], [Detail], [RecordId], [EmployerSignedIn], [Seq], [RecordHash], [PayloadHash], [PrevHash], [EntryHash])
    VALUES
        (@TenantId, @Now, @ActorKind, @ActorUserId, @ActorEmployeeId, @Action, @SubjectKind, @SubjectId,
         @EmployeeId, @Detail, @RecordId, @EmployerSignedIn, @Seq, @RecordHash, @PayloadHash, @PrevHash, @EntryHash);

    UPDATE [ops].[ProofChainHead] SET [LastSeq] = @Seq, [LastHash] = @EntryHash, [UpdatedUtc] = @Now
    WHERE [TenantId] = @TenantId;

    COMMIT TRANSACTION;
END;
