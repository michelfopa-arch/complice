<#
.SYNOPSIS
  Restore drill: proves the database backups and the file soft delete really bring data back. Safe to run again.

.DESCRIPTION
  Database
  1. Point-in-time restore of Complice, as it was 15 minutes ago (or -PointInTime), into a NEW database
     Complice-drill-<yyyyMMddHHmm> on the same server (Basic). Production is never written to (except the
     two markers of -ProveRpo, below).
  2. Waits until the copy is online and prints how long it took: that is our real restore time.
  3. Read-only checks on the copy, compared with production: row counts of key tables (reference data must match),
     latest timestamps (none after the restore point), number of tables, Row-Level Security on (no tenant row visible
     without a tenant), the AppExecutor role and the web app's user in it, and ops.Health_Check.
  4. Deletes the copy (only ever a database named "Complice-drill-*"), unless -Keep.
  This laptop's IP address is let through the SQL firewall for the run only. Sign-in: your az login (Entra token).

  Files
  5. Counts the blobs in "files" if your sign-in may read them (by design it may not: only the app reads customer
     files; customer blobs are never touched).
  6. Uploads a test blob to media/drill/, deletes it, brings it back from its previous version (versioning is on, so
     a deleted blob is kept as a version for 30 days; "undelete" alone does not bring back the current blob), checks
     its content, then deletes it (its old versions go 30 days later by the lifecycle rule).

  Data-loss proof (-ProveRpo)
  Before step 1, writes marker A into production (ops.DrillMarker_Write: one row in ops.DrillMarker, no business or
  personal data; the only write the drill ever makes), waits -RpoWaitMinutes (5), writes marker B, and restores to
  30 seconds after A. The copy must hold A (a change made about 5 minutes before the restore request is not lost) and
  must not hold B (the copy really is the database as it was at the restore point). If production does not have
  ops.DrillMarker yet (the DACPAC that adds it is not deployed), the proof is skipped with a message and the usual
  drill runs.

  Ends with the timings and a PASS/FAIL summary. Exit code 1 on FAIL. No secret, key or token is printed.

.EXAMPLE
  ./scripts/azure-restore-drill.ps1
  ./scripts/azure-restore-drill.ps1 -ProveRpo                                       # about 5 minutes longer
  ./scripts/azure-restore-drill.ps1 -PointInTime "2026-12-14T15:00:00Z" -Keep      # first step of a real restore
  ./scripts/azure-restore-drill.ps1 -SkipStorage
#>
param(
    [string]$Prefix = "complice-on",
    [string]$PointInTime,         # UTC, e.g. 2026-12-14T15:00:00Z; default: 15 minutes ago
    [switch]$Keep,                # keep the restored copy (a real restore, or to look at it)
    [switch]$SkipStorage,
    [switch]$SkipDatabase,
    [switch]$ProveRpo,            # write a marker, wait, restore to just after it, find it in the copy
    [int]$RpoWaitMinutes = 5,
    [int]$TimeoutMinutes = 90
)
if ($ProveRpo -and ($PointInTime -or $SkipDatabase)) { throw "-ProveRpo chooses the restore point itself: do not combine it with -PointInTime or -SkipDatabase." }

$ErrorActionPreference = "Stop"
. (Join-Path $PSScriptRoot "azure/AzureNames.ps1")
. (Join-Path $PSScriptRoot "azure/AzureSql.ps1")

function Write-Step([string]$text) { Write-Host "`n== $text" -ForegroundColor Cyan }

$results = New-Object System.Collections.Generic.List[object]
function Add-Result([string]$check, [bool]$ok, [string]$detail) {
    $results.Add([pscustomobject]@{ Check = $check; Result = $(if ($ok) { "PASS" } else { "FAIL" }); Detail = $detail })
    $color = if ($ok) { "Green" } else { "Red" }
    Write-Host ("  [{0}] {1}: {2}" -f $(if ($ok) { "PASS" } else { "FAIL" }), $check, $detail) -ForegroundColor $color
}
function Format-Duration([TimeSpan]$t) { "{0}m {1:00}s" -f [int][Math]::Floor($t.TotalMinutes), $t.Seconds }

# The only databases this script may ever delete. Anything else is a bug: stop.
function Assert-DrillName([string]$name) {
    if (-not $name -or -not $name.StartsWith("Complice-drill-", [StringComparison]::Ordinal) -or $name.Length -le 15) {
        throw "Refusing to delete database '$name': only databases named Complice-drill-* may be deleted by the drill."
    }
}
function Remove-DrillDatabase([string]$name) {
    Assert-DrillName $name
    Invoke-AzChecked sql db delete --server $n.SqlServer --resource-group $rg --name $name --yes | Out-Null
}

$n = Get-CompliceAzureNames -Prefix $Prefix
$rg = $n.ResourceGroup
$sqlHost = "$($n.SqlServer).database.windows.net"
$timings = [ordered]@{}
$runStart = Get-Date
$notes = New-Object System.Collections.Generic.List[string]

# ------------------------------------------------------------------ Data-loss proof: markers in production
$markerA = $null; $markerB = $null; $markerAUtc = $null; $markerBUtc = $null
if ($ProveRpo) {
    Write-Step "Data-loss proof: marker in $($n.Database), then $RpoWaitMinutes minutes' wait"
    $rpoRule = $null
    try {
        $rpoRule = Open-SqlFirewallForMe $n.SqlServer $rg
        $token = Get-SqlAccessToken
        $hasMarker = (Invoke-SqlWithToken $sqlHost $n.Database $token "SELECT CASE WHEN OBJECT_ID(N'ops.DrillMarker_Write', N'P') IS NULL OR OBJECT_ID(N'ops.DrillMarker_Find', N'P') IS NULL THEN 0 ELSE 1 END AS [Ready];").Rows[0].Ready
        if ([int]$hasMarker -ne 1) {
            $msg = "Data-loss proof skipped: production has no ops.DrillMarker yet (it comes with the next deploy of the DACPAC). The usual drill runs."
            Write-Host "  $msg" -ForegroundColor Yellow
            $notes.Add($msg)
        }
        else {
            # Random GUIDs made here, so nothing from outside goes into the SQL text.
            $a = [guid]::NewGuid()
            $markerAUtc = [datetime](Invoke-SqlWithToken $sqlHost $n.Database $token "EXEC [ops].[DrillMarker_Write] @Marker = '$a';").Rows[0].WrittenUtc
            $markerA = $a
            Write-Host "  Marker A written at $($markerAUtc.ToString('yyyy-MM-ddTHH:mm:ss.fffZ')); waiting $RpoWaitMinutes minutes" -ForegroundColor DarkGray
            Close-SqlFirewallForMe $n.SqlServer $rg $rpoRule; $rpoRule = $null
            $token = $null
            Start-Sleep -Seconds ($RpoWaitMinutes * 60)
            $rpoRule = Open-SqlFirewallForMe $n.SqlServer $rg
            $token = Get-SqlAccessToken
            $b = [guid]::NewGuid()
            $markerBUtc = [datetime](Invoke-SqlWithToken $sqlHost $n.Database $token "EXEC [ops].[DrillMarker_Write] @Marker = '$b';").Rows[0].WrittenUtc
            $markerB = $b
            $PointInTime = $markerAUtc.AddSeconds(30).ToString("yyyy-MM-ddTHH:mm:ssZ")
            Write-Host "  Marker B written at $($markerBUtc.ToString('yyyy-MM-ddTHH:mm:ss.fffZ')); restore point $PointInTime (30 s after A)" -ForegroundColor DarkGray
        }
        $token = $null
    }
    finally { Close-SqlFirewallForMe $n.SqlServer $rg $rpoRule }
}

# ------------------------------------------------------------------ Database
if (-not $SkipDatabase) {
    Write-Step "Database: point-in-time restore of $($n.Database) on $($n.SqlServer)"
    $source = Invoke-AzChecked sql db show --server $n.SqlServer --resource-group $rg --name $n.Database `
        --query "{status:status, earliest:earliestRestoreDate, sku:currentServiceObjectiveName}" -o json | ConvertFrom-Json
    if ($source.status -ne "Online") { throw "$($n.Database) is $($source.status), not Online." }
    $earliest = ([DateTimeOffset]::Parse([string]$source.earliest)).UtcDateTime
    $nowUtc = (Get-Date).ToUniversalTime()
    $pit = if ($PointInTime) { ([DateTimeOffset]::Parse($PointInTime)).UtcDateTime } else { $nowUtc.AddMinutes(-15) }
    if ($pit -gt $nowUtc) { throw "-PointInTime is in the future." }
    if ($pit -lt $earliest) {
        if ($PointInTime) { throw "-PointInTime is before the earliest restore point ($($earliest.ToString('u')))." }
        $pit = $earliest.AddMinutes(1)
    }
    $pitText = $pit.ToString("yyyy-MM-ddTHH:mm:ssZ")
    $drill = "Complice-drill-" + $nowUtc.ToString("yyyyMMddHHmm")
    Assert-DrillName $drill
    $ltr = Invoke-AzChecked sql db ltr-policy show --server $n.SqlServer --resource-group $rg --name $n.Database -o json | ConvertFrom-Json
    Write-Host "  Long-term backups: weekly $($ltr.weeklyRetention), monthly $($ltr.monthlyRetention), yearly $($ltr.yearlyRetention) (plan: P5W, P3M, none yearly: PT0S)" -ForegroundColor DarkGray
    Write-Host "  Source tier $($source.sku); earliest restore point $($earliest.ToString('yyyy-MM-ddTHH:mm:ssZ')); restoring to $pitText into $drill" -ForegroundColor DarkGray

    # Filtered here, not in --query: az is a .cmd and cmd.exe mangles parentheses.
    $others = @(Invoke-AzChecked sql db list --server $n.SqlServer --resource-group $rg --query "[].name" -o tsv) |
        ForEach-Object { $_ -split "`r?`n" } | Where-Object { $_ -like "Complice-drill-*" -and $_ -ne $drill }
    if ($others) { Write-Warning "Drill copies left from earlier runs (cost money; delete when no longer needed): $($others -join ', ')" }
    if (Invoke-AzQuiet sql db show --server $n.SqlServer --resource-group $rg --name $drill --query name -o tsv --only-show-errors) {
        throw "$drill already exists (a drill started this minute). Wait a minute and run again."
    }

    $restoreWatch = [Diagnostics.Stopwatch]::StartNew()
    $restoreStarted = $false
    $rule = $null
    try {
        $restoreRequestedUtc = (Get-Date).ToUniversalTime()
        Invoke-AzChecked sql db restore --resource-group $rg --server $n.SqlServer --name $n.Database --dest-name $drill `
            --time $pitText --edition Basic --service-objective Basic --no-wait | Out-Null
        $restoreStarted = $true
        $deadline = (Get-Date).AddMinutes($TimeoutMinutes)
        $status = ""
        while ($true) {
            $status = Invoke-AzQuiet sql db show --server $n.SqlServer --resource-group $rg --name $drill --query status -o tsv --only-show-errors
            if ($status -eq "Online") { break }
            if ((Get-Date) -gt $deadline) { throw "The copy was not online after $TimeoutMinutes minutes (status: '$status')." }
            Write-Host ("  {0} {1}" -f (Format-Duration $restoreWatch.Elapsed), $(if ($status) { $status } else { "restore in progress" })) -ForegroundColor DarkGray
            Start-Sleep -Seconds 20
        }
        $restoreWatch.Stop()
        $timings["Database restore (request to online)"] = Format-Duration $restoreWatch.Elapsed
        Add-Result "Restore" $true "$drill online after $(Format-Duration $restoreWatch.Elapsed), restore point $pitText"

        Write-Step "Database: read-only checks, copy vs production"
        $rule = Open-SqlFirewallForMe $n.SqlServer $rg
        $token = Get-SqlAccessToken

        # Counts with the operator context: Row-Level Security would otherwise hide every tenant row (dbo included).
        # sp_set_session_context only sets this connection's context; nothing is written.
        $countsSql = @"
EXEC sp_set_session_context N'Operator', 1;
SELECT [TableName], [RowTotal], [LatestUtc], [Reference] FROM (
              SELECT N'rules.Jurisdiction'    AS [TableName], COUNT_BIG(*) AS [RowTotal], CAST(NULL AS DATETIME2(0)) AS [LatestUtc], 1 AS [Reference] FROM [rules].[Jurisdiction]
    UNION ALL SELECT N'rules.Obligation',     COUNT_BIG(*), NULL, 1 FROM [rules].[Obligation]
    UNION ALL SELECT N'rules.Template',       COUNT_BIG(*), NULL, 1 FROM [rules].[Template]
    UNION ALL SELECT N'rules.TemplateVersion',COUNT_BIG(*), NULL, 1 FROM [rules].[TemplateVersion]
    UNION ALL SELECT N'rules.Poster',         COUNT_BIG(*), NULL, 1 FROM [rules].[Poster]
    UNION ALL SELECT N'rules.TrainingCourse', COUNT_BIG(*), NULL, 1 FROM [rules].[TrainingCourse]
    UNION ALL SELECT N'tenant.Tenant',        COUNT_BIG(*), MAX([CreatedUtc]), 0 FROM [tenant].[Tenant]
    UNION ALL SELECT N'auth.AppUser',         COUNT_BIG(*), MAX([CreatedUtc]), 0 FROM [auth].[AppUser]
    UNION ALL SELECT N'tenant.Employee',      COUNT_BIG(*), MAX([CreatedUtc]), 0 FROM [tenant].[Employee]
    UNION ALL SELECT N'auth.LoginCode',       COUNT_BIG(*), MAX([CreatedUtc]), 0 FROM [auth].[LoginCode]
    UNION ALL SELECT N'ops.EmailOutbox',      COUNT_BIG(*), MAX([CreatedUtc]), 0 FROM [ops].[EmailOutbox]
    UNION ALL SELECT N'(all user tables)',    (SELECT SUM(p.[row_count]) FROM sys.dm_db_partition_stats p JOIN sys.tables t ON t.[object_id] = p.[object_id] WHERE p.[index_id] IN (0, 1)), NULL, 0
    UNION ALL SELECT N'(number of tables)',   (SELECT COUNT_BIG(*) FROM sys.tables), NULL, 1
) x;
"@
        $prod = Invoke-SqlWithToken $sqlHost $n.Database $token $countsSql
        $copy = Invoke-SqlWithToken $sqlHost $drill $token $countsSql

        $rows = foreach ($c in $copy.Rows) {
            $p = $prod.Rows | Where-Object { $_.TableName -eq $c.TableName } | Select-Object -First 1
            [pscustomobject]@{
                Table       = $c.TableName
                Production  = $p.RowTotal
                Copy        = $c.RowTotal
                CopyLatest  = $(if ($c.LatestUtc -is [DBNull]) { "" } else { ([datetime]$c.LatestUtc).ToString("yyyy-MM-dd HH:mm:ss") })
                ProdLatest  = $(if ($p.LatestUtc -is [DBNull]) { "" } else { ([datetime]$p.LatestUtc).ToString("yyyy-MM-dd HH:mm:ss") })
                Reference   = [int]$c.Reference -eq 1
            }
        }
        $rows | Format-Table Table, Production, Copy, ProdLatest, CopyLatest -AutoSize | Out-String | Write-Host

        $refDiff = @($rows | Where-Object { $_.Reference -and $_.Production -ne $_.Copy })
        Add-Result "Reference data and schema" ($refDiff.Count -eq 0) $(if ($refDiff.Count -eq 0) { "same counts as production in $(@($rows | Where-Object Reference).Count) checks" } else { "differs: $(($refDiff | ForEach-Object { "$($_.Table) $($_.Production)/$($_.Copy)" }) -join ', ') (a deploy after the restore point would explain it)" })
        $jur = ($rows | Where-Object Table -eq "rules.Jurisdiction").Copy
        Add-Result "Copy has data" ([long]$jur -gt 0) "rules.Jurisdiction rows: $jur; all user tables: $(($rows | Where-Object Table -eq '(all user tables)').Copy) rows (production $(($rows | Where-Object Table -eq '(all user tables)').Production))"
        $late = @($rows | Where-Object { $_.CopyLatest -and ([datetime]$_.CopyLatest) -gt $pit.AddSeconds(1) })
        Add-Result "Nothing after the restore point" ($late.Count -eq 0) $(if ($late.Count -eq 0) { "latest timestamps in the copy are all before $pitText" } else { "rows after the restore point in: $(($late | ForEach-Object Table) -join ', ')" })
        $tenantDiff = @($rows | Where-Object { -not $_.Reference -and $_.Table -notlike "(*" -and $_.Production -ne $_.Copy })
        Write-Host ("  Info: business tables differing from production (changes since the restore point, expected): {0}" -f $(if ($tenantDiff) { ($tenantDiff | ForEach-Object { "$($_.Table) $($_.Production)->$($_.Copy)" }) -join ', ' } else { "none" })) -ForegroundColor DarkGray

        $securitySql = @"
SELECT
    (SELECT COUNT(*) FROM sys.security_policies WHERE [name] = N'TenantIsolation' AND [is_enabled] = 1) AS [RlsOn],
    (SELECT COUNT(*) FROM [tenant].[Tenant]) AS [TenantsWithoutContext],
    (SELECT COUNT(*) FROM sys.database_principals WHERE [name] = N'AppExecutor' AND [type] = 'R') AS [AppExecutor],
    (SELECT COUNT(*) FROM sys.database_role_members m
        JOIN sys.database_principals r ON r.[principal_id] = m.[role_principal_id]
        JOIN sys.database_principals u ON u.[principal_id] = m.[member_principal_id]
        WHERE r.[name] = N'AppExecutor' AND u.[name] = N'$($n.WebApp)') AS [AppUserInRole];
"@
        $sec = (Invoke-SqlWithToken $sqlHost $drill $token $securitySql).Rows[0]
        $tenants = [long](($rows | Where-Object Table -eq "tenant.Tenant").Copy)
        $rlsOk = ([int]$sec.RlsOn -eq 1) -and ([int]$sec.TenantsWithoutContext -eq 0)
        Add-Result "Row-Level Security" $rlsOk "policy on: $([int]$sec.RlsOn -eq 1); tenant rows visible without a tenant: $($sec.TenantsWithoutContext) of $tenants"
        Add-Result "App access" (([int]$sec.AppExecutor -eq 1) -and ([int]$sec.AppUserInRole -eq 1)) "AppExecutor role: $($sec.AppExecutor); web app user in it: $($sec.AppUserInRole)"

        $health = (Invoke-SqlWithToken $sqlHost $drill $token "EXEC [ops].[Health_Check];").Rows[0]
        Add-Result "ops.Health_Check" (($health.DatabaseName -eq $drill) -and ([int]$health.ActiveJurisdictionCount -gt 0)) "database $($health.DatabaseName), active jurisdictions $($health.ActiveJurisdictionCount)"

        if ($markerA) {
            $foundA = (Invoke-SqlWithToken $sqlHost $drill $token "EXEC [ops].[DrillMarker_Find] @Marker = '$markerA';").Rows.Count
            $foundB = (Invoke-SqlWithToken $sqlHost $drill $token "EXEC [ops].[DrillMarker_Find] @Marker = '$markerB';").Rows.Count
            $lag = $restoreRequestedUtc - $markerAUtc
            Add-Result "Data loss (recovery point)" ($foundA -eq 1) $(if ($foundA -eq 1) { "marker A, written $(Format-Duration $lag) before the restore request, is in the copy" } else { "marker A, written $(Format-Duration $lag) before the restore request, is NOT in the copy" })
            Add-Result "Copy stops at the restore point" ($foundB -eq 0) $(if ($foundB -eq 0) { "marker B, written after the restore point, is not in the copy" } else { "marker B, written after the restore point, is in the copy" })
            $timings["Marker A to restore request"] = Format-Duration $lag
        }
        $token = $null
    }
    catch {
        Add-Result "Database drill" $false $_.Exception.Message
    }
    finally {
        Close-SqlFirewallForMe $n.SqlServer $rg $rule
        if ($restoreStarted) {
            if ($Keep) {
                Write-Host "`n  Kept: $drill (delete it when done: it costs about 5 USD a month)." -ForegroundColor Yellow
            }
            else {
                Write-Step "Database: deleting $drill"
                try {
                    $deleteWatch = [Diagnostics.Stopwatch]::StartNew()
                    Remove-DrillDatabase $drill
                    $timings["Drill copy delete"] = Format-Duration $deleteWatch.Elapsed
                    $left = Invoke-AzQuiet sql db show --server $n.SqlServer --resource-group $rg --name $drill --query name -o tsv --only-show-errors
                    Add-Result "Drill copy removed" (-not $left) $(if ($left) { "$drill still exists" } else { "$drill deleted" })
                }
                catch { Add-Result "Drill copy removed" $false "$($_.Exception.Message) - delete $drill by hand once it is online." }
            }
        }
    }
}

# ------------------------------------------------------------------ Files
if (-not $SkipStorage) {
    Write-Step "Files: storage account $($n.Storage)"
    $account = $n.Storage
    $props = Invoke-AzChecked storage account blob-service-properties show --account-name $account --resource-group $rg `
        --query "{softDelete:deleteRetentionPolicy.enabled, days:deleteRetentionPolicy.days, versioning:isVersioningEnabled}" -o json | ConvertFrom-Json
    Add-Result "Soft delete and versioning" ([bool]$props.softDelete -and [bool]$props.versioning) "soft delete $($props.softDelete) ($($props.days) days), versioning $($props.versioning)"

    # Customer files: count only, and only if this sign-in may read them.
    $count = Invoke-AzQuiet storage blob list --account-name $account --container-name files --auth-mode login --num-results "*" --query "length(@)" -o tsv --only-show-errors
    if ($count) { Write-Host "  Info: blobs in 'files' (customer documents, not touched): $count" -ForegroundColor DarkGray }
    else { Write-Host "  Info: 'files' not counted: your sign-in has no data role on it (by design, only the app reads customer files)." -ForegroundColor DarkGray }

    $container = "media"
    $stamp = (Get-Date).ToUniversalTime().ToString("yyyyMMddHHmmss")
    $blob = "drill/restore-drill-$stamp.txt"
    $temp = Join-Path ([IO.Path]::GetTempPath()) "complice-drill-$stamp"
    New-Item -ItemType Directory -Force -Path $temp | Out-Null
    $upload = Join-Path $temp "up.txt"
    $back = Join-Path $temp "back.txt"
    $content = "Complice restore drill $stamp $([guid]::NewGuid())"
    [IO.File]::WriteAllText($upload, $content, (New-Object Text.UTF8Encoding($false)))

    function Remove-DrillBlobs([string]$name) {
        if (-not $name.StartsWith("drill/restore-drill-", [StringComparison]::Ordinal)) { throw "Refusing to delete blob '$name'." }
        # The current blob only. Its old versions cannot be deleted with Storage Blob Data Contributor (that needs
        # deleteBlobVersion, which the drill does not ask for): the lifecycle rule "delete-old-versions" removes them
        # 30 days later, as for every file.
        Invoke-AzQuiet storage blob delete --account-name $account --container-name $container --name $name --auth-mode login --only-show-errors | Out-Null
    }

    try {
        # Leftovers of a crashed earlier run (drill blobs only).
        $leftovers = @(Invoke-AzQuiet storage blob list --account-name $account --container-name $container --prefix "drill/restore-drill-" --auth-mode login --query "[].name" -o tsv --only-show-errors) | Where-Object { $_ }
        foreach ($l in $leftovers) { Remove-DrillBlobs $l }

        Invoke-AzChecked storage blob upload --account-name $account --container-name $container --name $blob --file $upload --auth-mode login --no-progress | Out-Null
        Invoke-AzChecked storage blob delete --account-name $account --container-name $container --name $blob --auth-mode login | Out-Null
        $gone = Invoke-AzChecked storage blob exists --account-name $account --container-name $container --name $blob --auth-mode login --query exists -o tsv
        if ($gone -ne "false") { throw "The test blob still exists after delete." }

        $blobWatch = [Diagnostics.Stopwatch]::StartNew()
        # With versioning on, the deleted blob lives on as its last version: copying that version over the name restores it.
        $version = (@(Invoke-AzChecked storage blob list --account-name $account --container-name $container --prefix $blob --include v --auth-mode login --query "[?name=='$blob'].versionId" -o tsv) -split "`r?`n" | Where-Object { $_ } | Sort-Object | Select-Object -Last 1)
        if (-not $version) { throw "No previous version found for the deleted test blob." }
        Invoke-AzChecked storage blob copy start --account-name $account --destination-container $container --destination-blob $blob `
            --source-uri "https://$account.blob.core.windows.net/$container/$($blob)?versionid=$version" --auth-mode login | Out-Null
        Invoke-AzChecked storage blob download --account-name $account --container-name $container --name $blob --file $back --auth-mode login --no-progress -o none | Out-Null
        $blobWatch.Stop()
        $restored = [IO.File]::ReadAllText($back)
        $timings["File restore (deleted blob back)"] = Format-Duration $blobWatch.Elapsed
        Add-Result "File restore" ($restored -eq $content) $(if ($restored -eq $content) { "deleted test blob brought back from its version, content identical" } else { "content differs after restore" })
    }
    catch {
        Add-Result "File restore" $false $_.Exception.Message
    }
    finally {
        Remove-DrillBlobs $blob
        Remove-Item $temp -Recurse -Force -ErrorAction SilentlyContinue
        $still = Invoke-AzQuiet storage blob exists --account-name $account --container-name $container --name $blob --auth-mode login --query exists -o tsv --only-show-errors
        Write-Host "  Test blob removed: $($still -eq 'false') (its old versions, a few bytes, go by the 30-day lifecycle rule)" -ForegroundColor DarkGray
    }
}

# ------------------------------------------------------------------ Summary
$timings["Whole drill"] = Format-Duration ((Get-Date) - $runStart)
Write-Step "Summary ($((Get-Date).ToUniversalTime().ToString('yyyy-MM-dd HH:mm')) UTC)"
foreach ($k in $timings.Keys) { Write-Host ("  {0,-38} {1}" -f $k, $timings[$k]) }
foreach ($note in $notes) { Write-Host "  Note: $note" -ForegroundColor Yellow }
$results | Format-Table Result, Check, Detail -AutoSize -Wrap | Out-String | Write-Host
$failed = @($results | Where-Object Result -eq "FAIL")
if ($failed.Count -eq 0 -and $results.Count -gt 0) {
    Write-Host "RESTORE DRILL: PASS" -ForegroundColor Green
    exit 0   # otherwise the exit code would be that of the last az call, which may be non-zero on a pass
}
else {
    Write-Host "RESTORE DRILL: FAIL ($($failed.Count) check(s))" -ForegroundColor Red
    exit 1
}
