# Setting up a new computer for Complice

This guide covers Windows. Each step lists the command to run in PowerShell.

## Fast path: a second laptop in three steps

The steps below are all done by one script, `scripts/setup-laptop.ps1` (safe to run again).

1. **On the old laptop**, right before moving, in PowerShell from `C:\git\Complice`:
   `powershell -ExecutionPolicy Bypass -File scripts\make-transfer.ps1`
   It writes `complice-transfer.zip` on the Desktop: this project's Claude Code conversations and memory, and
   `docs\private`. Copy it to the new laptop's Downloads folder (USB key or a shared folder). Keep it private.
   **Shared folder on the home network:** the old laptop shares `C:\Complice-transfer` read-only for its own Windows
   account. On the new laptop, in File Explorer, type `\\<old laptop name>\Complice-transfer`, sign in with the old
   laptop's Windows user name and password (for a Microsoft account, its email and password, not the PIN), and copy the
   zip to Downloads. Make the zip again right before copying (step 1 with `-Out C:\Complice-transfer\complice-transfer.zip`).
   Afterwards the Director removes the share.
2. **On the new laptop**, in PowerShell (run as administrator if SQL Server Express must be installed):
   ```powershell
   irm https://raw.githubusercontent.com/michelfopa-arch/complice/main/scripts/setup-laptop.ps1 -OutFile $env:TEMP\setup-laptop.ps1
   powershell -ExecutionPolicy Bypass -File $env:TEMP\setup-laptop.ps1 -Transfer "$HOME\Downloads\complice-transfer.zip"
   ```
   It installs the tools, makes sure SQL Server has an instance named SQLEXPRESS (adds SQL Server Express next to
   another instance), clones the code, publishes the local database, builds, creates the desktop shortcut, and puts the
   history and memory in place.
3. **In VS Code** on the new laptop: install the Claude Code extension, sign in, open `C:\git\Complice`, and type
   **laptop**. Claude checks the setup, finishes what is left, and the earlier conversations are in Claude Code's
   history list. Then sign in once: `gh auth login` (GitHub), and `az login` only for the Azure scripts.

Secrets are never in the zip: set the Stripe test keys or the Gmail app password again with `dotnet user-secrets` if
that laptop needs them.

## 1. Install the tools

| Tool | Why | Install |
|---|---|---|
| Git | Version control | `winget install Git.Git` |
| VS Code | Editor | `winget install Microsoft.VisualStudioCode` |
| Claude Code | AI assistant, used with BMAD | Install the **Claude Code** extension in VS Code and sign in |
| uv | Runs the BMAD helper scripts (it downloads its own Python) | `powershell -ExecutionPolicy ByPass -c "irm https://astral.sh/uv/install.ps1 \| iex"` |
| Node.js (LTS) | Needed only to update BMAD (`npx skills update`) | `winget install OpenJS.NodeJS.LTS` |
| .NET SDK (current LTS) | Builds and runs the web app | `winget install Microsoft.DotNet.SDK.10` |
| SQL Server Developer edition | Local database (free for development) | Download from microsoft.com/sql-server, choose **Developer** |
| SQL Server Management Studio | Browse the database, run scripts | `winget install Microsoft.SQLServerManagementStudio` |
| SqlPackage | Publishes the SQL Database Project to the local server | `dotnet tool install -g microsoft.sqlpackage --version 170.4.83` (see note below) |
| Visual Studio (Community or higher) | Optional: IDE for C# and SQL Database Projects | `winget install Microsoft.VisualStudio.Community` |

After installing, close and reopen PowerShell so the new tools are on the `PATH`.

## 2. Get the code

```powershell
cd c:\git
git clone https://github.com/michelfopa-arch/complice.git Complice
cd Complice
```

The first time you push or pull, Windows opens a browser window to sign in to GitHub. Sign in with **michelfopa-arch**.

## 3. Set the git identity for this project

The project's git identity is not copied by `git clone`. Without this step, commits would use the computer's global identity, which may be another GitHub account.

```powershell
git config user.name "michelfopa-arch"
git config user.email "237788392+michelfopa-arch@users.noreply.github.com"
```

This address is GitHub's private address for the account, so your personal email stays out of the history.

## 4. Finish the BMAD setup

BMAD (the AI method we use to analyse, plan and build) is already in the repository, under `.claude/skills/` and `_bmad/`. Only the personal settings are not committed.

1. Open `c:\git\Complice` in VS Code.
2. In Claude Code, type **`bmad setup`**. It recreates `_bmad/custom/config.user.toml` (personal settings) and checks that everything is current.

**SqlPackage note:** each SqlPackage release needs a minimum .NET 10 patch. Version 170.4.83 runs on .NET 10.0.8. If the computer has a newer .NET 10 (check with `dotnet --list-runtimes`), the latest SqlPackage works too.

**SQL Server:** install it with the instance name **`SQLEXPRESS`** (the default for Express). Then the committed connection string works with no change.

## 5. Desktop shortcut: build and run without Visual Studio

Run this once on each computer, from `c:\git\Complice`:

```powershell
powershell -ExecutionPolicy Bypass -File scripts\install-desktop-shortcut.ps1
```

It creates a **Complice** folder on the desktop with a **Build and run** shortcut. It also trusts the local HTTPS certificate; Windows may ask you to confirm once.

Double-click **Build and run** to:
1. Stop the app if it is already running.
2. Build the whole solution.
3. Publish the database to `.\SQLEXPRESS`, only when its files changed since the last run on this computer (for example after a `git pull`).
4. Start the app and open `https://localhost:7180` in your default browser.

The window that opens shows the app's log, including sign-in codes. **Close the window to stop the app.** After changing code, close the window and double-click the shortcut again.

## 6. Local development

Each computer has its own SQL Server and its own files. Nothing runs on Azure until deployment. Git holds everything needed to rebuild the same state on any computer.

```powershell
cd c:\git\Complice
./scripts/db-publish.ps1                     # create or upgrade the database, with test data
dotnet test                                  # run the tests (some use the local database)
dotnet run --project src/Complice.Web        # start the app on https://localhost:7180
```

- **Database:** `db-publish.ps1` builds `src/Complice.Database` and publishes it to `.\SQLEXPRESS`, database `Complice`. Run it again after each `git pull` that changes the database: it upgrades in place and keeps your local data. To start from zero, drop the `Complice` database and run it again.
- **Settings:** `src/Complice.Web/appsettings.Development.json` is committed and works on every computer whose instance is `SQLEXPRESS`. A different computer overrides only what differs, once, with `dotnet user-secrets` in `src/Complice.Web`.
- **Files and emails:** files go to `%LOCALAPPDATA%\Complice\files`, and emails are written as `.eml` files to `%LOCALAPPDATA%\Complice\mail` instead of being sent.
- **Signing in locally:** enter any email (Gmail or other) on the sign-in page. The 6-digit code appears in the app's console and in the newest `.eml` file in `%LOCALAPPDATA%\Complice\mail` (double-click it to open it in Outlook or Mail).
- **Optional: receive codes in your real Gmail inbox.** Gmail requires 2-Step Verification on the account, then an **app password** (Google Account → Security → App passwords). Set it once on each laptop:
  ```powershell
  cd src/Complice.Web
  dotnet user-secrets set "Email:Provider" "Smtp"
  dotnet user-secrets set "Email:FromAddress" "you@gmail.com"
  dotnet user-secrets set "Email:Smtp:Username" "you@gmail.com"
  dotnet user-secrets set "Email:Smtp:Password" "the 16-letter app password"
  ```
  The secrets stay on that laptop, never in git. To go back to `.eml` files: `dotnet user-secrets remove "Email:Provider"`. On Azure, emails go through Azure Communication Services only.
- **Province:** `https://localhost:7180/?jurisdiction=QC` shows the app as Québec would see it (development only).
- **Seeing tenant rows in SSMS:** Row-Level Security hides them until you run `EXEC sp_set_session_context N'TenantId', 1;` in the same query window.

## 7. Two laptops: how we work

Since 2026-12-18 both laptops share Claude's history and memory and `docs\private` through Google Drive, so either
laptop picks up where the other stopped. Code, docs and the roadmap still travel through git.

- **How:** the folders stay where they are on each laptop. A Windows task, "Complice laptop sync", runs
  `scripts\laptop-sync.ps1` every 5 minutes and copies whichever side is newer, file by file, to and from
  `G:\My Drive\Complice` (`claude-history` and `docs-private`; the drive letter may differ). It deletes nothing, and it
  works with VS Code open. If Google Drive is not running, it waits for the next run. The folder is private: never
  share it.
- **Switching laptops:**
  1. On the laptop you leave: ask Claude to finish (it merges, pushes, syncs and says when you can close), then close
     VS Code. Leave the laptop on until the Google Drive icon near the clock says everything is up to date.
  2. On the other laptop: check that Google Drive is up to date, wait 5 minutes, then open VS Code on
     `C:\git\Complice`. Claude starts every session with `git pull`.
- **Use one laptop at a time.** If the same file changes on both, the newer one wins; Google Drive keeps the older
  version for 30 days.
- **Setting up a laptop:** install Google Drive for desktop and sign in with the same Google account, then type
  **laptop** in Claude Code. `scripts\setup-laptop.ps1` installs the task and does the first sync.
- **Checking it:** `last-sync-<laptop>.txt` in the Drive folder says when each laptop last synced; the log is
  `%USERPROFILE%\Complice-backups\laptop-sync.log`. To sync now: `powershell -ExecutionPolicy Bypass -File scripts\laptop-sync.ps1`.
- **Agents, the release check and the local databases** run on one laptop at a time; each laptop has its own SQL
  Server databases (`db-publish.ps1` rebuilds them from git).
- **Before stopping:** Claude commits and pushes; nothing is kept only in a worktree.

`scripts\make-transfer.ps1` stays for a laptop without Google Drive (it packs the same folders into a zip).

## Where things are

| Folder | Contents |
|---|---|
| `.claude/skills/` | BMAD skills (agents and workflows) |
| `_bmad/` | BMAD configuration (`config.toml`) and helper scripts |
| `_bmad-output/` | Documents produced with BMAD (briefs, PRD, architecture…) |
| `creative/` | Creative record (voice, audience) for the Creative module |
| `docs/` | Project documentation, including this guide |

---

**Résumé en français :** installez Git, VS Code (avec Claude Code), uv, Node.js, le SDK .NET, SQL Server Developer, SSMS et SqlPackage ; clonez le dépôt dans `c:\git\Complice` ; définissez l'identité git du projet (étape 3) ; ouvrez le projet et tapez `bmad setup` ; lancez une fois `scripts\install-desktop-shortcut.ps1` pour créer le dossier **Complice** sur le bureau, puis double-cliquez **Build and run** pour compiler, mettre à jour la base de données et ouvrir l'application dans votre navigateur. Ensuite : `git pull` avant de travailler, commit et push en fin de séance.
