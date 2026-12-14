<#
.SYNOPSIS
  Creates (or checks) the Azure OpenAI resource that drafts the support agent's replies (roadmap #80). Safe to run again.

.DESCRIPTION
  One Azure OpenAI resource (kind OpenAI, S0, pay per use: nothing to pay when idle) in Canada East, with a regional
  Standard deployment of GPT-4o (2024-11-20). Canada East is the only Canadian region that offers a GPT-4o-class
  model as a regional Standard deployment (checked 2026-12-14 with "az cognitiveservices model list"); Global
  deployments would process the text outside Canada, so they are not used.

  Key-less: local (key) authentication is turned off and the web app's managed identity gets the role
  "Cognitive Services OpenAI User" on this resource only. The web app gets Ai__Endpoint and Ai__Deployment; the
  drafts start only once the support mailbox is set up too (scripts/azure-support-mailbox.ps1).

  Cost: about 2.75 USD per million input tokens and 11 USD per million output tokens (regional Standard GPT-4o; check
  the Azure pricing page). A draft is about 3,000 tokens in and 400 out, about 1.5 cents: 200 emails a month cost
  about 3 USD. The deployment is capped at 10,000 tokens a minute.

  Called by scripts/azure-provision.ps1; run alone to change the model. Run azure-provision.ps1 first (resource group, web app).

.EXAMPLE
  az login
  ./scripts/azure-ai.ps1
#>
param(
    [string]$Prefix = "complice-on",
    [string]$Model = "gpt-4o",
    [string]$ModelVersion = "2024-11-20",
    [string]$Deployment = "gpt-4o",
    [int]$Capacity = 10,
    [switch]$SkipAppSettings   # create the resource and the role only; the web app (and its restart) is left alone
)

$ErrorActionPreference = "Stop"
. (Join-Path $PSScriptRoot "azure/AzureNames.ps1")

function Invoke-Az {
    $output = az @args --only-show-errors 2>&1
    if ($LASTEXITCODE -ne 0) { throw "az $($args -join ' ') failed:`n$output" }
    return ($output | Out-String).Trim()
}

$n = Get-CompliceAzureNames -Prefix $Prefix
$rg = $n.ResourceGroup

Invoke-Az provider register --namespace Microsoft.CognitiveServices --wait | Out-Null

$account = Invoke-AzQuiet cognitiveservices account show --name $n.OpenAI --resource-group $rg -o json --only-show-errors
if (-not $account) {
    Write-Host "Creating Azure OpenAI resource $($n.OpenAI) (S0, $($n.AiLocation))..." -ForegroundColor Cyan
    # The custom subdomain is needed for sign-in with Microsoft Entra ID (managed identity) instead of keys.
    Invoke-Az cognitiveservices account create --name $n.OpenAI --resource-group $rg --kind OpenAI --sku S0 `
        --location $n.AiLocation --custom-domain $n.OpenAI --tags app=complice purpose=support-drafts --yes | Out-Null
    $account = Invoke-Az cognitiveservices account show --name $n.OpenAI --resource-group $rg -o json
}
$account = $account | Out-String | ConvertFrom-Json
Write-Host "Azure OpenAI resource $($n.OpenAI) is there ($($account.location))." -ForegroundColor Green

# Key-less: no key can call it, only identities with a role on it.
if (-not $account.properties.disableLocalAuth) {
    Invoke-Az resource update --ids $account.id --set properties.disableLocalAuth=true | Out-Null
    Write-Host "  Keys turned off: only managed identities with a role can call it." -ForegroundColor DarkGray
}

$existing = Invoke-AzQuiet cognitiveservices account deployment show --name $n.OpenAI --resource-group $rg --deployment-name $Deployment `
    --query "{model:properties.model.name, version:properties.model.version, sku:sku.name}" -o json --only-show-errors
if ($existing) {
    $d = $existing | Out-String | ConvertFrom-Json
    Write-Host "Deployment $Deployment is there: $($d.model) $($d.version), $($d.sku)." -ForegroundColor Green
}
else {
    Write-Host "Deploying $Model $ModelVersion as $Deployment (regional Standard, $Capacity thousand tokens a minute)..." -ForegroundColor Cyan
    Invoke-Az cognitiveservices account deployment create --name $n.OpenAI --resource-group $rg --deployment-name $Deployment `
        --model-name $Model --model-version $ModelVersion --model-format OpenAI --sku-name Standard --sku-capacity $Capacity | Out-Null
    Write-Host "Deployment $Deployment created." -ForegroundColor Green
}

$principalId = Invoke-AzQuiet webapp identity show --name $n.WebApp --resource-group $rg --query principalId -o tsv --only-show-errors
if (-not $principalId) {
    Write-Host "The web app $($n.WebApp) or its managed identity is not there yet: run ./scripts/azure-provision.ps1." -ForegroundColor Yellow
    return
}
$role = "Cognitive Services OpenAI User"
$has = Invoke-AzQuiet role assignment list --assignee $principalId --role $role --scope $account.id --query "[0].id" -o tsv --only-show-errors
if (-not $has) {
    Invoke-Az role assignment create --assignee-object-id $principalId --assignee-principal-type ServicePrincipal --role $role --scope $account.id | Out-Null
    Write-Host "The web app's identity can now use the deployment ($role)." -ForegroundColor Green
}

$endpoint = "https://$($n.OpenAI).openai.azure.com/"
if ($SkipAppSettings) {
    Write-Host "Web app settings not changed (-SkipAppSettings). To set them: Ai__Endpoint=$endpoint, Ai__Deployment=$Deployment (run without the switch)." -ForegroundColor DarkGray
    return
}
$settingsFile = Join-Path ([IO.Path]::GetTempPath()) "complice-ai-$([guid]::NewGuid().ToString('N')).json"
$settingsJson = ConvertTo-Json @(
    @{ name = "Ai__Endpoint"; value = $endpoint; slotSetting = $false },
    @{ name = "Ai__Deployment"; value = $Deployment; slotSetting = $false }
) -Depth 3
[IO.File]::WriteAllText($settingsFile, $settingsJson, (New-Object Text.UTF8Encoding($false)))
try { Invoke-Az webapp config appsettings set --name $n.WebApp --resource-group $rg --settings "@$settingsFile" | Out-Null }
finally { Remove-Item $settingsFile -ErrorAction SilentlyContinue }

Write-Host "Web app settings: Ai__Endpoint=$endpoint, Ai__Deployment=$Deployment." -ForegroundColor Green
Write-Host "Drafts start once the support mailbox is set up: ./scripts/azure-support-mailbox.ps1" -ForegroundColor DarkGray
