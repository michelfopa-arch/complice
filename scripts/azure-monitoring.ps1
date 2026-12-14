<#
.SYNOPSIS
  Uptime checks from outside Azure's data centre in Canada: Application Insights standard availability tests on each
  province's domain, with an alert to the existing action group. Safe to run again. Called by azure-provision.ps1.

.DESCRIPTION
  For each test: a GET of the page from -Locations Microsoft test sites (US: Canada has none), every -FrequencySeconds,
  with retries, expecting HTTP 200, the text "Healthy" for /health, and a valid TLS certificate with at least 7 days
  left. One metric alert per test fires when -FailedLocations sites or more fail in the same window; it emails the
  action group ag-<prefix> (the alert address given to azure-provision.ps1), once on failure and once on recovery.

  Default: /health of complicequebec.ca and compliceontario.ca, 2 US sites (Virginia, Chicago), every 15 minutes,
  alert when both sites fail. About 6.50 USD a month (0.00056 USD per test run, Canada Central retail price
  2026-12-14): see docs/ops/azure-go-live.md, "Uptime monitoring". -IncludeHomePages adds the French home page of each
  domain (doubles the cost). The App Service health check alert (complice-health, free) already watches /health from
  inside Azure; these tests add what it cannot see: DNS, the custom domains, their certificates, reachability.

  Tests this script made before (named avail-*) that are no longer wanted are deleted, with their alerts.
  Everything goes through "az rest" with JSON files: az is a .cmd on Windows and cmd.exe breaks ( ) and ; in values.

.EXAMPLE
  ./scripts/azure-monitoring.ps1
  ./scripts/azure-monitoring.ps1 -IncludeHomePages -Locations us-va-ash-azr,us-il-ch1-azr,us-tx-sn1-azr -FailedLocations 2
  ./scripts/azure-monitoring.ps1 -FrequencySeconds 300       # launch: every 5 minutes (3 times the cost)
#>
param(
    [string]$Prefix = "complice-on",
    [string[]]$Domains = @("complicequebec.ca", "compliceontario.ca"),
    # East US (Virginia) and North Central US (Chicago): the sites closest to Canada.
    [string[]]$Locations = @("us-va-ash-azr", "us-il-ch1-azr"),
    [ValidateSet(300, 600, 900)] [int]$FrequencySeconds = 900,
    [int]$FailedLocations = 2,
    [switch]$IncludeHomePages
)

$ErrorActionPreference = "Stop"
. (Join-Path $PSScriptRoot "azure/AzureNames.ps1")
. (Join-Path $PSScriptRoot "azure/AzureSql.ps1")   # Invoke-AzChecked

function Write-Step([string]$text) { Write-Host "`n== $text" -ForegroundColor Cyan }
if ($FailedLocations -lt 1 -or $FailedLocations -gt $Locations.Count) { throw "-FailedLocations must be between 1 and the number of -Locations." }

$n = Get-CompliceAzureNames -Prefix $Prefix
$rg = $n.ResourceGroup
$api = "api-version=2022-06-15"
$alertApi = "api-version=2018-03-01"
$rgUrl = "https://management.azure.com/subscriptions/$($n.SubscriptionId)/resourceGroups/$rg/providers/Microsoft.Insights"
$component = Invoke-AzChecked monitor app-insights component show --app $n.AppInsights --resource-group $rg --query id -o tsv
$actionGroup = Invoke-AzChecked monitor action-group show --name $n.ActionGroup --resource-group $rg --query id -o tsv

# Only domains already bound to the web app (azure-domain.ps1): a test on a domain not set up yet would only alert.
$bound = @(Invoke-AzChecked webapp show --name $n.WebApp --resource-group $rg --query hostNames -o tsv) | ForEach-Object { $_ -split "\s+" } | Where-Object { $_ }
$skipped = @($Domains | Where-Object { $bound -notcontains $_ })
if ($skipped) { Write-Warning "Not bound to $($n.WebApp) yet, no test: $($skipped -join ', '). Run again after ./scripts/azure-domain.ps1." }
$Domains = @($Domains | Where-Object { $bound -contains $_ })

function Invoke-AzRestJson([string]$method, [string]$url, $body) {
    $file = Join-Path ([IO.Path]::GetTempPath()) "complice-monitoring-$([guid]::NewGuid().ToString('N')).json"
    [IO.File]::WriteAllText($file, ($body | ConvertTo-Json -Depth 10), (New-Object Text.UTF8Encoding($false)))
    try { Invoke-AzChecked rest --method $method --url $url --body "@$file" | Out-Null }
    finally { Remove-Item $file -ErrorAction SilentlyContinue }
}

# Wanted tests: name, address, text that must be on the page (none for the home page: it changes with the copy).
$wanted = New-Object System.Collections.Generic.List[object]
foreach ($domain in $Domains) {
    $slug = ($domain -replace '\.ca$', '' -replace '[^a-z0-9]', '-')
    $wanted.Add([pscustomobject]@{ Name = "avail-$slug-health"; Url = "https://$domain/health"; Match = "Healthy" })
    if ($IncludeHomePages) { $wanted.Add([pscustomobject]@{ Name = "avail-$slug-home-fr"; Url = "https://$domain/fr"; Match = $null }) }
}

Write-Step "Availability tests ($($Locations.Count) sites, every $($FrequencySeconds / 60) minutes)"
foreach ($t in $wanted) {
    $validation = [ordered]@{
        ExpectedHttpStatusCode        = 200
        IgnoreHttpStatusCode          = $false
        SSLCheck                      = $true
        SSLCertRemainingLifetimeCheck = 7
    }
    if ($t.Match) { $validation.ContentValidation = @{ ContentMatch = $t.Match; IgnoreCase = $false; PassIfTextFound = $true } }
    $test = @{
        location   = $n.Location
        kind       = "standard"
        # The portal shows a test under its Application Insights resource through this tag.
        tags       = @{ "hidden-link:$component" = "Resource"; app = "complice" }
        properties = [ordered]@{
            SyntheticMonitorId = $t.Name
            Name               = $t.Name
            Description        = "GET $($t.Url): HTTP 200$(if ($t.Match) { ", text '$($t.Match)'" }), TLS certificate valid 7+ days. Made by scripts/azure-monitoring.ps1."
            Enabled            = $true
            Frequency          = $FrequencySeconds
            Timeout            = 30
            Kind               = "standard"
            RetryEnabled       = $true
            Locations          = @($Locations | ForEach-Object { @{ Id = $_ } })
            Request            = @{ RequestUrl = $t.Url; HttpVerb = "GET"; ParseDependentRequests = $false; FollowRedirects = $true }
            ValidationRules    = $validation
        }
    }
    Invoke-AzRestJson put "$rgUrl/webtests/$($t.Name)?$api" $test
    $testId = "/subscriptions/$($n.SubscriptionId)/resourceGroups/$rg/providers/Microsoft.Insights/webtests/$($t.Name)"

    $windowMinutes = [Math]::Max(5, $FrequencySeconds / 60)
    $alert = @{
        location   = "global"
        tags       = @{ "hidden-link:$component" = "Resource"; "hidden-link:$testId" = "Resource"; app = "complice" }
        properties = [ordered]@{
            description         = "$($t.Url) failed from $FailedLocations or more of $($Locations.Count) test sites (US). The site or its domain may be down for customers. Details: Application Insights $($n.AppInsights), Availability."
            severity            = 1
            enabled             = $true
            scopes              = @($testId, $component)
            evaluationFrequency = "PT5M"
            windowSize          = "PT$($windowMinutes)M"
            autoMitigate        = $true
            criteria            = @{
                "odata.type"        = "Microsoft.Azure.Monitor.WebtestLocationAvailabilityCriteria"
                webTestId           = $testId
                componentId         = $component
                failedLocationCount = $FailedLocations
            }
            actions             = @(@{ actionGroupId = $actionGroup })
        }
    }
    Invoke-AzRestJson put "$rgUrl/metricAlerts/$($t.Name)?$alertApi" $alert
    Write-Host "  $($t.Name): $($t.Url), alert when $FailedLocations+ of $($Locations.Count) sites fail" -ForegroundColor DarkGray
}

Write-Step "Tests no longer wanted"
$existing = @(Invoke-AzChecked resource list --resource-group $rg --resource-type Microsoft.Insights/webtests --query "[].name" -o tsv) |
    ForEach-Object { $_ -split "`r?`n" } | Where-Object { $_ -like "avail-*" }
$removed = 0
foreach ($name in $existing) {
    if ($wanted.Name -contains $name) { continue }
    Invoke-AzQuiet rest --method delete --url "$rgUrl/metricAlerts/$($name)?$alertApi" --only-show-errors | Out-Null
    Invoke-AzChecked rest --method delete --url "$rgUrl/webtests/$($name)?$api" | Out-Null
    Write-Host "  deleted $name and its alert" -ForegroundColor DarkGray
    $removed++
}
if ($removed -eq 0) { Write-Host "  none" -ForegroundColor DarkGray }

$runsPerMonth = $wanted.Count * $Locations.Count * (30 * 24 * 3600 / $FrequencySeconds)
Write-Host ("`nUptime monitoring ready: {0} test(s), about {1:N0} runs and {2:N2} USD a month (0.00056 USD a run)." -f $wanted.Count, $runsPerMonth, ($runsPerMonth * 0.00056)) -ForegroundColor Green
