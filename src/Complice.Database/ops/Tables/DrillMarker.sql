-- Restore drill markers (scripts/azure-restore-drill.ps1 -ProveRpo): the drill writes a random marker, waits a few
-- minutes, restores the database to a point just after the write, and looks for the marker in the copy. Finding it
-- proves how little data a restore loses (the recovery point). A second marker written after the restore point must
-- be missing from the copy. Holds no business and no personal information, so it is outside Row-Level Security like
-- the other ops tables. Rows older than 90 days are deleted by ops.DrillMarker_Write.
CREATE TABLE [ops].[DrillMarker]
(
    [DrillMarkerId] INT              IDENTITY (1, 1) NOT NULL,
    [Marker]        UNIQUEIDENTIFIER NOT NULL,
    [WrittenUtc]    DATETIME2(3)     NOT NULL CONSTRAINT [DF_DrillMarker_WrittenUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_DrillMarker] PRIMARY KEY CLUSTERED ([DrillMarkerId]),
    CONSTRAINT [UQ_DrillMarker_Marker] UNIQUE ([Marker])
);
