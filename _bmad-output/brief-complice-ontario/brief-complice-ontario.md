---
title: "Complice Ontario — Product Brief"
template: brief
label: "Product Brief"
version: 1.4.0
status: draft
created: "2026-12-09"
updated: "2026-12-09"
sources:
  - _bmad-output/brainstorm-quebec-compliance-documents/ideas.md
companions:
  - brief-complice-ontario-mockups.html
---

# Complice Ontario — Product Brief

## Executive summary

Complice Ontario is a self-serve web app for Ontario businesses with 5 to 99 employees. It tells an owner which workplace obligations apply to a business like theirs, gives them the templates to meet those obligations, collects employee signatures, reminds them of deadlines, and builds the binder an inspector asks for. When the law changes, Complice updates the templates and tells the owner what to do.

Small employers carry the same written-policy and training obligations as large ones, but without an HR department. Today they copy free templates that go stale, pay consultants they can rarely afford, or do nothing. Complice sells peace of mind for about the price of a phone plan, and the yearly law changes are what keep customers subscribed.

Complice gives information and tools, not legal advice, so one developer can build and run it without a lawyer. Customers find it through search: free tools such as a job-posting checker and calculators answer the questions owners already type into Google. Ontario comes first. The same rules engine will later serve Québec.

## Problem

Ontario small businesses with roughly 5 to 99 employees must have written policies, post notices, train workers and review documents every year under the Employment Standards Act and the Occupational Health and Safety Act. Most have no HR department. The owner learns about an obligation from an inspector, a complaint or an accountant, often too late. The rules also change almost every year through the "Working for Workers" acts. For example, new job-posting rules apply from January 2026 to employers with 25 or more employees. [ASSUMPTION: thresholds and dates to verify on e-Laws]

Today the owner has three options: search Google and copy a free template that may be out of date, pay an HR consultant or lawyer they can rarely afford, or do nothing and hope.

## Solution

A self-serve web app. The owner answers about five questions (headcount, sector, use of AI in hiring…). Complice then:

1. **Lists the obligations** that apply to businesses like theirs, each with its official source (e-Laws, Ontario government guides).
2. **Provides templates** for the required policies. The owner fills them in and adopts them.
3. **Collects employee acknowledgments**: each worker reads and signs on a phone, and Complice keeps the record.
4. **Sends reminders**: annual reviews, deadlines and renewals, on a calendar.
5. **Builds the inspection binder**: one PDF with policies, signatures and training proof.
6. **Keeps everything current**: when the law changes, it tells the owner what to update and offers the new template.

Free public tools bring in search traffic: a **job-posting checker** that flags missing required items such as the pay range, **calculators** that apply public minimums (notice, vacation pay), and a **"Which policies do I need?" quiz**.

**Boundary: information and tools, not legal advice.** Complice never says a document is "valid" or that a business is "100% compliant". It never reviews a customer's own contracts and never answers an individual legal question.

The main screens are sketched in the [screen mockups](brief-complice-ontario-mockups.html).

## What makes it different

- **Kept up to date:** free templates go stale when the law changes. Complice updates them automatically, and that is the reason to subscribe.
- **Sized for 5 to 99 employees:** cheaper than an HR consultant and simpler than full HR software. [ASSUMPTION: existing HR suites are too broad or too expensive for this segment; to check with a competitor scan]
- **Proof, not only documents:** the signature log and the inspection binder show the work was done.
- **Bilingual and portable:** templates in English and French, and the same rules engine will serve Québec later.

## Who it serves

**Primary user:** the owner or manager of an Ontario business with 5 to 99 employees, such as a restaurant, shop, clinic or contractor. They have no time and no HR staff. They want to know in 10 minutes what they must do, have it done, and stop worrying about an inspection.

**Secondary users:**
- **Bookkeepers and accountants** who manage several small clients and already get their HR questions.
- **Employees**, who read and sign policies on their phone.

## Success criteria

- **Early signal:** the free job-posting checker gets 1,000 visits a month within 3 months of going online. [ASSUMPTION: target to confirm]
- **Interest:** 5% of free-tool visitors leave their email or create a free account. [ASSUMPTION]
- **First revenue:** the first paying business signs up within 8 weeks of the paid plans opening. [ASSUMPTION]
- **12 months after launch:** 100 paying businesses, about $3,000–4,000 a month in recurring revenue. [ASSUMPTION: user's own goal still to set]
- **Retention:** at least 85% of paying customers still subscribe after 6 months. [ASSUMPTION]
- **Solo-run:** support takes less than 3 hours a week. [ASSUMPTION]

## Scope

**In v1 (Ontario, employment and workplace safety only):**
- Business profile and obligations list with sources.
- Policy templates (EN/FR) and employee acknowledgments.
- Reminders and calendar.
- Inspection binder.
- Free job-posting checker, calculators and SEO pages for each obligation.
- Self-serve subscription.

**Outside v1:**
- Contract clause review and any legal opinion (dropped for good).
- Referral fees from lawyers (Ontario conduct rules generally forbid them).
- City bylaws, landlords (Landlord and Tenant Board forms) and construction (prompt payment).
- Québec (later, after checking Québec's rules on acts reserved to lawyers).
- Phone support.

**Pricing ideas:** free tier (obligations report + 1 policy), about $29/month under 25 employees, about $59/month for 25 to 99, one-time documents at $29–99, and an accountant plan at about $149/month for 25 clients. [ASSUMPTION: prices to test]

**Working constraints:** one developer; customers come from search, with no ads and no sales calls; no lawyer required. Risk is managed with official sources, a disclaimer, errors and omissions insurance, and an optional one-time lawyer review of the terms of use.

**Technical direction (owner's choice):**
- Microsoft stack, deployed on Azure.
- **Azure SQL Database** holds the data and the business logic in **stored procedures**. Obligations, thresholds and templates live as data in tables, so a law change means new rows, not new code.
- **ASP.NET Core** web app reads and writes through **Dapper**, calling the stored procedures.
- **Azure App Service** hosts the app. **Azure Communication Services** sends the reminder emails.
- The database schema and procedures live in a **SQL Database Project** in git and deploy as a DACPAC.
- **One app, one database, one domain for every province.** The province is a column in the rules tables. Each customer's data is isolated by `TenantId`, with Azure SQL Row-Level Security as a safety net.
- **One domain per province, served by the same app:** for example `compliceontario.ca`, later `complicequebec.ca`. The app reads the request's domain to pick the province. Paths split the language: `/en/…` and `/fr/…`. [ASSUMPTION: domain names not chosen or checked for availability]
- **Ontario feel:** the brand is "Complice Ontario", with Ontario law names, cities and examples. No government look: no trillium, nothing that imitates ontario.ca, and "Not affiliated with the Government of Ontario" in the footer.
- Data is hosted in Canada (Canada Central).
- Public pages use server-rendered Razor Pages so search engines can index them.
- Recommended for the architect: **Stripe** (Checkout + Customer Portal) for payments, **QuestPDF** for the inspection binder.

**Local development first (owner's choice):** everything runs on each laptop with its own local SQL Server. Azure comes only at deployment.
- **Same level on every laptop:** git holds everything needed to rebuild the database from zero. The SQL Database Project holds the schema and stored procedures. Its post-deployment scripts load the reference data: obligations, thresholds, templates and test businesses. On a new laptop: `git pull`, publish the project to the local SQL Server, run the app.
- **Azure-compatible from day one:** the SQL Database Project targets **Azure SQL Database**, so the build flags any feature Azure SQL lacks (SQL Agent jobs, cross-database queries, CLR) even while it deploys to the local SQL Server. Scheduled work such as reminders runs in the app as a .NET background service, not in SQL Agent.
- **Switchable file storage:** the app saves files through one interface with two providers, chosen in configuration. `Local` writes to a folder on disk, outside the repository. `AzureBlob` writes to Azure Blob Storage. The database stores only a relative file key (for example `tenants/<id>/binders/<file>.pdf`), never a full path. Moving to Azure means copying the files (AzCopy) and changing one setting.
- **Same pattern for email:** a `File` provider writes emails to a local folder for testing; the `AzureCommunicationServices` provider sends them for real.
- **Per-laptop settings stay out of git:** the connection string and file folder live in .NET user secrets or an uncommitted `appsettings.Development.json`.

**Backup on Azure (recommended):**
- Azure SQL automatic backups with point-in-time restore (14–35 days on a Standard tier or above) and geo-redundant backup storage kept in Canada (Canada Central paired with Canada East).
- Long-term retention: one backup per week for 5 weeks, one per month for 12 months, one per year for 7 years.
- Blob Storage: soft delete and versioning (30 days), geo-redundant.
- A monthly BACPAC export, made from a database copy, kept outside Azure as a last resort.
- Resource locks against accidental deletion, MFA on the Azure account, Key Vault purge protection.
- A restore test every quarter.

**Hosting cost estimate (to confirm with the Azure Pricing Calculator):**

| Phase | Setup | Approximate cost |
|---|---|---|
| Development | Local SQL Server + local files on each laptop | $0 |
| Launch | App Service Basic B1 **Linux** (~$13 USD), Azure SQL Basic or serverless free offer ($0–5), Azure DNS, Blob Storage, email, monitoring (a few dollars) | ~$20–35 CAD / month |
| Growth | App Service Standard S1 (~$70 USD), larger SQL tier (~$15–30 USD) | ~$100–150 USD / month |
| Domains | `.ca` from a CIRA-certified registrar (Azure does not sell `.ca`) | ~$15–25 CAD / year each |
| Payments | Stripe, per transaction, no monthly fee | — |

Some pieces have no Microsoft equivalent: card payments (for example Stripe) and PDF generation for the inspection binder need a third-party service or library. The architect decides those.

## Vision

The same rules engine with a Québec rules file becomes Complice Québec (CNESST harassment policy, Law 25 privacy obligations, French-language rules), then other provinces. Over time, Complice can become the "compliance passport" a small business shows to clients, insurers and banks.

## Open questions

- Verify every threshold and date (6, 20, 25, 50 employees; January 2026 job-posting rules) on e-Laws before building. Owner: founder, before the obligations table is filled.
- Run a competitor scan: who already sells policy templates or compliance tools to Ontario small employers, and at what price? Owner: Mary (analyst), before pricing is final.
- Confirm the success targets above, including the 12-month goal and the time available to build. Owner: founder.
- Confirm Stripe and QuestPDF, and design the storage and email provider interfaces. Owner: Winston (architect).
- Choose and register the domain names (check availability first). Owner: founder.
