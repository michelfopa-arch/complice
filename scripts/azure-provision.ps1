<#
.SYNOPSIS
  Creates (or brings up to date) everything Complice needs in Azure, in Canada Central. Safe to run again.

.DESCRIPTION
  One resource group with:
  - App Service plan B1 Linux and the web app (.NET 10, Always On, HTTPS only, health check /health, managed identity)
  - Azure SQL server (Microsoft Entra sign-in only, you as admin) and the Complice database (Basic, geo-redundant backups)
  - Storage account: "files" for documents and "dataprotection" for sign-in keys (soft delete, versioning, no public access)
  - Key Vault for the Stripe secrets (read by the web app through its managed identity)
  - Communication Services email with an Azure-managed sender domain (DoNotReply@....azurecomm.net), no DNS needed
  - Log Analytics + Application Insights (daily data cap 0.5 GB), and a monthly budget alert
  - Error alerts by email to -AlertEmail: Azure alerts on server errors and on the /health check, and the app's own
    error email (Operator:Emails is set to -AlertEmail, which also opens the admin page to that sign-in address)
  The web app reaches SQL, storage, email and Key Vault with its managed identity: no passwords anywhere.
  Then run ./scripts/azure-deploy.ps1 to publish the database and the app, and ./scripts/stripe-setup.ps1 -Target Azure.

.EXAMPLE
  az login
  ./scripts/azure-provision.ps1 -AlertEmail you@example.com
#>
param(
    [string]$Prefix = "complice-on",
    [Parameter(Mandatory)] [string]$AlertEmail,
    [int]$MonthlyBudget = 50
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
Write-Host "Subscription $($n.SubscriptionId), signed in as $($me.upn). Web app: $($n.WebApp)" -ForegroundColor DarkGray

Write-Step "Resource providers"
foreach ($ns in "Microsoft.Web", "Microsoft.Sql", "Microsoft.Storage", "Microsoft.KeyVault", "Microsoft.Communication",
                "Microsoft.Insights", "Microsoft.OperationalInsights", "Microsoft.Consumption") {
    Invoke-Az provider register --namespace $ns --wait | Out-Null
}
Invoke-Az extension add --name communication --upgrade | Out-Null
Invoke-Az extension add --name application-insights --upgrade | Out-Null

Write-Step "Resource group $rg"
Invoke-Az group create --name $rg --location $n.Location --tags app=complice | Out-Null

Write-Step "Monitoring"
$workspaceId = Invoke-Az monitor log-analytics workspace create --resource-group $rg --workspace-name $n.LogAnalytics --location $n.Location --retention-time 30 --quota 0.5 --query id -o tsv
$insights = Invoke-Az monitor app-insights component create --app $n.AppInsights --resource-group $rg --location $n.Location --workspace $workspaceId --application-type web --query connectionString -o tsv

Write-Step "App Service plan and web app"
Invoke-Az appservice plan create --name $n.Plan --resource-group $rg --location $n.Location --is-linux --sku B1 | Out-Null
$exists = az webapp show --name $n.WebApp --resource-group $rg --query name -o tsv 2>$null
if (-not $exists) {
    Invoke-Az webapp create --name $n.WebApp --resource-group $rg --plan $n.Plan --runtime "DOTNETCORE:10.0" | Out-Null
}
$principalId = Invoke-Az webapp identity assign --name $n.WebApp --resource-group $rg --query principalId -o tsv
Invoke-Az webapp update --name $n.WebApp --resource-group $rg --https-only true | Out-Null
Invoke-Az webapp config set --name $n.WebApp --resource-group $rg --always-on true --http20-enabled true --min-tls-version 1.2 --ftps-state Disabled | Out-Null
$webScope = Invoke-Az webapp show --name $n.WebApp --resource-group $rg --query id -o tsv
Invoke-Az resource update --ids "$webScope/config/web" --set properties.healthCheckPath=/health | Out-Null

function Grant-Role([string]$assignee, [string]$type, [string]$role, [string]$scope) {
    $has = az role assignment list --assignee $assignee --role $role --scope $scope --query "[0].id" -o tsv 2>$null
    if (-not $has) { Invoke-Az role assignment create --assignee-object-id $assignee --assignee-principal-type $type --role $role --scope $scope | Out-Null }
}

Write-Step "Storage account $($n.Storage)"
Invoke-Az storage account create --name $n.Storage --resource-group $rg --location $n.Location --sku Standard_LRS --kind StorageV2 --min-tls-version TLS1_2 --allow-blob-public-access false --https-only true | Out-Null
Invoke-Az storage account blob-service-properties update --account-name $n.Storage --resource-group $rg --enable-delete-retention true --delete-retention-days 30 --enable-container-delete-retention true --container-delete-retention-days 30 --enable-versioning true | Out-Null
$storageScope = Invoke-Az storage account show --name $n.Storage --resource-group $rg --query id -o tsv
$storageKey = Invoke-Az storage account keys list --account-name $n.Storage --resource-group $rg --query "[0].value" -o tsv
foreach ($container in "files", "dataprotection") {
    Invoke-Az storage container create --name $container --account-name $n.Storage --account-key $storageKey | Out-Null
}
Grant-Role $principalId "ServicePrincipal" "Storage Blob Data Contributor" $storageScope

Write-Step "Key Vault $($n.KeyVault)"
$vaultExists = az keyvault show --name $n.KeyVault --resource-group $rg --query name -o tsv 2>$null
if (-not $vaultExists) {
    Invoke-Az keyvault create --name $n.KeyVault --resource-group $rg --location $n.Location --enable-rbac-authorization true --retention-days 90 | Out-Null
}
$vaultScope = Invoke-Az keyvault show --name $n.KeyVault --resource-group $rg --query id -o tsv
Grant-Role $me.id "User" "Key Vault Secrets Officer" $vaultScope
Grant-Role $principalId "ServicePrincipal" "Key Vault Secrets User" $vaultScope

Write-Step "Azure SQL $($n.SqlServer) / $($n.Database)"
$sqlExists = az sql server show --name $n.SqlServer --resource-group $rg --query name -o tsv 2>$null
if (-not $sqlExists) {
    Invoke-Az sql server create --name $n.SqlServer --resource-group $rg --location $n.Location --enable-ad-only-auth `
        --external-admin-principal-type User --external-admin-name $me.upn --external-admin-sid $me.id --minimal-tls-version 1.2 | Out-Null
}
Invoke-Az sql server firewall-rule create --server $n.SqlServer --resource-group $rg --name AllowAzureServices --start-ip-address 0.0.0.0 --end-ip-address 0.0.0.0 | Out-Null
$dbExists = az sql db show --server $n.SqlServer --resource-group $rg --name $n.Database --query name -o tsv 2>$null
if (-not $dbExists) {
    Invoke-Az sql db create --server $n.SqlServer --resource-group $rg --name $n.Database --edition Basic --capacity 5 --backup-storage-redundancy Geo | Out-Null
}
# Long-term backups (brief): weekly for 5 weeks, monthly for 12 months, yearly for 7 years.
Invoke-Az sql db ltr-policy set --server $n.SqlServer --resource-group $rg --database $n.Database --weekly-retention P5W --monthly-retention P12M --yearly-retention P7Y --week-of-year 1 | Out-Null

Write-Step "Email (Communication Services, Azure-managed domain)"
$emailExists = az communication email show --name $n.EmailService --resource-group $rg --query name -o tsv 2>$null
if (-not $emailExists) {
    Invoke-Az communication email create --name $n.EmailService --resource-group $rg --location global --data-location Canada | Out-Null
}
$domainExists = az communication email domain show --domain-name AzureManagedDomain --email-service-name $n.EmailService --resource-group $rg --query name -o tsv 2>$null
if (-not $domainExists) {
    Invoke-Az communication email domain create --domain-name AzureManagedDomain --email-service-name $n.EmailService --resource-group $rg --location global --domain-management AzureManaged | Out-Null
}
$domain = Invoke-Az communication email domain show --domain-name AzureManagedDomain --email-service-name $n.EmailService --resource-group $rg -o json | ConvertFrom-Json
$acsExists = az communication show --name $n.Communication --resource-group $rg --query name -o tsv 2>$null
if (-not $acsExists) {
    Invoke-Az communication create --name $n.Communication --resource-group $rg --location global --data-location Canada --linked-domains $domain.id | Out-Null
}
$acs = Invoke-Az communication show --name $n.Communication --resource-group $rg -o json | ConvertFrom-Json
Grant-Role $principalId "ServicePrincipal" "Communication and Email Service Owner" $acs.id
$fromAddress = "DoNotReply@$($domain.mailFromSenderDomain)"

Write-Step "Web app settings"
$baseUrl = "https://$($n.WebApp).azurewebsites.net"
# Once azure-domain.ps1 has moved the site and the sender to the custom domain, keep them on a rerun.
$current = @(az webapp config appsettings list --name $n.WebApp --resource-group $rg -o json --only-show-errors 2>$null | ConvertFrom-Json)
$currentBase = ($current | Where-Object name -eq "Jurisdictions__BaseUrls__ON" | Select-Object -First 1).value
$currentFrom = ($current | Where-Object name -eq "Email__FromAddress" | Select-Object -First 1).value
if ($currentBase -and $currentBase -notlike "*.azurewebsites.net") { $baseUrl = $currentBase }
if ($currentFrom -and $currentFrom -notlike "*.azurecomm.net") { $fromAddress = $currentFrom }
$settings = @(
    "ASPNETCORE_ENVIRONMENT=Production",
    "ASPNETCORE_FORWARDEDHEADERS_ENABLED=true",
    "APPLICATIONINSIGHTS_CONNECTION_STRING=$insights",
    "Storage__Provider=AzureBlob",
    "Storage__BlobServiceUri=https://$($n.Storage).blob.core.windows.net",
    "Storage__BlobContainer=files",
    "DataProtection__BlobUri=https://$($n.Storage).blob.core.windows.net/dataprotection/keys.xml",
    "Email__Provider=AzureCommunicationServices",
    "Email__AcsEndpoint=https://$($acs.hostName)",
    "Email__FromAddress=$fromAddress",
    "Jurisdictions__BaseUrls__ON=$baseUrl",
    "Operator__Emails__0=$AlertEmail",
    "Stripe__SecretKey=@Microsoft.KeyVault(VaultName=$($n.KeyVault);SecretName=StripeSecretKey)",
    "Stripe__WebhookSecret=@Microsoft.KeyVault(VaultName=$($n.KeyVault);SecretName=StripeWebhookSecret)"
)
Invoke-Az webapp config appsettings set --name $n.WebApp --resource-group $rg --settings @settings | Out-Null
$connection = "Server=tcp:$($n.SqlServer).database.windows.net,1433;Database=$($n.Database);Authentication=Active Directory Managed Identity;Encrypt=True;TrustServerCertificate=False;Connection Timeout=60"
Invoke-Az webapp config connection-string set --name $n.WebApp --resource-group $rg --connection-string-type SQLAzure --settings "Complice=$connection" | Out-Null

Write-Step "Error alerts (to $AlertEmail)"
# The app emails new errors itself (roadmap #19, Operator:Emails above). These two Azure alerts also work when the
# app or its database is down, when it cannot send anything: server errors, and the /health check failing.
$actionGroup = Invoke-Az monitor action-group create --name $n.ActionGroup --resource-group $rg --short-name complice `
    --action email operator $AlertEmail --query id -o tsv
Invoke-Az monitor metrics alert create --name "complice-server-errors" --resource-group $rg --scopes $webScope `
    --condition "total Http5xx > 5" --window-size 15m --evaluation-frequency 5m --severity 2 --action $actionGroup `
    --description "More than 5 server errors (HTTP 5xx) in 15 minutes. Details: the admin page, or Application Insights." | Out-Null
Invoke-Az monitor metrics alert create --name "complice-health" --resource-group $rg --scopes $webScope `
    --condition "avg HealthCheckStatus < 100" --window-size 15m --evaluation-frequency 5m --severity 1 --action $actionGroup `
    --description "The /health check (app and database) failed during the last 15 minutes." | Out-Null

Write-Step "Monthly budget alert ($MonthlyBudget CAD-equivalent, to $AlertEmail)"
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
Write-Host "Emails will come from $fromAddress"
Write-Host "Next: ./scripts/azure-deploy.ps1, then ./scripts/stripe-setup.ps1 -Target Azure"
