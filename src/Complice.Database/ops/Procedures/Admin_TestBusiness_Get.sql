-- One province's test business for the admin page (roadmap #116). One row always:
--   TenantId, PublicId, LegalName, CreatedUtc, Employees: the open test business; NULL when there is none;
--   OwnerElsewhere: @OwnerEmail already signs in for another, ordinary business, so none can be created or reset.
-- Reads every business: call it on the operator connection (AD-23).
CREATE PROCEDURE [ops].[Admin_TestBusiness_Get]
    @JurisdictionCode CHAR(2),
    @OwnerEmail       NVARCHAR(256)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT t.[TenantId], t.[PublicId], t.[LegalName], t.[CreatedUtc],
           (SELECT COUNT(*) FROM [tenant].[Employee] e WHERE e.[TenantId] = t.[TenantId] AND e.[IsArchived] = 0) AS [Employees],
           CAST(CASE WHEN EXISTS (SELECT 1 FROM [auth].[AppUser] u
                                  WHERE u.[Email] = @OwnerEmail AND u.[TenantId] IS NOT NULL AND u.[TenantId] <> ISNULL(t.[TenantId], 0))
                     THEN 1 ELSE 0 END AS BIT) AS [OwnerElsewhere]
    FROM (VALUES (1)) x ([One])
    LEFT JOIN [tenant].[Tenant] t ON t.[JurisdictionCode] = @JurisdictionCode AND t.[IsTest] = 1 AND t.[IsArchived] = 0;
END;
