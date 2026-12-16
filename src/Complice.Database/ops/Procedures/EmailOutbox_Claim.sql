-- Claims a batch of due emails for the background sender (AD-9).
-- READPAST lets two senders work side by side without taking the same rows.
-- A claim older than @ClaimTimeoutMinutes is considered abandoned (the app stopped) and is claimed again.
CREATE PROCEDURE [ops].[EmailOutbox_Claim]
    @BatchSize           INT = 20,
    @ClaimTimeoutMinutes INT = 10
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Now DATETIME2(0) = SYSUTCDATETIME();

    WITH [due] AS
    (
        SELECT TOP (@BatchSize) *
        FROM [ops].[EmailOutbox] WITH (UPDLOCK, READPAST, ROWLOCK)
        WHERE ([Status] = 'P' AND [NextAttemptUtc] <= @Now)
           OR ([Status] = 'C' AND [ClaimedUtc] < DATEADD(MINUTE, -@ClaimTimeoutMinutes, @Now))
        ORDER BY [EmailOutboxId]
    )
    UPDATE [due]
    SET [Status] = 'C', [ClaimedUtc] = @Now
    OUTPUT [inserted].[EmailOutboxId], [inserted].[ToAddress], [inserted].[Subject],
           [inserted].[HtmlBody], [inserted].[TextBody], [inserted].[ListUnsubscribeUrl], [inserted].[JurisdictionCode], [inserted].[FromName],
           [inserted].[AttachmentFileKey], [inserted].[AttachmentName], [inserted].[AttachmentContentType];
END;
