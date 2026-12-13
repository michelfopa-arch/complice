# Complice: how we work

Bilingual (EN/FR) compliance SaaS for small employers in Ontario and Québec. ASP.NET Core Razor Pages, Dapper,
stored procedures, SQL Database Project (DACPAC) on local SQL Server `.\SQLEXPRESS`. Everything runs locally until
the owner says Azure is ready; nothing is deployed before that.

## Who decides

- The owner proposes ideas and does not decide: Claude and the BMad team decide. Winston (`/bmad-agent-architect`)
  is the architect for technical design. The owner is told outcomes; only what a person must do (accounts, logins,
  payments, buying domains) is asked of them.
- Claude drives the plan and its order (docs/roadmap.html). Claude may stop at any time, even in the middle of
  development, and readjust the plan: reorder, split, add or drop items, and say why in a few lines.
- At the start of each working day, before building, Claude reviews the plan: what shipped, what was learned, and
  whether the order still holds. Changes go into the roadmap with the reason.

## Every finished feature

1. Build, add tests (`dotnet test tests/Complice.Tests`), add a browser path step when the feature has a page.
2. Run `.\scripts\release-check.ps1` (about 17 minutes). Only push when it says "Ready to release".
3. Commit, push to main, update docs/roadmap.html and republish the roadmap artifact.
4. Note anything a lawyer must check in docs/legal-review.md, with the sources used and what came from memory.

## Rules that always apply

- Never print secrets or Stripe keys; they go through user-secrets or hidden prompts.
- Never send the owner's personal details to outside services.
- Do not stop the owner's dev app (port 7180). Build the web project to a temp folder:
  `dotnet build src/Complice.Web -o $TEMP/complice-check-build2`.
- French is gender-neutral ("personne propriétaire", "du personnel"), without point médian.
- Québec content never comes from the Ontario domain; each province has its own domain.
- Sign-in stays simple: one email = one account = one business. Employees and applicants use links, never accounts.
- Stable metadata (course content, tax tables, form definitions) may be JSON in a column; anything filtered, totalled
  or tenant-secured stays in ordinary columns.
- Information and tools, not legal advice: every legal statement cites an official source.
