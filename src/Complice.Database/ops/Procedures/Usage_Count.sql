-- Adds to today's usage count (ops.UsageDaily). Called inside the procedures that make the change, so the count
-- rolls back with it. What happens in a test business (roadmap #116, the connection's tenant) is not counted.
CREATE PROCEDURE [ops].[Usage_Count]
    @EventCode        VARCHAR(40),
    @JurisdictionCode CHAR(2),
    @Detail           VARCHAR(60) = '',
    @Count            INT = 1
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (SELECT 1 FROM [tenant].[Tenant] WHERE [TenantId] = CAST(SESSION_CONTEXT(N'TenantId') AS INT) AND [IsTest] = 1)
        RETURN;

    DECLARE @Day DATE = [rules].[fn_Today]();
    SET @Detail = ISNULL(@Detail, '');

    UPDATE [ops].[UsageDaily] WITH (UPDLOCK, HOLDLOCK)
    SET [Count] = [Count] + @Count
    WHERE [Day] = @Day AND [JurisdictionCode] = @JurisdictionCode AND [EventCode] = @EventCode AND [Detail] = @Detail;

    IF @@ROWCOUNT = 0
        INSERT INTO [ops].[UsageDaily] ([Day], [JurisdictionCode], [EventCode], [Detail], [Count])
        VALUES (@Day, @JurisdictionCode, @EventCode, @Detail, @Count);
END;
