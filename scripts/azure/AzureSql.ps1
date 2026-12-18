# Helpers for the scripts that reach Azure SQL from this laptop (azure-deploy.ps1, azure-restore-drill.ps1).
# Sign-in is your Microsoft Entra account (az login): no SQL password exists anywhere.

function Invoke-AzChecked {
    $output = az @args --only-show-errors 2>&1
    if ($LASTEXITCODE -ne 0) { throw "az $($args[0..2] -join ' ') ... failed:`n$output" }
    return ($output | Out-String).Trim()
}

# Lets this laptop's public IP address through the SQL firewall, for the length of one script run.
# Returns the rule name; pass it to Close-SqlFirewallForMe in a finally block so the rule never stays open.
# -Rule names the rule (the GitHub deploy uses one per run); by default it is named after this computer.
function Open-SqlFirewallForMe([string]$Server, [string]$ResourceGroup, [string]$Rule) {
    $ip = (Invoke-RestMethod "https://api.ipify.org" -TimeoutSec 20).Trim()
    if ($ip -notmatch '^\d{1,3}(\.\d{1,3}){3}$') { throw "Could not find this laptop's public IP address." }
    $rule = if ($Rule) { $Rule } else { "laptop-$([Environment]::MachineName.ToLowerInvariant())" }
    Invoke-AzChecked sql server firewall-rule create --server $Server --resource-group $ResourceGroup --name $rule `
        --start-ip-address $ip --end-ip-address $ip | Out-Null
    return $rule
}

function Close-SqlFirewallForMe([string]$Server, [string]$ResourceGroup, [string]$Rule) {
    if (-not $Rule) { return }
    Invoke-AzQuiet sql server firewall-rule delete --server $Server --resource-group $ResourceGroup --name $Rule --only-show-errors | Out-Null
}

# An access token for Azure SQL from the az sign-in. Never printed.
function Get-SqlAccessToken {
    return Invoke-AzChecked account get-access-token --resource https://database.windows.net/ --query accessToken -o tsv
}

# Raises the "update in progress" notice on every page (roadmap #115, ops.DeployNotice_Start), so people get about a
# minute's warning before the restart. Call it while the SQL firewall is open, after the schema publish (the first
# deploy creates the procedure). The newly started app ends the notice itself; it also expires after 15 minutes.
# Never fails a deploy: returns the time it was raised, or nothing with a warning.
function Start-DeployNotice([string]$ServerHost, [string]$Database, [string]$Token) {
    try {
        Invoke-SqlWithToken $ServerHost $Database $Token 'EXEC ops.DeployNotice_Start' | Out-Null
        Write-Host 'The pages now say that an update is in progress.'
        return [DateTimeOffset]::UtcNow
    }
    catch { Write-Warning "The pages do not announce this update: $($_.Exception.Message)" }
}

# Waits until the notice has been up for a minute: builds and clean-up done since then count.
function Wait-DeployNotice($RaisedAt) {
    if (-not $RaisedAt) { return }
    $left = [math]::Ceiling(60 - ([DateTimeOffset]::UtcNow - $RaisedAt).TotalSeconds)
    if ($left -gt 0) { Write-Host "Waiting $left s so people can finish what they are doing..."; Start-Sleep -Seconds ([math]::Min($left, 60)) }
}

# Runs SQL with the token and returns the rows of the first result set (empty for statements without one).
function Invoke-SqlWithToken([string]$ServerHost, [string]$Database, [string]$Token, [string]$Sql) {
    $connection = New-Object System.Data.SqlClient.SqlConnection("Server=tcp:$ServerHost,1433;Database=$Database;Encrypt=True;TrustServerCertificate=False;Connection Timeout=60")
    $connection.AccessToken = $Token
    $connection.Open()
    try {
        $command = $connection.CreateCommand()
        $command.CommandText = $Sql
        $command.CommandTimeout = 120
        $table = New-Object System.Data.DataTable
        $reader = $command.ExecuteReader()
        try { $table.Load($reader) } finally { $reader.Dispose() }
        return , $table
    }
    finally {
        $connection.Dispose()
    }
}
