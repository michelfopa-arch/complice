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
