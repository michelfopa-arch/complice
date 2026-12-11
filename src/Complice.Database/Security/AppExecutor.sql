-- The web app's database user joins this role. It can run procedures and nothing else:
-- no direct SELECT, INSERT, UPDATE or DELETE on tables (AD-3).
CREATE ROLE [AppExecutor] AUTHORIZATION [dbo];
GO
GRANT EXECUTE ON SCHEMA::[rules] TO [AppExecutor];
GO
GRANT EXECUTE ON SCHEMA::[tenant] TO [AppExecutor];
GO
GRANT EXECUTE ON SCHEMA::[billing] TO [AppExecutor];
GO
GRANT EXECUTE ON SCHEMA::[ops] TO [AppExecutor];
GO
GRANT EXECUTE ON SCHEMA::[auth] TO [AppExecutor];
GO
GRANT EXECUTE ON SCHEMA::[news] TO [AppExecutor];
