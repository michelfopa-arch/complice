-- Contact-form messages for the admin page: new ones first, then the latest (roadmap #17).
CREATE PROCEDURE [ops].[Admin_Messages]
    @Top INT = 50
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (@Top) [ContactMessageId], [JurisdictionCode], [Culture], [Topic], [Email], [Name], [Message], [PagePath],
           [UserId], [TenantId], [Reference], [Status], [CreatedUtc]
    FROM [ops].[ContactMessage]
    ORDER BY CASE WHEN [Status] = 'N' THEN 0 ELSE 1 END, [CreatedUtc] DESC, [ContactMessageId] DESC;
END;
