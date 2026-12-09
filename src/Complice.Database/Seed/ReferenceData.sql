-- Reference data shared by every environment. No GO statements: this file is included by :r.
MERGE [rules].[Jurisdiction] AS [target]
USING (VALUES
    ('ON', N'Ontario', N'Ontario', 1),
    ('QC', N'Quebec',  N'Québec',  0)   -- Québec comes later: inactive for now.
) AS [source] ([JurisdictionCode], [NameEn], [NameFr], [IsActive])
ON [target].[JurisdictionCode] = [source].[JurisdictionCode]
WHEN MATCHED THEN
    UPDATE SET [NameEn] = [source].[NameEn], [NameFr] = [source].[NameFr], [IsActive] = [source].[IsActive]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([JurisdictionCode], [NameEn], [NameFr], [IsActive])
    VALUES ([source].[JurisdictionCode], [source].[NameEn], [source].[NameFr], [source].[IsActive]);
