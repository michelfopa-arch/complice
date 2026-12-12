<#
.SYNOPSIS
    Runs every main path through the real app in a browser (roadmap #22).

.DESCRIPTION
    Builds the web app into a temporary folder (so a running dev app does not get in the way), starts it on
    https://localhost:5199 and runs tools/browser/paths.mjs: a new customer from the first visit to closing the
    business (free tools, newsletter, contact, sign-up, employees, a policy signed by an employee from the email
    link, training, posters, calendar, binder, team, reminders, billing up to Stripe's door, admin, export).
    Then it stops the app and deletes every business, user, email and file the run created.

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

$app = $null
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
}
finally {
    Stop-TestApp $app
    Remove-TestData $Server $Database $business 'e2e-check-'
}

if ($exit -eq 0) { Write-Host 'Every path passed.' -ForegroundColor Green }
else { Write-Host 'Some paths failed: see above, tools/browser/paths-report.json and tools/browser/failures/.' -ForegroundColor Red }
exit $exit
