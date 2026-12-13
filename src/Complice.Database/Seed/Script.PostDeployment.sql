/*
Post-deployment script (AD-14). Runs after every publish; every statement is safe to run again.
- Reference data: always.
- Test data: only when the SQLCMD variable SeedTestData is 1 (laptops). Production uses 0.
*/
:r .\ReferenceData.sql
:r .\ObligationsOntario.sql
:r .\ObligationsQuebec.sql
:r .\TemplatesOntario.sql
:r .\TemplatesQuebec.sql
:r .\TrainingOntario.sql
:r .\TrainingQuebec.sql
:r .\PolicyQuestionsOntario.sql
:r .\PolicyQuestionsQuebec.sql
:r .\PostersOntario.sql
:r .\PostersQuebec.sql
-- Law changes made with scripts/law-change.ps1 (generated): after the files above, which they extend.
:r .\LawChanges.sql

IF '$(SeedTestData)' = '1'
BEGIN
    PRINT 'Loading test data (SeedTestData = 1).';
    :r .\TestData.sql
END;
