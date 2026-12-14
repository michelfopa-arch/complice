<#
.SYNOPSIS
  Builds the Complice database project and publishes it to the local SQL Server.

.DESCRIPTION
  Creates the database the first time, then upgrades it in place (local data is kept).
  Works the same on every laptop whose SQL Server instance is named SQLEXPRESS (AD-13).
  Signs in with Windows, unless the environment variables COMPLICE_SQL_USER and COMPLICE_SQL_PASSWORD name a SQL
  login (the GitHub Actions run, .github/workflows/ci.yml, publishes to a SQL Server container that way).

.EXAMPLE
  ./scripts/db-publish.ps1                 # publish with test data
  ./scripts/db-publish.ps1 -SeedTestData 0 # publish without test data
  ./scripts/db-publish.ps1 -Server ".\OTHER" -Database ComplicePlay
#>
param(
    [string]$Server = ".\SQLEXPRESS",
    [string]$Database = "Complice",
    [ValidateSet("0", "1")]
    [string]$SeedTestData = "1"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root "src/Complice.Database/Complice.Database.sqlproj"
$dacpac = Join-Path $root "src/Complice.Database/bin/Debug/Complice.Database.dacpac"

if (-not (Get-Command sqlpackage -ErrorAction SilentlyContinue)) {
    throw "SqlPackage is missing. Install it with: dotnet tool install -g microsoft.sqlpackage"
}

Write-Host "Building the database project..." -ForegroundColor Cyan
dotnet build $project -c Debug --nologo -v quiet
if ($LASTEXITCODE -ne 0) { throw "Database project build failed." }

$auth = if ($env:COMPLICE_SQL_USER) { "User ID=$($env:COMPLICE_SQL_USER);Password=$($env:COMPLICE_SQL_PASSWORD)" } else { "Trusted_Connection=True" }
Write-Host "Publishing to $Server, database $Database (SeedTestData=$SeedTestData)..." -ForegroundColor Cyan
sqlpackage /Action:Publish `
    /SourceFile:"$dacpac" `
    /TargetConnectionString:"Server=$Server;Database=$Database;$auth;TrustServerCertificate=True;Connect Timeout=120" `
    /Variables:SeedTestData=$SeedTestData `
    /p:AllowIncompatiblePlatform=True `
    /p:BlockOnPossibleDataLoss=True `
    /p:CommandTimeout=900   # several developers publish at once on this laptop: the default timeout failed under load
if ($LASTEXITCODE -ne 0) { throw "Publish failed." }

Write-Host "Database $Database is up to date on $Server." -ForegroundColor Green
