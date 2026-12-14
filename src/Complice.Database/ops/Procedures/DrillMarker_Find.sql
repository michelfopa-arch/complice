-- Looks for a restore drill marker (in the restored copy): one row when it is there, none otherwise.
CREATE PROCEDURE [ops].[DrillMarker_Find]
    @Marker UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT [Marker], [WrittenUtc] FROM [ops].[DrillMarker] WHERE [Marker] = @Marker;
END;
