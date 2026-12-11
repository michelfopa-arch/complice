-- One schema per module (see the architecture spine, "Design paradigm and boundaries").
CREATE SCHEMA [rules] AUTHORIZATION [dbo];
GO
CREATE SCHEMA [tenant] AUTHORIZATION [dbo];
GO
CREATE SCHEMA [billing] AUTHORIZATION [dbo];
GO
CREATE SCHEMA [ops] AUTHORIZATION [dbo];
GO
CREATE SCHEMA [auth] AUTHORIZATION [dbo];
GO
-- Row-Level Security functions and policies.
CREATE SCHEMA [security] AUTHORIZATION [dbo];
GO
-- "What changed in Ontario law" newsletter: subscribers and sent issues. Not tenant data.
CREATE SCHEMA [news] AUTHORIZATION [dbo];
