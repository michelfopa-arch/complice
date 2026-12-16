-- NH-04: an Ontario employee opened the employment standards poster through Complice's link (the signing link's
-- poster address, which then sends them to the PDF on ontario.ca). Records 'esa_poster_open' the first time only, with
-- no user (the person has no account). It says the link was opened, never that the poster was given.
-- Roadmap #103: in Québec the same address leads to the CNESST rights page and records 'rights_open' the same way
-- (the "Your rights" step of the new-hire pack).
-- Runs on a connection for the link's business. Does nothing for an unknown or archived employee.
CREATE PROCEDURE [tenant].[NewHirePoster_Opened]
    @TenantId   INT,
    @EmployeeId INT
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO [tenant].[NewHireStep] ([TenantId], [EmployeeId], [StepCode], [DoneOn], [RecordedByUserId])
    SELECT @TenantId, e.[EmployeeId], s.[StepCode], [rules].[fn_Today](), NULL
    FROM [tenant].[Employee] e
    JOIN [tenant].[Tenant] t ON t.[TenantId] = e.[TenantId]
    CROSS APPLY (SELECT CASE t.[JurisdictionCode] WHEN 'QC' THEN 'rights_open' ELSE 'esa_poster_open' END AS [StepCode]) s
    WHERE e.[TenantId] = @TenantId AND e.[EmployeeId] = @EmployeeId AND e.[IsArchived] = 0
      AND NOT EXISTS (SELECT 1 FROM [tenant].[NewHireStep] n
                      WHERE n.[TenantId] = @TenantId AND n.[EmployeeId] = @EmployeeId AND n.[StepCode] = s.[StepCode]);
END;
