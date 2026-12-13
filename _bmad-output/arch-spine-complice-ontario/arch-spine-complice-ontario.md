---
title: "Complice Ontario — Architecture Spine"
template: arch-spine
label: "Architecture Spine"
version: 1.0.0
status: draft
created: "2026-12-09"
updated: "2026-12-09"
sources:
  - _bmad-output/brief-complice-ontario/brief-complice-ontario.md
  - _bmad-output/brief-complice-ontario/brief-complice-ontario-mockups.html
  - _bmad-output/content-plan-complice-ontario.md
---

# Complice Ontario — Architecture Spine

## Table of Contents

- [Context and inherited invariants](#context-and-inherited-invariants): brief, success targets, owner decisions
- [Design paradigm and boundaries](#design-paradigm-and-boundaries): modular monolith, layers, tenancy
- [Invariants and decisions](#invariants-and-decisions): AD-1 to AD-35
- [Consistency conventions](#consistency-conventions): naming, procedures, IDs, dates, errors
- [Stack](#stack): versions to pin
- [Structural seed and operations](#structural-seed-and-operations): solution layout, data model, local dev, Azure
- [Explicitly deferred decisions](#explicitly-deferred-decisions)
- [Open questions](#open-questions)

## Context and inherited invariants

This spine is the build substrate for one standalone app, built by one developer. There is no PRD or initiative yet; it builds directly on the [product brief](../brief-complice-ontario/brief-complice-ontario.md), its [screen mockups](../brief-complice-ontario/brief-complice-ontario-mockups.html) and the [content plan](../content-plan-complice-ontario.md).

**Targets that bound the design** (from the brief's success criteria, still assumptions there):
- Up to about 100 paying businesses in year one, each with 5 to 99 employees. That is under 10,000 employee records and a few thousand page views a day at most. One small App Service and one small database carry this load.
- Support under 3 hours a week. The design favours self-serve flows and few moving parts.
- Hosting about $20–35 CAD a month at launch.

**Hard boundaries from the brief:**
- **Information and tools, not legal advice.** No feature judges a customer's own document or gives an opinion on a situation.
- **Every obligation shows its official source** and a "last checked" date.
- **Ontario first; Québec later from the same engine.**
- **Data stays in Canada.**

**Owner decisions taken as settled** (marked `[ADOPTED]` below): Microsoft stack on Azure; business logic in stored procedures; Dapper; SQL Database Project; one app and one database for all provinces; one domain per province; local development on each laptop's own SQL Server with no Azure until deployment; switchable file and email providers; Stripe; QuestPDF; Canada Central.

## Design paradigm and boundaries

**Paradigm: modular monolith with a database-centred core.** One ASP.NET Core web app serves the public pages, the owner app, the employee signing page and the background jobs. The database owns the rules and the state changes through stored procedures. The C# code receives requests, calls procedures, renders pages and talks to outside services: files, email, Stripe, PDF.

```mermaid
flowchart LR
  subgraph Web["Complice.Web (ASP.NET Core)"]
    Pub["Public pages + free tools<br/>(Razor Pages)"]
    App["Owner app<br/>(Razor Pages)"]
    Sign["Employee signing page<br/>(token link)"]
    Jobs["Background services<br/>(reminders, email outbox)"]
    Hooks["Stripe webhook"]
  end
  subgraph Core["Complice.Core"]
    Data["Procedure calls (Dapper)<br/>+ tenant session context"]
    Prov["Providers: IFileStore, IEmailSender"]
    Pdf["PDF documents (QuestPDF)"]
    Pay["Stripe client"]
  end
  DB[("SQL Server / Azure SQL<br/>tables + stored procedures + RLS")]
  Files[("Local folder / Azure Blob")]
  Mail[("Local folder / Azure Communication Services")]
  Stripe[("Stripe")]
  Pub --> Data
  App --> Data
  App --> Pdf
  App --> Pay
  Sign --> Data
  Jobs --> Data
  Jobs --> Prov
  Hooks --> Data
  Pdf --> Prov
  Data --> DB
  Prov --> Files
  Prov --> Mail
  Pay --> Stripe
```

**Module boundaries inside the database** (one schema each):

| Schema | Owns | Tenant-scoped |
|---|---|---|
| `rules` | Jurisdictions, profile questions, obligations, conditions, sources, templates and versions, localized texts | No (shared reference data) |
| `tenant` | Businesses, their profile answers, users, employees, adopted policies, acknowledgments, evidence, reminders, file records | Yes |
| `billing` | Subscriptions, processed Stripe events | Yes (subscriptions) |
| `ops` | Email outbox, job runs | Mixed |
| `auth` | Users' sign-in codes and employee signing tokens | Carries `TenantId`, but no Row-Level Security: sign-in finds the user before the tenant is known. Procedures filter explicitly |

**Tenancy, audit and telemetry backbone:**
- **Tenancy:** every row in `tenant`, `billing` and `auth` carries `TenantId`. See tenant isolation (AD-4).
- **Audit:** acknowledgments and adopted policies are insert-only evidence. See immutable evidence (AD-7).
- **Telemetry:** daily counts in `ops.UsageDaily` measure the brief's targets: `tool.used` (which free tool), `account.created`, `subscription.started`, `policy.adopted`, `ack.signed`. Errors go to `ops.AppError` and are emailed to the operator. Application Insights on Azure for requests and performance. See usage and errors (AD-25).

## Invariants and decisions

### AD-1 — One server-rendered web app, Razor Pages everywhere
- **Binds:** all
- **Prevents:** two UI paradigms to maintain; public pages that search engines index poorly.
- **Rule:** Public pages, free tools, the owner app and the signing page are ASP.NET Core Razor Pages in one project. Interactivity uses small vanilla JavaScript where needed. No Blazor in v1.
- **Why:** Razor Pages renders on the server (good for SEO), keeps no live connection per user (unlike Blazor Server), and one paradigm is easier for a solo developer.

### AD-2 — Business logic lives in stored procedures `[ADOPTED]`
- **Binds:** all
- **Prevents:** rules split between C# and SQL, so a rule change touches two places.
- **Rule:** Stored procedures own rule evaluation, validation of business state and every data change. C# checks input shape (required fields, lengths) and maps results to pages. C# never decides whether an obligation applies.

### AD-3 — The app reaches data only through stored procedures
- **Binds:** all
- **Prevents:** ad-hoc SQL in C#, and an app login that can read every table if the app is compromised.
- **Rule:** C# calls procedures with Dapper (`CommandType.StoredProcedure`). No inline SQL in C#. The app's database login has `EXECUTE` on the schemas and no direct table permissions. There are no exceptions, including for login.

### AD-4 — Tenant isolation by `TenantId` plus Row-Level Security `[ADOPTED]`
- **Binds:** all
- **Prevents:** one business seeing another business's employees, policies or signatures.
- **Rule:** Every tenant-scoped table has `TenantId`. Every tenant procedure takes `@TenantId` as its first parameter and filters on it. The connection factory sets `SESSION_CONTEXT(N'TenantId')` when it opens a connection for a signed-in user. A Row-Level Security policy on each tenant table filters rows on that value, as a safety net behind the procedure filter.
- **Why:** two layers: a bug in one procedure still cannot leak another tenant's rows. Row-Level Security works on SQL Server Express and Azure SQL alike.

### AD-5 — The request's domain picks the province; the path picks the language `[ADOPTED]`
- **Binds:** all
- **Prevents:** province logic scattered through pages; Québec forcing a second app.
- **Rule:** A middleware maps the host name to a jurisdiction code (`ON`, later `QC`) from configuration, and `/en` or `/fr` to the culture. Unknown hosts fall back to `ON`. In Development, `localhost` maps to `ON`, and the query string `?jurisdiction=QC` overrides it for testing.

### AD-6 — Rules are versioned data, never edited in place
- **Binds:** all
- **Prevents:** a law change silently rewriting what a business adopted last year; losing proof of which rule applied when.
- **Rule:** Obligations and template versions carry an effective period: `EffectiveFrom` and `EffectiveTo`, calendar dates of the law (`DATE`, not UTC). Conditions belong to an obligation row. A law change adds new rows and closes the old ones. A published template version is immutable. An adopted policy points to the exact template version it came from.
- **Why:** the "kept up to date" promise needs a diff between the version a business adopted and the current one.

### AD-7 — Evidence is insert-only
- **Binds:** all
- **Prevents:** altered or deleted signatures, which would make the inspection binder worthless.
- **Rule:** Acknowledgment and adopted-policy records are inserted, never updated or deleted, by any procedure. Each acknowledgment stores the employee, the adopted policy, the UTC time, the typed name, the IP address, the user agent and a SHA-256 hash of the exact document text signed. A correction is a new record.
- **Rule:** Each adopted policy also stores a content hash per language: the text without its adoption date. A signature of an earlier adoption still counts for the policy in force when the content hash in the language signed is the same (`tenant.fn_SignaturesInForce`, used by every signature count and request). So adopting again only asks the employees whose own text changed to sign again.
- **Rule:** A policy template can have a short quiz (`rules.PolicyQuestion`, one correct choice per question). `tenant.Acknowledgment_Sign` refuses to sign (50054 QUIZ_NOT_PASSED) until every question is answered correctly, and stores the questions and answers as shown, in the language read (`QuizJson`), so later changes to the questions never alter a past record.
- **Rule:** Poster records (`tenant.PosterRecord`) are insert-only too: "posted" and "taken down" are both new rows, and the latest row per poster is where it stands. Which posters apply comes from the obligations that apply (`rules.Poster.ObligationCode`, plus `AlsoNeedsObligationCode` when posting has its own condition).
- **Rule:** New-hire steps (`tenant.NewHireStep`) are insert-only; the latest row per employee and step is when it was done. The deadlines (job information by the first day for 25+ employees, the employment standards poster within 30 days) are computed in `NewHireData.Tasks`, not stored. The pack (`tenant.NewHirePack_Send`) is one sensitive email: it creates signing links only for policies in force the employee has not signed, expires their older unused links, and records `pack_sent` and `esa_poster` for today. The ESA poster is given, not posted, so it is not in `rules.Poster`.
- **Rule:** Uploaded proofs (training certificates, poster photos) share one set of checks (`ProofFile`, `ProofUpload`): PDF, PNG or JPEG of at most 5 MB, typed from their first bytes, saved under `tenants/{PublicId:N}/{training|posters}/`, the plan checked before anything is saved.
- **Rule:** Training records (`tenant.TrainingRecord`) are never edited either. A record entered by mistake is marked removed (`RemovedUtc`, `RemovedByUserId`) and entered again; the removed row stays. Certificates are PDF, PNG or JPEG of at most 5 MB, typed from their first bytes, and kept under `tenants/{PublicId:N}/training/{random}.{ext}`; only the business that uploaded one can download it (the procedure reads through RLS).

### AD-8 — Files and email go through switchable providers `[ADOPTED]`
- **Binds:** all
- **Prevents:** code tied to disk paths or to Azure; a different code path on the laptops and in production.
- **Rule:** `IFileStore` has two implementations, `Local` (a folder outside the repository) and `AzureBlob`. `IEmailSender` has `File` (writes `.eml` files to a folder, the laptop default), `Smtp` (laptops only, opt-in through user secrets: real emails through Gmail with an app password) and `AzureCommunicationServices` (the only provider on Azure). Configuration picks each one. The database stores only relative file keys such as `tenants/{tenantPublicId}/binders/{fileId}.pdf`, never full paths or URLs.

### AD-9 — Background work runs inside the app, through an outbox
- **Binds:** all
- **Prevents:** a dependency on SQL Agent (Azure SQL Database has none, SQL Express has none); emails sent twice or lost.
- **Rule:** A .NET `BackgroundService` in the web app wakes every 5 minutes. It calls procedures that create due reminders and claim pending rows in `ops.EmailOutbox`, sends them, then marks them sent or failed. Procedures write emails to the outbox; the background service is the only sender. On Azure, App Service "Always On" stays enabled.

### AD-10 — Stripe owns billing; the app mirrors status
- **Binds:** all
- **Prevents:** card data on our servers; billing state that drifts from Stripe.
- **Rule:** Sign-up for a paid plan goes through Stripe Checkout, and plan changes through the Stripe Customer Portal. A webhook endpoint verifies the Stripe signature, skips events already recorded in `billing.StripeEvent`, then calls a procedure that updates `billing.Subscription`. Features check the subscription status through a procedure, not through Stripe on each request.

### AD-11 — Owners sign in with an email code; employees use one-time links
- **Binds:** all
- **Prevents:** passwords to store, reset and protect; login configuration on each laptop; an exception to the procedures-only rule.
- **Rule:** Owners and accountants sign in without a password. They enter their email (Gmail or any address). `auth.LoginCode_Create` stores a 6-digit code and a link token, both hashed, valid 10 minutes and single use. The email holds the code and a link to a "Confirm sign-in" page; the page needs a button press, so email scanners that open links cannot consume it. `auth.LoginCode_Verify` checks the code and returns the user. ASP.NET Core cookie authentication then signs the user in for 30 days.
- **Rule:** `auth.LoginCode_Create` refuses more than 5 codes per email per hour. `auth.LoginCode_Verify` invalidates a code after 5 wrong attempts.
- **Rule:** In Development, the email goes to the `File` provider and the code is also written to the console log.
- **Rule:** Employees never get an account: they sign through a link holding a random token. The database stores only the token's hash, with an expiry date and single use.
- **Rule:** A business has one owner (`auth.AppUser.Role = 'owner'`, who set it up) and up to 2 managers, counting pending invitations. Only the owner manages billing and the team; procedures check it (`50080 OWNER_REQUIRED`), and pages hide or redirect. The owner invites by email (`auth.Invitation`, token hashed, 7 days, single use, paid plan). The invitation page needs a button press; accepting proves the email, so it signs the invitee in. Invitation links are read in two steps: `auth.Invitation_TenantGet` finds the business, then a connection for that business reads or accepts it (Row-Level Security). A person belongs to one business at a time; a removed manager keeps their account with no business.
- **Rule:** The cookie is re-checked against `auth.AppUser_Get` at most every minute (`UserClaims.ValidateAsync`): a removed manager loses the business within a minute, and a role change applies without signing out.
- **Why:** no password code to write or secure, no Google or Microsoft keys to manage, and every login step stays in stored procedures. "Sign in with Google" can be added later as an option.

### AD-12 — The database project targets Azure SQL Database `[ADOPTED]`
- **Binds:** all
- **Prevents:** code that works on the laptops and fails on Azure.
- **Rule:** The SQL Database Project's target platform is Azure SQL Database, while it deploys to the local SQL Server during development. Features Azure SQL lacks (SQL Agent, cross-database queries, CLR, `xp_cmdshell`) do not build.

### AD-13 — The same settings work on both laptops `[ADOPTED]`
- **Binds:** all
- **Prevents:** editing a setting after each laptop switch.
- **Rule:** `appsettings.Development.json` is committed with the connection string `Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True`. The `.` means "this computer". Both of the owner's laptops use the instance name `SQLEXPRESS`, so the same string works on both with no override. A future machine with a different instance overrides it once with .NET user secrets. The development HTTPS port is fixed at `7180` in the committed `launchSettings.json`. The local file and email folders default to `%LOCALAPPDATA%\Complice\files` and `%LOCALAPPDATA%\Complice\mail`, which also work on both laptops.

### AD-14 — The database is rebuilt from git, with idempotent seed data
- **Binds:** all
- **Prevents:** laptops drifting apart; production receiving test businesses.
- **Rule:** Publishing the SQL Database Project creates or upgrades the schema and procedures. Its post-deployment script loads reference data (jurisdictions, profile questions, obligations, sources, templates) with `MERGE` statements that are safe to run again. Test businesses, users and employees load only when the SQLCMD variable `SeedTestData` is `1`. Production publishes with `SeedTestData=0`.

### AD-15 — French and English at every level
- **Binds:** all
- **Prevents:** pages, emails or legal text that exist in only one language; English shown silently where French was expected.
- **Rule:** URLs carry the language: `/en/…` and `/fr/…`, with a slug per language for guide pages and `hreflang` links between the twins. The bare domain redirects to the saved preference, then the browser language, then the province default (`en` for Ontario, `fr` for Québec).
- **Rule:** Interface text lives in `.resx` resource files (`SharedResource.resx`, `SharedResource.fr.resx`). A test fails when a key is missing in either language.
- **Rule:** Database content uses `<Entity>Text` tables with `Culture` in `en`, `fr`. Procedures take `@Culture`. A rule, obligation or template version cannot be published until both languages exist: no silent fallback for legal content.
- **Rule:** A business's answers to template fields marked `IsTranslatable` (job titles, descriptions) are saved per language as `field:en` and `field:fr`; names and numbers are saved once. One language is enough to adopt. Until the other is written, that language's text shows the answer as typed, and the policy page tells the owner which employees read it in that language.
- **Rule:** Guide pages (the content plan's answer pages) are JSON files in `Complice.Core/Guides/Content`, one per guide with both languages and a slug per language, embedded in the assembly. A test fails when a language, a field, a source or a next-step target is missing.
- **Rule:** Emails go out in the recipient's `PreferredCulture`. An acknowledgment records the language of the text signed, with that text's hash.
- **Rule:** Dates and amounts use `en-CA` or `fr-CA` formatting. Law names and links in French use the official French versions on e-Laws.

### AD-16 — One business, one province
- **Binds:** all
- **Prevents:** obligations from one province shown for employees who work in another.
- **Rule:** In v1 a business belongs to one jurisdiction (`Tenant.JurisdictionCode`), and all its employees work there. Onboarding asks whether all employees work in that province. IF the owner answers no, THEN Complice explains that it covers single-province businesses for now and does not show an obligations list.
- **Why:** most businesses with 5 to 99 employees work in one province; the simpler model is faster to build. Multi-province support is deferred (see Explicitly deferred decisions).

### AD-17 — Everything that can be scripted is scripted `[ADOPTED]`
- **Binds:** all
- **Prevents:** setup that lives only in someone's memory or in portal clicks; a second laptop or a rebuild that differs from the first.
- **Rule:** Every setup step for Azure, the database, Stripe, DNS and email is a PowerShell script in `scripts/` using the official CLIs (`az`, `stripe`, `sqlpackage`). Each script is safe to run again: it creates what is missing and updates the rest. A new setup step goes into a script, never into a portal. Only these steps stay manual: creating accounts, signing in (`az login`, `stripe login`), entering payment or bank details, buying a domain, and entering the Azure name servers at the registrar once per domain.
- **Why:** owner requirement (2026-12-11). One person runs the product from two laptops; a scripted setup can be repeated, reviewed in git and rebuilt after a mistake.

### AD-18 — The newsletter follows Canada's anti-spam law (CASL) `[ADOPTED]`
- **Binds:** news, ops
- **Prevents:** emailing people who never agreed, unsubscribes that do not work, and old items sent by surprise.
- **Rule:**
  - **Content:** news items live in JSON files beside the guides (`Complice.Core/News/Content`), with a slug per language.
  - **Sign-up:** double opt-in. `news.Subscriber` keeps the consent record: the wording shown, when it was asked for, and when it was confirmed. Requests never confirmed are deleted after 30 days.
  - **Every newsletter email** names the sender, gives the mailing address (`Newsletter:MailingAddress`) and carries a personal unsubscribe link. It also has the `List-Unsubscribe` and `List-Unsubscribe-Post` headers for one-click unsubscribe (RFC 8058).
  - **Unsubscribe** takes effect at once and drops waiting newsletter emails.
  - **Sending:** an item marked `send` goes out once (`news.Issue`), only within `SendWithinDays` of its publish date.
  - **Without a mailing address,** the sign-up form is hidden and nothing is sent.
  - **"Email me this result"** on the free tools: one email that the visitor asked for, with no advertising. It is queued as sensitive, so its body is cleared once sent. `ops.ToolEmail` keeps only a hash of the address, to allow at most 3 a day per address; on top of that, 300 an hour for the site and 10 per 10 minutes per IP address. The newsletter is offered only through its own unchecked box, which leads to the same double opt-in. The email reuses the tool's `_...Result` partial, so the page and the email always show the same result.
- **Why:** roadmap item #9 (2026-12-11). CASL needs proof of consent, sender identification and an unsubscribe that works, processed within 10 business days.

### AD-19 — Personal data is kept only as long as the privacy policy says `[ADOPTED]`
- **Binds:** auth, ops, news; the legal pages
- **Prevents:** a privacy policy that promises deletion the app never does.
- **Rule:** `ops.Retention_Purge`, run daily by `RetentionWorker`, deletes sign-in codes 30 days after they expire, sent or failed emails after 90 days, unconfirmed newsletter sign-ups and tool-email counters after 30 days. Business records stay while the account exists. When a retention period changes, change the procedure, the privacy policy (both languages) and `LegalInfo.Updated` together. Placeholders for unset legal settings show on the page, never a guess.
- **Why:** roadmap item #12 (2026-12-11); PIPEDA principle 4.5 (keep only as long as needed) [from memory].

### AD-20 — Users manage, export and delete their own data `[ADOPTED]`
- **Binds:** auth, tenant, ops, billing; the My account page
- **Prevents:** privacy requests that need the operator, and deletions that break business records.
- **Rule:**
  - **Email change:** a link to the new address (1 hour, `auth.EmailChange`), confirmed by a button press; the old address is told. Whether the new address already has an account is checked only at confirmation, so the form cannot probe addresses.
  - **Deleting a user** erases the row instead of removing it (`auth.AppUser_Erase`: email replaced, name cleared, `DeletedUtc` set), because business records point to it. `AppUser_Get` ignores erased users, so their sessions end. The address can sign up again.
  - **Closing a business** (owner, typing its name): Stripe subscriptions are cancelled first, then `tenant.Tenant_Close` ends all access at once and records `ops.TenantClosure`. After 30 days `ClosedBusinessPurge` deletes the rows (`tenant.Tenant_Purge`, which refuses a business that is not closed and due) and the `tenants/{publicId:N}/` files.
  - **Export:** the owner gets a ZIP (a CSV per table from `tenant.Tenant_Export`, the policies in force in both languages, the uploaded files); anyone else gets their own data as JSON.
- **Why:** roadmap item #13 (2026-12-11); PIPEDA access and deletion, and the terms' closing section.

### AD-21 — Every optional email can be stopped from the email itself `[ADOPTED]`
- **Binds:** auth, ops, news; reminder emails, the My account page
- **Prevents:** people who cannot stop an email they never needed.
- **Rule:**
  - **Optional emails** are the weekly reminder and the newsletter. Each carries a personal stop link and the `List-Unsubscribe` and `List-Unsubscribe-Post` headers (RFC 8058). The link opens a page with one button, and a POST without a form token only turns that email off.
  - **The weekly reminder** is chosen per user (`auth.AppUser.WeeklyReminders`, on by default). The owner's dashboard switch still turns it off for the whole business. `Reminder_Record` queues only users who keep it on (the development test button excepted). The stop token (`EmailPrefsToken`, 64 hex characters) is made the first time a reminder is prepared and cleared when the user is erased.
  - **Always sent,** because the app needs them: sign-in codes, invitations, email-change messages and account notices. Emails to employees (signature requests, new-hire packs) are sent for their employer and have no stop link.
- **Why:** roadmap item #14 (2026-12-11).

### AD-22 — The contact form never emails the address typed into it `[ADOPTED]`
- **Binds:** ops; the help page
- **Prevents:** the form being used to send email to strangers, and support messages lost in an inbox.
- **Rule:** `ops.ContactMessage` stores every message (topic, language, page, and the account when signed in) and queues one notice to `Support:Email`, in the same transaction. No acknowledgment goes to the sender; the page says when to expect an answer. Limits: 5 posts a minute per IP address (reading the page is never limited), 5 messages a day per email address, 100 an hour for the site. Messages are deleted after 1 year, or with their business.
- **Why:** roadmap item #15 (2026-12-11).

### AD-23 — One operator connection sees every business, only behind the operator check `[ADOPTED]`
- **Binds:** security, ops, Core/Data, the admin page
- **Prevents:** an admin page that needs a back door around Row-Level Security, or a check that can be skipped.
- **Rule:**
  - `security.fn_TenantFilter` lets a row through when `SESSION_CONTEXT(N'Operator') = 1`. Only `SqlConnectionFactory.OpenForOperatorAsync` sets it (read-only for the connection), and only `AdminData` calls that, for its reads of business data. Status changes touch `ops` tables on ordinary connections.
  - **The admin page** (`/Admin`) requires signing in and answers 404 unless the email is in `Operator:Emails`. That setting lives in user secrets (`scripts/set-operator.ps1`) or Azure app settings, never in git. The menu shows Admin only to operators.
  - The `ops.Admin_*` procedures run with the same app role. On an ordinary connection they see no business.
- **Why:** roadmap item #17 (2026-12-11).

### AD-24 — Law changes are files, checked and tested before any database sees them `[ADOPTED]`
- **Binds:** rules seed data, `tools/Complice.LawChange`, `scripts/law-change.ps1`
- **Prevents:** hand-edited SQL strings for legal text, a French version that lost a paragraph, and a placeholder with no field.
- **Rule:**
  - **Each change is a folder** in `src/Complice.Database/LawChanges`: `change.json` (with a note naming the source), plus `body.en.md` and `body.fr.md` for a template.
    - `new-template` starts a new template version from the current one; `new-rule` starts a new rule version from the one in force.
  - **`check`** refuses a change when:
    - text is missing in one language, or a TODO is left;
    - a placeholder has no field, or a field is never used;
    - the English and French texts differ in shape (headings, list items, paragraphs);
    - a version label or date comes before an existing one;
    - a condition is not one of the business questions' answers, or a source is not https.
  - **`build`** writes `Seed/LawChanges.sql`, which the post-deployment script runs after the main seed files on every publish:
    - template versions and their fields are inserted once and never changed;
    - a rule change ends the current version and adds the new one, with its own conditions and sources, again on every publish, because the main seed re-applies its rows.
  - **`publish-local`** builds, publishes the local database and runs every test. A test fails when `LawChanges.sql` is out of date with the folders.
  - **`preview`** shows the line changes and how many businesses will be asked to update.
- **Why:** roadmap item #18 (2026-12-11).

### AD-25 — Usage is counted, not tracked; errors are logged in the database and emailed `[ADOPTED]`
- **Binds:** `ops.UsageDaily`, `ops.AppError`, `Complice.Core.Monitoring`, `MonitoringWorker`, the admin page, `scripts/azure-provision.ps1`
- **Prevents:** a tracking script and cookie banner on a site for small businesses; errors seen only by whoever reads the logs; an alert email for every failing request.
- **Rule:**
  - **Usage is a count per day, province, event and detail**, with no person, business or address. Events that change data (account created, policy adopted or updated, signature, subscription started or canceled) are counted by their procedure, in the same transaction. Free-tool results are counted in memory by the web app, robots excluded, and saved every minute.
  - **Every log entry at Error or above** also goes to a bounded in-memory queue (`ErrorLogProvider`). The worker saves it to `ops.AppError`, one row per kind of error: same source, exception type, message template and the method that threw.
  - **Alerts:** the worker emails `Operator:Emails` about new errors, and errors back after being marked fixed, at most once an hour per kind. On Azure, two Azure Monitor alerts also cover the case where the app or its database is down: server errors and the `/health` check.
  - **Retention:** error rows are deleted 30 days after they were last seen, as the privacy policy says for logs. Usage counts have no personal data and are kept.
  - The worker logs its own failures as warnings, so they never feed the error log.
- **Why:** roadmap item #19 (2026-12-12). Application Insights stays on Azure for performance and request traces; this design works on the laptop too and needs no consent.

### AD-26 — Every page meets WCAG 2.2 AA, on a phone and on paper, checked by a script `[ADOPTED]`
- **Binds:** `_Layout.cshtml`, `wwwroot/css/site.css`, `wwwroot/js/page.js`, the error page, `tools/browser/scan.mjs`, `scripts/a11y-check.ps1`
- **Prevents:** a compliance product that fails the accessibility law it explains (AODA, which points to WCAG); a menu that does not fit a phone; printouts full of buttons.
- **Rule:**
  - **Layout:** a "skip to content" link first; the menu folds behind a "Menu" button below 768 px (public) or 1400 px (signed in, 11 links); `aria-current="page"` on the current menu link.
  - **Text:** 16 px base. Colours of at least 4.5:1, including on the tinted panels and alerts: darker grey, link, red and amber than Bootstrap's defaults (`site.css`).
  - **Targets:** at least 24 px tall, or spaced so they do not touch (lists of links, footer links, questions).
  - **Structure:** one `h1` per page, then no skipped heading levels. No `aside` inside `main`. Every table column has a header, even if only for screen readers.
  - **Forms:** errors are written next to their field; `page.js` ties each message to its field (`aria-describedby`, `aria-invalid`).
  - **Errors:** unknown addresses (404), too many requests (429) and crashes show the error page in the visitor's language, with no technical detail.
  - **Print:** no menu, footer, form or button; collapsed answers open; links underlined in black.
  - **No inline script:** handlers live in `page.js` (`data-print` for print buttons), ready for a content security policy.
  - **Check:** `scripts/a11y-check.ps1` crawls about 260 pages in both languages, anonymous and signed in, with axe-core (WCAG 2.2 A and AA and best practices), four screen widths and print. It must pass before a release.
- **Why:** roadmap item #20 (2026-12-12).

### AD-27 — Security headers, rate limits, and three layers between businesses `[ADOPTED]`
- **Binds:** `Program.cs`, `Complice.Core/Security/SecurityHeaders.cs`, `Security/TenantIsolation.sql`, `wwwroot/css/site.css`, `wwwroot/js/page.js`, `TenantIsolationTests`, `SecurityHeaderTests`
- **Prevents:** one business seeing or changing another's records; injected script; the site shown in another site's frame; a private page brought back from a shared computer's browser cache; floods.
- **Rule:**
  - **Between businesses, three layers:**
    - Pages take the business only from the sign-in cookie, which is read again from the database every minute.
    - Every tenant procedure filters by `@TenantId`.
    - Row-Level Security sits under both. The filter predicate hides other businesses' rows. Block predicates (`AFTER INSERT`, `AFTER UPDATE`) refuse writing a row for another business on a tenant connection. Connections with no tenant (sign-up, Stripe, reminders, closure, operator) are not limited.
    - `TenantIsolationTests` tries B's real ids from A at all three layers, and fails when a table with a `TenantId` column is neither under the policy nor listed with its reason.
  - **Headers on every response:**
    - Content security policy: scripts, styles, images and fonts from this site only, with no `unsafe-inline`. Forms may lead to Stripe Checkout and the Stripe portal. `frame-ancestors 'none'`.
    - Also `nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: same-origin` (secret links never leak), a `Permissions-Policy` that turns off camera, microphone and location, and `Cross-Origin-Opener-Policy`.
    - HSTS for one year outside Development. No `Server` header.
  - **No inline style or script:** pages use classes in `site.css`, and `page.js` (`data-progress`, `data-select-all`, `data-print`). `SecurityHeaderTests` fails on `style="`, `on…="` or an inline `<script>`.
  - **No browser cache for private pages:** `Cache-Control: no-store` for every page a signed-in person sees (static files keep their caching), and for secret-link pages: signing, email preferences, newsletter confirm and unsubscribe, account and calendar.
  - **Rate limits per IP address:**
    - 600 requests a minute for everything except `/health`.
    - Tighter limits on sign-in (10), newsletter (10), suggestions (10), help messages (5), tools (30) and signing links (120), plus the database's limits per email and per site.
    - On Azure the address comes from `X-Forwarded-For` (`ASPNETCORE_FORWARDEDHEADERS_ENABLED`, set by `azure-provision.ps1`). Locally that header is ignored, so nobody can fake an address.
  - **Check:** `scripts/a11y-check.ps1` also fails on a missing header, a signed-in page without `no-store`, a `Server` header, or anything the browser refuses under the policy.
- **Accepted for now:**
  - A sign-in cookie stays valid until it expires (30 days, sliding), even after signing out on another device. There is no "sign out everywhere".
  - Uploads keep the server's 30 MB request limit, so the 5 MB check can answer with a clear message.
- **Why:** roadmap item #21 (2026-12-12).

### AD-28 — A release goes out only after one script passes: database, tests, packages, every path, every page `[ADOPTED]`
- **Binds:** `scripts/release-check.ps1`, `scripts/e2e-check.ps1`, `scripts/a11y-check.ps1`, `scripts/lib/TestApp.ps1`, `tools/browser/paths.mjs`, `tools/browser/scan.mjs`
- **Prevents:** a release where a main path is broken although every unit test passes; checks run by hand and forgotten; test businesses left in the database.
- **Rule:**
  - **One command:** `scripts/release-check.ps1` publishes the database, runs the tests, refuses packages with a known vulnerability (NuGet and npm), builds the web app once into a temporary folder (a dev app on port 7180 keeps running), then runs the paths and the page scan on port 5199. It prints one table and exits with 1 when a step failed. `-SkipPages` drops the 10-minute page scan for a quick run, never for a release.
  - **Paths:** `paths.mjs` plays a new customer in a real browser, from the first visit to closing the business: free tools, newsletter, help message, sign-up, set-up, policy, employees, a signature by an employee in French from the email link (with the quiz), the new-hire pack, an obligation done, training with a certificate, a poster with a photo, the calendar feed, the binder, a team member who joins and is removed, a reminder and its email preferences link, billing up to Stripe Checkout (the browser stops before Stripe, nothing is paid), admin, French dashboard, export, sign-out and sign-in, closing. Emails are read from the file mail folder; a failure saves a screenshot in `tools/browser/failures/`.
  - **Own data only:** every business a check creates starts with "E2E check" or "A11y check" and every address with "e2e-check-" or "a11y-check-". `Remove-TestData` purges them (rows as `Tenant_Purge`, files as the retention worker) before and after each run, so a crashed run is cleaned up by the next.
  - **Release:** only from a green run, on a commit with nothing uncommitted.
- **Why:** roadmap item #22 (2026-12-12). Its first run found a garbled "Â·" on the dashboard and long-time employees listed as owed the written job information, which applies only to people hired since July 1, 2025; both are fixed and now have tests.

### AD-29 — A policy can be bought once, with 12 months of new versions `[ADOPTED]`
- **Binds:** `billing.PolicyPurchase`, `billing.fn_PolicyBought`, `tenant.Policy_Adopt`, `tenant.Policy_List`, `StripeBilling`, `Pages/App/Billing`, `Pages/App/Policies`, `scripts/stripe-setup.ps1`
- **Prevents:** losing the owner who needs one policy and will never subscribe; a purchase that unlocks more than was paid for; a payment that does not unlock anything.
- **Rule:**
  - **What is sold (owner decision, 2026-12-12):** one policy for $49 or every policy of the province for $99, CAD, no tax yet. Stripe prices `complice_on_policy_once` and `complice_on_policies_all_once`, made by `stripe-setup.ps1`. Document only: filling in, adopting, PDF and the printed sheet. E-signatures, reminders and the binder stay in the monthly plans.
  - **Updates:** a purchase covers every version of the policy published on or before 12 months after buying (`UpdatesUntilUtc`). After that, buy again or subscribe.
  - **One rule, in the database:** on the free plan `Policy_Adopt` accepts a version that is bought, or the one free policy; bought policies do not use up the free one. `Policy_List` returns `CanAdopt` and `BoughtUpdatesUntil` from the same rule, so pages never decide it themselves.
  - **Payment:** Stripe Checkout in `payment` mode on the business's Stripe customer, with an invoice (receipt) and the business and policy in the metadata. The purchase is recorded once per Checkout session, from the return page (session read back) or the `checkout.session.completed` webhook, whichever comes first. A charge refunded in full (`charge.refunded`) ends the purchase; the business is read from the payment's metadata, because a connection without a business sees no purchases.
  - **Isolation:** `billing.PolicyPurchase` is under Row-Level Security (filter and block predicates), purged with the business and included in the data export.
- **Why:** roadmap item #23 (2026-12-12). A real test-mode payment (card 4242) was checked once from the policies page through Stripe Checkout back to an unlocked policy.


### AD-30 — An accountant's practice works on up to 25 client businesses with one sign-in `[ADOPTED]`
- **Binds:** `auth.Practice`, `auth.PracticeClient`, `auth.fn_SignedInUser`, `auth.PracticeClient_Add`, `auth.Practice_Open`, `auth.PracticeClient_Remove`, `auth.Invitation` (`Kind`), `billing.PracticeSubscription`, `billing.fn_Access`, `tenant.Tenant_Create` (`@AsClient`), `tenant.Tenant_Archive`, `UserClaims`, `StripeBilling`, `Pages/App/Clients`, `Pages/App/Team`, `scripts/stripe-setup.ps1`
- **Prevents:** an accountant needing one account per client; a client paying while its accountant already pays; a practice going past what it paid for; a business left with no one able to open it.
- **Rule:**
  - **What is sold (owner decision, 2026-12-12):** $149 a month (Stripe price `complice_on_accountant_monthly`) covers up to 25 client businesses, which pay nothing. The limit is hard: a 26th client is refused when it is set up and when an invitation is accepted (`PracticeClient_Add`, under an app lock per practice).
  - **Two ways in (owner decision):** the accountant sets a business up (`Tenant_Create @AsClient = 1`; no owner yet) and hands it over with an `owner` invitation; or a business invites its accountant with an `accountant` invitation, which creates the practice on acceptance if needed. A business has one accountant at a time (unique filtered index).
  - **One sign-in, one business open:** `AppUser.CurrentClientTenantId` names the client open now. `auth.fn_SignedInUser` is the only place that turns a user into the cookie's TenantId and role: the client instead of the user's own business, with role `accountant` (does what a manager does) or `owner` while the client has no owner yet. Every procedure that signs in or checks the actor's role reads it, and the cookie is re-read every minute, so removing an accountant takes effect like removing a manager.
  - **Row-Level Security unchanged:** the connection still carries one TenantId, the open client's. `auth.PracticeClient` is outside the policy (the practice lists all its clients at once) and keeps a copy of each client's name, updated by `TenantProfile_Save`, so the list needs no connection per client.
  - **Billing:** `fn_Access` returns `paid` for a business whose practice subscription is active, trialing or past due; `Plan_Get` names the practice (`CoveredBy`). Practice subscriptions carry `practice_id` in Stripe metadata and are mirrored into `billing.PracticeSubscription` by the same webhook, once per event and never older than the stored state.
  - **Leaving:** the owner removes the accountant from the Team page; the accountant removes a client from the Clients page. A client with no owner is closed instead (typing its name), through `Tenant_Archive`, shared with `Tenant_Close`. An accountant with clients cannot delete their account or close their own business (50097).
- **Why:** roadmap item #24 (2026-12-12). A real test-mode subscription (card 4242) was checked once from the Clients page through Stripe Checkout; the practice became active and its client moved from free to paid.


### AD-31 — A harassment complaint case keeps a reference and dates, never names `[ADOPTED]`
- **Binds:** `tenant.ComplaintCase`, `tenant.ComplaintCase_Save`, `tenant.ComplaintCase_List`, `tenant.ComplaintCase_ListOpen`, `tenant.ComplaintCase_Delete`, `tenant.Tenant_Export`, `tenant.Tenant_Purge`, `auth.ReminderRecipient_List` (`Role`), `Complice.Core.Complaints`, `ReminderService`, `Pages/App/Complaints`, `Pages/App/ComplaintForm`
- **Prevents:** Complice holding the most sensitive facts an employer has (who accused whom of what); a manager seeing a complaint that may be about them; the Code of Practice times being shown as legal deadlines.
- **Rule:**
  - **Dates only (owner decision, 2026-12-12):** a case is a reference chosen by the owner (no names, 40 characters), who investigates (inside or outside the business) and four dates: received, investigation started, investigation ended, results sent in writing. The procedure checks that none is in the future and each comes after the one before (50101). Names and details live only in the printable forms, filled in by hand and kept offline.
  - **Owner only:** saving, listing and deleting check `auth.fn_SignedInUser` for the owner role; a manager or an accountant gets an empty list. The weekly reminder lists open cases to owners only (`ReminderRecipient_List` returns the role).
  - **Paid (owner decision):** the free plan sees the steps and the timeline; the forms and case tracking need a paid plan or the trial (`fn_Access`, 50060).
  - **Timeline:** OHSA s. 32.0.7 requires an investigation appropriate in the circumstances and written results to both people. The 90-day and 10-day targets (`Complaints.InvestigationDays`, `ResultsDays`) come from the Ministry's Code of Practice and are shown as guidance.
  - **Row-Level Security:** the table is under the tenant policy; the export includes cases, and purge deletes them.
- **Why:** roadmap item #25 (2026-12-12).

### AD-32 — Every plan is paid monthly or yearly; GST/HST waits behind one switch `[ADOPTED]`
- **Binds:** `Plans.LookupKey`, `BillingIntervals`, `billing.Subscription.BillingInterval`, `billing.PracticeSubscription.BillingInterval`, `billing.StripeEvent_Apply`, `billing.PracticeStripeEvent_Apply`, `billing.Plan_Get`, `auth.Practice_Get`, `StripeBilling`, `StripeOptions.CollectTax`, `Pages/App/Billing`, `Pages/App/Clients`, `scripts/stripe-setup.ps1`
- **Prevents:** a second price list kept by hand; a business switching itself onto the accountant plan in the portal; tax charged before the operator is registered, or prices that change when it starts.
- **Rule:**
  - **Yearly (owner decision, 2026-12-12):** Essentials, Plus and the accountant plan each have a yearly price, ten times the monthly one (lookup keys `complice_on_<plan>_yearly`). The owner or the accountant picks monthly or yearly before Checkout. The interval stored is read from the Stripe price, so a switch made in the portal shows on the next event.
  - **Two portal settings:** `audience=business` lets a business move between Essentials and Plus, monthly and yearly; `audience=practice` lets a practice move between its two prices only.
  - **Tax:** every price is tax-exclusive. While the operator is a small supplier nothing is collected. Once registered, `stripe-setup.ps1 -RegisterGstHst` sets up Stripe Tax (head office Ontario, Canadian GST/HST registration) and `Stripe:CollectTax=true` makes Checkout ask for the billing address, accept a tax number and add the tax.
- **Why:** roadmap item #26 (2026-12-12).

### AD-33 — Québec opens on its own host with its own rules, wording and prices `[ADOPTED]`
- **Binds:** `rules.Jurisdiction` (QC `IsActive=1`), `Seed/ObligationsQuebec.sql`, `CK_Obligation_Category`, `ProvinceLocalizer`, `Cultures.ForVisitor`, `Jurisdictions:Hosts`, `Jurisdictions:BaseUrls`, `Pages/Tools/Index`, `StripeBilling.PortalConfigurationIdAsync`, `scripts/stripe-setup.ps1`
- **Prevents:** Ontario wording or Ontario-only tools shown to a Québec visitor; a second copy of each page for Québec; a Québec business moved onto Ontario prices in the portal.
- **Rule:**
  - **Host picks the province (AD-5):** complicequebec.ca (dev: `quebec.dev.localhost:7180`, covered by the dev certificate) is Québec. Same app, same database; Québec is rows: questions (incl. `payroll_2m`), 12 obligations with conditions and official sources, categories `language` and `privacy`.
  - **Wording:** `ProvinceLocalizer` stands in for `IStringLocalizer<SharedResource>`. On a non-Ontario request it first looks for `Key__QC`, then the plain key; texts that differ by province get an override, the rest is shared.
  - **French first:** a Québec visitor with no saved language gets French, whatever the browser says.
  - **Ontario-only pages stay Ontario-only:** the pay calculators, job posting checker, guides and news answer 404 or are hidden on Québec until their Québec versions exist (roadmap #29 to #32). The rules quiz and the rules pages work for both.
  - **Prices (owner decision, 2026-12-12):** Québec prices equal Ontario prices, under their own lookup keys `complice_qc_<plan>_<interval>`. The business portal for Québec is `audience=business-qc`; the practice portal covers both provinces.
- **Why:** roadmap item #28 (2026-12-12).

### AD-34 — Each province has its own domain, and its emails and contact addresses use it `[ADOPTED]`
- **Binds:** `ops.EmailOutbox.JurisdictionCode`, `ops.EmailOutbox_Claim`, every procedure that queues an email, `EmailOptions.FromAddresses`, `EmailOptions.FromFor`, `EmailMessage.From`, `EmailOutboxWorker`, `LegalOptions.PrivacyEmails`, `LegalInfo`, `scripts/azure-domain.ps1`
- **Prevents:** a Québec customer getting emails from compliceontario.ca, or reading an Ontario privacy address on the Québec site; the second domain's setup silently moving every province's sender.
- **Rule (owner decision, 2026-12-12):**
  - Ontario is compliceontario.ca, Québec is complicequebec.ca; one app answers both (AD-5). Links in emails already use `Jurisdictions:BaseUrls:<province>`.
  - Every queued email records its province: business emails take the business's, newsletter, tool and contact emails the one they were sent from, sign-in and email-change emails the site the person is on. Operator emails (error alerts) have none.
  - The outbox worker sends each email from `Email:FromAddresses:<province>`, or `Email:FromAddress` when the province has none.
  - The privacy address on the legal pages is `Legal:PrivacyEmails:<province>`, or `Legal:PrivacyEmail`. `Support:Email` stays one inbox: it is the operator's, never shown.
  - `azure-domain.ps1 -Domain complicequebec.ca -Jurisdiction QC` sets only Québec's site address and sender (sender name "Complice Québec"); the Ontario run also sets the default sender.
- **Why:** the owner's reminder that Québec uses its own domain (2026-12-12).

### AD-35 — Québec templates are rows; a long answer prints one line per line `[ADOPTED]`
- **Binds:** `Seed/TemplatesQuebec.sql`, `Seed/PolicyQuestionsQuebec.sql`, `PolicyValues.Clean`, `PolicyValues.MultiLineFrom`, `TemplateRenderer.Render`, `_PolicyField`
- **Prevents:** a Québec page or code path for policies; a risk list or a list of measures printed as one run-on paragraph.
- **Rule:**
  - Québec's templates use the same tables, codes and pages as Ontario's (AD-6), keyed by province: the harassment policy (the 9 elements of LNT s. 81.19 as the CNESST lists them), the action plan (under 20 workers) and the prevention program (20 or more), each tied to its Québec obligation. French is written first; English follows the French.
  - An answer in a big box (over `PolicyValues.MultiLineFrom` = 200 characters, a text area) keeps its line breaks. A blank alone on its line prints one block per answer line: "- " makes a list item, anything else a paragraph; an answer never makes a heading. Small boxes and blanks inside a sentence stay one line, so no Ontario text or signature hash changes.
  - Answers that are words (risks, measures, training) are translatable (two boxes); names are not.
- **Why:** roadmap item #29 (2026-12-12).

## Consistency conventions

| Concern | Convention |
|---|---|
| Table names | Singular PascalCase inside a schema: `rules.Obligation`, `tenant.Employee` |
| Procedure names | `<schema>.<Entity>_<Verb>`: `tenant.Employee_List`, `tenant.Policy_Adopt`, `rules.Obligation_EvaluateForTenant` |
| Procedure parameters | `@TenantId` first on tenant procedures; `@ActorUserId` second when a user makes a change |
| Procedure results | Result sets with stable column names mapped by Dapper to C# records of the same name: `EmployeeListItem` |
| Errors | Procedures raise business errors with `THROW` numbers 50000–50999 and a message code such as `POLICY_ALREADY_ADOPTED`. C# maps the code to a localized message. Other errors are logged and show a generic page. |
| Primary keys | `INT IDENTITY` named `<Entity>Id` |
| Public IDs | Anything in a URL uses `PublicId UNIQUEIDENTIFIER` (default `NEWID()`), never the integer key |
| Dates and times | `DATETIME2(0)` in UTC, column suffix `Utc`. Display in `America/Toronto` |
| Localized text | Child table `<Entity>Text (<Entity>Id, Culture, …)` with `Culture` in `en`, `fr`. UI strings in `.resx` files |
| Jurisdiction codes | Two letters: `ON`, `QC` |
| Soft delete | None for evidence (AD-7). Other tenant data uses `IsArchived BIT` |
| Configuration | Options classes bound to sections `Storage`, `Email`, `Stripe`, `Jurisdictions`, `Jobs` |
| Secrets | User secrets locally; Azure Key Vault references in production. Never in git |
| Logging | `ILogger` with structured properties; never log personal data such as employee names or emails |
| Free tools | Run without an account. Their rule checks use the same `rules` procedures as the app |

## Stack

Versions are **from memory, not verified on the web**. Confirm and pin the current releases when the solution is created.

| Name | Version | Note |
|---|---|---|
| .NET SDK / ASP.NET Core | 10 (LTS) | `net10.0` |
| SQL Server (local) | Express, current installed version | Must be 2016 SP1 or later for Row-Level Security; any current version qualifies |
| Azure SQL Database | Current | Target platform of the database project |
| SQL Database Project | `Microsoft.Build.Sql` SDK, current | SDK-style `.sqlproj`, builds a DACPAC with `dotnet build` |
| SqlPackage | Current | Publishes the DACPAC (`dotnet tool install -g microsoft.sqlpackage`) |
| Microsoft.Data.SqlClient | Current 6.x | Connection to SQL Server and Azure SQL |
| Dapper | Current 2.x | Procedure calls |
| ASP.NET Core cookie authentication | Same as .NET | Session after email-code sign-in (AD-11) |
| QuestPDF | Current | Community licence: check revenue terms |
| Stripe.net | Current | Checkout, Customer Portal, webhooks |
| Azure.Storage.Blobs | Current | `AzureBlob` file provider |
| Azure.Communication.Email | Current | Email provider on Azure |
| Azure.Identity | Current | Managed identity to Blob, SQL and Key Vault on Azure |
| xUnit | Current | Tests |

## Structural seed and operations

### Solution layout

```
Complice.slnx
src/
  Complice.Web/         ASP.NET Core Razor Pages: public site, free tools, owner app,
                        signing page, Stripe webhook, background services
    Pages/Public/  Pages/App/  Pages/Sign/
    Resources/          .resx (en, fr)
  Complice.Core/        Procedure calls (Dapper) + tenant connection factory,
                        IFileStore / IEmailSender and their providers,
                        PDF documents (QuestPDF), Stripe client
  Complice.Database/    SQL Database Project (target: Azure SQL Database)
    rules/ tenant/ billing/ ops/ auth/   tables, procedures, RLS policy per schema
    Security/           app role with EXECUTE only
    Seed/               Script.PostDeployment.sql + reference and test data
tests/
  Complice.Tests/       xUnit: procedure tests against the local database,
                        rule-evaluation cases, provider tests
scripts/
  db-publish.ps1        Builds the DACPAC and publishes it to the local server
docs/
  SETUP.md
```

### Core data model (names and relationships only)

Column lists are left to the build of each feature.

```mermaid
erDiagram
  Jurisdiction ||--o{ ProfileQuestion : asks
  Jurisdiction ||--o{ Obligation : defines
  Obligation ||--o{ ObligationCondition : "applies when"
  ProfileQuestion ||--o{ ObligationCondition : "tested by"
  Obligation ||--o{ ObligationSource : "cites"
  Obligation ||--o{ Template : "met by"
  Template ||--o{ TemplateVersion : "published as"
  Jurisdiction ||--o{ Tenant : "hosts"
  Tenant ||--o{ TenantProfileAnswer : answers
  ProfileQuestion ||--o{ TenantProfileAnswer : "answered in"
  Tenant ||--o{ AppUser : "has"
  AppUser ||--o{ LoginCode : "signs in with"
  Tenant ||--o{ Employee : employs
  Tenant ||--o{ AdoptedPolicy : adopts
  TemplateVersion ||--o{ AdoptedPolicy : "source of"
  AdoptedPolicy ||--o{ Acknowledgment : "signed through"
  Employee ||--o{ Acknowledgment : signs
  Employee ||--o{ SigningToken : receives
  Tenant ||--o{ ObligationEvidence : records
  Obligation ||--o{ ObligationEvidence : "proved by"
  Tenant ||--o{ Reminder : schedules
  Tenant ||--o{ StoredFile : owns
  Tenant ||--o| Subscription : "pays through"
  Tenant ||--o{ EmailOutbox : queues
```

**How the rules engine works:** a business answers the profile questions (headcount band, sector, uses AI in hiring…). Each condition row allows one answer to one question; an obligation applies when every question it names has an allowed answer. Texts sit in `En`/`Fr` columns on each row. `rules.fn_ObligationsForAnswers` holds the logic; `rules.Obligation_EvaluateForTenant` returns each obligation whose conditions all match the answers and whose effective dates cover today. It joins the business's adopted policies and evidence to give a status: done, missing, or review due. The free quiz runs the same procedure on answers that are not saved.

### Local development (each laptop)

1. Install the tools in [SETUP.md](../../docs/SETUP.md). SQL Server Express with the instance name `SQLEXPRESS` needs no settings change (AD-13).
2. `scripts/db-publish.ps1`: builds `Complice.Database` and publishes it to `.\SQLEXPRESS`, database `Complice`, with `SeedTestData=1`.
3. `dotnet run --project src/Complice.Web`: files and emails land in `%LOCALAPPDATA%\Complice\`.
4. After a `git pull` that changes the database, run step 2 again. It upgrades the schema in place and keeps local data.
5. To start from zero: drop the `Complice` database, then run step 2.

### Azure (when ready to deploy)

| Piece | Choice |
|---|---|
| Region | Canada Central, with geo-redundant backups paired to Canada East |
| Hosting | App Service plan Basic B1 on **Linux** at launch, "Always On" enabled; Standard S1 later for deployment slots |
| Database | Azure SQL Database, Basic at launch, Standard when customers arrive (14–35 days point-in-time restore) |
| Files | Storage account with a `files` container, soft delete and versioning |
| Email | Azure Communication Services with a verified domain |
| Secrets | Key Vault, read through the App Service's managed identity |
| Access | Managed identity to SQL, Blob and Key Vault: no passwords in configuration |
| Domains | `compliceontario.ca` now, `complicequebec.ca` reserved; bought at a CIRA-certified registrar, DNS hosted in Azure DNS; `scripts/azure-domain.ps1` binds each to the App Service with free managed certificates and sets up email (SPF, DKIM, DMARC) |
| Deployment | GitHub Actions: build and test, publish the DACPAC with `SeedTestData=0`, deploy the web app |
| Monitoring | Application Insights; a health endpoint at `/health`; an Azure budget alert at $50 a month |
| Backups | As in the brief: point-in-time restore, long-term retention, monthly BACPAC kept outside Azure, quarterly restore test |

**Cost envelope:** about $20–35 CAD a month at launch; $100–150 USD a month during growth (from the brief, to confirm with the Azure Pricing Calculator).

## Explicitly deferred decisions

| Deferred | Decided when | Trigger to revisit |
|---|---|---|
| Column lists of each table and each procedure's parameters | While building each feature | Start of that feature |
| Québec rules, French-language rules, Law 25 module | Before the Québec launch | Ontario reaches its 12-month target |
| Businesses with employees in several provinces: a `Workplace` table per jurisdiction, employees attached to a workplace, obligations evaluated per workplace. Migration creates one workplace per existing business | Second province launch, or repeated requests | Several businesses decline at the "all employees in this province?" question |
| New provinces (Alberta, others) and federally regulated businesses (Canada Labour Code as `FED`): a jurisdiction row, a domain or a path, and rules content. No code change for the rules themselves | After Ontario is profitable | Ontario reaches its 12-month target |
| Accountant multi-business access (one login, several tenants) | Accountant plan | First accountant partner asks |
| Staging environment and deployment slots | Move to App Service Standard | First paying customers |
| Caching of rules and public pages | Performance work | Page response over 500 ms at the 95th percentile |
| Full-text search across guides | Content passes about 100 pages | Visitors cannot find pages |
| Infrastructure as code (Bicep) instead of the idempotent `az` scripts of AD-17 | Only if the scripts become hard to maintain | Several environments (staging, a second region) |

## Open questions

- Check the exact current versions in the Stack table when the solution is created. (Winston, at solution creation.)
