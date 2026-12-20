<#
.SYNOPSIS
    Runs every main path through the real app in a browser (roadmap #22).

.DESCRIPTION
    Builds the web app into a temporary folder (so a running dev app does not get in the way), starts it on
    https://localhost:5199 and runs tools/browser/paths.mjs: a new customer from the first visit to closing the
    business (free tools, newsletter, contact, sign-up, employees, a policy signed by an employee from the email
    link, training, posters, calendar, binder, team, reminders, billing up to Stripe's door, admin, export).
    Then it stops the app and deletes every business, user, email and file the run created. Last, it starts the app
    once more on the next port as the site is before the public launch (Seo:NoIndex with Seo:IndexAllowList:QC) and
    runs tools/browser/seo-preview.mjs: only the Québec public pages can be listed.

    Needs Node.js (the first run installs Playwright in tools/browser/node_modules). Takes about 2 minutes. Exits
    with 1 when a path fails; tools/browser/paths-report.json has the results and tools/browser/failures/ a
    screenshot of each failure. Part of scripts/release-check.ps1.

.EXAMPLE
    .\scripts\e2e-check.ps1
#>
param(
    [string]$Server = '.\SQLEXPRESS',
    [string]$Database = 'Complice',
    [int]$Port = 5199,
    [switch]$SkipBuild
)

$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [Text.Encoding]::UTF8
. "$PSScriptRoot/lib/TestApp.ps1"
$root = Resolve-Path (Join-Path $PSScriptRoot '..')
$suffix = [guid]::NewGuid().ToString('N').Substring(0, 8)
$owner = "e2e-check-$suffix@example.com"
$business = 'E2E check'   # paths.mjs names every business "E2E check …" and every address "e2e-check-…"

Install-BrowserTools
if (-not $SkipBuild) { Build-TestApp $root }
Remove-TestData $Server $Database $business 'e2e-check-'   # what a crashed run left
# The two test businesses (roadmap #116) have fixed addresses and stay after the run, as their last reset made them.
# Their old sign-in codes go, so that several runs in a row do not reach the limit of codes per address.
Invoke-TestSql $Server $Database "DELETE FROM auth.LoginCode WHERE Email IN ('support+test-on@compliceontario.ca', 'support+test-qc@complicequebec.ca');" | Out-Null

# Another database than the default: the app uses it too, not only the clean-up and sqlcmd (2026-12-20: the app had
# run on the old local database Complice and every sign-in failed).
if ($Database -ne 'Complice') {
    $env:ConnectionStrings__Complice = "Server=$Server;Database=$Database;Trusted_Connection=True;TrustServerCertificate=True"
}

# The path of the update banner (roadmap #115) raises and ends the notice with sqlcmd, as a deploy does.
$env:COMPLICE_CHECK_SERVER = $Server
$env:COMPLICE_CHECK_DATABASE = $Database

$app = $null
$preview = $null
$exit = 1
try {
    $app = Start-TestApp $Port @($owner)   # the owner is also an operator, for the admin page
    Write-Host "Running the main paths on https://localhost:$Port (about 2 minutes)..." -ForegroundColor Cyan
    Push-Location $BrowserTools
    try {
        node paths.mjs "https://localhost:$Port" $MailFolder $suffix (Join-Path $BrowserTools 'paths-report.json') | Out-Host
        $exit = $LASTEXITCODE
    }
    finally { Pop-Location }
    Stop-TestApp $app
    $app = $null

    # The site before the public launch, as on Azure (docs/seo/search-console-steps.md): private, except the Québec
    # public pages. Its own app on the next port, started once the first is stopped (never two apps on the database).
    $env:Seo__NoIndex = 'true'
    $env:Seo__IndexAllowList__QC = 'home,pilot,guides,tools,pricing,accountants,user-guide'
    try { $preview = Start-TestApp ($Port + 1) }
    finally { Remove-Item env:Seo__NoIndex, env:Seo__IndexAllowList__QC -ErrorAction SilentlyContinue }
    Push-Location $BrowserTools
    try {
        node seo-preview.mjs "https://localhost:$($Port + 1)" (Join-Path $BrowserTools 'seo-preview-report.json') | Out-Host
        if ($LASTEXITCODE -ne 0) { $exit = 1 }
    }
    finally { Pop-Location }
}
finally {
    Remove-Item env:COMPLICE_CHECK_SERVER, env:COMPLICE_CHECK_DATABASE -ErrorAction SilentlyContinue
    if ($Database -ne 'Complice') { Remove-Item env:ConnectionStrings__Complice -ErrorAction SilentlyContinue }
    Stop-TestApp $preview
    Stop-TestApp $app
    Remove-TestData $Server $Database $business 'e2e-check-'
}

if ($exit -eq 0) { Write-Host 'Every path passed.' -ForegroundColor Green }
else { Write-Host 'Some paths failed: see above, tools/browser/paths-report.json and tools/browser/failures/.' -ForegroundColor Red }
exit $exit
