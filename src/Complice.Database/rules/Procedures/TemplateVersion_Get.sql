-- A template version with its fields. @TemplateVersionId null: the current version of @TemplateCode.
-- Result 1: the version (no row if not found). Result 2: its fields.
CREATE PROCEDURE [rules].[TemplateVersion_Get]
    @JurisdictionCode  CHAR(2),
    @TemplateCode      VARCHAR(60),
    @TemplateVersionId INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF @TemplateVersionId IS NULL
        SELECT @TemplateVersionId = cv.[TemplateVersionId]
        FROM [rules].[Template] t
        JOIN [rules].[fn_CurrentTemplateVersion]([rules].[fn_Today]()) cv ON cv.[TemplateId] = t.[TemplateId]
        WHERE t.[JurisdictionCode] = @JurisdictionCode AND t.[TemplateCode] = @TemplateCode;

    SELECT v.[TemplateVersionId], t.[TemplateCode], t.[ObligationCode], t.[TitleEn], t.[TitleFr],
           v.[VersionLabel], v.[PublishedOn], v.[BodyEn], v.[BodyFr],
           v.[ChangeSummaryEn], v.[ChangeSummaryFr]
    FROM [rules].[TemplateVersion] v
    JOIN [rules].[Template] t ON t.[TemplateId] = v.[TemplateId]
    WHERE v.[TemplateVersionId] = @TemplateVersionId
      AND t.[JurisdictionCode] = @JurisdictionCode AND t.[TemplateCode] = @TemplateCode;

    SELECT f.[FieldCode], f.[SortOrder], f.[LabelEn], f.[LabelFr], f.[HintEn], f.[HintFr], f.[IsRequired], f.[MaxLength], f.[DefaultValue], f.[IsTranslatable],
           f.[KeyPersonRole], f.[KeyPersonPart]
    FROM [rules].[TemplateField] f
    JOIN [rules].[TemplateVersion] v ON v.[TemplateVersionId] = f.[TemplateVersionId]
    JOIN [rules].[Template] t ON t.[TemplateId] = v.[TemplateId]
    WHERE f.[TemplateVersionId] = @TemplateVersionId
      AND t.[JurisdictionCode] = @JurisdictionCode AND t.[TemplateCode] = @TemplateCode
    ORDER BY f.[SortOrder];
END;
