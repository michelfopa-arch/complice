# Sign-in with Google or Microsoft

Decision (Winston, 2026-12-13): the sign-in page offers "Continue with Google" and "Continue with Microsoft" next to
the email code. They are another way to prove the same thing the code proves: *this person controls this email
address*. The rule stays: one email = one account = one business. Employees and applicants never sign in; they keep
using links.

## Flow

1. The sign-in page shows a button for each configured provider. The button posts to `SignIn?handler=External`
   (antiforgery token, the `signin` rate limit of 10 a minute per IP address).
2. The handler starts an OpenID Connect challenge (`Microsoft.AspNetCore.Authentication.OpenIdConnect`): authorization
   code flow with PKCE, `response_mode=query`, scopes `openid email` only, `prompt=select_account`. The language, the
   province of the current domain and the return address go into the protected `state` (signed and encrypted with the
   app's data protection keys).
3. The provider sends the person back to `/signin-google` or `/signin-microsoft` **on the domain they started from**
   (the handler builds `redirect_uri` from the request's host). That host picks the province, as everywhere else, so a
   Québec visitor comes back to the Québec site. The callback also checks that the province in `state` is the current
   one, and refuses otherwise.
4. ASP.NET Core redeems the code (with the client secret and the PKCE verifier) and validates the id token: signature
   from the provider's published keys, audience, lifetime, nonce. Google's issuer is fixed; Microsoft's `common`
   endpoint issues tokens whose issuer names the account's own tenant, so `MicrosoftIssuer` requires it to be exactly
   `https://login.microsoftonline.com/{tid}/v2.0` for the `tid` in the token.
5. `OnTicketReceived` takes the email (`ExternalEmail.TryGetVerified`), normalizes it like a typed email, and calls
   `auth.AppUser_SignInVerifiedEmail`: the existing account with that email, or a new one exactly as the first email
   code creates it (no business yet, so the app sends the person to set one up). Then the usual 30-day cookie
   (`UserClaims.SignInAsync`), and a redirect to the return address if it is a local path, else `/{culture}/app`.
6. Any failure (cancelled at the provider, expired state, bad token, no verified email) returns to the sign-in page
   with a short message; the email code still works.

Code: `src/Complice.Core/Auth/ExternalSignIn.cs` (rules, tested), `src/Complice.Web/Auth/ExternalSignIn.cs`
(handler wiring), `src/Complice.Web/Pages/Account/SignIn.cshtml(.cs)`, tests in
`tests/Complice.Tests/SignInProviderTests.cs`.

## What is stored

- **Nothing new.** Only the email address, in the existing `auth.AppUser.Email`. No provider user id, no name, no
  photo, no access, refresh or id token (`SaveTokens = false`, the provider's ticket is never signed in), no user-info
  call.
- Because nothing links the account to the provider, the person can switch freely between the email code, Google and
  Microsoft, and changing the account email (ChangeEmail page) works as before.
- Short-lived cookies during the round trip only: ASP.NET Core's correlation and nonce cookies (deleted at callback).

## Security points

- **state, nonce, PKCE:** handled by ASP.NET Core. `state` carries a correlation id tied to a cookie (login CSRF on
  the callback fails), the nonce ties the id token to this browser, PKCE ties the code to this request. Starting the
  flow needs a POST with an antiforgery token, so another site cannot make a browser start it.
- **Open redirect:** the return address is checked twice (`ExternalSignInState.IsLocalUrl`): when it goes into `state`
  and when it comes out. Only a path on this site (`/...`, not `//...`, no backslash, no control character) is
  followed; anything else goes to `/{culture}/app`. The provider's `redirect_uri` is fixed by the registration (exact
  match at Google and Microsoft).
- **Account takeover through an unverified email:** the main risk, since an email maps to an existing account.
  - Google: the email is taken only when the id token says `email_verified: true`. Gmail and Google Workspace
    addresses are always verified; for a Google account on another address, Google verified it by email.
  - Microsoft: **we accept the `email` claim.** For personal Microsoft accounts Microsoft verified the address. For
    work or school accounts the `email` claim comes from the tenant's directory, and a tenant administrator can set
    any address there (the "nOAuth" problem). Microsoft's mitigation is the optional claim `xms_edov` (email domain
    owner verified): the app registration asks for it (`scripts/azure-signin-apps.ps1`), and the app **refuses** the
    email when the claim is present and false. When it is absent (personal accounts, or older tenants) the email is
    accepted. Remaining risk: an administrator of a Microsoft tenant who can set users' email addresses and whose
    tenant does not send `xms_edov`. Accepted for now because the accounts hold one small business's compliance
    records and the owner can always use the email code. If this becomes a concern, the stricter choice is a
    one-line change (applied: Director decision 2026-12-13; work accounts need xms_edov true, personal accounts are accepted) in `ExternalEmail.TryGetVerified`: require `xms_edov == true` for work accounts (tid other than
    `9188040d-6c67-4c5b-b112-36a304b66dad`, the personal-accounts tenant), at the cost of refusing some real users.
  - `preferred_username` and `upn` are never used: they are not verified email addresses.
- **Deleted accounts:** a deleted user's email is replaced in `auth.AppUser`, so a provider sign-in with the old
  address starts a new account, exactly as the email code does.
- **Secrets:** client secrets only in user secrets (laptop) and Key Vault (Azure, read by the web app's managed
  identity through `@Microsoft.KeyVault(...)` references). A reference to a missing secret is treated as not
  configured. Nothing is committed or printed.
- **CSP:** `form-action` allows `https://accounts.google.com`, `https://login.microsoftonline.com` and
  `https://login.live.com`, because the button's POST is answered with a redirect there.
- **Behind Azure's front end:** `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true` (set by azure-provision.ps1) makes the
  request scheme https, so the `redirect_uri` is `https://...` and matches the registration.

## How to turn it off

- A provider is **off unless both** `Authentication:<Provider>:ClientId` and `Authentication:<Provider>:ClientSecret`
  are set. With neither provider configured the page is exactly the email code page.
- Azure: `./scripts/azure-signin-apps.ps1 -Disable Google` (or `Microsoft`) deletes the two app settings; the app
  restarts without the button. In an emergency, removing the app setting in the portal does the same.
- Laptop: `dotnet user-secrets remove Authentication:Google:ClientSecret --project src/Complice.Web`.
- To cut every session started that way: none is distinguishable (same cookie as the email code), so rotate the
  data protection keys only if a provider itself was compromised.
- The browser paths (`scripts/e2e-check.ps1`) run with both providers off.

Setup steps for the owner: `docs/ops/oauth-setup.md`.
