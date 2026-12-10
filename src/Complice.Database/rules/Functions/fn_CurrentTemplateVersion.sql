-- The current version of each template: the latest one published on or before @AsOf.
CREATE FUNCTION [rules].[fn_CurrentTemplateVersion] (@AsOf DATE)
RETURNS TABLE
AS
RETURN
    SELECT [TemplateId], [TemplateVersionId]
    FROM
    (
        SELECT [TemplateId], [TemplateVersionId],
               ROW_NUMBER() OVER (PARTITION BY [TemplateId] ORDER BY [PublishedOn] DESC, [TemplateVersionId] DESC) AS [Rank]
        FROM [rules].[TemplateVersion]
        WHERE [PublishedOn] <= @AsOf
    ) v
    WHERE [Rank] = 1;
