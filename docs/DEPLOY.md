# Payments and Azure: setup by script

Everything is done by scripts in `scripts/`. They are safe to run again: each one creates what is missing and updates the rest. Nothing is configured by clicking in the Stripe or Azure portals.

## What only you can do

| Step | Where | When |
|---|---|---|
| Create a Stripe account (test mode needs no business details) | stripe.com | Once |
| Copy the **test** secret key (`sk_test_...`) when a script asks for it | Stripe Dashboard > Developers > API keys | Once per laptop, and once for Azure |
| Create an Azure account with a pay-as-you-go subscription | azure.microsoft.com | Once |
| Sign in to Azure: `az login` | This laptop | When the sign-in expires |
| Activate live payments (business details, bank account), then rerun `stripe-setup.ps1 -Target Azure` with the **live** key | Stripe Dashboard | At launch |
| Buy `compliceontario.ca` from a CIRA registrar | Registrar | Later |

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
```

Deploy again after each change with `./scripts/azure-deploy.ps1`.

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
