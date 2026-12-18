<#
.SYNOPSIS
  Tests, then publishes the database and the web app to Azure (after scripts/azure-provision.ps1).
  Also rolls the web app back to a package deployed earlier.

.DESCRIPTION
  1. Refuses to deploy uncommitted changes (so every deploy is a commit you can go back to).
  2. Runs the tests against this laptop's database (skip with -SkipTests).
  3. Publishes the database project to Azure SQL with your Microsoft Entra sign-in, without test data (SeedTestData=0),
     and never dropping data, users, role members or permissions. This laptop's IP address is let through the SQL
     firewall for the publish only, then removed. The time just before the publish is printed: it is the point to
     restore to with scripts/azure-restore-drill.ps1 -PointInTime if the new schema goes wrong.
  4. Gives the web app's managed identity access to the database (role AppExecutor: run procedures only).
     Then every page announces the update (roadmap #115), at least a minute before the restart; the new app ends the
     announcement once healthy. -Rollback does not announce: it goes back at once and never opens the SQL firewall.
  5. Publishes the web app (Release), keeps a copy of the package in %LOCALAPPDATA%\Complice\deploys (last 10),
     deploys it and waits for /health to answer Healthy.

  Rollback of the web app: ./scripts/azure-deploy.ps1 -Rollback deploys the package before the current one again
  (or -Package <zip> for a given one). It does not touch the database: the schema only ever grows, so an older app
  still runs on it; to undo data changes, restore the database to the printed time.

.EXAMPLE
  ./scripts/azure-deploy.ps1
  ./scripts/azure-deploy.ps1 -SkipTests
  ./scripts/azure-deploy.ps1 -Rollback
  ./scripts/azure-deploy.ps1 -Package "$env:LOCALAPPDATA\Complice\deploys\20261213-1015-a163d68.zip"
#>
param(
    [string]$Prefix = "complice-on",
    [switch]$SkipTests,
    [switch]$Rollback,
    [string]$Package,
    [switch]$AllowUncommitted
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot "azure/AzureNames.ps1")
. (Join-Path $PSScriptRoot "azure/AzureSql.ps1")

function Invoke-Az {
    $output = az @args --only-show-errors 2>&1
    if ($LASTEXITCODE -ne 0) { throw "az $($args -join ' ') failed:`n$output" }
    return ($output | Out-String).Trim()
}
function Write-Step([string]$text) { Write-Host "`n== $text" -ForegroundColor Cyan }

function Wait-Healthy([string]$url) {
    Write-Host "Waiting for $url/health ..." -ForegroundColor DarkGray
    for ($i = 0; $i -lt 60; $i++) {
        try { if ((Invoke-WebRequest "$url/health" -UseBasicParsing -TimeoutSec 20).Content -eq "Healthy") { return } } catch { }
        Start-Sleep -Seconds 5
    }
    throw "The site did not answer Healthy. Look at its log: az webapp log tail --name $($n.WebApp) --resource-group $rg. To go back: ./scripts/azure-deploy.ps1 -Rollback"
}

function Publish-Zip([string]$zip) {
    Invoke-Az webapp deploy --name $n.WebApp --resource-group $rg --src-path $zip --type zip --clean true --restart true | Out-Null
}

$n = Get-CompliceAzureNames -Prefix $Prefix
$rg = $n.ResourceGroup
$sqlHost = "$($n.SqlServer).database.windows.net"
$url = "https://$($n.WebApp).azurewebsites.net"
$deploys = Join-Path $env:LOCALAPPDATA "Complice\deploys"
New-Item -ItemType Directory -Force -Path $deploys | Out-Null

# ---- Rollback: an earlier package, no build, no tests, no database change.
if ($Rollback -or $Package) {
    if (-not $Package) {
        $packages = @(Get-ChildItem $deploys -Filter *.zip | Sort-Object Name -Descending)
        if ($packages.Count -lt 2) { throw "No earlier package in $deploys to go back to. Deploy an older commit instead: git checkout <commit>, then this script." }
        $Package = $packages[1].FullName
    }
    if (-not (Test-Path $Package)) { throw "Package not found: $Package" }
    Write-Step "Rollback: $(Split-Path -Leaf $Package) -> $($n.WebApp)"
    Publish-Zip $Package
    Wait-Healthy $url
    # -Rollback always means "the package before the newest one"; to go further back, name one with -Package.
    Write-Host "`nRolled back: $url" -ForegroundColor Green
    return
}

# ---- A deploy is always a commit.
$commit = (git -C $root rev-parse --short HEAD).Trim()
$dirty = git -C $root status --porcelain
if ($dirty -and -not $AllowUncommitted) { throw "Uncommitted changes: commit them first (a deploy must be a commit you can go back to), or pass -AllowUncommitted." }
$branch = (git -C $root rev-parse --abbrev-ref HEAD).Trim()
if ($branch -ne "main") { Write-Warning "Deploying branch '$branch', not main." }

if (-not $SkipTests) {
    Write-Step "Tests"
    dotnet test (Join-Path $root "tests/Complice.Tests") --nologo -v quiet
    if ($LASTEXITCODE -ne 0) { throw "Tests failed: nothing was deployed." }
}

Write-Step "Database: $sqlHost / $($n.Database)"
# The database must exist with its tier (Basic) before the publish; sqlpackage would otherwise create a costly default one.
$dbExists = Invoke-AzQuiet sql db show --server $n.SqlServer --resource-group $rg --name $n.Database --query name -o tsv --only-show-errors
if (-not $dbExists) { throw "Database $($n.Database) not found. Run ./scripts/azure-provision.ps1 first." }

dotnet build (Join-Path $root "src/Complice.Database/Complice.Database.sqlproj") -c Release --nologo -v quiet
if ($LASTEXITCODE -ne 0) { throw "Database project build failed." }
$dacpac = Join-Path $root "src/Complice.Database/bin/Release/Complice.Database.dacpac"

$restorePoint = (Get-Date).ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ")
$rule = Open-SqlFirewallForMe $n.SqlServer $rg
try {
    $token = Get-SqlAccessToken
    sqlpackage /Action:Publish /SourceFile:"$dacpac" /TargetServerName:$sqlHost /TargetDatabaseName:$($n.Database) `
        /AccessToken:$token /Variables:SeedTestData=0 /p:BlockOnPossibleDataLoss=True `
        /p:DropObjectsNotInSource=False /p:DropRoleMembersNotInSource=False /p:DropPermissionsNotInSource=False
    if ($LASTEXITCODE -ne 0) { throw "Database publish failed. The web app was not changed." }
    Write-Host "Restore point before this publish (UTC): $restorePoint" -ForegroundColor DarkGray

    Write-Step "Database access for the web app"
    # The managed identity becomes a database user from its application id, so no directory lookup is needed.
    $principalId = Invoke-Az webapp identity show --name $n.WebApp --resource-group $rg --query principalId -o tsv
    $appId = Invoke-Az ad sp show --id $principalId --query appId -o tsv
    $sid = "0x" + ((([Guid]$appId).ToByteArray() | ForEach-Object { $_.ToString("X2") }) -join "")
    $grant = @"
IF DATABASE_PRINCIPAL_ID(N'$($n.WebApp)') IS NULL
    CREATE USER [$($n.WebApp)] WITH SID = $sid, TYPE = E;
IF IS_ROLEMEMBER(N'AppExecutor', N'$($n.WebApp)') = 0
    ALTER ROLE [AppExecutor] ADD MEMBER [$($n.WebApp)];
-- The app's user must have no other role: it runs procedures only (AD-3), and Row-Level Security applies to it.
SELECT r.name AS RoleName FROM sys.database_role_members m
JOIN sys.database_principals r ON r.principal_id = m.role_principal_id
JOIN sys.database_principals u ON u.principal_id = m.member_principal_id
WHERE u.name = N'$($n.WebApp)' AND r.name <> N'AppExecutor';
"@
    $extra = Invoke-SqlWithToken $sqlHost $n.Database $token $grant
    if ($extra.Rows.Count -gt 0) { Write-Warning "The web app's database user is also in: $(($extra.Rows | ForEach-Object RoleName) -join ', '). Remove it: it should only be in AppExecutor." }
    $notice = Start-DeployNotice $sqlHost $n.Database $token
}
finally {
    Close-SqlFirewallForMe $n.SqlServer $rg $rule
}

Write-Step "Web app: $($n.WebApp) (commit $commit)"
$out = Join-Path ([IO.Path]::GetTempPath()) "complice-publish"
$zip = Join-Path $deploys ("{0}-{1}.zip" -f (Get-Date -Format "yyyyMMdd-HHmm"), $commit)
Remove-Item $out -Recurse -Force -ErrorAction SilentlyContinue
dotnet publish (Join-Path $root "src/Complice.Web") -c Release -o $out --nologo -v quiet
if ($LASTEXITCODE -ne 0) { throw "Web app publish failed." }
# Entry names must use "/": Linux (App Service) cannot read "\\". In Windows PowerShell 5.1 both Compress-Archive and
# ZipFile.CreateFromDirectory write "\\" (the first deploy failed on it), so each file is added with its own name.
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
Remove-Item $zip -Force -ErrorAction SilentlyContinue
$base = (Resolve-Path $out).Path.TrimEnd('\', '/')
$archive = [IO.Compression.ZipFile]::Open($zip, [IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($file in Get-ChildItem $base -Recurse -File) {
        $entry = $file.FullName.Substring($base.Length + 1).Replace('\', '/')
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $file.FullName, $entry, [IO.Compression.CompressionLevel]::Optimal) | Out-Null
    }
}
finally { $archive.Dispose() }
Get-ChildItem $deploys -Filter *.zip | Sort-Object Name -Descending | Select-Object -Skip 10 | Remove-Item -Force

Wait-DeployNotice $notice
Publish-Zip $zip
Wait-Healthy $url

# While the site is private (Seo__NoIndex=true), every page must ask search engines not to list it.
$noIndex = Invoke-AzQuiet webapp config appsettings list --name $n.WebApp --resource-group $rg --query "[?name=='Seo__NoIndex'].value | [0]" -o tsv --only-show-errors
if ($noIndex -eq "true") {
    $robots = (Invoke-WebRequest "$url/en" -UseBasicParsing -TimeoutSec 30).Headers["X-Robots-Tag"]
    if ($robots -notlike "*noindex*") { Write-Warning "The site is meant to be private but pages do not carry X-Robots-Tag: noindex." }
}

Write-Host "`nDeployed commit $commit`: $url" -ForegroundColor Green
Write-Host "Package kept: $zip" -ForegroundColor DarkGray
