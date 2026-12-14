<#
.SYNOPSIS
  Sets up "Continue with Microsoft" (and stores the Google client) for Complice sign-in. Safe to run again.

.DESCRIPTION
  Run after scripts/azure-provision.ps1, with az signed in (az login). See docs/ops/oauth-setup.md and
  docs/design/sign-in-providers.md.
  1. An app registration "complice-sign-in" in Microsoft Entra ID for personal and work or school Microsoft accounts
     (sign-in audience AzureADandPersonalMicrosoftAccount, v2 tokens), with:
     - the redirect URIs https://<host>/signin-microsoft for each province's domain (with and without www), the
       Azure web app's own address, and https://localhost:7180 for this laptop;
     - the delegated Microsoft Graph permissions openid and email only, and the optional id token claims email and
       xms_edov (whether the email's domain owner verified it);
     - a service principal in this tenant.
  2. A client secret (2 years), created only when Key Vault does not hold one yet or with -RotateSecret. It goes
     straight from az into Key Vault (secret SignInMicrosoftClientSecret) through a temporary file that is deleted at
     once: it is never printed. Older secrets of this app are then removed.
  3. With -Google: asks for the Google OAuth client id and secret (the secret with hidden typing), made by hand in the
     Google Cloud console as docs/ops/oauth-setup.md describes, and stores the secret in Key Vault
     (SignInGoogleClientSecret).
  4. The web app's settings Authentication__<Provider>__ClientId and a Key Vault reference for each
     Authentication__<Provider>__ClientSecret that exists. The app restarts and shows the buttons.
  5. With -Local: copies the client ids and secrets from Key Vault into this laptop's user secrets (through standard
     input, never on a command line), for https://localhost:7180.
  To turn a provider off: ./scripts/azure-signin-apps.ps1 -Disable Microsoft (or Google) removes its two settings.
  Prints identifiers (client id, redirect URIs) only.

.EXAMPLE
  az login
  ./scripts/azure-signin-apps.ps1
  ./scripts/azure-signin-apps.ps1 -Google -Local
  ./scripts/azure-signin-apps.ps1 -RotateSecret
  ./scripts/azure-signin-apps.ps1 -Disable Google
#>
param(
    [string]$Prefix = "complice-on",
    [string]$AppName = "complice-sign-in",
    [string[]]$Domains = @("compliceontario.ca", "complicequebec.ca"),
    [switch]$Google,         # store the Google client made in the Google Cloud console
    [switch]$Local,          # also copy the settings into this laptop's user secrets
    [switch]$RotateSecret,   # a new Microsoft client secret even if Key Vault holds one
    [ValidateSet("Google", "Microsoft")] [string]$Disable
)

$ErrorActionPreference = "Stop"
. (Join-Path $PSScriptRoot "azure/AzureNames.ps1")
. (Join-Path $PSScriptRoot "azure/AzureSql.ps1")   # Invoke-AzChecked

function Write-Step([string]$text) { Write-Host "`n== $text" -ForegroundColor Cyan }

# Writes JSON to a temporary file for "az ... @file": Windows PowerShell 5.1 mangles quotes passed to native commands.
function New-JsonFile($Object) {
    $file = Join-Path ([IO.Path]::GetTempPath()) "complice-signin-$([guid]::NewGuid().ToString('N')).json"
    [IO.File]::WriteAllText($file, ($Object | ConvertTo-Json -Depth 8), (New-Object Text.UTF8Encoding($false)))
    return $file
}

# Stores a secret in Key Vault from memory: written to a temporary file (no newline, no BOM) that az reads, then
# deleted. The value never appears on a command line or on screen.
function Set-VaultSecret([string]$Vault, [string]$Name, [string]$Value) {
    $file = Join-Path ([IO.Path]::GetTempPath()) "complice-signin-$([guid]::NewGuid().ToString('N')).txt"
    try {
        [IO.File]::WriteAllText($file, $Value, (New-Object Text.UTF8Encoding($false)))
        Invoke-AzChecked keyvault secret set --vault-name $Vault --name $Name --file $file --encoding utf-8 --query id -o tsv | Out-Null
    }
    finally { Remove-Item $file -Force -ErrorAction SilentlyContinue }
}

function Get-VaultSecret([string]$Vault, [string]$Name) {
    return Invoke-AzQuiet keyvault secret show --vault-name $Vault --name $Name --query value -o tsv --only-show-errors
}

$n = Get-CompliceAzureNames -Prefix $Prefix
$rg = $n.ResourceGroup
$vault = $n.KeyVault
$secretNames = @{ Microsoft = "SignInMicrosoftClientSecret"; Google = "SignInGoogleClientSecret" }
Write-Host "Subscription $($n.SubscriptionId). Web app: $($n.WebApp). Key Vault: $vault" -ForegroundColor DarkGray

if ($Disable) {
    Write-Step "Turning off $Disable sign-in"
    Invoke-AzChecked webapp config appsettings delete --name $n.WebApp --resource-group $rg `
        --setting-names "Authentication__${Disable}__ClientId" "Authentication__${Disable}__ClientSecret" | Out-Null
    Write-Host "$Disable sign-in is off: its button is gone after the restart. The secret stays in Key Vault ($($secretNames[$Disable]))." -ForegroundColor Green
    Write-Host "Locally: dotnet user-secrets remove Authentication:${Disable}:ClientSecret --project src/Complice.Web" -ForegroundColor DarkGray
    return
}

# Every address the provider may send people back to: each province's domain, with and without www, the web app's
# own address (before the domains), and this laptop's dev app.
$webHost = Invoke-AzChecked webapp show --name $n.WebApp --resource-group $rg --query defaultHostName -o tsv
$origins = @()
foreach ($domain in $Domains) { $origins += "https://$domain"; $origins += "https://www.$domain" }
$origins += "https://$webHost"
$origins += "https://localhost:7180"

# ---- 1. Microsoft app registration
Write-Step "Microsoft Entra app registration $AppName"
$appId = Invoke-AzQuiet ad app list --display-name $AppName --query "[0].appId" -o tsv --only-show-errors
if (-not $appId) { $appId = Invoke-AzChecked ad app create --display-name $AppName --sign-in-audience AzureADMyOrg --query appId -o tsv }
$appId = "$appId".Trim()
$objectId = Invoke-AzChecked ad app show --id $appId --query id -o tsv
$graphApi = "https://graph.microsoft.com/v1.0/applications/$objectId"

# Personal Microsoft accounts need v2 tokens, set before the audience can include them.
$graph = "00000003-0000-0000-c000-000000000000"
$body = New-JsonFile @{
    api = @{ requestedAccessTokenVersion = 2 }
    web = @{
        redirectUris = @($origins | ForEach-Object { "$_/signin-microsoft" })
        implicitGrantSettings = @{ enableIdTokenIssuance = $false; enableAccessTokenIssuance = $false }
    }
    requiredResourceAccess = @(@{
        resourceAppId = $graph
        resourceAccess = @(
            @{ id = "37f7f235-527c-4136-accd-4a02d197296e"; type = "Scope" },   # openid
            @{ id = "64a6cdd6-aab1-4aaf-94b8-3cc8405e90d0"; type = "Scope" }    # email
        )
    })
    optionalClaims = @{ idToken = @(@{ name = "email"; essential = $false }, @{ name = "xms_edov"; essential = $false }) }
}
try { Invoke-AzChecked rest --method patch --url $graphApi --headers "Content-Type=application/json" --body "@$body" | Out-Null }
finally { Remove-Item $body -Force }
$body = New-JsonFile @{ signInAudience = "AzureADandPersonalMicrosoftAccount" }
try { Invoke-AzChecked rest --method patch --url $graphApi --headers "Content-Type=application/json" --body "@$body" | Out-Null }
finally { Remove-Item $body -Force }

$spId = Invoke-AzQuiet ad sp show --id $appId --query id -o tsv --only-show-errors
if (-not $spId) { Invoke-AzChecked ad sp create --id $appId --query id -o tsv | Out-Null }
Write-Host "Client id $appId (personal and work or school accounts)" -ForegroundColor DarkGray

# ---- 2. Microsoft client secret, straight into Key Vault
Write-Step "Microsoft client secret in Key Vault"
$hasSecret = [bool](Invoke-AzQuiet keyvault secret show --vault-name $vault --name $secretNames.Microsoft --query id -o tsv --only-show-errors)
if (-not $hasSecret -or $RotateSecret) {
    # --only-show-errors keeps az's "protect this credential" warning out of the captured value.
    $password = Invoke-AzQuiet ad app credential reset --id $appId --append --display-name "complice-sign-in" --years 2 --query password -o tsv --only-show-errors
    if (-not $password) { throw "Could not create a client secret for $AppName." }
    try { Set-VaultSecret $vault $secretNames.Microsoft "$password".Trim() }
    catch { throw "Could not store the secret in Key Vault $vault (a new role can take a few minutes to apply: run this script again with -RotateSecret).`n$($_.Exception.Message)" }
    finally { $password = $null }
    # Keep only the newest secret of this app.
    $credentials = @(Invoke-AzChecked ad app credential list --id $appId -o json | ConvertFrom-AzJsonList | Sort-Object { [datetime]$_.startDateTime } -Descending)
    foreach ($old in ($credentials | Select-Object -Skip 1)) { Invoke-AzChecked ad app credential delete --id $appId --key-id $old.keyId | Out-Null }
    Write-Host "A new secret is in Key Vault ($($secretNames.Microsoft)); it expires in 2 years: run again with -RotateSecret before then." -ForegroundColor Green
}
else {
    Write-Host "Key Vault already holds $($secretNames.Microsoft): kept (use -RotateSecret for a new one)." -ForegroundColor DarkGray
}

# ---- 3. Google client (made by hand in the Google Cloud console)
$googleId = $null
if ($Google) {
    Write-Step "Google OAuth client"
    $googleId = (Read-Host "Google OAuth client ID (ends with .apps.googleusercontent.com)").Trim()
    if ($googleId -notmatch '\.apps\.googleusercontent\.com$') { throw "That does not look like a Google OAuth client ID." }
    $secure = Read-Host "Google client secret (hidden)" -AsSecureString
    $pointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
    try {
        $value = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($pointer)
        if (-not $value) { throw "No secret typed." }
        Set-VaultSecret $vault $secretNames.Google $value.Trim()
    }
    finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($pointer); $value = $null }
    Write-Host "The Google secret is in Key Vault ($($secretNames.Google))." -ForegroundColor Green
}
else {
    $current = Invoke-AzQuiet webapp config appsettings list --name $n.WebApp --resource-group $rg --query "[?name=='Authentication__Google__ClientId'].value" -o tsv --only-show-errors
    if ($current) { $googleId = "$current".Trim() }
}

# ---- 4. Web app settings: the client ids, and Key Vault references for the secrets that exist
Write-Step "Web app settings"
$settings = @(
    "Authentication__Microsoft__ClientId=$appId",
    "Authentication__Microsoft__ClientSecret=@Microsoft.KeyVault(VaultName=$vault;SecretName=$($secretNames.Microsoft))"
)
$hasGoogleSecret = [bool](Invoke-AzQuiet keyvault secret show --vault-name $vault --name $secretNames.Google --query id -o tsv --only-show-errors)
if ($googleId -and $hasGoogleSecret) {
    $settings += "Authentication__Google__ClientId=$googleId"
    $settings += "Authentication__Google__ClientSecret=@Microsoft.KeyVault(VaultName=$vault;SecretName=$($secretNames.Google))"
}
else {
    Write-Host "  Google is not set up yet: its button stays off until this script runs with -Google." -ForegroundColor DarkGray
}
# Through a JSON file: cmd.exe breaks the ";" and parentheses of a Key Vault reference.
$settingsFile = New-JsonFile @($settings | ForEach-Object {
    $i = $_.IndexOf("=")
    @{ name = $_.Substring(0, $i); value = $_.Substring($i + 1); slotSetting = $false }
})
try { Invoke-AzChecked webapp config appsettings set --name $n.WebApp --resource-group $rg --settings "@$settingsFile" | Out-Null }
finally { Remove-Item $settingsFile -ErrorAction SilentlyContinue }

# ---- 5. This laptop's user secrets
if ($Local) {
    Write-Step "This laptop's user secrets"
    $values = @{ "Authentication:Microsoft:ClientId" = $appId; "Authentication:Microsoft:ClientSecret" = (Get-VaultSecret $vault $secretNames.Microsoft) }
    if ($googleId -and $hasGoogleSecret) {
        $values["Authentication:Google:ClientId"] = $googleId
        $values["Authentication:Google:ClientSecret"] = (Get-VaultSecret $vault $secretNames.Google)
    }
    if (-not $values["Authentication:Microsoft:ClientSecret"]) { throw "Could not read the Microsoft secret from Key Vault $vault." }
    $webProject = Join-Path $PSScriptRoot "../src/Complice.Web"
    # "dotnet user-secrets set" with no name reads a JSON object from standard input: no secret on a command line.
    ($values | ConvertTo-Json -Compress) | dotnet user-secrets set --project $webProject | Out-Null
    $values = $null
    if ($LASTEXITCODE -ne 0) { throw "Could not save the sign-in settings in user secrets." }
    Write-Host "Saved in this laptop's user secrets. Restart the dev app to see the buttons." -ForegroundColor Green
}

Write-Host "`nMicrosoft sign-in is on for $($n.WebApp)." -ForegroundColor Green
Write-Host "Google: the console's 'Authorized redirect URIs' must list exactly:"
$origins | ForEach-Object { Write-Host "  $_/signin-google" }
