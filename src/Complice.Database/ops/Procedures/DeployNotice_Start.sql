-- Says a deploy is about to replace the web app (roadmap #115), for 15 minutes at most. Run by the deploy itself
-- (.github/workflows/deploy.yml, scripts/azure-deploy.ps1). Run again, it starts the 15 minutes over.
CREATE PROCEDURE [ops].[DeployNotice_Start]
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now DATETIME2(3) = SYSUTCDATETIME();

    BEGIN TRANSACTION;
    DELETE FROM [ops].[DeployNotice] WITH (TABLOCKX);
    INSERT INTO [ops].[DeployNotice] ([DeployNoticeId], [StartedUtc], [ExpiresUtc])
    VALUES (1, @Now, DATEADD(MINUTE, 15, @Now));
    COMMIT;

    SELECT [StartedUtc], [ExpiresUtc] FROM [ops].[DeployNotice];
END;
