-- Today's date in the jurisdiction. Ontario and Québec are both on Eastern time.
-- Laws apply by calendar day, so 8 p.m. in Toronto is still "today", not tomorrow in UTC.
CREATE FUNCTION [rules].[fn_Today] ()
RETURNS DATE
AS
BEGIN
    RETURN CAST(SYSUTCDATETIME() AT TIME ZONE 'UTC' AT TIME ZONE 'Eastern Standard Time' AS DATE);
END;
