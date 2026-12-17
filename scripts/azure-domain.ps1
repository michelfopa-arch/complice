<#
.SYNOPSIS
  Puts the Complice web app and its email on a domain you own (default compliceontario.ca). Safe to run again.

.DESCRIPTION
  Run after ./scripts/azure-provision.ps1 and ./scripts/azure-deploy.ps1.
  1. DNS: creates an Azure DNS zone for the domain and prints its 4 name servers. The only step outside
     Azure is to enter those name servers at the registrar, once. Until they are in place, the script
     stops after printing them; run it again later (the change can take a few hours to spread).
  2. Web: points the domain and www to the web app, adds both host names, and creates and binds free
     App Service managed certificates.
  3. Email: adds the domain to Communication Services, writes its verification, SPF, DKIM and DMARC
     records to the zone, waits for Azure to verify them, creates the sender noreply@<domain> and
     links the domain to the Communication Services resource.
  4. Inbound email (optional): MX records you pass, for a forwarding service now or Microsoft 365 later.
  5. Web app settings: the site address of that province and its sender address switch to the domain.
     Each province has its own domain and sends from it (Email__FromAddresses__<province>, AD-34); the
     Ontario run also sets the default sender, used for operator emails such as error alerts.
  6. Search engines (optional, docs/seo/search-console.md): the google-site-verification TXT value that Google
     Search Console gives for a Domain property, and the CNAME Bing Webmaster Tools gives, if Bing is not
     imported from Google.

  Apex TXT records ("@") hold several values (Azure email ownership, SPF, the Microsoft 365 MS= value, Google's).
  The script keeps every value already there and only adds or replaces its own: a new SPF value replaces the
  old one (a domain may have only one), anything else is never dropped.

  The zone belongs to this script: records it manages are replaced on each run. Add any other record
  to this script rather than in the portal, so a rerun never removes it.

.EXAMPLE
  ./scripts/azure-domain.ps1
  ./scripts/azure-domain.ps1 -MailExchangers "10 mx1.improvmx.com","20 mx2.improvmx.com"
  ./scripts/azure-domain.ps1 -Domain complicequebec.ca -Jurisdiction QC
  ./scripts/azure-domain.ps1 -Domain complicequebec.ca -Jurisdiction QC -SkipWeb -SkipEmail -GoogleSiteVerification "google-site-verification=abc123"
#>
param(
    [string]$Prefix = "complice-on",
    [string]$Domain = "compliceontario.ca",
    [ValidateSet("ON", "QC")] [string]$Jurisdiction = "ON",
    [string]$DisplayName = "Complice",   # the sender name on every email (NH-07: "Complice", never "Complice Ontario" or "Complice Québec")
    [string[]]$MailExchangers = @(),
    [switch]$Microsoft365,       # Microsoft 365 mailboxes on this domain (the domain is already added to the organization)
    [string]$PrivacyAddress = "", # Legal:PrivacyEmails:<province>, an address at this domain (needs -MailExchangers to be read)
    [switch]$SkipWeb,
    [switch]$SkipEmail,
    [int]$VerifyMinutes = 30,
    # Google Search Console, Domain property: the TXT value it shows, with or without "google-site-verification=".
    [string]$GoogleSiteVerification = "",
    # Bing Webmaster Tools, DNS verification: the CNAME name it shows (a code); the record points to verify.bing.com.
    [string]$BingCname = ""
)

$ErrorActionPreference = "Stop"
. (Join-Path $PSScriptRoot "azure/AzureNames.ps1")

function Invoke-Az {
    # Windows PowerShell turns az warnings on stderr into errors under "Stop": read them as text instead.
    $ErrorActionPreference = "Continue"
    $output = az @args --only-show-errors 2>&1 | ForEach-Object { "$_" }
    if ($LASTEXITCODE -ne 0) { throw "az $($args -join ' ') failed:`n$output" }
    return ($output | Out-String).Trim()
}
function Write-Step([string]$text) { Write-Host "`n== $text" -ForegroundColor Cyan }

# Runs an action again while DNS changes spread (Azure checks the public DNS before it accepts a host name).
function Invoke-Retry([scriptblock]$action, [int]$tries = 20, [int]$seconds = 30) {
    for ($i = 1; ; $i++) {
        try { return & $action }
        catch {
            if ($i -ge $tries) { throw }
            Write-Host "  not ready yet, trying again in $seconds s ($i/$tries)" -ForegroundColor DarkGray
            Start-Sleep -Seconds $seconds
        }
    }
}

$Domain = $Domain.Trim().TrimEnd('.').ToLowerInvariant()

# The app picks the province from the host name with Jurisdictions:Hosts in src/Complice.Web/appsettings.json. That
# list cannot be set as an app setting on Linux (a host name has dots, which app setting names cannot carry), so the
# domain and www must already be there, with this province: a Québec domain must never show the Ontario site.
$appSettingsFile = Join-Path (Split-Path -Parent $PSScriptRoot) "src/Complice.Web/appsettings.json"
$hosts = (Get-Content $appSettingsFile -Raw | ConvertFrom-Json).Jurisdictions.Hosts
foreach ($hostName in @($Domain, "www.$Domain")) {
    $mapped = $hosts.$hostName
    if ($mapped -ne $Jurisdiction) {
        throw "$hostName is mapped to '$mapped', not $Jurisdiction, in Jurisdictions:Hosts of src/Complice.Web/appsettings.json. Add it there, deploy, then run this script."
    }
}
if ($PrivacyAddress -and $PrivacyAddress -notlike "*@$Domain") { throw "-PrivacyAddress must be an address at $Domain." }
if ($Microsoft365 -and $MailExchangers.Count -gt 0) { throw "Use -Microsoft365 or -MailExchangers, not both: they write the same MX record." }
$GoogleSiteVerification = $GoogleSiteVerification.Trim().Trim('"')
if ($GoogleSiteVerification -and $GoogleSiteVerification -notlike "google-site-verification=*") {
    $GoogleSiteVerification = "google-site-verification=$GoogleSiteVerification"
}
if ($GoogleSiteVerification -and $GoogleSiteVerification -notmatch '^google-site-verification=[A-Za-z0-9_\-]{10,}$') {
    throw "-GoogleSiteVerification does not look like the value Google Search Console gives (google-site-verification=...)."
}
$BingCname = $BingCname.Trim().TrimEnd('.').ToLowerInvariant()
if ($BingCname -and $BingCname -notmatch '^[a-z0-9]{8,64}$') { throw "-BingCname is the code Bing shows as the CNAME name (letters and digits only)." }

$n = Get-CompliceAzureNames -Prefix $Prefix
$rg = $n.ResourceGroup
$app = $n.WebApp

# ---- Record helpers: each one replaces the whole record set, so a rerun gives the same zone.
function Remove-RecordSet([string]$type, [string]$name) {
    Invoke-AzQuiet network dns record-set $type delete --resource-group $rg --zone-name $Domain --name $name --yes --only-show-errors | Out-Null
}
function Set-TxtRecord([string]$name, [string[]]$values) {
    Remove-RecordSet txt $name
    Invoke-Az network dns record-set txt create --resource-group $rg --zone-name $Domain --name $name --ttl 3600 | Out-Null
    foreach ($value in $values) {
        Invoke-Az network dns record-set txt add-record --resource-group $rg --zone-name $Domain --record-set-name $name --value $value | Out-Null
    }
}
function Set-CnameRecord([string]$name, [string]$target) {
    Remove-RecordSet cname $name
    Invoke-Az network dns record-set cname create --resource-group $rg --zone-name $Domain --name $name --ttl 3600 | Out-Null
    Invoke-Az network dns record-set cname set-record --resource-group $rg --zone-name $Domain --record-set-name $name --cname $target | Out-Null
}
function Set-ARecord([string]$name, [string]$ip) {
    Remove-RecordSet a $name
    Invoke-Az network dns record-set a create --resource-group $rg --zone-name $Domain --name $name --ttl 3600 | Out-Null
    Invoke-Az network dns record-set a add-record --resource-group $rg --zone-name $Domain --record-set-name $name --ipv4-address $ip | Out-Null
}
# "selector1._domainkey.compliceontario.ca" -> "selector1._domainkey"; the domain itself -> "@".
function Get-RelativeName([string]$name) {
    $name = "$name".Trim().TrimEnd('.').ToLowerInvariant()
    if ($name -eq "" -or $name -eq "@" -or $name -eq $Domain) { return "@" }
    if ($name.EndsWith(".$Domain")) { return $name.Substring(0, $name.Length - $Domain.Length - 1) }
    return $name
}

Write-Step "DNS zone $Domain"
Invoke-Az provider register --namespace Microsoft.Network --wait | Out-Null
Invoke-Az network dns zone create --resource-group $rg --name $Domain | Out-Null
$nameServers = @(Invoke-Az network dns zone show --resource-group $rg --name $Domain --query nameServers -o json | ConvertFrom-Json |
    ForEach-Object { $_.TrimEnd('.').ToLowerInvariant() })

$public = @()
try {
    $public = @(Resolve-DnsName -Name $Domain -Type NS -Server 1.1.1.1 -DnsOnly -ErrorAction Stop |
        Where-Object Type -eq "NS" | ForEach-Object { $_.NameHost.TrimEnd('.').ToLowerInvariant() })
}
catch { }
$delegated = @($public | Where-Object { $nameServers -contains $_ }).Count -gt 0
if (-not $delegated) {
    Write-Host "`nOne step at the registrar (once): replace the domain's name servers with these 4:" -ForegroundColor Yellow
    $nameServers | ForEach-Object { Write-Host "  $_" }
    Write-Host "Then run this script again. The change can take a few hours to spread." -ForegroundColor Yellow
    return
}
Write-Host "The domain points to Azure DNS." -ForegroundColor DarkGray

# Apex TXT values are gathered and written once, because the email checks share the name "@".
$apexTxt = New-Object System.Collections.Generic.List[string]
$settings = New-Object System.Collections.Generic.List[string]

if (-not $SkipWeb) {
    Write-Step "Web: $Domain and www.$Domain -> $app"
    $verificationId = Invoke-Az webapp show --name $app --resource-group $rg --query customDomainVerificationId -o tsv
    $appIp = (Resolve-DnsName -Name "$app.azurewebsites.net" -Type A -DnsOnly | Where-Object Type -eq "A" | Select-Object -First 1).IPAddress
    if (-not $appIp) { throw "Could not find the IP address of $app.azurewebsites.net." }

    Set-ARecord "@" $appIp
    Set-CnameRecord "www" "$app.azurewebsites.net"
    Set-TxtRecord "asuid" @($verificationId)
    Set-TxtRecord "asuid.www" @($verificationId)

    foreach ($hostName in @($Domain, "www.$Domain")) {
        $bound = Invoke-AzQuiet webapp config hostname list --webapp-name $app --resource-group $rg --query "[?name=='$hostName'].name" -o tsv --only-show-errors
        if (-not $bound) {
            Invoke-Retry { Invoke-Az webapp config hostname add --webapp-name $app --resource-group $rg --hostname $hostName | Out-Null }
        }
        # A managed certificate carries the host name in canonicalName; subjectName is often empty.
        $certQuery = "[?canonicalName=='$hostName' || subjectName=='$hostName'].thumbprint | [0]"
        $thumbprint = Invoke-AzQuiet webapp config ssl list --resource-group $rg --query $certQuery -o tsv --only-show-errors
        if (-not $thumbprint) {
            Write-Host "  certificate for $hostName (a few minutes)" -ForegroundColor DarkGray
            Invoke-Retry { Invoke-Az webapp config ssl create --name $app --resource-group $rg --hostname $hostName | Out-Null }
            $thumbprint = Invoke-Retry {
                $found = Invoke-AzQuiet webapp config ssl list --resource-group $rg --query $certQuery -o tsv --only-show-errors
                if (-not $found) { throw "certificate for $hostName not listed yet" }
                $found
            } 20 15
        }
        Invoke-Az webapp config ssl bind --name $app --resource-group $rg --certificate-thumbprint $thumbprint --ssl-type SNI --hostname $hostName | Out-Null
        Write-Host "  https://$hostName ready" -ForegroundColor Green
    }
    $settings.Add("Jurisdictions__BaseUrls__$Jurisdiction=https://$Domain")
}

if ($MailExchangers.Count -gt 0) {
    Write-Step "Inbound email (MX)"
    Remove-RecordSet mx "@"
    Invoke-Az network dns record-set mx create --resource-group $rg --zone-name $Domain --name "@" --ttl 3600 | Out-Null
    foreach ($entry in $MailExchangers) {
        $parts = $entry.Trim() -split '\s+'
        if ($parts.Count -ne 2) { throw "Write each mail server as '<preference> <host>', for example '10 mx1.example.com'." }
        Invoke-Az network dns record-set mx add-record --resource-group $rg --zone-name $Domain --record-set-name "@" --preference $parts[0] --exchange $parts[1] | Out-Null
    }
}

$emailReady = $false
if (-not $SkipEmail) {
    Write-Step "Email: $Domain in Communication Services"
    $emailArgs = @("--domain-name", $Domain, "--email-service-name", $n.EmailService, "--resource-group", $rg)
    $exists = Invoke-AzQuiet communication email domain show @emailArgs --query name -o tsv --only-show-errors
    if (-not $exists) {
        Invoke-Az communication email domain create @emailArgs --location global --domain-management CustomerManaged | Out-Null
    }
    $emailDomain = Invoke-Az communication email domain show @emailArgs -o json | ConvertFrom-Json

    # Write the records Azure asks for: TXT at "@" (ownership, SPF) go together; DKIM are CNAMEs; DMARC is a TXT.
    $kinds = @("Domain", "SPF", "DKIM", "DKIM2", "DMARC")
    $hasDmarc = $false
    foreach ($kind in $kinds) {
        $record = $emailDomain.verificationRecords.$kind
        if (-not $record) { continue }
        $name = Get-RelativeName $record.name
        if ($record.type -eq "CNAME") { Set-CnameRecord $name $record.value.TrimEnd('.') }
        elseif ($name -eq "@") { $apexTxt.Add($record.value) }
        else { Set-TxtRecord $name @($record.value) }
        if ($kind -eq "DMARC") { $hasDmarc = $true }
    }
    if (-not $hasDmarc) { Set-TxtRecord "_dmarc" @("v=DMARC1; p=quarantine; adkim=r; aspf=r") }
}

# Microsoft 365 mailboxes on this domain (roadmap #66, decided 2026-12-14): the domain must already be added to the
# organization (Microsoft Graph POST /domains). Its ownership TXT joins the other apex TXT values; the MX and the
# autodiscover CNAME come from Microsoft's own list for the domain. SPF: Azure email already writes
# "include:spf.protection.outlook.com", the same one Microsoft 365 needs; it is added here only if email was skipped.
$m365Verified = $false
if ($Microsoft365) {
    Write-Step "Microsoft 365: $Domain"
    $m365 = Invoke-Az rest --method get --url "https://graph.microsoft.com/v1.0/domains/$Domain" -o json | ConvertFrom-Json
    if (-not $m365.isVerified) {
        $txt = Invoke-Az rest --method get --url "https://graph.microsoft.com/v1.0/domains/$Domain/verificationDnsRecords" --query "value[?recordType=='Txt'].text | [0]" -o tsv
        if ($txt) { $apexTxt.Add($txt) }
    }
    $service = (Invoke-Az rest --method get --url "https://graph.microsoft.com/v1.0/domains/$Domain/serviceConfigurationRecords" -o json | ConvertFrom-Json).value
    $mx = @($service | Where-Object { $_.recordType -eq "Mx" })
    if ($mx.Count -gt 0) {
        Remove-RecordSet mx "@"
        Invoke-Az network dns record-set mx create --resource-group $rg --zone-name $Domain --name "@" --ttl 3600 | Out-Null
        foreach ($record in $mx) {
            Invoke-Az network dns record-set mx add-record --resource-group $rg --zone-name $Domain --record-set-name "@" --preference $record.preference --exchange $record.mailExchange.TrimEnd('.') | Out-Null
        }
    }
    foreach ($record in @($service | Where-Object { $_.recordType -eq "CName" -and $_.label -like "autodiscover.*" })) {
        Set-CnameRecord (Get-RelativeName $record.label) $record.canonicalName.TrimEnd('.')
    }
    if ($SkipEmail -and -not ($apexTxt | Where-Object { $_ -like "v=spf1*" })) { $apexTxt.Add("v=spf1 include:spf.protection.outlook.com -all") }
}
# Search engines (docs/seo/search-console.md): Google's value joins the apex TXT values; Bing's is its own CNAME.
if ($GoogleSiteVerification) {
    Write-Step "Search engines: Google Search Console verification"
    $apexTxt.Add($GoogleSiteVerification)
}
if ($BingCname) {
    Write-Step "Search engines: Bing Webmaster Tools verification"
    Set-CnameRecord $BingCname "verify.bing.com"
}

# Apex TXT: keep every value already in the zone (the MS= value of Microsoft 365, Azure email ownership, SPF, Google)
# and add this run's. A new SPF value replaces the old one, since a domain may publish only one SPF record.
if ($apexTxt.Count -gt 0) {
    # Read the whole record set, not a --query: the Azure CLI renamed "txtRecords" to "TXTRecords" and a query on the
    # old name returned nothing, so on 2026-12-17 (and once before) the values below replaced every existing one.
    $apexSet = Invoke-AzQuiet network dns record-set txt show --resource-group $rg --zone-name $Domain --name "@" `
        -o json --only-show-errors | ConvertFrom-AzJsonList
    # PowerShell property names ignore case, so this reads "TXTRecords" and the older "txtRecords" alike.
    $existingTxt = @(@($apexSet.TXTRecords) | Where-Object { $_ } | ForEach-Object { ($_.value -join '') } | Select-Object -Unique)
    if ($apexSet -and $existingTxt.Count -eq 0) {
        throw "The apex TXT record set of $Domain exists but its values could not be read: nothing is replaced. Check 'az network dns record-set txt show' output."
    }
    $newHasSpf = [bool]($apexTxt | Where-Object { $_ -like "v=spf1*" })
    $merged = New-Object System.Collections.Generic.List[string]
    foreach ($value in @($existingTxt) + @($apexTxt)) {
        if (-not $value) { continue }
        if ($newHasSpf -and $value -like "v=spf1*" -and -not ($apexTxt -contains $value)) { continue }
        if (-not $merged.Contains($value)) { $merged.Add($value) }
    }
    $kept = @($existingTxt | Where-Object { $_ -and $merged.Contains($_) }).Count
    if ($kept -gt 0) { Write-Host "  apex TXT: $kept value(s) already in the zone kept" -ForegroundColor DarkGray }
    Set-TxtRecord "@" $merged.ToArray()
}

if ($Microsoft365) {
    # Microsoft checks the public DNS: retry while the new TXT spreads.
    $m365Verified = [bool](Invoke-AzQuiet rest --method get --url "https://graph.microsoft.com/v1.0/domains/$Domain" --query isVerified -o tsv --only-show-errors | Where-Object { $_ -eq "true" })
    if (-not $m365Verified) {
        Invoke-Retry { Invoke-Az rest --method post --url "https://graph.microsoft.com/v1.0/domains/$Domain/verify" | Out-Null } 20 30
        $m365Verified = $true
    }
    Write-Host "  Microsoft 365 mail for $Domain is set up (MX, autodiscover, SPF)." -ForegroundColor Green
}

if (-not $SkipEmail) {
    $checks = @("Domain", "SPF", "DKIM", "DKIM2")
    if ($hasDmarc) { $checks += "DMARC" }
    foreach ($kind in $checks) {
        $status = $emailDomain.verificationStates.$kind.status
        if ($status -in @("NotStarted", "VerificationFailed", $null)) {
            Invoke-Retry { Invoke-Az communication email domain initiate-verification @emailArgs --verification-type $kind | Out-Null } 5 30
        }
    }
    $deadline = (Get-Date).AddMinutes($VerifyMinutes)
    do {
        $emailDomain = Invoke-Az communication email domain show @emailArgs -o json | ConvertFrom-Json
        $pending = @($checks | Where-Object { $emailDomain.verificationStates.$_.status -ne "Verified" })
        if ($pending.Count -eq 0) { break }
        $failed = @($pending | Where-Object { $emailDomain.verificationStates.$_.status -eq "VerificationFailed" })
        foreach ($kind in $failed) { Invoke-Az communication email domain initiate-verification @emailArgs --verification-type $kind | Out-Null }
        Write-Host "  waiting for Azure to verify: $($pending -join ', ')" -ForegroundColor DarkGray
        Start-Sleep -Seconds 30
    } while ((Get-Date) -lt $deadline)

    if ($pending.Count -gt 0) {
        Write-Warning "Email checks not verified yet ($($pending -join ', ')). Emails keep coming from the Azure address. Run this script again later."
    }
    else {
        $sender = Invoke-AzQuiet communication email domain sender-username show @emailArgs --sender-username noreply --query name -o tsv --only-show-errors
        if (-not $sender) {
            Invoke-Az communication email domain sender-username create @emailArgs --sender-username noreply --username noreply --display-name $DisplayName | Out-Null
        }
        else {
            # NH-07: Azure Communication Services takes the display name from the sender address, not from each email.
            Invoke-Az communication email domain sender-username update @emailArgs --sender-username noreply --display-name $DisplayName | Out-Null
        }
        $acs = Invoke-Az communication show --name $n.Communication --resource-group $rg -o json | ConvertFrom-Json
        $linked = @($acs.linkedDomains | Where-Object { $_ })
        if ($linked -notcontains $emailDomain.id) {
            Invoke-Az communication update --name $n.Communication --resource-group $rg --linked-domains @($linked + $emailDomain.id) | Out-Null
        }
        $settings.Add("Email__FromAddresses__$Jurisdiction=noreply@$Domain")
        if ($Jurisdiction -eq "ON") { $settings.Add("Email__FromAddress=noreply@$Domain") }
        $emailReady = $true
        Write-Host "  $Jurisdiction emails now come from noreply@$Domain" -ForegroundColor Green
    }
}

if ($PrivacyAddress) { $settings.Add("Legal__PrivacyEmails__$Jurisdiction=$PrivacyAddress") }

if ($settings.Count -gt 0) {
    Write-Step "Web app settings"
    Invoke-Az webapp config appsettings set --name $app --resource-group $rg --settings @($settings.ToArray()) | Out-Null
    $settings | ForEach-Object { Write-Host "  $_" -ForegroundColor DarkGray }
}

Write-Host "`nDone: $Domain" -ForegroundColor Green
if (-not $SkipWeb) { Write-Host "Site: https://$Domain" }
if (-not $SkipEmail -and -not $emailReady) { Write-Host "Email: not switched yet; run the script again once Azure has verified the domain." }
if ($GoogleSiteVerification) { Write-Host "Google: the TXT value is in DNS; click Verify in Search Console (it can take a few minutes to an hour)." }
if ($BingCname) { Write-Host "Bing: the CNAME is in DNS; click Verify in Bing Webmaster Tools." }
