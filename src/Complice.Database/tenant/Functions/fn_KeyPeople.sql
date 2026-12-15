-- The key people a business saved (tenant.KeyPerson, roadmap #87), with "same person as the signer" filled in from the
-- signer's row. UpdatedUtc: the later of the row and the row it copies, so a new signer also counts as a change for
-- the roles that follow them. No row for a role that was not saved, or that copies a signer who was not saved.
CREATE FUNCTION [tenant].[fn_KeyPeople] (@TenantId INT)
RETURNS TABLE
AS
RETURN
    SELECT k.[RoleCode], k.[SameAsRole],
           COALESCE(s.[FullName], k.[FullName]) AS [FullName],
           CASE WHEN k.[SameAsRole] IS NULL THEN k.[PositionCode] ELSE s.[PositionCode] END AS [PositionCode],
           CASE WHEN k.[SameAsRole] IS NULL THEN k.[PositionEn] ELSE s.[PositionEn] END AS [PositionEn],
           CASE WHEN k.[SameAsRole] IS NULL THEN k.[PositionFr] ELSE s.[PositionFr] END AS [PositionFr],
           k.[Contact],
           CASE WHEN s.[UpdatedUtc] > k.[UpdatedUtc] THEN s.[UpdatedUtc] ELSE k.[UpdatedUtc] END AS [UpdatedUtc]
    FROM [tenant].[KeyPerson] k
    LEFT JOIN [tenant].[KeyPerson] s ON s.[TenantId] = k.[TenantId] AND s.[RoleCode] = k.[SameAsRole]
    WHERE k.[TenantId] = @TenantId
      AND (k.[SameAsRole] IS NULL OR s.[RoleCode] IS NOT NULL);
