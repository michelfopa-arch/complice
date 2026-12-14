-- Writes one restore drill marker and returns when the server wrote it (the restore point is taken from it).
-- Deletes markers older than 90 days, so the table stays a handful of rows.
CREATE PROCEDURE [ops].[DrillMarker_Write]
    @Marker UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DELETE FROM [ops].[DrillMarker] WHERE [WrittenUtc] < DATEADD(DAY, -90, SYSUTCDATETIME());

    INSERT INTO [ops].[DrillMarker] ([Marker]) VALUES (@Marker);

    SELECT [Marker], [WrittenUtc] FROM [ops].[DrillMarker] WHERE [Marker] = @Marker;
END;
