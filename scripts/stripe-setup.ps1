<#
.SYNOPSIS
  Sets up Stripe for Complice: products, monthly prices, Customer Portal and webhook. Safe to run again.

.DESCRIPTION
  Everything goes through the Stripe API with your secret key; nothing is clicked in the dashboard.
  - Products and prices (CAD, monthly), found again by lookup key: complice_on_essentials_monthly, complice_on_plus_monthly.
  - One-time prices (roadmap #23): complice_on_policy_once ($49, one policy), complice_on_policies_all_once ($99, every policy).
  - Accountant plan (roadmap #24): complice_on_accountant_monthly ($149, up to 25 client businesses).
  - Yearly prices (roadmap #26): complice_on_<plan>_yearly for each plan, ten times the monthly price.
  - Every price is tax-exclusive, so GST/HST can be added later without changing the amounts shown.
  - -RegisterGstHst (once registered with the CRA): Stripe Tax settings (head office in Ontario, prices exclusive of
    tax) and a Canadian GST/HST registration from today; Target Local also sets Stripe:CollectTax=true.
  - Customer Portal settings (change card, invoices, cancel at period end, switch between monthly and yearly),
    tagged metadata app=complice.
  - Target Local: stores the key and the "stripe listen" webhook secret in this laptop's user secrets.
    scripts/start-dev.ps1 then forwards Stripe events to https://localhost:7180/stripe/webhook.
  - Target Azure: creates the webhook endpoint for the Azure site and stores both secrets in Key Vault.

  The secret key is read from -SecretKey, else the STRIPE_SECRET_KEY environment variable, else this laptop's
  user secrets, else asked for (hidden typing). Use a test key (sk_test_...) until launch.

.EXAMPLE
  ./scripts/stripe-setup.ps1                  # this laptop, test mode
  ./scripts/stripe-setup.ps1 -Target Azure    # the Azure site (after scripts/azure-provision.ps1)
#>
param(
    [ValidateSet("Local", "Azure")]
    [string]$Target = "Local",
    [string]$SecretKey,
    [string]$Prefix = "complice-on",
    # Only after registering for GST/HST: turns on Stripe Tax (roadmap #26).
    [switch]$RegisterGstHst
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$webProject = Join-Path $root "src/Complice.Web"

# Plans sold in Ontario (decided 2026-12-10). Amounts in cents, CAD, no tax collected yet.
$plans = @(
    @{ Code = "essentials"; Name = "Complice Essentials (Ontario)"; Amount = 2900; Description = "Fewer than 25 employees" },
    @{ Code = "plus";       Name = "Complice Plus (Ontario)";       Amount = 5900; Description = "25 to 99 employees" },
    # The accountant plan (roadmap #24, decided 2026-12-12): one practice, up to 25 client businesses that pay nothing.
    @{ Code = "accountant"; Name = "Complice for accountants (Ontario)"; Amount = 14900; Description = "Up to 25 client businesses" }
)
# Each plan paid by the year too (roadmap #26, decided 2026-12-12): a year costs ten months.
$plans += @($plans | ForEach-Object {
    @{ Code = $_.Code; Key = "complice_on_$($_.Code)_yearly"; Name = $_.Name; Amount = $_.Amount * 10; Description = $_.Description; Interval = "year" }
})
# Policies bought once (decided 2026-12-12): Recurring = $false makes a one-time price.
$plans += @(
    @{ Code = "policy";       Key = "complice_on_policy_once";       Name = "Complice policy, bought once (Ontario)";       Amount = 4900; Description = "One policy, new versions for 12 months"; Recurring = $false },
    @{ Code = "policies_all"; Key = "complice_on_policies_all_once"; Name = "Complice, every policy bought once (Ontario)"; Amount = 9900; Description = "Every policy, new versions for 12 months"; Recurring = $false }
)
$events = @("customer.subscription.created", "customer.subscription.updated", "customer.subscription.deleted",
            "customer.subscription.paused", "customer.subscription.resumed",
            "checkout.session.completed", "checkout.session.async_payment_succeeded", "charge.refunded")

if (-not (Get-Command stripe -ErrorAction SilentlyContinue)) { throw "The Stripe CLI is missing. Run ./scripts/install-tools.ps1 first." }

function Get-UserSecret([string]$name) {
    $line = dotnet user-secrets list --project $webProject 2>$null | Where-Object { $_ -like "$name = *" } | Select-Object -First 1
    if ($line) { return $line.Substring($name.Length + 3) }
    return $null
}

function Set-UserSecret([string]$name, [string]$value) {
    dotnet user-secrets set $name $value --project $webProject | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "Could not save $name in user secrets." }
}

# 1. The secret key.
if (-not $SecretKey) { $SecretKey = $env:STRIPE_SECRET_KEY }
if (-not $SecretKey -and $Target -eq "Local") { $SecretKey = Get-UserSecret "Stripe:SecretKey" }
if (-not $SecretKey) {
    $secure = Read-Host "Stripe secret key (Dashboard > Developers > API keys; starts with sk_test_)" -AsSecureString
    $SecretKey = [Runtime.InteropServices.Marshal]::PtrToStringBSTR([Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure))
}
if ($SecretKey -notmatch '^(sk|rk)_(test|live)_') { throw "That does not look like a Stripe secret key (sk_test_... or sk_live_...)." }
$live = $SecretKey -match '^(sk|rk)_live_'
$modeArgs = @("--api-key", $SecretKey) + $(if ($live) { @("--live") } else { @() })
Write-Host ("Stripe mode: " + $(if ($live) { "LIVE (real payments)" } else { "test" })) -ForegroundColor $(if ($live) { "Yellow" } else { "Cyan" })

# The CLI writes notes on stderr; Windows PowerShell 5.1 turns those into errors when
# $ErrorActionPreference is Stop, so read stdout only and judge by the exit code.
function Invoke-StripeCli([string[]]$cliArgs) {
    $previous = $ErrorActionPreference
    $ErrorActionPreference = "Continue"
    try { $output = & stripe @cliArgs 2>$null }
    finally { $ErrorActionPreference = $previous }
    return , @($output)
}

function Invoke-Stripe([string]$method, [string]$path, [string[]]$data = @()) {
    $cliArgs = @($method, $path) + ($data | ForEach-Object { @("-d", $_) }) + $modeArgs
    $output = Invoke-StripeCli $cliArgs
    if ($LASTEXITCODE -ne 0) { throw "stripe $method $path failed (exit $LASTEXITCODE)." }
    $json = ($output | Out-String) | ConvertFrom-Json
    if ($json.error) { throw "Stripe refused $method $path : $($json.error.message)" }
    return $json
}

# 2. Products and prices, found again by lookup key.
$priceIds = @{}     # lookup key -> price id, for the portal's plan switching
$productIds = @{}   # plan code -> product id
foreach ($plan in $plans) {
    $lookupKey = if ($plan.Key) { $plan.Key } else { "complice_on_$($plan.Code)_monthly" }
    $recurring = $plan.Recurring -ne $false
    $interval = if ($plan.Interval) { $plan.Interval } else { "month" }
    $existing = (Invoke-Stripe "get" "/v1/prices" @("lookup_keys[]=$lookupKey", "active=true")).data | Select-Object -First 1
    if ($existing -and $existing.unit_amount -eq $plan.Amount -and $existing.currency -eq "cad" -and [bool]$existing.recurring -eq $recurring `
        -and (-not $recurring -or $existing.recurring.interval -eq $interval)) {
        # Prices made before roadmap #26 have no tax behaviour; Stripe lets it be set once.
        if ($existing.tax_behavior -eq "unspecified") {
            Invoke-Stripe "post" "/v1/prices/$($existing.id)" @("tax_behavior=exclusive") | Out-Null
            Write-Host "Price $lookupKey is now exclusive of tax ($($existing.id))." -ForegroundColor Green
        } else {
            Write-Host "Price $lookupKey is ready ($($existing.id))." -ForegroundColor DarkGray
        }
        $priceIds[$lookupKey] = $existing.id
        $productIds[$plan.Code] = $existing.product
        continue
    }

    $product = (Invoke-Stripe "get" "/v1/products" @("active=true", "limit=100")).data |
        Where-Object { $_.metadata.plan -eq "on_$($plan.Code)" } | Select-Object -First 1
    if (-not $product) {
        $product = Invoke-Stripe "post" "/v1/products" @("name=$($plan.Name)", "description=$($plan.Description)",
            "metadata[app]=complice", "metadata[plan]=on_$($plan.Code)")
        Write-Host "Created product $($plan.Name) ($($product.id))." -ForegroundColor Green
    }

    # A new amount means a new price; the lookup key moves to it and older subscriptions keep their price.
    $priceData = @("product=$($product.id)", "unit_amount=$($plan.Amount)", "currency=cad",
        "lookup_key=$lookupKey", "transfer_lookup_key=true", "tax_behavior=exclusive", "metadata[app]=complice")
    if ($recurring) { $priceData += "recurring[interval]=$interval" }
    $price = Invoke-Stripe "post" "/v1/prices" $priceData
    Write-Host "Created price $lookupKey ($($price.id))." -ForegroundColor Green
    $priceIds[$lookupKey] = $price.id
    $productIds[$plan.Code] = $product.id
}

# 3. Customer Portal settings: one for businesses, one for accountant practices, so each can only switch between its
#    own prices (a business never onto the accountant plan). Businesses may move between Essentials and Plus and
#    between monthly and yearly; a practice between monthly and yearly.
function Get-SwitchData([string[]]$codes) {
    $data = @("features[subscription_update][enabled]=true", "features[subscription_update][default_allowed_updates][]=price",
        "features[subscription_update][proration_behavior]=create_prorations")
    for ($i = 0; $i -lt $codes.Count; $i++) {
        $code = $codes[$i]
        $data += "features[subscription_update][products][$i][product]=$($productIds[$code])"
        $data += "features[subscription_update][products][$i][prices][]=$($priceIds["complice_on_$($code)_monthly"])"
        $data += "features[subscription_update][products][$i][prices][]=$($priceIds["complice_on_$($code)_yearly"])"
    }
    return $data
}
$portalBase = @("business_profile[headline]=Complice", "metadata[app]=complice",
    "features[invoice_history][enabled]=true",
    "features[payment_method_update][enabled]=true",
    "features[subscription_cancel][enabled]=true", "features[subscription_cancel][mode]=at_period_end",
    "features[customer_update][enabled]=true",
    "features[customer_update][allowed_updates][]=email", "features[customer_update][allowed_updates][]=name",
    "features[customer_update][allowed_updates][]=address", "features[customer_update][allowed_updates][]=tax_id")
$configs = (Invoke-Stripe "get" "/v1/billing_portal/configurations" @("active=true", "limit=100")).data |
    Where-Object { $_.metadata.app -eq "complice" }
foreach ($audience in @(@{ Name = "business"; Codes = @("essentials", "plus") }, @{ Name = "practice"; Codes = @("accountant") })) {
    $portal = $portalBase + @("metadata[audience]=$($audience.Name)") + (Get-SwitchData $audience.Codes)
    # The first configuration (before roadmap #26) had no audience: it becomes the business one.
    $config = $configs | Where-Object { $_.metadata.audience -eq $audience.Name } | Select-Object -First 1
    if (-not $config -and $audience.Name -eq "business") { $config = $configs | Where-Object { -not $_.metadata.audience } | Select-Object -First 1 }
    if ($config) {
        Invoke-Stripe "post" "/v1/billing_portal/configurations/$($config.id)" $portal | Out-Null
        Write-Host "Customer Portal settings for each $($audience.Name) updated ($($config.id))." -ForegroundColor DarkGray
    } else {
        $config = Invoke-Stripe "post" "/v1/billing_portal/configurations" $portal
        Write-Host "Customer Portal settings for each $($audience.Name) created ($($config.id))." -ForegroundColor Green
    }
}

# 4. GST/HST, only once registered with the CRA (roadmap #26). Until then no tax is collected (small supplier).
if ($RegisterGstHst) {
    Invoke-Stripe "post" "/v1/tax/settings" @("defaults[tax_behavior]=exclusive", "defaults[tax_code]=txcd_10103001",
        "head_office[address][country]=CA", "head_office[address][state]=ON") | Out-Null
    $registered = (Invoke-Stripe "get" "/v1/tax/registrations" @("status=active", "limit=100")).data | Where-Object country -eq "CA"
    if ($registered) {
        Write-Host "The Canadian GST/HST registration is already in Stripe Tax ($($registered[0].id))." -ForegroundColor DarkGray
    } else {
        $registration = Invoke-Stripe "post" "/v1/tax/registrations" @("country=CA", "country_options[ca][type]=standard", "active_from=now")
        Write-Host "Stripe Tax now collects GST/HST in Canada ($($registration.id))." -ForegroundColor Green
    }
}

# 5. Where the secrets go.
if ($Target -eq "Local") {
    Set-UserSecret "Stripe:SecretKey" $SecretKey
    if ($RegisterGstHst) { Set-UserSecret "Stripe:CollectTax" "true" }
    $webhookSecret = ((Invoke-StripeCli (@("listen", "--print-secret") + $modeArgs)) | Select-Object -Last 1).Trim()
    if ($webhookSecret -notmatch '^whsec_') { throw "stripe listen did not return a webhook secret." }
    Set-UserSecret "Stripe:WebhookSecret" $webhookSecret
    Write-Host "`nSaved in this laptop's user secrets. start-dev.ps1 now forwards Stripe events to the app." -ForegroundColor Green
    return
}

. (Join-Path $PSScriptRoot "azure/AzureNames.ps1")
$names = Get-CompliceAzureNames -Prefix $Prefix
$url = "https://$($names.WebApp).azurewebsites.net/stripe/webhook"

$hasSecret = [bool](az keyvault secret list --vault-name $names.KeyVault --query "[?name=='StripeWebhookSecret'].name" -o tsv)
$endpoint = (Invoke-Stripe "get" "/v1/webhook_endpoints" @("limit=100")).data | Where-Object url -eq $url | Select-Object -First 1
$eventData = $events | ForEach-Object { "enabled_events[]=$_" }
if ($endpoint -and $hasSecret) {
    Invoke-Stripe "post" "/v1/webhook_endpoints/$($endpoint.id)" $eventData | Out-Null
    Write-Host "Webhook endpoint updated: $url" -ForegroundColor DarkGray
} else {
    # Stripe shows an endpoint's secret only when it is created: recreate it if the secret was lost.
    if ($endpoint) { Invoke-Stripe "delete" "/v1/webhook_endpoints/$($endpoint.id)" | Out-Null }
    $endpoint = Invoke-Stripe "post" "/v1/webhook_endpoints" (@("url=$url", "description=Complice $($names.WebApp)", "metadata[app]=complice") + $eventData)
    az keyvault secret set --vault-name $names.KeyVault --name StripeWebhookSecret --value $endpoint.secret --only-show-errors | Out-Null
    Write-Host "Webhook endpoint created: $url" -ForegroundColor Green
}
az keyvault secret set --vault-name $names.KeyVault --name StripeSecretKey --value $SecretKey --only-show-errors | Out-Null
if ($RegisterGstHst) {
    az webapp config appsettings set --name $names.WebApp --resource-group $names.ResourceGroup --settings "Stripe__CollectTax=true" --only-show-errors | Out-Null
}
az webapp restart --name $names.WebApp --resource-group $names.ResourceGroup --only-show-errors
Write-Host "`nStripe secrets are in Key Vault $($names.KeyVault); the site was restarted to read them." -ForegroundColor Green
