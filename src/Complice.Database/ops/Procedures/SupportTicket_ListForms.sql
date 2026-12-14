-- Contact-form messages and pilot applications received since @Since that have no ticket yet (roadmap #80). Their
-- text stays in ops.ContactMessage and ops.PilotApplication: the ticket only points to them.
CREATE PROCEDURE [ops].[SupportTicket_ListForms]
    @Since DATETIME2(0)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT 'contact' AS [Source], c.[ContactMessageId] AS [Id], c.[CreatedUtc], c.[Email], c.[Name], c.[JurisdictionCode], c.[Culture],
           c.[Topic], c.[Message] AS [Text], c.[UserId], c.[TenantId]
    FROM [ops].[ContactMessage] c
    WHERE c.[CreatedUtc] >= @Since AND c.[Status] = 'N'
      AND NOT EXISTS (SELECT 1 FROM [ops].[SupportTicket] t WHERE t.[ContactMessageId] = c.[ContactMessageId])
    UNION ALL
    SELECT 'pilot', p.[PilotApplicationId], p.[CreatedUtc], p.[Email], p.[ContactName], p.[JurisdictionCode], p.[Culture],
           'pilot', p.[Hope], NULL, NULL
    FROM [ops].[PilotApplication] p
    WHERE p.[CreatedUtc] >= @Since
      AND NOT EXISTS (SELECT 1 FROM [ops].[SupportTicket] t WHERE t.[PilotApplicationId] = p.[PilotApplicationId])
    ORDER BY [CreatedUtc];
END;
