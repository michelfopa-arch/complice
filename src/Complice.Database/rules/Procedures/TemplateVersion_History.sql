-- Every version of a template, without the text: label, date and why it was published.
-- Oldest first. Includes versions published after today.
CREATE PROCEDURE [rules].[TemplateVersion_History]
    @JurisdictionCode CHAR(2),
    @TemplateCode     VARCHAR(60)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT v.[TemplateVersionId], v.[VersionLabel], v.[PublishedOn], v.[ChangeSummaryEn], v.[ChangeSummaryFr]
    FROM [rules].[TemplateVersion] v
    JOIN [rules].[Template] t ON t.[TemplateId] = v.[TemplateId]
    WHERE t.[JurisdictionCode] = @JurisdictionCode AND t.[TemplateCode] = @TemplateCode
    ORDER BY v.[PublishedOn], v.[TemplateVersionId];
END;
