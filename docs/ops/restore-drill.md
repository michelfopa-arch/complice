# Restore drill

Before the public launch we must prove that the backups bring data back (release plan L11, go/no-go "Restore drill
done once"). This page says what the drill proves, how to run it, what today's drill found, and how to do a real
restore.

## What it proves

`./scripts/azure-restore-drill.ps1` (safe to run again; about 8 minutes today):

| Part | What it does | Proves |
|---|---|---|
| Database restore | Point-in-time restore of `Complice` as it was 15 minutes ago (or `-PointInTime`) into a new database `Complice-drill-<yyyyMMddHHmm>` on the same server, Basic tier; waits until online | Azure SQL point-in-time backups exist and restore; how long it takes (our real restore time) |
| Copy vs production | Read-only queries on both: row counts of reference tables (`rules.*`) and of key business tables (`tenant.Tenant`, `auth.AppUser`, `tenant.Employee`, `auth.LoginCode`, `ops.EmailOutbox`), total rows, number of tables, latest `CreatedUtc` | The copy is complete and consistent, and holds nothing after the restore point |
| Security on the copy | Row-Level Security policy `TenantIsolation` on and no tenant row visible without a tenant; role `AppExecutor` exists; the web app's user is in it; `ops.Health_Check` runs | A restored database is usable by the app as it is, without re-granting anything |
| Cleanup | Deletes the copy, unless `-Keep`. The delete is guarded: it throws for any name not starting with `Complice-drill-` | Production is never touched; the drill costs only minutes of a Basic database |
| Data loss (`-ProveRpo`) | Writes marker A into production (`ops.DrillMarker_Write`, one row, no business or personal data), waits 5 minutes (`-RpoWaitMinutes`), writes marker B, restores to 30 s after A; then `ops.DrillMarker_Find` on the copy | A is in the copy: a change made about 5 minutes before the restore request is not lost. B is not: the copy stops at the restore point. Skipped with a message while production has no `ops.DrillMarker` (it comes with the DACPAC deploy) |
| Files | Checks soft delete (30 days) and versioning are on; uploads a test blob to `media/drill/`, deletes it, brings it back from its version, compares the content, deletes it again | A deleted file can be brought back |

Notes on the files part:

- With versioning on, deleting a blob keeps it as a previous version; `az storage blob undelete` alone does **not**
  bring back the current blob (tried today). The way back is to copy the last version over the name, which the
  script does (`az storage blob copy start --source-uri ...?versionid=...`).
- The test runs in the `media` container because the team's sign-in has a data role only there. Customer files
  (`files`) are never touched; the script only tries to count them, and today it could not (no data role on
  `files`, by design: only the app reads customer files). Soft delete and versioning are account-wide, so the same
  settings protect `files`.
- The test blob's old versions stay until the lifecycle rule `delete-old-versions` removes them after 30 days:
  deleting a version needs the `deleteBlobVersion` permission, which Storage Blob Data Contributor does not have (a
  403 today). A few bytes; no role was added for it.

## How to run

```powershell
$env:Path = [Environment]::GetEnvironmentVariable("Path","Machine") + ";" + [Environment]::GetEnvironmentVariable("Path","User")
az login                                   # the Entra admin of the SQL server
./scripts/azure-restore-drill.ps1          # monthly, and after any change of database tier
./scripts/azure-restore-drill.ps1 -PointInTime "2026-12-14T15:00:00Z" -Keep   # first step of a real restore
./scripts/azure-restore-drill.ps1 -SkipStorage                                 # database only
./scripts/azure-restore-drill.ps1 -ProveRpo                                    # plus the data-loss proof (+5 min)
```

`-ProveRpo` is the only time the drill writes to production: two rows in `ops.DrillMarker` (a GUID and the server
time), kept 90 days (`ops.DrillMarker_Write` deletes older ones). The table is outside Row-Level Security like the
other `ops` tables; it has no `TenantId`, so it is not on the `TenantIsolationTests` list (that list is only for tables
with a `TenantId`). It cannot be combined with `-PointInTime` or `-SkipDatabase`.

The laptop's IP address is let through the SQL firewall for the run only (rule `laptop-<computer>`, removed in a
`finally`). SQL is reached with the az sign-in's access token; no password, key or token is printed. Exit code 1
on any FAIL. Write the result of each drill below.

## Result of the drill on 2026-12-14

Run at 15:35 UTC from the laptop. **Result: PASS (10 of 10 checks).**

| Timing | Measured |
|---|---|
| Database restore, request to online (`Complice-drill-202612141535`, restore point 2026-12-14T15:20:26Z) | **1 min 55 s** |
| Deleting the copy | 28 s |
| File: deleted blob back and content checked | 1 min 52 s (mostly az start-up time per command) |
| Whole drill | 8 min 23 s |

Row counts, production vs copy:

| Table | Production | Copy | Latest `CreatedUtc` (both) |
|---|---|---|---|
| rules.Jurisdiction | 2 | 2 | |
| rules.Obligation | 32 | 32 | |
| rules.Template | 9 | 9 | |
| rules.TemplateVersion | 16 | 16 | |
| rules.Poster | 11 | 11 | |
| rules.TrainingCourse | 5 | 5 | |
| tenant.Tenant | 1 | 1 | 2026-12-13 19:33:23 |
| auth.AppUser | 1 | 1 | 2026-12-13 19:31:52 |
| tenant.Employee | 0 | 0 | |
| auth.LoginCode | 5 | 5 | 2026-12-14 01:30:27 |
| ops.EmailOutbox | 7 | 7 | 2026-12-14 01:30:27 |
| All user tables (row total) | 454 | 448 | |
| Number of tables | 50 | 50 | |

The 6-row gap in the total is rows written after the restore point in tables not listed (such as usage counters
and the app's error log): expected for a copy 15 minutes old. Security on the copy: RLS on, 0 of 1 tenant rows
visible without a tenant, `AppExecutor` present with the web app's user in it, `ops.Health_Check` answered with 2
active jurisdictions. The copy was deleted; no drill database and no laptop firewall rule were left.

## Drill on 2026-12-14, 16:13 UTC (`-ProveRpo -SkipStorage`)

**Result: PASS (8 of 8 checks).** Restore request to online **1 min 19 s** (`Complice-drill-202612141613`, restore
point 15:58:53Z), copy deleted in 28 s, whole drill 3 min 34 s. 461 rows and 51 tables in both production and copy.
The data-loss proof was **skipped as designed**: production does not have `ops.DrillMarker` yet. No drill database
and no laptop firewall rule were left. The script now also ends with exit code 0 on PASS (it returned the last az
call's code before).

## Measured against the plan

| | Plan (brief, arch spine, go-live runbook) | Measured / known |
|---|---|---|
| Point-in-time window | 7 days on Basic (14-35 on Standard later) | Earliest restore point 2026-12-13T18:59Z (the day the database was created): the window is filling up as expected |
| Restore time (RTO), bad data change | not set in numbers | **2 min** for the restore itself (tiny database: 454 rows). A real restore adds the swap below (untested): estimate 15-30 min with the provision and deploy runs. Restore time grows with database size: re-measure monthly |
| Data loss (RPO), bad data change | restore to just before the problem | Down to the chosen second; the copy held nothing after its restore point. Not shown today: a write in the last minutes before the restore point (no writes happened between 01:30 and 15:20 UTC). Next drill: `-ProveRpo` (a marker written 5 minutes before the restore request, looked for in the copy) |
| RPO / RTO, region loss | "hours, up to about an hour of data lost" (go-live runbook) | **Not tested.** Geo-restore and storage failover are from memory |
| Long-term backups | weekly 5 weeks, monthly 12 months, yearly 7 years | Policy read today: P5W, P12M, P7Y (the drill prints it); **not restored** (the first weekly copy may not exist yet) |
| Files | soft delete 30 days, versioning, GRS | Settings confirmed; a deleted blob restored with identical content |
| Quarterly restore test (brief) | quarterly | Monthly in the runbook; first done 2026-12-14 |

## Restore for real

**Tested today**: step 1 only (restore to a new database, checks, `-Keep` is the same path without the delete).
**Not tested**: steps 2-6 (commands from memory; check each with `--help` first).

Bad data change (someone or a bug damaged data at a known time):

1. `./scripts/azure-restore-drill.ps1 -PointInTime <UTC time just before the problem> -Keep -SkipStorage`
   (restores to `Complice-drill-<now>`, checks it, keeps it). **Tested.**
2. `az webapp stop --name <web app> --resource-group rg-complice-on` (no writes into the damaged database from here on).
   *Untested.*
3. `az sql db rename --server sql-complice-on-0bfba1-ce --resource-group rg-complice-on --name Complice --new-name Complice-bad`
   *Untested.*
4. `az sql db rename --server sql-complice-on-0bfba1-ce --resource-group rg-complice-on --name Complice-drill-<stamp> --new-name Complice`
   *Untested.* The web app's connection string names `Complice`, so no app setting changes.
5. `./scripts/azure-provision.ps1 -AlertEmail <alert address>` (puts back geo-redundant backups, the 7-day
   point-in-time and long-term retention policies, and the database alert on the renamed database), then
   `./scripts/azure-deploy.ps1 -SkipTests` (database access for the web app; the drill showed the copy already has
   it), then `az webapp start ...` and check `/health`. *Untested.*
6. Keep `Complice-bad` a few days for comparison (rows written after the restore point can be copied over by hand),
   then delete it. *Untested.*

Lost: every change after the restore point. Tell the affected businesses what was lost.

One file deleted by mistake (customer document): needs a person with a data role on `files` (not granted to the
team today). Find the version: `az storage blob list --account-name stcompliceon0bfba1 --container-name files
--prefix <path> --include v --auth-mode login`, then copy it over the name as the script does. *Tested on `media`
only.*

Region loss: see the go-live runbook, section 8. *Untested, from memory.*

## Open

- Prove the RPO end to end: built (`-ProveRpo`, 2026-12-14; the SQL tested on a laptop database). Run it once
  the DACPAC with `ops.DrillMarker` is deployed (after the Director merges), and write the result above. Until then
  the drill says "Data-loss proof skipped" and runs as before.
- Restore one long-term backup once the first weekly one exists (`az sql db ltr-backup list` / `restore`).
- Try steps 2-6 once on a throw-away copy before launch, or accept them as untested in the go/no-go.
- Who may restore customer files (Director decision 2026-12-14): nobody keeps a data role on `files`. A customer
  file is restored only at that business's request: the owner grants Storage Blob Data Contributor on `files` for
  the restore, the version is copied back, and the role is removed the same day. Noted in the incident log.
- Next drill (DevOps, before the go/no-go): run with `-ProveRpo` to prove the data-loss window, and try steps
  2-6 on a throw-away copy, so nothing in the real restore stays untested at launch.
