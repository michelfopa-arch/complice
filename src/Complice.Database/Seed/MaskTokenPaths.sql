-- Error log addresses keep no link token: the token segment of the signing, email preferences, newsletter and
-- calendar addresses becomes "{token}", as Complice.Core.Security.TokenPaths does for every new error. This masks
-- rows saved before that; safe to run again (a masked address matches no longer changes).
UPDATE e
SET [RequestPath] = m.[Masked]
FROM [ops].[AppError] e
CROSS APPLY (SELECT CASE
    WHEN e.[RequestPath] LIKE N'/[a-z][a-z]/sign/%'              THEN LEFT(e.[RequestPath], 9)  + N'{token}'
    WHEN e.[RequestPath] LIKE N'/[a-z][a-z]/email-preferences/%' THEN LEFT(e.[RequestPath], 22) + N'{token}'
    WHEN e.[RequestPath] LIKE N'/[a-z][a-z]/news/confirm/%'      THEN LEFT(e.[RequestPath], 17) + N'{token}'
    WHEN e.[RequestPath] LIKE N'/[a-z][a-z]/news/unsubscribe/%'  THEN LEFT(e.[RequestPath], 21) + N'{token}'
    WHEN e.[RequestPath] LIKE N'/sign/%'                         THEN N'/sign/{token}'
    WHEN e.[RequestPath] LIKE N'/email-preferences/%'            THEN N'/email-preferences/{token}'
    WHEN e.[RequestPath] LIKE N'/news/confirm/%'                 THEN N'/news/confirm/{token}'
    WHEN e.[RequestPath] LIKE N'/news/unsubscribe/%'             THEN N'/news/unsubscribe/{token}'
    WHEN e.[RequestPath] LIKE N'/calendar/%.ics'                 THEN N'/calendar/{token}.ics'
    WHEN e.[RequestPath] LIKE N'/calendar/%'                     THEN N'/calendar/{token}'
END AS [Masked]) m
WHERE m.[Masked] IS NOT NULL AND e.[RequestPath] <> m.[Masked];
