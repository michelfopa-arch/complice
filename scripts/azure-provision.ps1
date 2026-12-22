<#
.SYNOPSIS
  Creates (or brings up to date) everything Complice needs in Azure, in Canada Central. Safe to run again.

.DESCRIPTION
  One resource group with:
  - App Service plan B1 Linux, one instance, and the web app (.NET 10, Always On, HTTPS only, health check /health,
    system-assigned managed identity). One instance on purpose: the background workers (email outbox, reminders,
    trial emails, newsletter, retention, monitoring) must run once. B1 cannot scale out by itself.
  - Azure SQL server (Microsoft Entra sign-in only, you as admin) and the Complice database (Basic, geo-redundant
    backups, 7 days of point-in-time restore, long-term backups 5 weeks / 3 months, no yearly copy). The firewall lets in
    the web app's outbound addresses only (and, during a script run, this laptop).
  - Storage account (geo-redundant, inside Canada): "files" for documents and "dataprotection" for sign-in keys
    (soft delete 30 days, versioning with old versions deleted after 30 days, no public access)
  - Key Vault for the Stripe secrets (read by the web app through its managed identity)
  - Communication Services email with an Azure-managed sender domain (DoNotReply@....azurecomm.net), no DNS needed.
    Both provinces send from it until scripts/azure-domain.ps1 gives each province its own domain: a Quebec email
    never comes from the Ontario domain.
  - Log Analytics + Application Insights (30 days, daily data cap 0.5 GB), and a monthly budget alert
  - Alerts by email to -AlertEmail: server errors, the /health check, database load; plus the app's own error email
    (Operator:Emails opens the admin page to that sign-in address only: -OperatorEmail, else the current setting,
    else -AlertEmail; so changing the alert address never changes who can open the admin page)
  - Uptime checks from US test sites on each province's domain (scripts/azure-monitoring.ps1), alerting the same address
  - Azure OpenAI in Canada East for the support agent's drafts (scripts/azure-ai.ps1; roadmap #80): pay per use,
    key-less. The mailbox side needs the owner once: scripts/azure-support-mailbox.ps1
  The web app reaches SQL, storage, email, Key Vault and Azure OpenAI with its managed identity: no passwords anywhere.

  The site stays private: Seo__NoIndex=true makes every page ask search engines not to list it. Run again with
  -Public only at launch (after the lawyer's review and the domains).

  Then run ./scripts/azure-deploy.ps1 to publish the database and the app, and ./scripts/stripe-setup.ps1 -Target Azure.

.EXAMPLE
  az login
  ./scripts/azure-provision.ps1 -AlertEmail you@example.com
  ./scripts/azure-provision.ps1 -AlertEmail you@example.com -OperatorName "9999-9999 Quebec Inc." -MailingAddress "PO Box 1, Toronto ON"
  ./scripts/azure-provision.ps1 -AlertEmail you@example.com -Public     # launch day only
#>
param(
    [string]$Prefix = "complice-on",
    [Parameter(Mandatory)] [string]$AlertEmail,
    [int]$MonthlyBudget = 50,
    [string]$SupportEmail,     # contact-form notices; default: the current setting, else -AlertEmail
    [string]$OperatorEmail,    # the admin sign-in address (Operator:Emails); default: the current setting, else -AlertEmail
    [string]$OperatorName,     # Legal:OperatorName, only in the terms' "Who we are" line (per province: app setting Legal__OperatorNames__QC/ON); kept when not given
    [string]$MailingAddress,   # Newsletter:MailingAddress (CASL): only in newsletter and tool-result emails, never on the pages; both stay off until it is set
    [switch]$LegalReviewed,    # Legal:Reviewed=true once the lawyer has reviewed the texts
    [switch]$Public            # launch: lets search engines list the site
)

$ErrorActionPreference = "Stop"
. (Join-Path $PSScriptRoot "azure/AzureNames.ps1")

function Invoke-Az {
    $output = az @args --only-show-errors 2>&1
    if ($LASTEXITCODE -ne 0) { throw "az $($args -join ' ') failed:`n$output" }
    return ($output | Out-String).Trim()
}
function Write-Step([string]$text) { Write-Host "`n== $text" -ForegroundColor Cyan }

$n = Get-CompliceAzureNames -Prefix $Prefix
$rg = $n.ResourceGroup
$me = Invoke-Az ad signed-in-user show --query "{id:id, upn:userPrincipalName}" -o json | ConvertFrom-Json
Write-Host "Subscription $($n.SubscriptionId). Web app: $($n.WebApp)" -ForegroundColor DarkGray

Write-Step "Resource providers"
foreach ($ns in "Microsoft.Web", "Microsoft.Sql", "Microsoft.Storage", "Microsoft.KeyVault", "Microsoft.Communication",
                "Microsoft.Insights", "Microsoft.OperationalInsights", "Microsoft.Consumption", "Microsoft.AlertsManagement") {
    Invoke-Az provider register --namespace $ns --wait | Out-Null
}
Invoke-Az extension add --name communication --upgrade | Out-Null
Invoke-Az extension add --name application-insights --upgrade | Out-Null

Write-Step "Resource group $rg"
Invoke-Az group create --name $rg --location $n.Location --tags app=complice | Out-Null

Write-Step "Monitoring"
$workspaceId = Invoke-Az monitor log-analytics workspace create --resource-group $rg --workspace-name $n.LogAnalytics --location $n.Location --retention-time 30 --quota 0.5 --query id -o tsv
$insights = Invoke-Az monitor app-insights component create --app $n.AppInsights --resource-group $rg --location $n.Location --workspace $workspaceId --application-type web --query connectionString -o tsv

Write-Step "App Service plan and web app (one instance)"
$planExists = Invoke-AzQuiet appservice plan show --name $n.Plan --resource-group $rg --query name -o tsv --only-show-errors
if (-not $planExists) {
    Invoke-Az appservice plan create --name $n.Plan --resource-group $rg --location $n.Location --is-linux --sku B1 --number-of-workers 1 | Out-Null
}
Invoke-Az appservice plan update --name $n.Plan --resource-group $rg --number-of-workers 1 | Out-Null
$exists = Invoke-AzQuiet webapp show --name $n.WebApp --resource-group $rg --query name -o tsv --only-show-errors
if (-not $exists) {
    Invoke-Az webapp create --name $n.WebApp --resource-group $rg --plan $n.Plan --runtime "DOTNETCORE:10.0" | Out-Null
}
$principalId = Invoke-Az webapp identity assign --name $n.WebApp --resource-group $rg --query principalId -o tsv
Invoke-Az webapp update --name $n.WebApp --resource-group $rg --https-only true | Out-Null
Invoke-Az webapp config set --name $n.WebApp --resource-group $rg --always-on true --http20-enabled true --min-tls-version 1.2 --ftps-state Disabled | Out-Null
# Security review L2: no publishing with basic-auth (SCM or FTP) credentials; deploys sign in with Entra (GitHub OIDC).
foreach ($kind in "scm", "ftp") {
    Invoke-Az resource update --resource-group $rg --name $kind --namespace Microsoft.Web --resource-type basicPublishingCredentialsPolicies --parent "sites/$($n.WebApp)" --set properties.allow=false | Out-Null
}
$webScope = Invoke-Az webapp show --name $n.WebApp --resource-group $rg --query id -o tsv
Invoke-Az resource update --ids "$webScope/config/web" --set properties.healthCheckPath=/health | Out-Null
# Console output kept a few days on the instance, for "az webapp log tail" when a deploy does not start.
Invoke-Az webapp log config --name $n.WebApp --resource-group $rg --docker-container-logging filesystem | Out-Null

function Grant-Role([string]$assignee, [string]$type, [string]$role, [string]$scope) {
    $has = Invoke-AzQuiet role assignment list --assignee $assignee --role $role --scope $scope --query "[0].id" -o tsv --only-show-errors
    if (-not $has) { Invoke-Az role assignment create --assignee-object-id $assignee --assignee-principal-type $type --role $role --scope $scope | Out-Null }
}

Write-Step "Storage account $($n.Storage)"
$storageExists = Invoke-AzQuiet storage account show --name $n.Storage --resource-group $rg --query name -o tsv --only-show-errors
if (-not $storageExists) {
    Invoke-Az storage account create --name $n.Storage --resource-group $rg --location $n.Location --sku Standard_GRS --kind StorageV2 --min-tls-version TLS1_2 --allow-blob-public-access false --https-only true | Out-Null
}
# Geo-redundant: the copy lives in the paired region, Canada East, so files never leave Canada.
# Microsoft Entra sign-in only (the app's managed identity, "az ... --auth-mode login" in the scripts): the account
# keys and SAS signed with them are refused. In the portal, browse the containers with "Microsoft Entra user account".
Invoke-Az storage account update --name $n.Storage --resource-group $rg --sku Standard_GRS --min-tls-version TLS1_2 --allow-blob-public-access false --https-only true --allow-shared-key-access false | Out-Null
Invoke-Az storage account blob-service-properties update --account-name $n.Storage --resource-group $rg --enable-delete-retention true --delete-retention-days 30 --enable-container-delete-retention true --container-delete-retention-days 30 --enable-versioning true | Out-Null
# Versioning keeps every old version forever unless a rule removes it: a deleted document must really go
# (account closure, retention). Old versions are deleted 30 days after they stop being current.
$policy = @{
    rules = @(@{
        enabled = $true; name = "delete-old-versions"; type = "Lifecycle"
        definition = @{
            actions = @{ version = @{ delete = @{ daysAfterCreationGreaterThan = 30 } } }
            filters = @{ blobTypes = @("blockBlob") }
        }
    })
} | ConvertTo-Json -Depth 8 -Compress
$policyFile = New-TemporaryFile
Set-Content -Path $policyFile -Value $policy -Encoding ascii
Invoke-Az storage account management-policy create --account-name $n.Storage --resource-group $rg --policy "@$policyFile" | Out-Null
Remove-Item $policyFile
$storageScope = Invoke-Az storage account show --name $n.Storage --resource-group $rg --query id -o tsv
Grant-Role $principalId "ServicePrincipal" "Storage Blob Data Contributor" $storageScope
# "media": marketing videos, recordings and print files (not used by the app; Git keeps only small files).
foreach ($container in "files", "dataprotection", "media") {
    # Through Azure (management plane): no storage key is read or printed.
    $has = (Invoke-Az storage container-rm exists --name $container --storage-account $n.Storage --resource-group $rg -o json | ConvertFrom-Json).exists
    if (-not $has) {
        Invoke-Az storage container-rm create --name $container --storage-account $n.Storage --resource-group $rg --public-access off | Out-Null
    }
}
# The signed-in person (the team, through az login) uploads and reads marketing media; the app never sees it.
Grant-Role $me.id "User" "Storage Blob Data Contributor" "$storageScope/blobServices/default/containers/media"

Write-Step "Key Vault $($n.KeyVault)"
$vaultExists = Invoke-AzQuiet keyvault show --name $n.KeyVault --resource-group $rg --query name -o tsv --only-show-errors
if (-not $vaultExists) {
    Invoke-Az keyvault create --name $n.KeyVault --resource-group $rg --location $n.Location --enable-rbac-authorization true --retention-days 90 --enable-purge-protection true | Out-Null
}
$vaultScope = Invoke-Az keyvault show --name $n.KeyVault --resource-group $rg --query id -o tsv
Grant-Role $me.id "User" "Key Vault Secrets Officer" $vaultScope
Grant-Role $principalId "ServicePrincipal" "Key Vault Secrets User" $vaultScope
# The sign-in keys of the app (container "dataprotection") are stored wrapped by this RSA key: reading the blob alone
# is not enough to use them. The app may only wrap and unwrap with it (Crypto User on this key, not on the vault).
$wrappingKey = "DataProtectionKey"
Grant-Role $me.id "User" "Key Vault Crypto Officer" $vaultScope
$keyExists = Invoke-AzQuiet keyvault key show --vault-name $n.KeyVault --name $wrappingKey --query key.kid -o tsv --only-show-errors
if (-not $keyExists) {
    # A role just granted can take a few minutes to apply: try again for up to 5 minutes.
    for ($try = 1; -not $keyExists; $try++) {
        $keyExists = Invoke-AzQuiet keyvault key create --vault-name $n.KeyVault --name $wrappingKey --kty RSA --size 3072 --ops wrapKey unwrapKey --query key.kid -o tsv --only-show-errors
        if (-not $keyExists) {
            if ($try -ge 20) { throw "Could not create the key $wrappingKey in $($n.KeyVault) (role Key Vault Crypto Officer not applied yet?). Run the script again in a few minutes." }
            Start-Sleep -Seconds 15
        }
    }
}
Grant-Role $principalId "ServicePrincipal" "Key Vault Crypto User" "$vaultScope/keys/$wrappingKey"
$vaultUri = (Invoke-Az keyvault show --name $n.KeyVault --resource-group $rg --query properties.vaultUri -o tsv).TrimEnd('/')

Write-Step "Azure SQL $($n.SqlServer) / $($n.Database)"
$sqlExists = Invoke-AzQuiet sql server show --name $n.SqlServer --resource-group $rg --query name -o tsv --only-show-errors
if (-not $sqlExists) {
    Invoke-Az sql server create --name $n.SqlServer --resource-group $rg --location $n.SqlLocation --enable-ad-only-auth `
        --external-admin-principal-type User --external-admin-name $me.upn --external-admin-sid $me.id --minimal-tls-version 1.2 | Out-Null
}
$dbExists = Invoke-AzQuiet sql db show --server $n.SqlServer --resource-group $rg --name $n.Database --query name -o tsv --only-show-errors
if (-not $dbExists) {
    Invoke-Az sql db create --server $n.SqlServer --resource-group $rg --name $n.Database --edition Basic --capacity 5 --backup-storage-redundancy Geo | Out-Null
}
# Point-in-time restore: 7 days (the most Basic allows). Long-term backups: weekly 5 weeks, monthly 3 months, no
# yearly copy (PT0S turns it off), as the privacy policy says ("up to 3 months"). Director decision 2026-12-22 (Law 25
# s. 23, destroy when the purpose is met; was monthly 12 months and yearly 7 years).
Invoke-Az sql db str-policy set --server $n.SqlServer --resource-group $rg --name $n.Database --retention-days 7 | Out-Null
Invoke-Az sql db ltr-policy set --server $n.SqlServer --resource-group $rg --name $n.Database --weekly-retention P5W --monthly-retention P3M --yearly-retention PT0S | Out-Null

# Firewall: the web app's outbound addresses only, not "all Azure services" (which lets in any Azure customer's
# resources). The list changes only if the plan changes tier: run this script again after such a change.
$outbound = @((Invoke-Az webapp show --name $n.WebApp --resource-group $rg --query possibleOutboundIpAddresses -o tsv) -split ',' |
    ForEach-Object { $_.Trim() } | Where-Object { $_ } | Sort-Object -Unique)
if ($outbound.Count -eq 0) { throw "Could not read the web app's outbound addresses." }
$rules = @(Invoke-Az sql server firewall-rule list --server $n.SqlServer --resource-group $rg -o json | ConvertFrom-AzJsonList)
foreach ($rule in $rules) {
    $stale = ($rule.name -like "webapp-out-*" -and $outbound -notcontains $rule.startIpAddress) -or $rule.name -eq "AllowAzureServices"
    if ($stale) { Invoke-Az sql server firewall-rule delete --server $n.SqlServer --resource-group $rg --name $rule.name | Out-Null }
}
foreach ($ip in $outbound) {
    $name = "webapp-out-" + ($ip -replace '\.', '-')
    if (-not ($rules | Where-Object { $_.name -eq $name })) {
        Invoke-Az sql server firewall-rule create --server $n.SqlServer --resource-group $rg --name $name --start-ip-address $ip --end-ip-address $ip | Out-Null
    }
}

Write-Step "Email (Communication Services, Azure-managed domain)"
$emailExists = Invoke-AzQuiet communication email show --name $n.EmailService --resource-group $rg --query name -o tsv --only-show-errors
if (-not $emailExists) {
    Invoke-Az communication email create --name $n.EmailService --resource-group $rg --location global --data-location Canada | Out-Null
}
$domainExists = Invoke-AzQuiet communication email domain show --domain-name AzureManagedDomain --email-service-name $n.EmailService --resource-group $rg --query name -o tsv --only-show-errors
if (-not $domainExists) {
    Invoke-Az communication email domain create --domain-name AzureManagedDomain --email-service-name $n.EmailService --resource-group $rg --location global --domain-management AzureManaged | Out-Null
}
$domain = Invoke-Az communication email domain show --domain-name AzureManagedDomain --email-service-name $n.EmailService --resource-group $rg -o json | ConvertFrom-Json
$acsExists = Invoke-AzQuiet communication show --name $n.Communication --resource-group $rg --query name -o tsv --only-show-errors
if (-not $acsExists) {
    Invoke-Az communication create --name $n.Communication --resource-group $rg --location global --data-location Canada --linked-domains $domain.id | Out-Null
}
$acs = Invoke-Az communication show --name $n.Communication --resource-group $rg -o json | ConvertFrom-Json
Grant-Role $principalId "ServicePrincipal" "Communication and Email Service Owner" $acs.id
$azureSender = "DoNotReply@$($domain.mailFromSenderDomain)"

Write-Step "Web app settings"
# Values that azure-domain.ps1 or an earlier run set are kept: the site address and sender of each province once on
# its own domain, the legal and support settings, and whether the site is public.
$current = @(Invoke-AzQuiet webapp config appsettings list --name $n.WebApp --resource-group $rg -o json --only-show-errors | ConvertFrom-AzJsonList)
function Get-Current([string]$name) { ($current | Where-Object name -eq $name | Select-Object -First 1).value }
function Get-Sender([string]$name) {
    $value = Get-Current $name
    if ($value -and $value -notlike "*.azurecomm.net") { return $value }
    return $azureSender
}

$baseUrl = Get-Current "Jurisdictions__BaseUrls__ON"
if (-not $baseUrl -or $baseUrl -like "*.azurewebsites.net") { $baseUrl = "https://$($n.WebApp).azurewebsites.net" }
if (-not $SupportEmail) { $SupportEmail = Get-Current "Support__Email" }
if (-not $SupportEmail) { $SupportEmail = $AlertEmail }
if (-not $OperatorEmail) { $OperatorEmail = Get-Current "Operator__Emails__0" }
if (-not $OperatorEmail) { $OperatorEmail = $AlertEmail }
$noIndex = if ($Public) { "false" } elseif (Get-Current "Seo__NoIndex") { Get-Current "Seo__NoIndex" } else { "true" }

$settings = @(
    "ASPNETCORE_ENVIRONMENT=Production",
    "ASPNETCORE_FORWARDEDHEADERS_ENABLED=true",
    "APPLICATIONINSIGHTS_CONNECTION_STRING=$insights",
    "Storage__Provider=AzureBlob",
    "Storage__BlobServiceUri=https://$($n.Storage).blob.core.windows.net",
    "Storage__BlobContainer=files",
    "DataProtection__BlobUri=https://$($n.Storage).blob.core.windows.net/dataprotection/keys.xml",
    # Without a version: new keys are wrapped with the key's latest version; each stored key names the version it used.
    "DataProtection__KeyVaultKeyUri=$vaultUri/keys/$wrappingKey",
    "Email__Provider=AzureCommunicationServices",
    "Email__AcsEndpoint=https://$($acs.hostName)",
    # The default sender (operator emails) and one per province, so no province ever falls back to another's domain.
    "Email__FromAddress=$(Get-Sender 'Email__FromAddress')",
    "Email__FromAddresses__ON=$(Get-Sender 'Email__FromAddresses__ON')",
    "Email__FromAddresses__QC=$(Get-Sender 'Email__FromAddresses__QC')",
    "Jurisdictions__BaseUrls__ON=$baseUrl",
    "Operator__Emails__0=$OperatorEmail",
    "Support__Email=$SupportEmail",
    "Seo__NoIndex=$noIndex"
)
if ($OperatorName) { $settings += "Legal__OperatorName=$OperatorName" }
if ($MailingAddress) { $settings += "Newsletter__MailingAddress=$MailingAddress" }
if ($LegalReviewed) { $settings += "Legal__Reviewed=true" }

# Stripe: Key Vault references only once scripts/stripe-setup.ps1 -Target Azure has stored the secrets. A reference
# to a missing secret would reach the app as the literal text "@Microsoft.KeyVault(...)", which looks like a key.
$secrets = @(Invoke-AzQuiet keyvault secret list --vault-name $n.KeyVault --query "[].name" -o tsv --only-show-errors)
if ($secrets -contains "StripeSecretKey" -and $secrets -contains "StripeWebhookSecret") {
    $settings += "Stripe__SecretKey=@Microsoft.KeyVault(VaultName=$($n.KeyVault);SecretName=StripeSecretKey)"
    $settings += "Stripe__WebhookSecret=@Microsoft.KeyVault(VaultName=$($n.KeyVault);SecretName=StripeWebhookSecret)"
}
else {
    Write-Host "  Stripe is not set up in Key Vault yet: payments stay off until ./scripts/stripe-setup.ps1 -Target Azure." -ForegroundColor DarkGray
}
# Through a JSON file: az is a .cmd on Windows, and cmd.exe breaks values holding ";" or "(" (the Key Vault references).
$settingsFile = Join-Path ([IO.Path]::GetTempPath()) "complice-settings-$([guid]::NewGuid().ToString('N')).json"
$settingsJson = ConvertTo-Json @($settings | ForEach-Object {
    $i = $_.IndexOf("=")
    @{ name = $_.Substring(0, $i); value = $_.Substring($i + 1); slotSetting = $false }
}) -Depth 3
[IO.File]::WriteAllText($settingsFile, $settingsJson, (New-Object Text.UTF8Encoding($false)))
try { Invoke-Az webapp config appsettings set --name $n.WebApp --resource-group $rg --settings "@$settingsFile" | Out-Null }
finally { Remove-Item $settingsFile -ErrorAction SilentlyContinue }
$connection = "Server=tcp:$($n.SqlServer).database.windows.net,1433;Database=$($n.Database);Authentication=Active Directory Managed Identity;Encrypt=True;TrustServerCertificate=False;Connection Timeout=60"
Invoke-Az webapp config connection-string set --name $n.WebApp --resource-group $rg --connection-string-type SQLAzure --settings "Complice=$connection" | Out-Null

Write-Step "Alerts (to the alert address)"
# The app emails new errors itself (roadmap #19, Operator:Emails above). These Azure alerts also work when the
# app or its database is down, when it cannot send anything.
$actionGroup = Invoke-Az monitor action-group create --name $n.ActionGroup --resource-group $rg --short-name complice `
    --action email operator $AlertEmail --query id -o tsv
Invoke-Az monitor metrics alert create --name "complice-server-errors" --resource-group $rg --scopes $webScope `
    --condition "total Http5xx > 5" --window-size 15m --evaluation-frequency 5m --severity 2 --action $actionGroup `
    --description "More than 5 server errors (HTTP 5xx) in 15 minutes. Details: the admin page, or Application Insights." | Out-Null
Invoke-Az monitor metrics alert create --name "complice-health" --resource-group $rg --scopes $webScope `
    --condition "avg HealthCheckStatus < 100" --window-size 15m --evaluation-frequency 5m --severity 1 --action $actionGroup `
    --description "The /health check (app and database) failed during the last 15 minutes." | Out-Null
$dbScope = Invoke-Az sql db show --server $n.SqlServer --resource-group $rg --name $n.Database --query id -o tsv
Invoke-Az monitor metrics alert create --name "complice-database-load" --resource-group $rg --scopes $dbScope `
    --condition "avg dtu_consumption_percent > 90" --window-size 30m --evaluation-frequency 15m --severity 3 --action $actionGroup `
    --description "The database (Basic, 5 DTU) was above 90% for 30 minutes: pages get slow. Consider Standard S0." | Out-Null

Write-Step "Uptime checks from outside (scripts/azure-monitoring.ps1)"
# Availability tests on each province's domain once it is bound, alerting the same action group. Run that script
# alone to change sites or frequency; its defaults are kept here so both runs give the same result.
& (Join-Path $PSScriptRoot "azure-monitoring.ps1") -Prefix $Prefix

Write-Step "Azure OpenAI for the support agent's drafts (scripts/azure-ai.ps1)"
# Canada East, regional Standard deployment, key-less (the web app's identity has a role on it). Pay per use only.
& (Join-Path $PSScriptRoot "azure-ai.ps1") -Prefix $Prefix

Write-Step "Monthly budget alert ($MonthlyBudget in the subscription's currency)"
$start = (Get-Date -Day 1).ToString("yyyy-MM-01")
$budget = @{
    properties = @{
        category = "Cost"; amount = $MonthlyBudget; timeGrain = "Monthly"
        timePeriod = @{ startDate = $start; endDate = (Get-Date -Day 1).AddYears(10).ToString("yyyy-MM-01") }
        notifications = @{
            actual80 = @{ enabled = $true; operator = "GreaterThan"; threshold = 80; contactEmails = @($AlertEmail); thresholdType = "Actual" }
            forecast100 = @{ enabled = $true; operator = "GreaterThan"; threshold = 100; contactEmails = @($AlertEmail); thresholdType = "Forecasted" }
        }
    }
} | ConvertTo-Json -Depth 6 -Compress
$budgetFile = New-TemporaryFile
Set-Content -Path $budgetFile -Value $budget -Encoding ascii
Invoke-Az rest --method put --url "https://management.azure.com/subscriptions/$($n.SubscriptionId)/resourceGroups/$rg/providers/Microsoft.Consumption/budgets/complice-monthly?api-version=2023-05-01" --body "@$budgetFile" | Out-Null
Remove-Item $budgetFile

Write-Host "`nAzure is ready: $baseUrl" -ForegroundColor Green
Write-Host "Emails come from $(Get-Sender 'Email__FromAddresses__ON') (Ontario) and $(Get-Sender 'Email__FromAddresses__QC') (Quebec)"
Write-Host "Search engines: $(if ($noIndex -eq 'true') { 'asked not to list the site (private)' } else { 'allowed (public)' })"
Write-Host "Next: ./scripts/azure-deploy.ps1, then ./scripts/stripe-setup.ps1 -Target Azure"
