-- Saves a business's key people (roadmap #87). @PeopleJson: [{"role", "sameAs", "fullName", "positionCode",
-- "positionEn", "positionFr", "contact"}], one per role given; roles not given are left as they are. A role with no
-- name and no "sameAs" is removed. A position code from rules.Position copies its names into PositionEn/Fr; without a
-- code the position is free text in one or both languages. The privacy officer is a Québec role only, and only the
-- privacy officer has a contact.
-- Errors: 50122 KEY_PEOPLE_INVALID (unknown role or position, a role given twice, a value too long, "same as" on a
-- role that cannot have it, the privacy officer outside Québec).
CREATE PROCEDURE [tenant].[KeyPeople_Save]
    @TenantId    INT,
    @ActorUserId INT,
    @PeopleJson  NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @JurisdictionCode CHAR(2) =
        (SELECT [JurisdictionCode] FROM [tenant].[Tenant] WHERE [TenantId] = @TenantId AND [IsArchived] = 0);
    IF @JurisdictionCode IS NULL OR ISJSON(@PeopleJson) <> 1
        THROW 50122, N'KEY_PEOPLE_INVALID', 1;

    DECLARE @People TABLE
    (
        [RoleCode]     NVARCHAR(400) NULL,
        [SameAsRole]   NVARCHAR(400) NULL,
        [FullName]     NVARCHAR(400) NULL,
        [PositionCode] NVARCHAR(400) NULL,
        [PositionEn]   NVARCHAR(400) NULL,
        [PositionFr]   NVARCHAR(400) NULL,
        [Contact]      NVARCHAR(400) NULL
    );
    INSERT INTO @People
    SELECT NULLIF(LTRIM(RTRIM([role])), N''), NULLIF(LTRIM(RTRIM([sameAs])), N''), NULLIF(LTRIM(RTRIM([fullName])), N''),
           NULLIF(LTRIM(RTRIM([positionCode])), N''), NULLIF(LTRIM(RTRIM([positionEn])), N''),
           NULLIF(LTRIM(RTRIM([positionFr])), N''), NULLIF(LTRIM(RTRIM([contact])), N'')
    FROM OPENJSON(@PeopleJson) WITH
    (
        [role] NVARCHAR(400), [sameAs] NVARCHAR(400), [fullName] NVARCHAR(400), [positionCode] NVARCHAR(400),
        [positionEn] NVARCHAR(400), [positionFr] NVARCHAR(400), [contact] NVARCHAR(400)
    );

    IF EXISTS (SELECT 1 FROM @People x
               WHERE x.[RoleCode] IS NULL OR x.[RoleCode] NOT IN (N'signer', N'complaints', N'alternate', N'privacy_officer')
                  OR (x.[RoleCode] = N'privacy_officer' AND @JurisdictionCode <> 'QC')
                  OR (x.[SameAsRole] IS NOT NULL AND (x.[SameAsRole] <> N'signer' OR x.[RoleCode] NOT IN (N'complaints', N'privacy_officer')))
                  OR LEN(x.[FullName]) > 100 OR LEN(x.[PositionEn]) > 100 OR LEN(x.[PositionFr]) > 100 OR LEN(x.[Contact]) > 200
                  OR (x.[Contact] IS NOT NULL AND x.[RoleCode] <> N'privacy_officer')
                  OR (x.[PositionCode] IS NOT NULL AND NOT EXISTS
                        (SELECT 1 FROM [rules].[Position] p
                         WHERE p.[PositionCode] = x.[PositionCode] AND p.[IsListed] = 1
                           AND (p.[JurisdictionCode] IS NULL OR p.[JurisdictionCode] = @JurisdictionCode))))
       OR EXISTS (SELECT [RoleCode] FROM @People GROUP BY [RoleCode] HAVING COUNT(*) > 1)
       -- "Same as the signer" needs a signer: given now, or saved before and not removed now.
       OR (EXISTS (SELECT 1 FROM @People WHERE [SameAsRole] IS NOT NULL)
           AND NOT EXISTS (SELECT 1 FROM @People WHERE [RoleCode] = N'signer' AND [FullName] IS NOT NULL)
           AND (EXISTS (SELECT 1 FROM @People WHERE [RoleCode] = N'signer')
                OR NOT EXISTS (SELECT 1 FROM [tenant].[KeyPerson] WHERE [TenantId] = @TenantId AND [RoleCode] = 'signer')))
        THROW 50122, N'KEY_PEOPLE_INVALID', 1;

    -- "Same as the signer" keeps only the contact; a position from the list takes the list's names.
    UPDATE @People SET [FullName] = NULL, [PositionCode] = NULL, [PositionEn] = NULL, [PositionFr] = NULL WHERE [SameAsRole] IS NOT NULL;
    UPDATE x SET [PositionEn] = p.[NameEn], [PositionFr] = p.[NameFr]
    FROM @People x JOIN [rules].[Position] p ON p.[PositionCode] = x.[PositionCode];

    DECLARE @Now DATETIME2(0) = SYSUTCDATETIME();

    BEGIN TRANSACTION;

    DELETE k FROM [tenant].[KeyPerson] k
    JOIN @People x ON x.[RoleCode] = k.[RoleCode]
    WHERE k.[TenantId] = @TenantId AND x.[FullName] IS NULL AND x.[SameAsRole] IS NULL;

    UPDATE k
    SET [SameAsRole] = x.[SameAsRole], [FullName] = x.[FullName], [PositionCode] = x.[PositionCode],
        [PositionEn] = x.[PositionEn], [PositionFr] = x.[PositionFr], [Contact] = x.[Contact],
        [UpdatedUtc] = @Now, [UpdatedByUserId] = @ActorUserId
    FROM [tenant].[KeyPerson] k
    JOIN @People x ON x.[RoleCode] = k.[RoleCode]
    WHERE k.[TenantId] = @TenantId
      AND (EXISTS (SELECT k.[SameAsRole], k.[FullName], k.[PositionCode], k.[PositionEn], k.[PositionFr], k.[Contact]
                   EXCEPT SELECT x.[SameAsRole], x.[FullName], x.[PositionCode], x.[PositionEn], x.[PositionFr], x.[Contact]));

    INSERT INTO [tenant].[KeyPerson] ([TenantId], [RoleCode], [SameAsRole], [FullName], [PositionCode], [PositionEn], [PositionFr], [Contact], [UpdatedUtc], [UpdatedByUserId])
    SELECT @TenantId, x.[RoleCode], x.[SameAsRole], x.[FullName], x.[PositionCode], x.[PositionEn], x.[PositionFr], x.[Contact], @Now, @ActorUserId
    FROM @People x
    WHERE (x.[FullName] IS NOT NULL OR x.[SameAsRole] IS NOT NULL)
      AND NOT EXISTS (SELECT 1 FROM [tenant].[KeyPerson] k WHERE k.[TenantId] = @TenantId AND k.[RoleCode] = x.[RoleCode]);

    COMMIT TRANSACTION;
END;
