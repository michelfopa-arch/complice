# Complice

Workplace compliance for small businesses: the obligations that apply, the templates to meet them, employee signatures, reminders and an inspection binder. Information and tools, not legal advice.

*Le complice des entrepreneurs pour leurs obligations en milieu de travail. Ontario d'abord, Québec ensuite.*

## Status

| Product | Jurisdiction | Status |
|---|---|---|
| Complice Ontario | Ontario employment and workplace-safety rules | In development |
| Complice Québec | Québec | Later, same app and database |

One web app and one database serve every province: the request's domain picks the province, and the rules are data.

## Structure

```
src/Complice.Web/        ASP.NET Core Razor Pages: public site, free tools, owner app
src/Complice.Core/       Stored-procedure calls (Dapper), file and email providers
src/Complice.Database/   SQL Database Project: tables, stored procedures, Row-Level Security, seed data
tests/Complice.Tests/    xUnit tests
scripts/db-publish.ps1   Builds and publishes the database to the local SQL Server
docs/SETUP.md            Setting up a computer and running the app locally
_bmad-output/            Planning documents: brief, architecture, content plan, brainstorm
```

## Getting started

See [docs/SETUP.md](docs/SETUP.md). In short, once per computer:

```powershell
powershell -ExecutionPolicy Bypass -File scripts\install-desktop-shortcut.ps1
```

Then double-click **Complice → Build and run** on the desktop: it builds, updates the local database when needed, starts the app and opens https://localhost:7180 in the default browser.

## Roadmap

[docs/roadmap.html](docs/roadmap.html) shows every feature until launch and after, with its status. **Keeping it up to date is a project requirement:** the commit that finishes a feature also marks it done on the roadmap (with the date) and marks the next one as being built, and the published copy of the page is updated at the same time. A feature added to the plan goes on the roadmap in its phase.

## Planning documents

- [Product brief](_bmad-output/brief-complice-ontario/brief-complice-ontario.md) and [screen mockups](_bmad-output/brief-complice-ontario/brief-complice-ontario-mockups.html)
- [Architecture spine](_bmad-output/arch-spine-complice-ontario/arch-spine-complice-ontario.md)
- [Content plan](_bmad-output/content-plan-complice-ontario.md)

The project follows the [BMAD method](https://docs.bmad-method.org): analysis → planning → architecture → development.
