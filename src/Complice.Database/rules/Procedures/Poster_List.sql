-- The posters of a jurisdiction, in display order. The app keeps those whose obligations apply to the business.
CREATE PROCEDURE [rules].[Poster_List]
    @JurisdictionCode CHAR(2)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT [PosterCode], [ObligationCode], [AlsoNeedsObligationCode], [TitleEn], [TitleFr], [HintEn], [HintFr], [SourceUrlEn], [SourceUrlFr]
    FROM [rules].[Poster]
    WHERE [JurisdictionCode] = @JurisdictionCode
    ORDER BY [SortOrder];
END;
