-- Test data for the laptops only (SeedTestData = 1). Fictional business and people.
-- No GO statements: this file is included by :r inside an IF block.

-- Row-Level Security hides tenant rows unless the session names the tenant,
-- so name tenant 1 before checking whether it exists.
EXEC sp_set_session_context @key = N'TenantId', @value = 1;

IF NOT EXISTS (SELECT 1 FROM [tenant].[Tenant] WHERE [TenantId] = 1)
BEGIN
    SET IDENTITY_INSERT [tenant].[Tenant] ON;
    INSERT INTO [tenant].[Tenant] ([TenantId], [PublicId], [JurisdictionCode], [LegalName], [PreferredCulture])
    VALUES (1, '11111111-1111-1111-1111-111111111111', 'ON', N'Bistro Lumière', 'en');
    SET IDENTITY_INSERT [tenant].[Tenant] OFF;
END;

EXEC sp_set_session_context @key = N'TenantId', @value = NULL;

IF NOT EXISTS (SELECT 1 FROM [auth].[AppUser] WHERE [Email] = N'sophie@example.com')
BEGIN
    INSERT INTO [auth].[AppUser] ([Email], [DisplayName], [TenantId], [PreferredCulture])
    VALUES (N'sophie@example.com', N'Sophie Tremblay', 1, 'en');
END;
