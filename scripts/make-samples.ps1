<#
.SYNOPSIS
    Makes the sample documents for a made-up business (roadmap #91) from the real app, on a fresh database.

.DESCRIPTION
    Drops and publishes the database named by -Database (never the main database "Complice"), without test data,
    builds the web app into a temporary folder, starts it on -Port with its own mail and file folders, and runs
    tools/browser/make-samples.mjs: per province, a fictional business ("Boulangerie Exemple inc." in Québec, in
    French; "Sample Hardware Ltd." in Ontario, in English) with invented staff adopts its policies, gets them signed
    (one person from the email link on a phone, one on paper), records a training and a poster. The script then saves
    what the app produces: the proof binder, a signature certificate and the adopted harassment policy as
    printed by the browser (both provinces since QT18-07). They go to -Out, and with -Publish to src/Complice.Web/wwwroot/samples/<province>/, where
    the home and pilot pages link them. Stops only the app it started.

.EXAMPLE
    .\scripts\make-samples.ps1 -Database Complice_Dev5 -Port 5401 -Publish
#>
param(
    [string]$Server = '.\SQLEXPRESS',
    [string]$Database = 'Complice_Samples',
    [int]$Port = 5401,
    [string]$Out = (Join-Path ([IO.Path]::GetTempPath()) 'complice-samples'),
    [switch]$Publish
)

$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [Text.Encoding]::UTF8
if ($Database -eq 'Complice') { throw 'The samples drop their database: name another one than Complice (-Database Complice_Samples).' }
$root = Resolve-Path (Join-Path $PSScriptRoot '..')
# The app's own build, mail and file folders, so nothing mixes with a dev app or another worktree's checks.
if (-not $env:COMPLICE_TEST_BUILD) { $env:COMPLICE_TEST_BUILD = Join-Path ([IO.Path]::GetTempPath()) "complice-samples-build-$Port" }
$work = Join-Path ([IO.Path]::GetTempPath()) "complice-samples-work-$Port"
$env:Email__FileFolder = Join-Path $work 'mail'
$env:Storage__LocalRoot = Join-Path $work 'files'
. "$PSScriptRoot/lib/TestApp.ps1"

Write-Host "Fresh database $Database..." -ForegroundColor Cyan
Invoke-TestSql $Server 'master' "IF DB_ID('$Database') IS NOT NULL BEGIN ALTER DATABASE [$Database] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$Database]; END" | Out-Null
& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'db-publish.ps1') -Server $Server -Database $Database -SeedTestData 0 | Out-Host
if ($LASTEXITCODE -ne 0) { throw 'The database could not be published.' }

Install-BrowserTools
Build-TestApp $root
if (Test-Path $work) { Remove-Item $work -Recurse -Force }
New-Item -ItemType Directory -Force -Path $env:Email__FileFolder, $env:Storage__LocalRoot | Out-Null
if (Test-Path $Out) { Remove-Item $Out -Recurse -Force }

$auth = if ($env:COMPLICE_SQL_USER) { "User ID=$($env:COMPLICE_SQL_USER);Password=$($env:COMPLICE_SQL_PASSWORD)" } else { 'Trusted_Connection=True' }
$env:ConnectionStrings__Complice = "Server=$Server;Database=$Database;$auth;TrustServerCertificate=True"
# Signatures record the signer's network address; locally it would be "::1". The sample app reads X-Forwarded-For (as on
# Azure) and make-samples.mjs sends 203.0.113.25, an address reserved for documentation (RFC 5737), never a real one.
$env:ASPNETCORE_FORWARDEDHEADERS_ENABLED = 'true'
$app = $null
$exit = 1
try {
    $app = Start-TestApp $Port
    Push-Location $BrowserTools
    try {
        node make-samples.mjs $Port $env:Email__FileFolder $Out | Out-Host
        $exit = $LASTEXITCODE
    }
    finally { Pop-Location }
}
finally {
    Stop-TestApp $app
    Remove-Item env:ConnectionStrings__Complice, env:Email__FileFolder, env:Storage__LocalRoot, env:ASPNETCORE_FORWARDEDHEADERS_ENABLED -ErrorAction SilentlyContinue
}
if ($exit -ne 0) { throw 'The samples could not be made: see above.' }

$files = Get-ChildItem $Out -Recurse -File -Filter *.pdf
$files | ForEach-Object { '{0,-50} {1,6} KB' -f $_.FullName.Substring($Out.Length + 1), [math]::Round($_.Length / 1KB) } | Out-Host
$large = @($files | Where-Object Length -gt 1MB)
if ($large) { Write-Warning "Over 1 MB: $($large.Name -join ', ')" }
if ($Publish) {
    $target = Join-Path $root 'src/Complice.Web/wwwroot/samples'
    foreach ($file in $files) {
        $dest = Join-Path $target $file.FullName.Substring($Out.Length + 1)
        New-Item -ItemType Directory -Force -Path (Split-Path $dest) | Out-Null
        Copy-Item $file.FullName $dest -Force
    }
    Write-Host "Copied to $target." -ForegroundColor Green
}
else { Write-Host "Samples in $Out (add -Publish to copy them to wwwroot/samples)." -ForegroundColor Green }
