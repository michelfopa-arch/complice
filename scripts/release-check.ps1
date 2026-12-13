<#
.SYNOPSIS
    The check to run before each release (roadmap #22): database, tests, packages, every main path, every page.

.DESCRIPTION
    Runs, in order, and stops at nothing so one run shows everything:
      1. Database   publishes the database project to the local SQL Server (db-publish.ps1);
      2. Tests      the unit and database tests (tests/Complice.Tests);
      3. Packages   no NuGet or npm package with a known vulnerability;
      4. Paths      every main path through the real app in a browser (e2e-check.ps1, about 2 minutes);
      5. Pages      every page for accessibility, phone widths, printing and security headers
                    (a11y-check.ps1, about 10 minutes).
    The web app is built once into a temporary folder, so a dev app running on port 7180 is not disturbed.
    Ends with a table of the steps; exits with 1 when any step failed. Release only from a green run, on a
    commit with nothing left uncommitted (the table says when there is).

.EXAMPLE
    .\scripts\release-check.ps1
.EXAMPLE
    .\scripts\release-check.ps1 -SkipPages   # the quick version, without the 10-minute page scan
#>
param(
    [string]$Server = '.\SQLEXPRESS',
    [string]$Database = 'Complice',
    [int]$Port = 5199,
    [switch]$SkipPages
)

$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [Text.Encoding]::UTF8
. "$PSScriptRoot/lib/TestApp.ps1"
$root = Resolve-Path (Join-Path $PSScriptRoot '..')
$results = [Collections.Generic.List[object]]::new()

function Invoke-Step([string]$Name, [scriptblock]$Run) {
    Write-Host ''
    Write-Host "=== $Name" -ForegroundColor Cyan
    $watch = [Diagnostics.Stopwatch]::StartNew()
    $note = ''
    try {
        $note = & $Run
        $ok = $true
    }
    catch {
        $ok = $false
        $note = $_.Exception.Message
        Write-Host $note -ForegroundColor Red
    }
    $results.Add([pscustomobject]@{ Step = $Name; Result = $(if ($ok) { 'passed' } else { 'FAILED' }); Minutes = [math]::Round($watch.Elapsed.TotalMinutes, 1); Note = "$note" })
}

# Runs a script in its own PowerShell so its exit code and "exit" do not end this one.
# Windows PowerShell on a laptop; pwsh on Linux (the GitHub Actions run, .github/workflows/ci.yml).
function Invoke-Script([string]$Script, [string[]]$Arguments) {
    $file = Join-Path $PSScriptRoot $Script
    if ([Environment]::OSVersion.Platform -eq 'Win32NT') {
        & powershell -NoProfile -ExecutionPolicy Bypass -File $file @Arguments | ForEach-Object { Write-Host $_ }
    }
    else { & pwsh -NoProfile -File $file @Arguments | ForEach-Object { Write-Host $_ } }
    if ($LASTEXITCODE -ne 0) { throw "$Script exited with $LASTEXITCODE." }
}

Push-Location $root
try {
    $commit = (git log -1 --format='%h %s' | Out-String).Trim()
    $dirty = @(git status --porcelain).Count
    Write-Host "Release check of $commit" -ForegroundColor Cyan
    foreach ($tool in 'dotnet', 'node', 'npm', 'sqlcmd', 'sqlpackage') {
        if (-not (Get-Command $tool -ErrorAction SilentlyContinue)) { throw "$tool is missing: see scripts/install-tools.ps1." }
    }

    Invoke-Step 'Database' { Invoke-Script 'db-publish.ps1' @('-Server', $Server, '-Database', $Database); 'published' }

    Invoke-Step 'Tests' {
        dotnet test (Join-Path $root 'tests/Complice.Tests') -nologo -v q --logger 'console;verbosity=minimal' | ForEach-Object { Write-Host $_ }
        if ($LASTEXITCODE -ne 0) { throw 'Some tests failed.' }
        'all passed'
    }

    Invoke-Step 'Packages' {
        $report = dotnet list (Join-Path $root 'Complice.slnx') package --vulnerable --include-transitive --format json | Out-String | ConvertFrom-Json
        $found = @(foreach ($project in $report.projects) { foreach ($framework in @($project.frameworks)) {
            foreach ($package in @($framework.topLevelPackages) + @($framework.transitivePackages)) {
                if ($package -and $package.vulnerabilities) { "$($package.id) $($package.resolvedVersion) ($(Split-Path $project.path -Leaf))" }
            } } })
        Install-BrowserTools
        Push-Location $BrowserTools
        try { $npm = npm audit --json | Out-String | ConvertFrom-Json } finally { Pop-Location }
        $npmCount = [int]$npm.metadata.vulnerabilities.total
        if ($found.Count -or $npmCount) { throw "Vulnerable packages: $($found -join ', ')$(if ($npmCount) { " npm: $npmCount" })" }
        'none vulnerable'
    }

    Invoke-Step 'Build' { Build-TestApp $root; 'built' }
    $built = $results[-1].Result -eq 'passed'

    if ($built) {
        Invoke-Step 'Paths' { Invoke-Script 'e2e-check.ps1' @('-Server', $Server, '-Database', $Database, '-Port', $Port, '-SkipBuild'); 'every main path' }
        if (-not $SkipPages) {
            Invoke-Step 'Pages' { Invoke-Script 'a11y-check.ps1' @('-Server', $Server, '-Database', $Database, '-Port', $Port, '-SkipBuild'); 'every page' }
        }
    }
}
finally { Pop-Location }

Write-Host ''
Write-Host "Release check of $commit" -ForegroundColor Cyan
Write-Host ($results | Format-Table -AutoSize | Out-String).TrimEnd()
if ($SkipPages) { Write-Host 'The page scan was skipped (-SkipPages): run it before the release.' -ForegroundColor Yellow }
if ($dirty) { Write-Host "$dirty file(s) not committed: commit them and run again before releasing." -ForegroundColor Yellow }
$failed = @($results | Where-Object Result -ne 'passed').Count
if ($env:GITHUB_STEP_SUMMARY) {   # the GitHub Actions run (.github/workflows/ci.yml): the table on the run's page
    $summary = @("### Release check of $commit", '', '| Step | Result | Minutes | Note |', '|---|---|---|---|')
    $summary += $results | ForEach-Object { "| $($_.Step) | $($_.Result) | $($_.Minutes) | $(($_.Note -replace '[\r\n|]+', ' ').Trim()) |" }
    Add-Content -Path $env:GITHUB_STEP_SUMMARY -Value $summary -Encoding utf8
}
if ($failed -eq 0 -and -not $SkipPages -and -not $dirty) { Write-Host 'Ready to release.' -ForegroundColor Green }
elseif ($failed -eq 0) { Write-Host 'Everything that ran passed.' -ForegroundColor Green }
else { Write-Host "$failed step(s) failed: not ready to release." -ForegroundColor Red }
exit $(if ($failed) { 1 } else { 0 })
