/*
Post-deployment script (AD-14). Runs after every publish; every statement is safe to run again.
- Reference data: always.
- Test data: only when the SQLCMD variable SeedTestData is 1 (laptops). Production uses 0.
*/
:r ./ReferenceData.sql
:r ./ObligationsOntario.sql
:r ./ObligationsQuebec.sql
:r ./TemplatesOntario.sql
:r ./TemplatesQuebec.sql
:r ./TrainingOntario.sql
:r ./TrainingQuebec.sql
:r ./PolicyQuestionsOntario.sql
:r ./PolicyQuestionsQuebec.sql
:r ./PostersOntario.sql
:r ./PostersQuebec.sql
-- Law changes made with scripts/law-change.ps1 (generated): after the files above, which they extend.
:r ./LawChanges.sql
-- Roadmap #87: positions for key people, and which key person fills which blank (by field code, so after law changes).
:r ./Positions.sql

-- Link tokens out of the error log addresses (rows saved before they were masked).
:r ./MaskTokenPaths.sql

-- Roadmap #72: every version says what it is. The first version of a template has nothing to compare with, so it gets
-- a neutral line; later versions carry their own summary (scripts/law-change.ps1 requires one).
UPDATE v
SET [ChangeSummaryEn] = COALESCE(v.[ChangeSummaryEn], N'First version of this template.'),
    [ChangeSummaryFr] = COALESCE(v.[ChangeSummaryFr], N'Première version de ce modèle.')
FROM [rules].[TemplateVersion] v
WHERE (v.[ChangeSummaryEn] IS NULL OR v.[ChangeSummaryFr] IS NULL)
  AND NOT EXISTS (SELECT 1 FROM [rules].[TemplateVersion] e
                  WHERE e.[TemplateId] = v.[TemplateId] AND (e.[PublishedOn] < v.[PublishedOn]
                        OR (e.[PublishedOn] = v.[PublishedOn] AND e.[TemplateVersionId] < v.[TemplateVersionId])));

IF '$(SeedTestData)' = '1'
BEGIN
    PRINT 'Loading test data (SeedTestData = 1).';
    :r ./TestData.sql
END;

-- Roadmap #93: every business has a journal chain head (tenant.Tenant_Create makes it for new ones). An existing
-- business starts with an empty journal: no backfill of history. Row-Level Security hides every business from a
-- session with no tenant, so this reads them as the operator, then clears it.
EXEC sp_set_session_context @key = N'Operator', @value = 1;
INSERT INTO [ops].[ProofChainHead] ([TenantId], [LastSeq], [LastHash])
SELECT t.[TenantId], 0, CONVERT(BINARY(32), 0x00)
FROM [tenant].[Tenant] t
WHERE NOT EXISTS (SELECT 1 FROM [ops].[ProofChainHead] h WHERE h.[TenantId] = t.[TenantId]);
EXEC sp_set_session_context @key = N'Operator', @value = NULL;
