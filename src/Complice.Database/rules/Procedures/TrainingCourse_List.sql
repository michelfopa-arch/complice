-- The trainings of a jurisdiction, in display order. The app keeps those whose obligation applies to the business.
CREATE PROCEDURE [rules].[TrainingCourse_List]
    @JurisdictionCode CHAR(2)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT [TrainingCode], [ObligationCode], [TitleEn], [TitleFr], [HintEn], [HintFr], [ValidMonths], [EveryEmployee]
    FROM [rules].[TrainingCourse]
    WHERE [JurisdictionCode] = @JurisdictionCode
    ORDER BY [SortOrder];
END;
