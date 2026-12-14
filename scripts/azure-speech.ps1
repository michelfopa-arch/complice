<#
.SYNOPSIS
  Creates (or checks) the Azure AI Speech resource that narrates the marketing videos (roadmap #53). Safe to run again.

.DESCRIPTION
  One Speech resource (kind SpeechServices) in the Complice resource group, Canada Central, on the free tier F0
  (0.5 million neural characters a month, enough for every video script) when the subscription has no F0 Speech
  resource yet, otherwise on S0 (pay as you go, about 16 USD per million characters).
  Only the team uses it, from a laptop, through tools/video: the web app never sees it.

  The key is never printed and never saved: tools/video asks az for it at run time
  (az cognitiveservices account keys list) and keeps it in memory for that run only.
  Run scripts/azure-provision.ps1 first (it creates the resource group).

.EXAMPLE
  az login
  ./scripts/azure-speech.ps1
#>
param(
    [string]$Prefix = "complice-on",
    [ValidateSet("F0", "S0")]
    [string]$Sku = "F0"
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

$existing = Invoke-AzQuiet cognitiveservices account show --name $n.Speech --resource-group $rg --query "sku.name" -o tsv --only-show-errors
if ($existing) {
    Write-Host "Speech resource $($n.Speech) is there (tier $existing)." -ForegroundColor Green
}
else {
    # A subscription may hold only one free (F0) Speech resource: fall back to S0 when another one already has it.
    $freeTaken = Invoke-AzQuiet cognitiveservices account list --query "[?kind=='SpeechServices' && sku.name=='F0'].name" -o tsv --only-show-errors
    $tier = if ($Sku -eq "F0" -and $freeTaken) { "S0" } else { $Sku }
    if ($tier -ne $Sku) { Write-Host "The free tier is already used by $freeTaken in this subscription: using S0." -ForegroundColor Yellow }
    Write-Host "Creating Speech resource $($n.Speech) ($tier, $($n.Location))..." -ForegroundColor Cyan
    try {
        Invoke-Az cognitiveservices account create --name $n.Speech --resource-group $rg --kind SpeechServices `
            --sku $tier --location $n.Location --tags app=complice purpose=video-narration --yes | Out-Null
    }
    catch {
        if ($tier -ne "F0") { throw }
        Write-Host "F0 was refused ($($_.Exception.Message.Split("`n")[0])): using S0." -ForegroundColor Yellow
        $tier = "S0"
        Invoke-Az cognitiveservices account create --name $n.Speech --resource-group $rg --kind SpeechServices `
            --sku $tier --location $n.Location --tags app=complice purpose=video-narration --yes | Out-Null
    }
    Write-Host "Speech resource $($n.Speech) created (tier $tier)." -ForegroundColor Green
}

Write-Host "Region: $($n.Location). tools/video reads the key with az at run time; it is not shown here." -ForegroundColor DarkGray
