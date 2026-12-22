# Azure go-live runbook

How Complice goes from this laptop to Azure (Canada Central), in order. Every Azure change is made by a script in
`scripts/`; nothing is clicked in the portal (AD-17). Every script is safe to run again. Written 2026-12-13 after a desk
audit of the scripts, which had never been run: expect the first run to find a few `az` details to fix (see "Risks").

## 0. Private first

Until the lawyer has reviewed the texts **and** the domains are in place, the site is private:

- It lives only at `https://<web app>.azurewebsites.net` (the name ends with a code from the subscription id; the
  provision script prints it). The address is not announced, linked or shared outside the team.
- Every response carries `X-Robots-Tag: noindex, nofollow` (app setting `Seo__NoIndex=true`, set by
  `azure-provision.ps1` until it runs with `-Public`). `azure-deploy.ps1` warns if a deployed page lacks it.
- Stripe stays in **test** mode (`sk_test_...`). No real customer signs up.
- The legal pages show the "draft" notice (`Legal:Reviewed` is not set).
- The `azurewebsites.net` address always opens the **Ontario** site (it is not in `Jurisdictions:Hosts`, so the
  default `ON` applies). The Québec site can only be seen once `complicequebec.ca` is bound (step 3). That is the
  rule "Québec content never comes from the Ontario domain" working as designed, not a fault.

## 1. What the owner does as a person

| Step | Why only a person can | When |
|---|---|---|
| Make sure the Azure subscription is pay-as-you-go with a payment method that works | Payment | Once |
| Run `./scripts/install-tools.ps1`, then close and reopen PowerShell | Installs software on the laptop (Azure CLI, Stripe CLI, SqlPackage) | Once |
| `az login` (browser sign-in, with the second factor) | Sign-in | When it expires |
| Choose the **alert address**: a mailbox the owner reads every day | It receives every alert, and it is the only sign-in that opens the admin page | Once |
| Paste the Stripe **test** secret key when `stripe-setup.ps1` asks (hidden prompt) | Account secret | Once for Azure |
| Later, for launch: buy `compliceontario.ca` and `complicequebec.ca` (CIRA registrar, auto-renew), enter the name servers the domain script prints, activate Stripe live payments, hire the lawyer | Purchases, accounts | Before launch |

If the sign-in has several subscriptions, check the right one is active: `az account show` (and
`az account set --subscription <name>`).

## 2. What the team runs, in order

```powershell
# a. Everything in Azure: resource group, plan, web app, SQL, storage, Key Vault, email, monitoring, alerts, budget
./scripts/azure-provision.ps1 -AlertEmail <alert address>
#    optional, when known: -OperatorName "<legal name>" -MailingAddress "<postal address, one line>" -SupportEmail <address>

# b. After .\scripts\release-check.ps1 says "Ready to release" and the commit is pushed
#    (automatic once 2b is set up: a green CI run on main deploys):
./scripts/azure-deploy.ps1            # tests, database (no test data), database access, app, waits for /health

# c. Payments (test mode): webhook for the Azure site, both secrets in Key Vault, Key Vault references in the app
./scripts/stripe-setup.ps1 -Target Azure

# d. One restore drill the day after the first deploy, then every month
./scripts/azure-restore-drill.ps1
```

Then the smoke test in section 7 on the `azurewebsites.net` address.

### 2b. Automatic releases (GitHub Actions)

Once `scripts/azure-github-oidc.ps1` has run, step b. is done by GitHub; `azure-deploy.ps1` stays for a deploy or a
rollback from the laptop.

- **CI** (`.github/workflows/ci.yml`): every push and pull request to main runs `scripts/release-check.ps1` on Linux
  (database with test data in a SQL Server 2022 container, tests, vulnerable packages, build, every main path, every
  page): about 20 to 25 minutes. The step table is on the run's page; on failure the artifact
  `release-check-reports` holds `paths-report.json`, `report.json`, the failure screenshots and the app's log.
  Not covered there: Stripe Checkout (no Stripe key on GitHub, the billing path stops at "payments not set up"),
  and Windows itself (laptop paths, `.\SQLEXPRESS`): the local release check still covers those and stays available.
- **Deploy** (`.github/workflows/deploy.yml`), set by the repository variable `DEPLOY_MODE`:
  - `auto` (now, and the default when the variable is missing): every push to main whose CI run is green deploys that
    same commit. A CI run that finishes after a newer commit reached main deploys nothing (the newer one deploys).
  - `release`: only a published GitHub release with a tag `v*` deploys (its commit must have a green CI run).
    Switch with `gh variable set DEPLOY_MODE --body release` (or Settings > Secrets and variables > Actions).
  - By hand, in either mode: Actions > Deploy > Run workflow, with a branch, tag or commit (green CI required unless
    "force" is ticked). Deploying an older commit this way is also a rollback.
- **What a deploy does:** builds the DACPAC and the package; signs in to Azure with OpenID Connect (no password or key
  in GitHub: the variables `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID` are identifiers); lets the
  runner's IP through the SQL firewall (rule `github-<run>`), publishes the database with `SeedTestData=0` and the same
  never-drop options as `azure-deploy.ps1`, then always removes the rule; deploys the package and waits for
  `/health` = `Healthy`. If it does not come up, the package of the last successful deploy (artifact
  `webapp-package`, kept 90 days) is deployed again and the run fails. The database is not rolled back; the run's
  summary shows the restore point. Deploys never overlap (concurrency group `deploy-production`) and run in the
  GitHub environment `production`, where an approval rule can be added.
- **The update banner** (roadmap #115): after the database publish, while the SQL firewall is still open, the deploy runs
  `ops.DeployNotice_Start`; every page then says the site may be unavailable for a moment, and the deploy waits
  until a minute has passed. The newly started app ends the notice about 25 seconds after its start, once healthy (also
  after a rollback); otherwise it expires after 15 minutes. A failure here is a warning in the run, never a failed
  deploy. To end it by hand: `EXEC ops.DeployNotice_Clear`.
- **Its rights** (`complice-github-deploy`): Website Contributor on the web app, the custom role
  "Complice SQL firewall (deploy)" on the SQL server, and `db_owner` in the database (a DACPAC publish changes the
  schema). It does not grant the web app's database access: that stays with provision and `azure-deploy.ps1`, and
  the publish never removes it.

One-time setup, by the team (az and gh signed in as the owner, who is SQL admin):

```powershell
az login
gh auth login
./scripts/azure-github-oidc.ps1     # app registration, federated credentials, rights, database user, repo variables
```

### 3. Domains (when bought; site still private)

```powershell
./scripts/azure-domain.ps1                                   # 1st run: DNS zone, prints the 4 name servers
./scripts/azure-domain.ps1                                   # after the registrar change: site, certificates, email
./scripts/azure-domain.ps1 -Domain complicequebec.ca -Jurisdiction QC
# With a mail forwarder, to receive email and show a privacy address at each domain:
./scripts/azure-domain.ps1 -MailExchangers "10 mx1.example.com" -PrivacyAddress privacy@compliceontario.ca
./scripts/azure-domain.ps1 -Domain complicequebec.ca -Jurisdiction QC -MailExchangers "10 mx1.example.com" -PrivacyAddress confidentialite@complicequebec.ca
```

The domain script refuses a domain that is not mapped to the same province in `Jurisdictions:Hosts` of
`src/Complice.Web/appsettings.json` (a Linux app setting name cannot hold the dots of a host name, so that list lives
in the file). Each province sends from its own domain once Azure has verified it; until then both send from the
neutral Azure address `DoNotReply@<code>.azurecomm.net`, never from the other province's domain.

### 4. Launch (after the lawyer's review)

```powershell
./scripts/stripe-setup.ps1 -Target Azure                     # with the sk_live_ key, hidden prompt
./scripts/azure-provision.ps1 -AlertEmail <alert address> -LegalReviewed -Public
```

## 5. What the app reads, and who sets it

| Setting | Read by | Set on Azure by |
|---|---|---|
| `ConnectionStrings:Complice` (managed identity, no password) | `SqlConnectionFactory` | provision (connection string, type SQLAzure) |
| `ASPNETCORE_ENVIRONMENT=Production`, `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true` | ASP.NET Core (real visitor IP for rate limits and signature evidence) | provision |
| `APPLICATIONINSIGHTS_CONNECTION_STRING` | `Program.cs` (OpenTelemetry) | provision |
| `DataProtection:BlobUri` | `Program.cs` (sign-in keys survive restarts) | provision |
| `Storage:Provider`, `BlobServiceUri`, `BlobContainer` | `AddCompliceCore` | provision |
| `Email:Provider`, `AcsEndpoint`, `FromAddress` | `AddCompliceCore`, `EmailOutboxWorker` | provision; domain script (ON run moves `FromAddress`) |
| `Email:FromAddresses:ON`, `Email:FromAddresses:QC` | `EmailOptions.FromFor` (every email of a province) | provision (Azure address); domain script (own domain) |
| `Jurisdictions:Hosts`, `Default`, `AllowQueryOverride=false` | `JurisdictionResolver` | `appsettings.json` (in git) |
| `Jurisdictions:BaseUrls:ON` / `:QC` | links in reminders, trial emails, newsletter, tool emails, admin alerts | provision (ON = azurewebsites); domain script; QC defaults to `https://complicequebec.ca` from `appsettings.json` |
| `Operator:Emails:0` | admin page (404 for anyone else), `MonitoringWorker` error email | provision (`-AlertEmail`) |
| `Support:Email` | contact-form and suggested-question notices | provision (`-SupportEmail`, default the alert address) |
| `Legal:OperatorName` (or `Legal:OperatorNames:QC`/`ON`), `Legal:Reviewed` | the terms' "Who we are" line only (optional; no address on any page) | provision (`-OperatorName`, `-LegalReviewed`) |
| `Legal:PrivacyEmails:<province>` | privacy page of that province | domain script (`-PrivacyAddress`, must be at that domain) |
| `Newsletter:MailingAddress` | newsletter and tool-result emails (off until set: CASL); never on the pages | provision (`-MailingAddress`) |
| `Stripe:SecretKey`, `Stripe:WebhookSecret` | billing, `/stripe/webhook` | Key Vault only; references added by `stripe-setup.ps1 -Target Azure` (provision adds them only if both secrets exist, so payments say "not set up" instead of failing) |
| `Stripe:CollectTax` | checkout | `stripe-setup.ps1 -RegisterGstHst` |
| `Stripe:RequireTermsConsent` | checkout: Stripe's own terms checkbox (the app records its own acceptance either way, `billing.PurchaseAcceptance`) | not set: `false`. Set `true` only after the terms URL is entered in the Stripe Dashboard (Settings, Public details), or Checkout fails |
| `Seo:NoIndex` | `SecurityHeaders` (`X-Robots-Tag`) | provision (`true` until `-Public`) |
| `RateLimits:RequestsPerMinute` | global rate limit | not set: default 600 per IP per minute |

`Legal:PrivacyEmail` (one address for both provinces) is deliberately **not** set on Azure: on the Québec site it
would show an Ontario-domain address. Until each domain has its own privacy address, the legal pages show the
highlighted "to be completed" marker, which is a no-go item for launch, not for the private phase.

## 6. Safety of the deploy path

- **No test data:** `azure-deploy.ps1` publishes with `SeedTestData=0` (the test businesses load only when it is 1),
  `BlockOnPossibleDataLoss=True`, and never drops objects, role members or permissions that are not in the project.
  It refuses to run if the database does not exist (SqlPackage would otherwise create a costly default tier).
- **Least privilege:** the web app's managed identity is a contained database user in role `AppExecutor` only
  (EXECUTE on the app schemas, no table access). The deploy warns if it has any other role.
- **Row-Level Security** depends only on `SESSION_CONTEXT` (`TenantId`, `Operator`), never on who is signed in, so it
  works the same for the managed identity as for the laptop. Pooled connections are reset between uses.
- **Firewall:** SQL lets in the web app's outbound addresses only (not "all Azure services"); a script run adds this
  laptop's address and removes it at the end, even on failure. A GitHub deploy does the same with its runner's
  address (rule `github-<run id>-<attempt>`); if a run is cancelled at the wrong second, delete any leftover
  `github-*` rule in the portal (SQL server > Networking).
- **Background workers run once:** one App Service instance (B1 cannot scale out; provision pins `--number-of-workers 1`),
  Always On so they never sleep. Do not add instances or deployment slots without first moving the workers' "list
  due, then record" steps to a database lock. A restart can overlap old and new process for a few seconds; the email
  outbox claims rows atomically, so at worst a reminder could be duplicated once.
- **Health check:** `/health` opens the database and runs `ops.Health_Check`; App Service pings it, the deploy waits
  for `Healthy`, and an alert fires if it fails for 15 minutes. It is not rate-limited.
- **Admin page:** under `/admin`, signed-in only, and a 404 unless the sign-in email is in `Operator:Emails`. Its
  database connection is the only one that sets the `Operator` flag. Keep the alert address private.
- **Secrets:** Stripe secrets are only in Key Vault (RBAC, purge protection); no storage key, SQL password or
  connection secret exists. Nothing is printed.

### Rollback

- **App:** `./scripts/azure-deploy.ps1 -Rollback` redeploys the package before the newest (the last 10 are kept in
  `%LOCALAPPDATA%\Complice\deploys`), or `-Package <zip>` for a given one. Takes about 2 minutes. Every deploy is a
  commit (the script refuses uncommitted changes), so `git checkout <commit>` and a normal deploy also work.
  From GitHub: a failed deploy rolls itself back; otherwise Actions > Deploy > Run workflow with the earlier commit.
- **Database schema:** changes are additive (no data-loss publish), so the previous app runs on the newer schema.
- **Data:** the deploy prints the UTC time just before the database publish. To go back to it, see "Restore for real".

## 7. Smoke test after each first deploy (on the azurewebsites.net address)

1. `/health` says `Healthy`; `/en` and `/fr` open; response headers include `X-Robots-Tag: noindex, nofollow`.
2. Sign up with a test address you own: the sign-in code email arrives from the `azurecomm.net` address.
3. Answer the business questions, adopt a policy, add an employee, send a signing link, sign it in a private window.
4. Upload/download a document (blob storage), generate the inspection binder PDF.
5. Plan page: subscribe with the Stripe test card `4242 4242 4242 4242`; the plan updates (webhook).
6. Sign in with the alert address: `/en/admin` opens. With another address it is a 404.
7. Restart the app (`az webapp restart`): you stay signed in (keys in blob storage).
8. Close the test business (Account page), so no test data stays in production.

## 8. Backups and restore

| What | How it is kept | From memory unless noted |
|---|---|---|
| Database, point in time | Every change, restorable to any minute of the last 7 days (Basic maximum) | 7 days: set by provision |
| Database, long term | Weekly 5 weeks, monthly 3 months, no yearly copy (matches the privacy policy; Director decision 2026-12-22) | set by provision |
| Database, region loss | Backups are geo-redundant: the SQL server is in Canada East (Canada Central refused it), copies go to the paired region, Canada Central | set by provision |
| Files (documents, sign-in keys) | Storage GRS (copy in Canada East), soft delete 30 days, old versions deleted after 30 days | set by provision |
| Code | git (GitHub) and the last 10 deploy packages on the laptop | |

**Drill** (monthly, and after any change to the database tier): `./scripts/azure-restore-drill.ps1` restores the
database as it was 15 minutes ago into `Complice-drill-<yyyyMMddHHmm>`, compares row counts with production, checks
Row-Level Security, the AppExecutor role and the app's user, runs `ops.Health_Check`, deletes the copy, and restores
a deleted test file. Note the minutes it took: that is the real restore time. With `-ProveRpo` it also writes a
marker row 5 minutes before restoring to just after it and checks the copy holds it (how much data a restore loses). Details and results:
[restore-drill.md](restore-drill.md) (first drill 2026-12-14: PASS, database restored in 1 min 55 s).

**Restore for real** (a bad data change; step 1 tested, the rest from memory, check each with `--help` first):

1. `./scripts/azure-restore-drill.ps1 -PointInTime <UTC time before the problem> -Keep` (checks the copy, keeps it).
2. `az webapp stop --name <web app> --resource-group rg-complice-on`
3. `az sql db rename --server <sql server> --resource-group rg-complice-on --name Complice --new-name Complice-bad`
4. `az sql db rename --server <sql server> --resource-group rg-complice-on --name Complice-drill-<stamp> --new-name Complice`
5. `./scripts/azure-provision.ps1 -AlertEmail <alert address>` (puts back Geo backups, long-term backups, alerts on the
   renamed database), then `./scripts/azure-deploy.ps1 -SkipTests` (database access), then `az webapp start`.
6. Keep `Complice-bad` a few days for comparison, then delete it.

**Region loss** (Canada Central down for hours): restore the latest geo-backup to a new server in Canada East
(`az sql db geo-backup restore`, from memory), fail the storage account over (`az storage account failover`, from
memory), and run provision/deploy with a new prefix in that region. Expect hours, with up to about an hour of data lost.
This is accepted for a small business tool; a hot standby would roughly double the cost.

## 9. Monitoring and alerts (all to the alert address)

| Signal | Source | Threshold |
|---|---|---|
| New error in the app (at most once an hour per kind) | the app's own email (`MonitoringWorker`), details on the admin page | each new error |
| Server errors | Azure metric alert `complice-server-errors` | more than 5 HTTP 5xx in 15 min |
| App or database down | Azure metric alert `complice-health` | `/health` failing over 15 min |
| Site unreachable from outside (DNS, domain, certificate) | availability tests `avail-complicequebec-health`, `avail-compliceontario-health` and their metric alerts of the same name | both US test sites fail in a 15-min window; certificate with less than 7 days left |
| Database too small | Azure metric alert `complice-database-load` | DTU above 90% for 30 min (move to Standard S0) |
| Cost | budget `complice-monthly` | 80% actual, 100% forecast of `-MonthlyBudget` (default 50) |
| Failed and waiting emails, usage | admin page | look weekly |

Logs and traces: Application Insights (30 days, 0.5 GB a day cap). Live console: `az webapp log tail`.

**How an alert reaches support@.** Every Azure alert above uses one action group, `ag-complice-on`, with one email
receiver (`operator`) set to the `-AlertEmail` given to `azure-provision.ps1`; today that is
support@complicequebec.ca. Azure sends one email when an alert fires and one when it resolves (from
`azure-noreply@microsoft.com`: keep it out of junk mail). To change the address, run provision again with the new
`-AlertEmail`. The app's own error emails go to `Operator:Emails`, which provision keeps separate on purpose.

### Uptime monitoring (availability tests)

`./scripts/azure-monitoring.ps1` (called by `azure-provision.ps1`; safe to run again) creates one Application
Insights **standard availability test** per province's domain, only for domains already bound to the web app:

| Test | Request | Passes when | Sites, frequency | Alert (same name, severity 1) |
|---|---|---|---|---|
| `avail-complicequebec-health` | GET https://complicequebec.ca/health | HTTP 200, text `Healthy`, TLS certificate valid 7+ days | East US (Virginia), North Central US (Chicago); every 15 min, retries on | both sites failing in a 15-min window |
| `avail-compliceontario-health` | GET https://compliceontario.ca/health | same | same | same |

Microsoft has no availability test site in Canada; these are the closest. The App Service health check
(`complice-health`, free) already watches `/health` from inside Azure; these tests add what it cannot see: DNS, the
custom domains and their certificates, and reachability from outside. Results: Application Insights
`appi-complice-on`, Availability.

Cost: standard tests are billed per run, **0.00056 USD a run** (Azure retail price API, meter "Standard Web Test
Execution", Canada Central, read 2026-12-14). 2 tests x 2 sites x 2,880 runs (every 15 min, 30 days) = 11,520 runs =
**about 6.50 USD a month** (6.70 in a 31-day month). The brief asked for every 5 minutes from 3 sites with the French
home pages too: 4 tests x 3 sites x 8,640 runs = about 58 USD a month, so it was cut to the two `/health` tests,
every 15 minutes (the longest allowed), from 2 sites. With 1 site, one site's hiccup would page; one test for both
domains would miss a broken domain. Options, by cost:

| Command | Runs a month | About |
|---|---|---|
| `./scripts/azure-monitoring.ps1` (default) | 11,520 | 6.50 USD |
| `... -Locations us-va-ash-azr,us-il-ch1-azr,us-tx-sn1-azr` (3 sites, alert at 2) | 17,280 | 9.70 USD |
| `... -IncludeHomePages` (adds `/fr` of each domain) | 23,040 | 12.90 USD |
| `... -FrequencySeconds 300` (every 5 min) | 34,560 | 19.40 USD |

Director decision 2026-12-14: 2 sites until launch; on launch day switch to 3 sites (alert at 2), about 10 USD a
month, and confirm once that an alert email reaches support@ (stop the app 15 minutes). Classic URL ping tests are free but deprecated
(removed 2028-09-30), so they are not used.

Checked on the real bill 2026-12-20: 0.31 CAD a day (about 9 a month), as planned, so nothing changes. A single "Observability
Agent" charge of 1.07 CAD on 2026-12-14 looks like Azure's alert-investigation assistant (cause not confirmed); it has not come back. If it
does, look at the resource `observabilityagents/default`.

## 10. Monthly cost estimate

All figures are **from memory** (Azure list prices, Canada Central, late 2025), in Canadian dollars, not verified
in this repo or against the Azure price calculator. Check them in the first invoice; the budget alert is the guard.

| Resource | Tier | About per month |
|---|---|---|
| App Service plan | B1 Linux, 1 instance | $18 |
| Azure SQL Database | Basic, 5 DTU, 2 GB | $7 |
| Long-term and geo backup storage | a few GB | $1 |
| Storage account | Standard GRS, a few GB | $1 |
| Key Vault | standard, few operations | under $1 |
| Communication Services email | about $0.35 per 1,000 emails | $1 |
| Log Analytics / Application Insights | under the free 5 GB a month | $0 (cap: at most about $40 if flooded) |
| Metric alerts | 3, plus 2 availability alerts | under $1 |
| Availability tests | 2 standard tests, 2 sites, every 15 min (0.00056 USD a run, retail price read 2026-12-14) | about $9 (6.50 USD) |
| DNS zones (after the domains) | 2 zones | $1.50 |
| Managed certificates | App Service | $0 |
| **Total** | | **about $40** (budget alert set at 50) |

Not Azure: the two `.ca` domains (about $20 a year each) and Stripe fees per payment.

## 11. Go / no-go

Before the **first deploy** (private):

- [ ] `release-check.ps1` said "Ready to release" on the commit, and it is pushed.
- [ ] `az account show` names the right subscription; a payment method is on it.
- [ ] The alert address is a mailbox the owner reads.
- [ ] Provision ran to the end and printed the `azurewebsites.net` address and both senders.

Before **telling anyone the address** (still private, trusted testers):

- [ ] Smoke test (section 7) passed, including the admin page 404 for a non-operator.
- [ ] `X-Robots-Tag: noindex` is on every page.
- [ ] A restore drill passed.
- [ ] A test error reached the alert address (for example stop the app for 15 minutes: the health alert and both
      availability alerts fire, then resolve).

Before **launch** (`-Public`):

- [ ] Lawyer's review done; `docs/legal-review.md` items closed; Québec legal texts (roadmap #32) done.
- [ ] Both domains bound with certificates; each province sends from its own domain (domain script said so).
- [ ] A privacy address per province and `Support:Email` set: no "to be completed" marker on any legal page of either
      site. `Newsletter:MailingAddress` (a PO box) before the first newsletter; `Legal:OperatorNames` optional.
- [ ] Stripe live key stored; one real payment made and refunded.
- [ ] Restore drill passed in the last month; rollback tried once (`-Rollback`, then deploy again).

## 12. Risks before the first deploy

- **Never run.** The scripts were checked by reading and by the PowerShell parser only. Some `az` flags are from
  memory (`sql db str-policy set`, `storage container-rm`, `webapp log config --docker-container-logging`,
  `appservice plan create --number-of-workers`). Run provision in a fresh window, read any error, fix the script,
  and run it again: it is idempotent.
- **AppExecutor-only access is new.** On the laptop the app runs as a database owner; on Azure it can only execute
  procedures. Any procedure that needs more (dynamic SQL, a table read outside a procedure) fails only on Azure.
  The smoke test is the first real test of this; the health check alone is not enough.
- **SQL admin from a personal Microsoft account.** If the owner signs in with a personal account (a guest in the
  directory), `az ad signed-in-user show` and the SQL Entra admin may need the account's directory object; if
  provision fails there, add a work account in the directory as SQL admin.
- **New roles take minutes.** Key Vault and storage roles can take up to 10 minutes to apply: rerun
  `stripe-setup.ps1 -Target Azure` if it cannot write the secrets the first time.
- **Accented values on the command line.** Windows PowerShell 5.1 may garble accented letters passed to `az`
  (for example in `-OperatorName`): check the value on the legal page, or run the script in PowerShell 7.
- **Sign-in keys at rest** are in private blob storage (encrypted by Azure) but not wrapped with a Key Vault key.
  Acceptable for now; adding `ProtectKeysWithAzureKeyVault` is a small app change if a review asks for it.
- **Québec preview.** The Québec site cannot be seen on Azure before `complicequebec.ca` is bound.
