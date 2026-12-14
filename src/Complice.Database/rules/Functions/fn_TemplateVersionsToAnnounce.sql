-- Template versions to tell businesses about (roadmap #72): the current version of each template, when it replaced
-- an earlier one in the last 60 days. Older ones were announced already, or concern no business any more.
CREATE FUNCTION [rules].[fn_TemplateVersionsToAnnounce] (@Today DATE)
RETURNS TABLE
AS
RETURN
    SELECT v.[TemplateVersionId], v.[TemplateId], v.[PublishedOn]
    FROM [rules].[fn_CurrentTemplateVersion](@Today) cv
    JOIN [rules].[TemplateVersion] v ON v.[TemplateVersionId] = cv.[TemplateVersionId]
    WHERE v.[PublishedOn] > DATEADD(DAY, -60, @Today)
      AND EXISTS (SELECT 1 FROM [rules].[TemplateVersion] e
                  WHERE e.[TemplateId] = v.[TemplateId] AND e.[TemplateVersionId] <> v.[TemplateVersionId] AND e.[PublishedOn] <= v.[PublishedOn]);
