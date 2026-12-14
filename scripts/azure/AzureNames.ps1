# Names of the Complice resources in Azure, the same on every laptop for the same subscription.
# Names that must be unique worldwide (web app, storage, Key Vault, SQL server) end with a short code
# derived from the subscription id, so nothing has to be saved between script runs.
# Runs az for a question whose normal answer may be "not found" (does it exist yet?): returns its output, or nothing
# when az fails. Windows PowerShell 5.1 turns a native command's stderr into a terminating error under
# $ErrorActionPreference = "Stop", even with 2>$null, so the preference is relaxed for this one call.
function Invoke-AzQuiet {
    $saved = $ErrorActionPreference
    $ErrorActionPreference = "Continue"
    try {
        $output = & az @args 2>$null
        if ($LASTEXITCODE -ne 0) { return }
        return $output
    }
    finally { $ErrorActionPreference = $saved }
}

# Reads a JSON array from az as one item per element. Windows PowerShell 5.1's ConvertFrom-Json returns the whole array
# as a single object, so "foreach" would see one item holding every element.
function ConvertFrom-AzJsonList {
    param([Parameter(ValueFromPipeline)] $Line)
    begin { $lines = New-Object System.Collections.Generic.List[string] }
    process { if ($null -ne $Line) { $lines.Add([string]$Line) } }
    end {
        $json = ($lines -join "`n").Trim()
        if ($json) { ($json | ConvertFrom-Json) | ForEach-Object { $_ } }
    }
}

function Get-CompliceAzureNames([string]$Prefix = "complice-on") {
    $subscriptionId = az account show --query id -o tsv
    if ($LASTEXITCODE -ne 0 -or -not $subscriptionId) { throw "Not signed in to Azure. Run: az login" }

    $sha = [Security.Cryptography.SHA256]::Create()
    $code = -join ($sha.ComputeHash([Text.Encoding]::UTF8.GetBytes("$subscriptionId/$Prefix"))[0..2] | ForEach-Object { $_.ToString("x2") })
    $compact = ($Prefix -replace '[^a-z0-9]', '')

    [pscustomobject]@{
        SubscriptionId = $subscriptionId
        Location       = "canadacentral"
        # Azure SQL: Canada Central refused new SQL servers for this subscription (2026-12-13, "RegionDoesNotAllowProvisioning").
        # Canada East keeps the data in Canada; its geo-backups go to the paired region, Canada Central.
        SqlLocation    = "canadaeast"
        ResourceGroup  = "rg-$Prefix"
        Plan           = "asp-$Prefix"
        WebApp         = "$Prefix-$code"
        Storage        = ("st$compact$code").Substring(0, [Math]::Min(24, ("st$compact$code").Length))
        KeyVault       = ("kv-$Prefix-$code").Substring(0, [Math]::Min(24, ("kv-$Prefix-$code").Length))
        # "-ce": the name without it stays held by Azure for Canada Central after the refused creation (2026-12-13).
        SqlServer      = "sql-$Prefix-$code-ce"
        Database       = "Complice"
        LogAnalytics   = "log-$Prefix"
        AppInsights    = "appi-$Prefix"
        ActionGroup    = "ag-$Prefix"
        EmailService   = "ecs-$Prefix-$code"
        Communication  = "acs-$Prefix-$code"
        # Azure AI Speech: neural voices for the marketing videos' narration (tools/video, scripts/azure-speech.ps1).
        Speech         = "spch-$Prefix-$code"
        # Azure OpenAI for the support agent's drafts (roadmap #80, scripts/azure-ai.ps1). Canada East: the only Canadian
        # region with a regional Standard deployment of a GPT-4o-class model (2026-12-14), so the text is processed in Canada.
        OpenAI         = "oai-$Prefix-$code"
        AiLocation     = "canadaeast"
    }
}
