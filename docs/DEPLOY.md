# Payments and Azure: setup by script

Everything is done by scripts in `scripts/`. They are safe to run again: each one creates what is missing and updates the rest. Nothing is configured by clicking in the Stripe or Azure portals. This is a project requirement (AD-17 in the architecture): a new setup step is added to a script, never done by hand.

## What only you can do

| Step | Where | When |
|---|---|---|
| Create a Stripe account (test mode needs no business details) | stripe.com | Once |
| Copy the **test** secret key (`sk_test_...`) when a script asks for it | Stripe Dashboard > Developers > API keys | Once per laptop, and once for Azure |
| Create an Azure account with a pay-as-you-go subscription | azure.microsoft.com | Once |
| Sign in to Azure: `az login` | This laptop | When the sign-in expires |
| Activate live payments (business details, bank account), then rerun `stripe-setup.ps1 -Target Azure` with the **live** key | Stripe Dashboard | At launch |
| Buy `compliceontario.ca` (and `complicequebec.ca` to reserve it) from a CIRA-certified registrar such as Webnames.ca: auto-renew on, no add-ons | Registrar | Before launch |
| Enter the 4 Azure name servers that `azure-domain.ps1` prints | Registrar, domain settings | Once per domain |

## Order

```powershell
./scripts/install-tools.ps1                       # az, stripe, sqlpackage (then reopen PowerShell)

# This laptop, Stripe test mode
./scripts/stripe-setup.ps1                        # products, prices, portal; key + webhook secret in user secrets
./scripts/start-dev.ps1                           # also forwards Stripe test events to the app

# Azure (Canada Central)
az login
./scripts/azure-provision.ps1 -AlertEmail <your email>
./scripts/azure-deploy.ps1
./scripts/stripe-setup.ps1 -Target Azure          # webhook for the Azure site, secrets in Key Vault

# Domain (after buying it)
./scripts/azure-domain.ps1                        # 1st run: DNS zone, prints the name servers for the registrar
./scripts/azure-domain.ps1                        # once they are in place: site, certificates, email records, sender
```

`azure-domain.ps1` puts the site on `https://compliceontario.ca` (and `www`) with free certificates, and moves emails to `noreply@compliceontario.ca` once Azure has verified the domain's SPF, DKIM and DMARC records. To receive email at the domain, pass the mail servers of a forwarding service or Microsoft 365, for example `-MailExchangers "10 mx1.improvmx.com","20 mx2.improvmx.com"`. The DNS zone belongs to the script: add any new record there, not in the portal.

Deploy again after each change with `./scripts/azure-deploy.ps1` (`-Rollback` puts the previous package back). Run `./scripts/azure-restore-drill.ps1` once a month. The full go-live runbook, with the private-first rule, costs, alerts and the go/no-go list, is [docs/ops/azure-go-live.md](ops/azure-go-live.md).

**Error alerts.** `-AlertEmail` receives three kinds of alert: the app's own email when a new error is logged (at most once an hour per kind of error, details on the admin page), and two Azure alerts that work even when the app or its database is down: more than 5 server errors in 15 minutes, and the `/health` check failing. The same address can open the admin page once signed in.

## Test a payment

Use Stripe's test card `4242 4242 4242 4242`, any future date, any CVC and any postal code. Then open **Plan** in the app: it shows the subscription right away, and the webhook keeps it up to date (renewals, card failures, cancellation).

## What the plans unlock

| | Trial (14 days, no card) | Free | Essentials $29 / Plus $59 a month |
|---|---|---|---|
| Obligations and status | Yes | Yes | Yes |
| Policies | All | One | All |
| Employee signatures | Yes | No | Yes |
| Inspection binder | Yes | No | Yes |
| Weekly reminders | Yes | No | Yes |

The plan offered follows the business's size: Plus from 25 employees, otherwise Essentials. No sales tax is charged yet. When you register for GST/HST, Stripe Tax can be switched on in `stripe-setup.ps1`.
