-- The business's saved job postings, last changed first (roadmap #121). Any signed-in person of the business sees
-- them; returns nothing to anyone else.
CREATE PROCEDURE [tenant].[JobPosting_List]
    @TenantId    INT,
    @ActorUserId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT p.[JobPostingId], p.[Title], p.[Duties], p.[Qualifications], p.[PayMin], p.[PayMax], p.[PayPeriod], p.[HoursPerWeek],
           p.[ExistingVacancy], p.[UsesAi], p.[EmployeeCount], p.[CreatedUtc], p.[UpdatedUtc]
    FROM [tenant].[JobPosting] p
    WHERE p.[TenantId] = @TenantId
      AND EXISTS (SELECT 1 FROM [auth].[fn_SignedInUser](@ActorUserId) WHERE [TenantId] = @TenantId)
    ORDER BY p.[UpdatedUtc] DESC, p.[JobPostingId] DESC;
END;
