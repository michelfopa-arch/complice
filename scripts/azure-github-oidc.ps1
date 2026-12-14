<#
.SYNOPSIS
  Lets GitHub Actions deploy Complice to Azure without any stored password (OpenID Connect). Safe to run again.

.DESCRIPTION
  Run once, after scripts/azure-provision.ps1, with az and gh signed in (az login; gh auth login):
  1. An app registration and service principal "complice-github-deploy" in Microsoft Entra ID, with federated
     credentials: GitHub can sign in as it from the repository's "production" environment (what
     .github/workflows/deploy.yml uses), from the main branch, and from tags v* (the last one needs flexible
     federated credentials; a warning is shown if the tenant does not offer them: the environment covers releases).
  2. Its Azure rights, nothing more:
     - Website Contributor on the web app (deploy the package, restart);
     - "Complice SQL firewall (deploy)", a custom role on the SQL server: read the server and its databases and add or
       remove firewall rules (the deploy lets its runner in for the publish only).
  3. A database user for it in the Complice database, member of db_owner: publishing a DACPAC changes the schema.
     Created with your Microsoft Entra sign-in (you are the SQL admin); this laptop is let through the SQL firewall
     for that statement only.
  4. The GitHub environment "production" and the repository variables AZURE_CLIENT_ID, AZURE_TENANT_ID and
     AZURE_SUBSCRIPTION_ID (identifiers, not secrets), and DEPLOY_MODE=auto when it is not set yet.
  Prints no token, password or key: none is created.

.EXAMPLE
  az login
  gh auth login
  ./scripts/azure-github-oidc.ps1
#>
param(
    [string]$Prefix = "complice-on",
    [string]$Repository = "michelfopa-arch/complice",
    [string]$AppName = "complice-github-deploy",
    [string]$Environment = "production"
)

$ErrorActionPreference = "Stop"
. (Join-Path $PSScriptRoot "azure/AzureNames.ps1")
. (Join-Path $PSScriptRoot "azure/AzureSql.ps1")

function Write-Step([string]$text) { Write-Host "`n== $text" -ForegroundColor Cyan }

# Writes JSON to a temporary file for "az ... @file": Windows PowerShell 5.1 mangles quotes passed to native commands.
function New-JsonFile($Object) {
    $file = Join-Path ([IO.Path]::GetTempPath()) "complice-oidc-$([guid]::NewGuid().ToString('N')).json"
    [IO.File]::WriteAllText($file, ($Object | ConvertTo-Json -Depth 6), (New-Object Text.UTF8Encoding($false)))
    return $file
}

# Runs gh; its stderr is relaxed for the call (Windows PowerShell 5.1 would stop on any stderr line, see Invoke-AzQuiet).
function Invoke-Gh {
    $saved = $ErrorActionPreference
    $ErrorActionPreference = "Continue"
    try { $output = gh @args 2>&1 } finally { $ErrorActionPreference = $saved }
    if ($LASTEXITCODE -ne 0) { throw "gh $($args[0..1] -join ' ') ... failed:`n$output" }
    return ($output | Out-String).Trim()
}

if (-not (Get-Command gh -ErrorAction SilentlyContinue)) { throw "The GitHub CLI (gh) is missing: winget install GitHub.cli, then gh auth login." }
try { Invoke-Gh auth status | Out-Null } catch { throw "Not signed in to GitHub. Run: gh auth login" }

$n = Get-CompliceAzureNames -Prefix $Prefix
$rg = $n.ResourceGroup
$tenantId = Invoke-AzChecked account show --query tenantId -o tsv
Write-Host "Subscription $($n.SubscriptionId), repository $Repository" -ForegroundColor DarkGray

# ---- 1. App registration, service principal, federated credentials
Write-Step "App registration $AppName"
$appId = Invoke-AzQuiet ad app list --display-name $AppName --query "[0].appId" -o tsv --only-show-errors
if (-not $appId) { $appId = Invoke-AzChecked ad app create --display-name $AppName --sign-in-audience AzureADMyOrg --query appId -o tsv }
$appId = "$appId".Trim()
$appObjectId = Invoke-AzChecked ad app show --id $appId --query id -o tsv
$spId = Invoke-AzQuiet ad sp show --id $appId --query id -o tsv --only-show-errors
if (-not $spId) { $spId = Invoke-AzChecked ad sp create --id $appId --query id -o tsv }
$spId = "$spId".Trim()
Write-Host "Client id $appId" -ForegroundColor DarkGray

$existing = @(Invoke-AzChecked ad app federated-credential list --id $appId --query "[].name" -o json | ConvertFrom-AzJsonList)
$credentials = @(
    @{ name = "github-environment-$Environment"; subject = "repo:${Repository}:environment:$Environment"; description = "GitHub Actions, environment $Environment (deploy.yml)" },
    @{ name = "github-branch-main"; subject = "repo:${Repository}:ref:refs/heads/main"; description = "GitHub Actions, branch main" }
)
# GitHub now names the repository in the token with immutable ids: repo:<owner>@<owner id>/<repo>@<repo id>:...
# (seen 2026-12-13). Trust both forms, so a rename or a change of format on either side keeps deploys working.
$repoIds = @(& gh api "repos/$Repository" --jq ".owner.id, .id")
if ($LASTEXITCODE -ne 0 -or $repoIds.Count -ne 2) { throw "Could not read the ids of $Repository with gh." }
$owner, $name = $Repository.Split('/')
$immutable = "$owner@$($repoIds[0])/$name@$($repoIds[1])"
$credentials += @(
    @{ name = "github-environment-$Environment-ids"; subject = "repo:${immutable}:environment:$Environment"; description = "GitHub Actions, environment $Environment (deploy.yml), id form" },
    @{ name = "github-branch-main-ids"; subject = "repo:${immutable}:ref:refs/heads/main"; description = "GitHub Actions, branch main, id form" }
)
foreach ($credential in $credentials) {
    if ($existing -contains $credential.name) { Write-Host "Federated credential $($credential.name) is there." -ForegroundColor DarkGray; continue }
    $file = New-JsonFile @{ name = $credential.name; issuer = "https://token.actions.githubusercontent.com"; subject = $credential.subject; description = $credential.description; audiences = @("api://AzureADTokenExchange") }
    try { Invoke-AzChecked ad app federated-credential create --id $appId --parameters "@$file" | Out-Null } finally { Remove-Item $file -ErrorAction SilentlyContinue }
    Write-Host "Federated credential $($credential.name) created." -ForegroundColor Green
}

# Tags v*: a subject with a wildcard needs a flexible federated credential (Microsoft Graph beta). Best effort: the
# deploy runs in the environment above, whose credential already covers a release.
$tagName = "github-tags-v"
if ($existing -notcontains $tagName) {
    $file = New-JsonFile @{
        name = $tagName; issuer = "https://token.actions.githubusercontent.com"; audiences = @("api://AzureADTokenExchange")
        description = "GitHub Actions, tags v*"
        claimsMatchingExpression = @{ value = "claims['sub'] matches 'repo:${Repository}:ref:refs/tags/v*'"; languageVersion = 1 }
    }
    try {
        Invoke-AzChecked rest --method POST --uri "https://graph.microsoft.com/beta/applications/$appObjectId/federatedIdentityCredentials" `
            --headers "Content-Type=application/json" --body "@$file" | Out-Null
        Write-Host "Federated credential $tagName (tags v*) created." -ForegroundColor Green
    }
    catch { Write-Warning "No credential for tags v* (flexible federated credentials not available): the '$Environment' environment credential covers the deploys." }
    finally { Remove-Item $file -ErrorAction SilentlyContinue }
}

# ---- 2. Azure rights
Write-Step "Azure rights"
function Grant-Role([string]$Role, [string]$Scope) {
    $has = Invoke-AzQuiet role assignment list --assignee $spId --role $Role --scope $Scope --query "[0].id" -o tsv --only-show-errors
    if ($has) { Write-Host "$Role is there." -ForegroundColor DarkGray; return }
    # A new service principal takes a moment to be visible to role assignments.
    for ($i = 1; ; $i++) {
        try { Invoke-AzChecked role assignment create --assignee-object-id $spId --assignee-principal-type ServicePrincipal --role $Role --scope $Scope | Out-Null; break }
        catch { if ($i -ge 6) { throw }; Start-Sleep -Seconds 10 }
    }
    Write-Host "$Role granted." -ForegroundColor Green
}

$webScope = Invoke-AzChecked webapp show --name $n.WebApp --resource-group $rg --query id -o tsv
Grant-Role "Website Contributor" $webScope

$sqlScope = Invoke-AzChecked sql server show --name $n.SqlServer --resource-group $rg --query id -o tsv
$rgScope = Invoke-AzChecked group show --name $rg --query id -o tsv
$roleName = "Complice SQL firewall (deploy)"
$roleExists = Invoke-AzQuiet role definition list --name $roleName --scope $rgScope --query "[0].name" -o tsv --only-show-errors
if (-not $roleExists) {
    $file = New-JsonFile @{
        Name = $roleName; IsCustom = $true
        Description = "Read the Complice SQL server and its databases, add and remove its firewall rules (GitHub deploy)."
        Actions = @("Microsoft.Sql/servers/read", "Microsoft.Sql/servers/databases/read", "Microsoft.Sql/servers/firewallRules/*")
        NotActions = @(); AssignableScopes = @($rgScope)
    }
    try { Invoke-AzChecked role definition create --role-definition "@$file" | Out-Null } finally { Remove-Item $file -ErrorAction SilentlyContinue }
    Write-Host "Custom role '$roleName' created." -ForegroundColor Green
    Start-Sleep -Seconds 20   # a new role definition takes a moment to be assignable
}
Grant-Role $roleName $sqlScope

# ---- 3. Database user (db_owner, for the DACPAC publish)
Write-Step "Database user $AppName in $($n.Database)"
$sqlHost = "$($n.SqlServer).database.windows.net"
$sid = "0x" + ((([Guid]$appId).ToByteArray() | ForEach-Object { $_.ToString("X2") }) -join "")
$rule = Open-SqlFirewallForMe $n.SqlServer $rg
try {
    $token = Get-SqlAccessToken
    $sql = @"
IF DATABASE_PRINCIPAL_ID(N'$AppName') IS NULL
    CREATE USER [$AppName] WITH SID = $sid, TYPE = E;
IF IS_ROLEMEMBER(N'db_owner', N'$AppName') = 0
    ALTER ROLE [db_owner] ADD MEMBER [$AppName];
SELECT IS_ROLEMEMBER(N'db_owner', N'$AppName') AS IsOwner;
"@
    $result = Invoke-SqlWithToken $sqlHost $n.Database $token $sql
    if ($result.Rows.Count -eq 0 -or $result.Rows[0].IsOwner -ne 1) { throw "The database user $AppName is not in db_owner." }
    Write-Host "Database user $AppName is in db_owner." -ForegroundColor Green
}
finally {
    Close-SqlFirewallForMe $n.SqlServer $rg $rule
}

# ---- 4. GitHub environment and variables
Write-Step "GitHub $Repository"
Invoke-Gh api --method PUT "repos/$Repository/environments/$Environment" --silent | Out-Null
Write-Host "Environment $Environment is there (add an approval rule in GitHub if deploys should wait for you)." -ForegroundColor DarkGray
Invoke-Gh variable set AZURE_CLIENT_ID --repo $Repository --body $appId | Out-Null
Invoke-Gh variable set AZURE_TENANT_ID --repo $Repository --body "$tenantId".Trim() | Out-Null
Invoke-Gh variable set AZURE_SUBSCRIPTION_ID --repo $Repository --body $n.SubscriptionId | Out-Null
$variables = Invoke-Gh variable list --repo $Repository --json name --jq ".[].name"
if (($variables -split "`r?`n") -notcontains "DEPLOY_MODE") {
    Invoke-Gh variable set DEPLOY_MODE --repo $Repository --body auto | Out-Null
    Write-Host "DEPLOY_MODE=auto: every green push to main deploys." -ForegroundColor DarkGray
}
Write-Host "Variables AZURE_CLIENT_ID, AZURE_TENANT_ID, AZURE_SUBSCRIPTION_ID set." -ForegroundColor Green

Write-Host "`nDone. The next green CI run on main deploys (or: Actions > Deploy > Run workflow)." -ForegroundColor Green
