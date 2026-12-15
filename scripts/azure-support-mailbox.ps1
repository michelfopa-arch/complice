<#
.SYNOPSIS
  Lets the support agent (roadmap #80) read the support mailbox and write drafts in it, and in no other mailbox.

.DESCRIPTION
  The web app reads support@complicequebec.ca through Microsoft Graph with its own managed identity (no password, no
  secret). Exchange Online "RBAC for Applications" gives that identity the role "Application Mail.ReadWrite"
  (read messages, create drafts) on that one mailbox only. No Microsoft Graph permission is granted in Microsoft Entra:
  such a grant would open every mailbox of the organization, and this script warns if one exists.

  Three steps, each safe to run again:

    ./scripts/azure-support-mailbox.ps1
        Prepares and checks (Azure sign-in only, changes nothing): the web app's identity, its ids, Graph grants that
        should not be there, Azure OpenAI, and prints what is left to do.

    ./scripts/azure-support-mailbox.ps1 -Grant            (the owner, once: needs an Exchange administrator)
        Opens a Microsoft sign-in window for Exchange Online, then:
        - checks the mailbox exists and has the aliases privacy@complicequebec.ca, support@compliceontario.ca and
          privacy@compliceontario.ca (adds the missing ones);
        - registers the web app's identity in Exchange and limits it to this mailbox (management scope + role
          assignment "Application Mail.ReadWrite");
        - deletes the mailbox's emails after 1 year (retention policy), as the privacy policy says;
        - with -ReplyFromAlias, lets drafts be sent from the province's own address (send from aliases);
        - tests the access (Test-ServicePrincipalAuthorization).
        Exchange can take up to 2 hours to apply a new role assignment.

    ./scripts/azure-support-mailbox.ps1 -Enable [-ReplyFromAlias]
        Turns the agent on in the web app (Support__Mailbox, Support__PollMinutes, Ai__Endpoint and Ai__Deployment when
        scripts/azure-ai.ps1 made the Azure OpenAI deployment; with -ReplyFromAlias the sender per
        province). -Disable turns it off again.

  Nothing in this script sends an email; the app never sends a reply: a person sends each draft from Outlook.

.EXAMPLE
  az login
  ./scripts/azure-support-mailbox.ps1
  ./scripts/azure-support-mailbox.ps1 -Grant -ReplyFromAlias
  ./scripts/azure-support-mailbox.ps1 -Enable -ReplyFromAlias
#>
param(
    [string]$Prefix = "complice-on",
    [string]$Mailbox = "support@complicequebec.ca",
    [string[]]$Aliases = @("privacy@complicequebec.ca", "support@compliceontario.ca", "privacy@compliceontario.ca"),
    [int]$PollMinutes = 15,
    [switch]$Grant,
    [switch]$Enable,
    [switch]$Disable,
    [switch]$ReplyFromAlias
)

$ErrorActionPreference = "Stop"
. (Join-Path $PSScriptRoot "azure/AzureNames.ps1")

function Invoke-Az {
    $output = az @args --only-show-errors 2>&1
    if ($LASTEXITCODE -ne 0) { throw "az $($args -join ' ') failed:`n$output" }
    return ($output | Out-String).Trim()
}
function Write-Step([string]$text) { Write-Host "`n== $text" -ForegroundColor Cyan }

$ScopeName = "Complice support mailbox"
$AssignmentName = "Complice support agent - Mail.ReadWrite"
$RetentionTag = "Complice support - delete after 1 year"
$RetentionPolicy = "Complice support mailbox"

$n = Get-CompliceAzureNames -Prefix $Prefix
$rg = $n.ResourceGroup
$azureTenant = Invoke-Az account show --query tenantId -o tsv

Write-Step "The web app's identity"
$principalId = Invoke-AzQuiet webapp identity show --name $n.WebApp --resource-group $rg --query principalId -o tsv --only-show-errors
if (-not $principalId) { throw "The web app $($n.WebApp) has no managed identity yet: run ./scripts/azure-provision.ps1 first." }
$appId = Invoke-Az ad sp show --id $principalId --query appId -o tsv
Write-Host "  Web app $($n.WebApp): service principal (object id) $principalId, application id $appId" -ForegroundColor DarkGray

# A Microsoft Graph Mail.* application permission in Entra would open every mailbox: RBAC for Applications only adds to it.
$graphGrants = @(Invoke-AzQuiet rest --method get --url "https://graph.microsoft.com/v1.0/servicePrincipals/$principalId/appRoleAssignments" `
    --query "value[].appRoleId" -o tsv --only-show-errors)
$mailRoles = @{
    "e2a3a72e-5f79-4c64-b1b1-878b674786c9" = "Mail.ReadWrite"; "810c84a8-4a9e-49e6-bf7d-12d183f40d01" = "Mail.Read";
    "b633e1c5-b582-4048-a93e-9f11b44c7e96" = "Mail.Send"; "693c5e45-0940-467d-9b8a-1022fb9d42ef" = "Mail.ReadBasic.All"
}
$wide = @($graphGrants | Where-Object { $mailRoles.ContainsKey($_) } | ForEach-Object { $mailRoles[$_] })
if ($wide.Count -gt 0) {
    Write-Host "  WARNING: the identity has the Microsoft Graph permission(s) $($wide -join ', ') in Entra: that opens EVERY mailbox." -ForegroundColor Red
    Write-Host "  Remove them (Entra admin center > Enterprise applications > $($n.WebApp) > Permissions); the Exchange role below is enough." -ForegroundColor Red
}
else {
    Write-Host "  No Microsoft Graph mail permission in Entra (good: access comes only from the Exchange role, one mailbox)." -ForegroundColor Green
}

Write-Step "Azure OpenAI (drafts)"
$aiDeployment = Invoke-AzQuiet cognitiveservices account deployment list --name $n.OpenAI --resource-group $rg --query "[0].name" -o tsv --only-show-errors
$ai = Invoke-AzQuiet webapp config appsettings list --name $n.WebApp --resource-group $rg --query "[?name=='Ai__Endpoint'].value | [0]" -o tsv --only-show-errors
if ($ai) { Write-Host "  Ai__Endpoint is set ($ai)." -ForegroundColor Green }
elseif ($aiDeployment) { Write-Host "  $($n.OpenAI) is ready (deployment $aiDeployment); -Enable sets it in the web app." -ForegroundColor Green }
else { Write-Host "  Not set up: run ./scripts/azure-ai.ps1 (without it, only acknowledgements are drafted)." -ForegroundColor Yellow }

if ($Grant) {
    Write-Step "Exchange Online (a sign-in window opens: sign in as an Exchange or Global administrator)"
    if (-not (Get-Module -ListAvailable -Name ExchangeOnlineManagement)) {
        Write-Host "  Installing the ExchangeOnlineManagement module for this Windows account..." -ForegroundColor DarkGray
        Install-Module ExchangeOnlineManagement -Scope CurrentUser -Force -AllowClobber
    }
    Import-Module ExchangeOnlineManagement
    Connect-ExchangeOnline -ShowBanner:$false
    try {
        $exchangeTenant = (Get-ConnectionInformation | Select-Object -First 1).TenantID
        if ($exchangeTenant -and "$exchangeTenant" -ne $azureTenant) {
            throw "Microsoft 365 (tenant $exchangeTenant) is not the Azure tenant ($azureTenant): a managed identity cannot reach it. Ask Claude for the app registration route."
        }

        $box = Get-Mailbox -Identity $Mailbox -ErrorAction SilentlyContinue
        if (-not $box) { throw "The mailbox $Mailbox does not exist yet. Create it in the Microsoft 365 admin center (Users > Active users, or a shared mailbox), then run this again." }
        Write-Host "  Mailbox $Mailbox found ($($box.RecipientTypeDetails))." -ForegroundColor Green

        # A new Microsoft 365 organization starts compact: scopes, role assignments and retention policies are
        # refused until this one-time step has run. Exchange can take a while to finish it.
        $justCustomized = $false
        if ((Get-OrganizationConfig).IsDehydrated) {
            Enable-OrganizationCustomization -ErrorAction Stop
            $justCustomized = $true
            Write-Host "  Organization customization turned on (one time)." -ForegroundColor Green
        }

        $accepted = @(Get-AcceptedDomain | ForEach-Object { "$($_.DomainName)".ToLowerInvariant() })
        $addresses = @($box.EmailAddresses | ForEach-Object { "$_".ToLowerInvariant() -replace '^smtp:', '' })
        foreach ($alias in $Aliases) {
            if ($addresses -contains $alias.ToLowerInvariant()) { continue }
            if ($accepted -notcontains $alias.Split('@')[1].ToLowerInvariant()) {
                Write-Host "  $alias not added: its domain is not verified in Microsoft 365 yet." -ForegroundColor Yellow
                continue
            }
            Set-Mailbox -Identity $Mailbox -EmailAddresses @{ add = $alias }
            Write-Host "  Alias $alias added." -ForegroundColor Green
        }

        if (-not (Get-ServicePrincipal -Identity $appId -ErrorAction SilentlyContinue)) {
            New-ServicePrincipal -AppId $appId -ObjectId $principalId -DisplayName "Complice support agent ($($n.WebApp))" | Out-Null
            Write-Host "  The web app's identity is registered in Exchange." -ForegroundColor Green
        }
        if (-not (Get-ManagementScope -Identity $ScopeName -ErrorAction SilentlyContinue)) {
            try { New-ManagementScope -Name $ScopeName -RecipientRestrictionFilter "PrimarySmtpAddress -eq '$Mailbox'" -ErrorAction Stop | Out-Null }
            catch {
                if ($justCustomized) { throw "Exchange is still finishing the one-time organization step. Nothing was granted. Run this again in about 1 hour." }
                throw
            }
            Write-Host "  Scope '$ScopeName': only $Mailbox." -ForegroundColor Green
        }
        if (-not (Get-ManagementRoleAssignment -Identity $AssignmentName -ErrorAction SilentlyContinue)) {
            New-ManagementRoleAssignment -Name $AssignmentName -App $appId -Role "Application Mail.ReadWrite" -CustomResourceScope $ScopeName -ErrorAction Stop | Out-Null
            Write-Host "  Role 'Application Mail.ReadWrite' given on that scope only." -ForegroundColor Green
        }

        # The privacy policy says the support emails are deleted after 1 year.
        if (-not (Get-RetentionPolicyTag -Identity $RetentionTag -ErrorAction SilentlyContinue)) {
            New-RetentionPolicyTag -Name $RetentionTag -Type All -AgeLimitForRetention 365 -RetentionAction DeleteAndAllowRecovery -RetentionEnabled $true -ErrorAction Stop | Out-Null
        }
        if (-not (Get-RetentionPolicy -Identity $RetentionPolicy -ErrorAction SilentlyContinue)) {
            New-RetentionPolicy -Name $RetentionPolicy -RetentionPolicyTagLinks $RetentionTag -ErrorAction Stop | Out-Null
        }
        if ("$($box.RetentionPolicy)" -ne $RetentionPolicy) {
            Set-Mailbox -Identity $Mailbox -RetentionPolicy $RetentionPolicy -ErrorAction Stop
            Write-Host "  Emails of $Mailbox are deleted after 1 year (retention policy '$RetentionPolicy')." -ForegroundColor Green
        }

        if ($ReplyFromAlias -and -not (Get-OrganizationConfig).SendFromAliasEnabled) {
            Set-OrganizationConfig -SendFromAliasEnabled $true
            Write-Host "  Sending from aliases is on: an Ontario sender gets the reply from support@compliceontario.ca." -ForegroundColor Green
        }

        Write-Step "Test"
        Test-ServicePrincipalAuthorization -Identity $appId -Resource $Mailbox -ErrorAction Stop | Format-Table RoleName, GrantedPermissions, AllowedResourceScope, InScope -AutoSize
        $other = Get-Mailbox -ResultSize 5 | Where-Object { $_.PrimarySmtpAddress -ne $Mailbox } | Select-Object -First 1
        if ($other) {
            Write-Host "Another mailbox, which must show InScope False:" -ForegroundColor DarkGray
            Test-ServicePrincipalAuthorization -Identity $appId -Resource $other.PrimarySmtpAddress | Format-Table RoleName, InScope -AutoSize
        }
        Write-Host "Done. Exchange may take up to 2 hours to apply it. Then: ./scripts/azure-support-mailbox.ps1 -Enable$(if ($ReplyFromAlias) { ' -ReplyFromAlias' })" -ForegroundColor Green
    }
    finally {
        Disconnect-ExchangeOnline -Confirm:$false -ErrorAction SilentlyContinue
    }
}

if ($Enable -or $Disable) {
    Write-Step "Web app settings"
    if ($Disable) {
        Invoke-Az webapp config appsettings delete --name $n.WebApp --resource-group $rg --setting-names Support__Mailbox | Out-Null
        Write-Host "Support agent off (Support__Mailbox removed). Tickets stay on the admin page." -ForegroundColor Green
        return
    }
    $settings = @(
        @{ name = "Support__Mailbox"; value = $Mailbox; slotSetting = $false },
        @{ name = "Support__PollMinutes"; value = "$PollMinutes"; slotSetting = $false }
    )
    if ($aiDeployment) {
        $settings += @{ name = "Ai__Endpoint"; value = "https://$($n.OpenAI).openai.azure.com/"; slotSetting = $false }
        $settings += @{ name = "Ai__Deployment"; value = $aiDeployment; slotSetting = $false }
    }
    if ($ReplyFromAlias) {
        $settings += @{ name = "Support__ReplyFrom__QC"; value = "support@complicequebec.ca"; slotSetting = $false }
        $settings += @{ name = "Support__ReplyFrom__ON"; value = "support@compliceontario.ca"; slotSetting = $false }
    }
    # Through a JSON file: az is a .cmd on Windows and cmd.exe breaks some values.
    $settingsFile = Join-Path ([IO.Path]::GetTempPath()) "complice-support-$([guid]::NewGuid().ToString('N')).json"
    [IO.File]::WriteAllText($settingsFile, (ConvertTo-Json @($settings) -Depth 3), (New-Object Text.UTF8Encoding($false)))
    try { Invoke-Az webapp config appsettings set --name $n.WebApp --resource-group $rg --settings "@$settingsFile" | Out-Null }
    finally { Remove-Item $settingsFile -ErrorAction SilentlyContinue }
    Write-Host "Support agent on: reads $Mailbox every $PollMinutes minutes. Tickets: the admin page, section Support." -ForegroundColor Green
    return
}

if (-not $Grant) {
    Write-Step "What is left (the owner)"
    Write-Host @"
  1. The mailbox $Mailbox exists in Microsoft 365 (a shared mailbox is enough and needs no licence).
  2. Run, signed in to Azure:  ./scripts/azure-support-mailbox.ps1 -Grant -ReplyFromAlias
     A Microsoft window opens: sign in as the Microsoft 365 Global administrator. The script limits the app to this
     one mailbox and tests it. Do not grant any Microsoft Graph "Mail" permission in Entra: it would open every mailbox.
  3. Two hours later:  ./scripts/azure-support-mailbox.ps1 -Enable -ReplyFromAlias
  4. Drafts appear in the mailbox's Drafts folder; read, change if needed, and send them yourself.
"@
}
