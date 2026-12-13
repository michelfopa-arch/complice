<#
.SYNOPSIS
  Restore drill: restores the Azure SQL database to a new temporary database, checks it can be read, then deletes it.
  Safe to run again. Changes nothing in the live database or the web app.

.DESCRIPTION
  1. Shows the earliest point the live database can be restored to (point-in-time restore keeps 7 days on Basic).
  2. Deletes a drill database left by an earlier run, if any, then restores the live database as it was at
     -PointInTime (default: 15 minutes ago) into "<database>-drill" on the same server, tier Basic, local backups.
  3. Read checks on the copy, with your Microsoft Entra sign-in (this laptop's IP address is let through the SQL
     firewall for the run only): reference data present, Row-Level Security on, the AppExecutor role and the web
     app's user present, and counts of businesses, users and emails (counts only, nothing personal is shown).
  4. Deletes the drill database (keep it with -Keep, for example to copy rows back after a mistake; delete it after).
  The restore takes 5 to 30 minutes for a small database. A drill database costs about the same as the live one
  per hour it exists.

  A real restore (after a bad deploy or a mistake) follows the same steps with -Keep, then the steps in
  docs/ops/azure-go-live.md ("Restore for real").

.EXAMPLE
  ./scripts/azure-restore-drill.ps1
  ./scripts/azure-restore-drill.ps1 -PointInTime 2026-12-13T14:05:00Z -Keep
#>
param(
    [string]$Prefix = "complice-on",
    [string]$PointInTime,   # UTC, ISO 8601; default: 15 minutes ago
    [switch]$Keep
)

$ErrorActionPreference = "Stop"
. (Join-Path $PSScriptRoot "azure/AzureNames.ps1")
. (Join-Path $PSScriptRoot "azure/AzureSql.ps1")

function Invoke-Az {
    $output = az @args --only-show-errors 2>&1
    if ($LASTEXITCODE -ne 0) { throw "az $($args -join ' ') failed:`n$output" }
    return ($output | Out-String).Trim()
}
function Write-Step([string]$text) { Write-Host "`n== $text" -ForegroundColor Cyan }

$n = Get-CompliceAzureNames -Prefix $Prefix
$rg = $n.ResourceGroup
$sqlHost = "$($n.SqlServer).database.windows.net"
$drill = "$($n.Database)-drill"

Write-Step "Backups of $($n.Database)"
$live = Invoke-Az sql db show --server $n.SqlServer --resource-group $rg --name $n.Database -o json | ConvertFrom-Json
$earliest = ([DateTime]$live.earliestRestoreDate).ToUniversalTime()
Write-Host "  Earliest restore point (UTC): $($earliest.ToString('yyyy-MM-dd HH:mm'))"
Write-Host "  Backup copies: $($live.currentBackupStorageRedundancy) (Geo = also in the paired region, Canada East)"
$ltr = Invoke-Az sql db ltr-policy show --server $n.SqlServer --resource-group $rg --name $n.Database -o json | ConvertFrom-Json
Write-Host "  Long-term: weekly $($ltr.weeklyRetention), monthly $($ltr.monthlyRetention), yearly $($ltr.yearlyRetention)"

if ($PointInTime) { $when = ([DateTime]::Parse($PointInTime, [Globalization.CultureInfo]::InvariantCulture, [Globalization.DateTimeStyles]::AdjustToUniversal)) }
else { $when = (Get-Date).ToUniversalTime().AddMinutes(-15) }
if ($when -lt $earliest) { throw "$($when.ToString('u')) is before the earliest restore point. Use a later -PointInTime." }
$whenText = $when.ToString("yyyy-MM-ddTHH:mm:ssZ")

Write-Step "Restore $($n.Database) at $whenText -> $drill"
$old = Invoke-AzQuiet sql db show --server $n.SqlServer --resource-group $rg --name $drill --query name -o tsv --only-show-errors
if ($old) {
    Write-Host "  deleting the drill database left by an earlier run" -ForegroundColor DarkGray
    Invoke-Az sql db delete --server $n.SqlServer --resource-group $rg --name $drill --yes | Out-Null
}
$started = Get-Date
Invoke-Az sql db restore --server $n.SqlServer --resource-group $rg --name $n.Database --dest-name $drill --time $whenText `
    --edition Basic --capacity 5 --backup-storage-redundancy Local | Out-Null
Write-Host "  restored in $([int]((Get-Date) - $started).TotalMinutes) min" -ForegroundColor DarkGray

$failures = New-Object System.Collections.Generic.List[string]
$rule = $null
try {
    Write-Step "Read checks on $drill"
    $rule = Open-SqlFirewallForMe $n.SqlServer $rg
    $token = Get-SqlAccessToken
    # The operator flag lets this session count every tenant's rows through Row-Level Security, as the admin page does.
    $checks = @"
EXEC sys.sp_set_session_context N'Operator', 1, 1;
SELECT
    (SELECT COUNT(*) FROM rules.Jurisdiction) AS Jurisdictions,
    (SELECT COUNT(*) FROM rules.Obligation) AS Obligations,
    (SELECT COUNT(*) FROM sys.security_policies WHERE is_enabled = 1) AS SecurityPoliciesOn,
    (SELECT COUNT(*) FROM sys.database_principals WHERE name = N'AppExecutor' AND type = 'R') AS AppExecutorRole,
    (SELECT COUNT(*) FROM sys.database_principals WHERE name = N'$($n.WebApp)') AS WebAppUser,
    (SELECT COUNT(*) FROM tenant.Tenant) AS Businesses,
    (SELECT COUNT(*) FROM auth.AppUser) AS Users,
    (SELECT COUNT(*) FROM ops.EmailOutbox) AS Emails;
"@
    $row = (Invoke-SqlWithToken $sqlHost $drill $token $checks).Rows[0]
    foreach ($column in $row.Table.Columns) { Write-Host ("  {0,-20} {1}" -f $column.ColumnName, $row[$column.ColumnName]) }
    if ($row.Jurisdictions -lt 2) { $failures.Add("reference data missing (jurisdictions)") }
    if ($row.Obligations -lt 1) { $failures.Add("reference data missing (obligations)") }
    if ($row.SecurityPoliciesOn -lt 1) { $failures.Add("Row-Level Security is off") }
    if ($row.AppExecutorRole -ne 1) { $failures.Add("role AppExecutor missing") }
    if ($row.WebAppUser -ne 1) { $failures.Add("the web app's database user is missing (run ./scripts/azure-deploy.ps1 once)") }

    # The same health procedure the web app calls on /health.
    $health = (Invoke-SqlWithToken $sqlHost $drill $token "EXEC ops.Health_Check;").Rows[0]
    Write-Host "  ops.Health_Check     $($health[0]), $($health[1]) active jurisdiction(s)"
}
catch {
    $failures.Add("read checks could not run: $($_.Exception.Message)")
}
finally {
    Close-SqlFirewallForMe $n.SqlServer $rg $rule
    if (-not $Keep) {
        Write-Step "Delete $drill"
        az sql db delete --server $n.SqlServer --resource-group $rg --name $drill --yes --only-show-errors | Out-Null
        if ($LASTEXITCODE -ne 0) { Write-Warning "Could not delete ${drill}: delete it with az sql db delete --server $($n.SqlServer) --resource-group $rg --name $drill --yes" }
    }
    else {
        Write-Host "`n$drill is kept on $sqlHost. Delete it when done: ./scripts/azure-restore-drill.ps1 runs delete it first, or az sql db delete." -ForegroundColor Yellow
    }
}

if ($failures.Count -gt 0) {
    Write-Host "`nRestore drill FAILED:" -ForegroundColor Red
    $failures | ForEach-Object { Write-Host "  - $_" -ForegroundColor Red }
    exit 1
}
Write-Host "`nRestore drill passed: the database at $whenText was restored and read in $([int]((Get-Date) - $started).TotalMinutes) min." -ForegroundColor Green
