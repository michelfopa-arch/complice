-- One field of the canonical form v1 of the proof chain (roadmap #93; Complice.Core.Proof.ProofChain.Field):
-- '{length}:{value}', the length in UTF-16 code units; NULL is '-'. Length prefixes make the form unambiguous whatever
-- a value contains. Callers turn values into text first: integers in decimal, dates 'yyyy-MM-dd', times
-- 'yyyy-MM-ddTHH:mm:ssZ', binary as lowercase hex, GUIDs lowercase, bits '0' or '1'.
CREATE FUNCTION [tenant].[fn_ProofField] (@Value NVARCHAR(MAX))
RETURNS NVARCHAR(MAX)
WITH SCHEMABINDING
AS
BEGIN
    RETURN CASE WHEN @Value IS NULL THEN N'-' ELSE CONCAT(DATALENGTH(@Value) / 2, N':', @Value) END;
END;
