# Setting up "Continue with Google" and "Continue with Microsoft"

What the owner does once, about 20 minutes. Until then the sign-in page shows only the email code, which keeps
working. Design and security notes: `docs/design/sign-in-providers.md`.

Microsoft is done by a script. Google has no command line for OAuth clients, so it is made by hand in the Google
Cloud console, then the script stores it.

The redirect URIs below must be typed **exactly** (https, no slash at the end). `<webapp>` is the Azure web app's
address, printed by `./scripts/azure-signin-apps.ps1` at the end (for example `complice-on-1a2b3c.azurewebsites.net`).

## 1. Microsoft (script)

```powershell
az login
./scripts/azure-signin-apps.ps1
```

It creates the Microsoft Entra app registration `complice-sign-in` (personal and work or school accounts, scopes
`openid email` only), its redirect URIs `https://<host>/signin-microsoft` for every host listed in section 2, a client
secret that goes straight into Key Vault (never shown), and the web app settings. Safe to run again. Every option is
in the script's help: `Get-Help ./scripts/azure-signin-apps.ps1 -Detailed`.

The secret lasts 2 years: put a reminder to run `./scripts/azure-signin-apps.ps1 -RotateSecret` before then.

## 2. Google (by hand, Google Cloud console)

Use a Google account for the business (not a personal one if you can avoid it).

1. Go to <https://console.cloud.google.com/>, accept the terms if asked.
2. Top bar, project picker > **New project**. Name: `Complice`. No organization. **Create**, then select it.
3. Menu > **APIs & Services** > **OAuth consent screen** (also called **Google Auth Platform** > **Branding**).
   Click **Get started**.
   - App name: `Complice`. User support email: the business address.
   - Audience: **External**.
   - Contact information: the business address. Accept the policy. **Create**.
4. **Branding** (same section):
   - App home page: `https://compliceontario.ca`
   - Privacy policy: `https://compliceontario.ca/en/privacy`
   - Terms of service: `https://compliceontario.ca/en/terms`
   - Authorized domains: `compliceontario.ca` and `complicequebec.ca`. **Save**.
   (Until the domains are bought, leave the links and authorized domains empty; add them on launch day.)
5. **Data access** > **Add or remove scopes**: tick only `openid` and `.../auth/userinfo.email`. **Update**, **Save**.
   Nothing else: no profile, no Drive, no contacts. With only these scopes Google needs no app verification.
6. **Audience**: while the site is private, leave it in **Testing** and add your own Google address under **Test
   users** (only test users can sign in). Done 2026-12-14: published (In production), open to everyone like Microsoft.
7. **Clients** > **Create client**:
   - Application type: **Web application**. Name: `Complice web`.
   - Authorized JavaScript origins: none needed.
   - Authorized redirect URIs, one per line:
     - `https://compliceontario.ca/signin-google`
     - `https://www.compliceontario.ca/signin-google`
     - `https://complicequebec.ca/signin-google`
     - `https://www.complicequebec.ca/signin-google`
     - `https://<webapp>/signin-google`
     - `https://localhost:7180/signin-google`
   - **Create**. A window shows the **Client ID** and **Client secret**. Keep the window open (or download the JSON to
     a private folder and delete it after step 8).
8. Store them (the secret is typed hidden and goes straight to Key Vault):

   ```powershell
   ./scripts/azure-signin-apps.ps1 -Google
   ```

## 3. This laptop (optional)

To see the buttons on `https://localhost:7180`, copy both clients from Key Vault into this laptop's user secrets,
then restart the dev app:

```powershell
./scripts/azure-signin-apps.ps1 -Local
```

The Québec dev address `https://quebec.dev.localhost:7180` is not registered: Google refuses `.localhost` sub-domains.
Test the Québec site's buttons on Azure.

## 4. Check

1. Open the sign-in page on each domain (`/en/account/signin` and `/fr/account/signin`): both buttons are there.
2. Sign in with Google with an address that already has an account: you land in that account, not a new one.
3. Sign in with Microsoft on the Québec domain: you stay on `complicequebec.ca`.
4. Cancel at Google: you come back to the sign-in page with "did not work"; the email code still works.

## Turning one off

```powershell
./scripts/azure-signin-apps.ps1 -Disable Google      # or Microsoft
```

Removes its two web app settings; the button disappears after the automatic restart. Run the script again (with
`-Google` for Google) to turn it back on.
