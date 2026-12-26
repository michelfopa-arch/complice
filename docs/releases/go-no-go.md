# Go/no-go checklist

The Director goes through this list before each release and writes the result at the bottom of the release's
entry in `release-plan.md` (date, Go or No-go, what was missing). One unticked line that applies is a No-go.
"x" = required for that release. M = each monthly release and each fix release.

## Build and tests

| Check | R0 | R1 | R2 | M |
|---|---|---|---|---|
| `dotnet test tests/Complice.Tests` passes on the commit to deploy | x | x | x | x |
| `.\scripts\release-check.ps1` says "Ready to release" on that commit, with a clean working tree | x | x | x | x |
| Every feature in the release has a browser path step when it has a page | x | x | x | x |
| The commit is on main, pushed, and tagged (`r0`, `r1`, `r2`, `r3`, ...) | x | x | x | x |
| Roadmap updated and the roadmap artifact republished | x | x | x | x |

## Security

| Check | R0 | R1 | R2 | M |
|---|---|---|---|---|
| DevOps audit of the Azure scripts done; no blocking finding open | x | | | |
| No vulnerable package reported by the release check | x | x | x | x |
| No secret or Stripe key in the repo, the logs or the release notes | x | x | x | x |
| Security review by Winston (architect) done: headers and content security policy on Azure, row-level security between businesses, sign-in links and codes, employee and applicant links, admin page access, Key Vault and managed identity, SQL firewall, rate limits; no high finding open | | | x | |
| A change to sign-in, links, payments or tenant data had Winston's review | | x | x | x |

## Privacy

| Check | R0 | R1 | R2 | M |
|---|---|---|---|---|
| No real customer data on Azure | x | | | |
| Each pilot business agreed in writing to the pilot terms (free, draft legal texts, how to delete data) | | x | | |
| Data stays in Azure Canada Central; the privacy policy says what the settings are (region, 30-day logs, backups up to 7 years, email provider) | x | x | x | x |
| `Legal:PrivacyEmail` and `Legal:PrivacyEmails:QC` set and receiving mail | | x | x | x |
| A new kind of personal data is described in the privacy policy (both provinces, both languages) before it ships | x | x | x | x |
| Daily purge job ran on Azure in the last 24 hours | | x | x | x |

## Provinces and languages

| Check | R0 | R1 | R2 | M |
|---|---|---|---|---|
| Québec pages, emails, guides and rules come from the Québec domain and Québec data only; none from the Ontario side | | x | x | x |
| Québec emails are sent from complicequebec.ca, Ontario emails from compliceontario.ca | | x | x | x |
| French is gender-neutral, without point médian (the #54 test passes) | | x | x | x |
| Every new legal statement cites an official source | x | x | x | x |
| Release notes written from release-notes-template.md, EN and FR, per province | | | x | x |

## Search and payments

| Check | R0 | R1 | R2 | M |
|---|---|---|---|---|
| Indexing off: `robots.txt` says `Disallow: /` and pages send `X-Robots-Tag: noindex` (#55) | x | | | |
| Indexing on for public pages only (app and link pages stay noindex), sitemaps read in Google Search Console for both domains (opened early: Québec 2026-12-14, Ontario 2026-12-17) | | x | x | |
| Stripe in test mode | x | | | |
| Stripe live: live key in Key Vault through the hidden prompt, webhook answered, one small real payment made and refunded (live since 2026-12-14) | | x | x | |

## Backups, monitoring, rollback

| Check | R0 | R1 | R2 | M |
|---|---|---|---|---|
| Restore drill done once (L11): backup restored to a new database, a known row found, time written down | x | | | |
| Restore drill repeated in the last 6 months | | | x | x |
| Long-term backup policy set (weekly 5 weeks, monthly 12 months, yearly 7 years) and matches the privacy policy | x | x | x | x |
| Alerts reach the operator email: app error email, server errors, /health; outside check that the site is up (L10) | x | x | x | x |
| Budget alert set | x | x | x | x |
| Rollback plan written for this release: redeploy the previous tag with `azure-deploy.ps1`; database changes are additive so the old app still runs on the new schema; if not, point-in-time restore and the data written since is lost (say how much) | x | x | x | x |
| Someone is available for 24 hours after the deploy to watch alerts and support | x | x | x | x |

## Legal

| Check | R0 | R1 | R2 | M |
|---|---|---|---|---|
| No lawyer review (owner decision 2026-12-15; the one-time review was dropped 2026-12-22): the legal checker has read the official source behind every legal statement in the terms, disclaimer, privacy policy, pilot terms and templates, and docs/legal-review.md has no open "from memory" item | | | x | |
| "No guarantee of compliance" shown in the terms, before every purchase, on every template and in the footer | | | x | |
| `Legal:OperatorName`, `Support:Email`, `Newsletter:MailingAddress` set; no "[to be completed]" on any page; `Legal:Reviewed=true` | | | x | |
| Errors and omissions insurance in force (L9) | | | x | x |
| New legal statements in this release noted in docs/legal-review.md with sources and what came from memory | x | x | x | x |
| A rule changed since the last release was checked against its official source | | x | x | x |

## Result

```
Release: R_   Date: ____-__-__   Decision: Go / No-go
Missing: ...
Rollback: previous tag ___, database change additive: yes / no
```
