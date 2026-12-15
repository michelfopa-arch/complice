-- The positions an owner can pick for a key person in a province (roadmap #87): the ones for both provinces and the
-- province's own, in list order. Withdrawn positions (IsListed = 0) are left out.
CREATE PROCEDURE [rules].[Position_List]
    @JurisdictionCode CHAR(2)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT [PositionCode], [NameEn], [NameFr]
    FROM [rules].[Position]
    WHERE [IsListed] = 1 AND ([JurisdictionCode] IS NULL OR [JurisdictionCode] = @JurisdictionCode)
    ORDER BY [SortOrder], [PositionCode];
END;
