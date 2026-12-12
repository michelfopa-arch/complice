# Names of the Complice resources in Azure, the same on every laptop for the same subscription.
# Names that must be unique worldwide (web app, storage, Key Vault, SQL server) end with a short code
# derived from the subscription id, so nothing has to be saved between script runs.
function Get-CompliceAzureNames([string]$Prefix = "complice-on") {
    $subscriptionId = az account show --query id -o tsv
    if ($LASTEXITCODE -ne 0 -or -not $subscriptionId) { throw "Not signed in to Azure. Run: az login" }

    $sha = [Security.Cryptography.SHA256]::Create()
    $code = -join ($sha.ComputeHash([Text.Encoding]::UTF8.GetBytes("$subscriptionId/$Prefix"))[0..2] | ForEach-Object { $_.ToString("x2") })
    $compact = ($Prefix -replace '[^a-z0-9]', '')

    [pscustomobject]@{
        SubscriptionId = $subscriptionId
        Location       = "canadacentral"
        ResourceGroup  = "rg-$Prefix"
        Plan           = "asp-$Prefix"
        WebApp         = "$Prefix-$code"
        Storage        = ("st$compact$code").Substring(0, [Math]::Min(24, ("st$compact$code").Length))
        KeyVault       = ("kv-$Prefix-$code").Substring(0, [Math]::Min(24, ("kv-$Prefix-$code").Length))
        SqlServer      = "sql-$Prefix-$code"
        Database       = "Complice"
        LogAnalytics   = "log-$Prefix"
        AppInsights    = "appi-$Prefix"
        ActionGroup    = "ag-$Prefix"
        EmailService   = "ecs-$Prefix-$code"
        Communication  = "acs-$Prefix-$code"
    }
}
