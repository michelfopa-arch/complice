-- Lists jurisdictions. The web app uses it to name the province picked from the request's domain (AD-5).
CREATE PROCEDURE [rules].[Jurisdiction_List]
    @ActiveOnly BIT = 1
AS
BEGIN
    SET NOCOUNT ON;

    SELECT [JurisdictionCode], [NameEn], [NameFr], [IsActive]
    FROM [rules].[Jurisdiction]
    WHERE @ActiveOnly = 0 OR [IsActive] = 1
    ORDER BY [JurisdictionCode];
END;
