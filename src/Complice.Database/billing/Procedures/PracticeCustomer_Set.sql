-- Remembers the Stripe customer created for an accountant practice before its first checkout (roadmap #24).
CREATE PROCEDURE [billing].[PracticeCustomer_Set]
    @PracticeId       INT,
    @StripeCustomerId VARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;
    MERGE [billing].[PracticeSubscription] WITH (HOLDLOCK) AS target
    USING (SELECT @PracticeId AS [PracticeId]) AS source ON target.[PracticeId] = source.[PracticeId]
    WHEN MATCHED THEN UPDATE SET [StripeCustomerId] = @StripeCustomerId, [UpdatedUtc] = SYSUTCDATETIME()
    WHEN NOT MATCHED THEN INSERT ([PracticeId], [StripeCustomerId]) VALUES (@PracticeId, @StripeCustomerId);
END;
