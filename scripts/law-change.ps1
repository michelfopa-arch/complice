<#
.SYNOPSIS
    Prepares a law change (a new template or rule version), checks it, and tests it on the local database before it
    goes anywhere else (roadmap #18).

.DESCRIPTION
    Changes are folders in src/Complice.Database/LawChanges, kept in git: change.json, plus body.en.md and body.fr.md
    for a template. "build" turns them into Seed/LawChanges.sql, which every database publish runs after the main
    seed files; the published database then shows the new version to businesses on its date.

    Steps for a law change:
      1. .\scripts\law-change.ps1 new-template harassment_policy 2027.1 2027-03-01
         (or new-rule ohs_policy 2027-03-01)
      2. Edit the files it created: the texts in both languages, the change summaries, the note with the source.
      3. .\scripts\law-change.ps1 preview <folder>     what changed, and how many businesses it reaches
      4. .\scripts\law-change.ps1 publish-local        build, publish the local database, run all tests
      5. Look at it in the app (start-dev.ps1), then commit. Azure gets it with the next deployment.

.EXAMPLE
    .\scripts\law-change.ps1 check
#>
param(
    [Parameter(Position = 0)][string]$Command = 'help',
    [Parameter(Position = 1, ValueFromRemainingArguments = $true)][string[]]$Rest
)

$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..')
$tool = Join-Path $root 'tools/Complice.LawChange'

function Invoke-Tool([string[]]$toolArgs) {
    Push-Location $root
    try {
        dotnet run --project $tool -v q -- @toolArgs | Out-Host
        return $LASTEXITCODE
    }
    finally { Pop-Location }
}

switch ($Command) {
    'publish-local' {
        if ((Invoke-Tool @('build')) -ne 0) { exit 1 }
        & (Join-Path $PSScriptRoot 'db-publish.ps1')
        if ($LASTEXITCODE -ne 0) { exit 1 }
        dotnet test (Join-Path $root 'tests/Complice.Tests') -v q -nologo
        if ($LASTEXITCODE -ne 0) { Write-Host 'Tests failed: fix the change before committing.'; exit 1 }
        Write-Host 'The local database has the change and every test passes. Check it in the app, then commit.'
    }
    'help' { Invoke-Tool @() | Out-Null; exit 0 }
    default {
        $code = Invoke-Tool (@($Command) + @($Rest | Where-Object { $_ }))
        exit $code
    }
}
