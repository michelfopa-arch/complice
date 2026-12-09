# Setting up a new computer for Complice

This guide covers Windows. Each step lists the command to run in PowerShell.

## 1. Install the tools

| Tool | Why | Install |
|---|---|---|
| Git | Version control | `winget install Git.Git` |
| VS Code | Editor | `winget install Microsoft.VisualStudioCode` |
| Claude Code | AI assistant, used with BMAD | Install the **Claude Code** extension in VS Code and sign in |
| uv | Runs the BMAD helper scripts (it downloads its own Python) | `powershell -ExecutionPolicy ByPass -c "irm https://astral.sh/uv/install.ps1 \| iex"` |
| Node.js (LTS) | Needed only to update BMAD (`npx skills update`) | `winget install OpenJS.NodeJS.LTS` |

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

## 5. Daily routine between the two computers

- **Before starting:** `git pull`
- **When stopping:** commit and push (or ask Claude: "commit and push")

Claude Code's conversation history and memory stay on each computer: they are not in the repository. Anything to keep (decisions, analyses, plans) belongs in the project files, such as `_bmad-output/` for BMAD documents, so it travels with `git pull`.

## Where things are

| Folder | Contents |
|---|---|
| `.claude/skills/` | BMAD skills (agents and workflows) |
| `_bmad/` | BMAD configuration (`config.toml`) and helper scripts |
| `_bmad-output/` | Documents produced with BMAD (briefs, PRD, architecture…) |
| `creative/` | Creative record (voice, audience) for the Creative module |
| `docs/` | Project documentation, including this guide |

---

**Résumé en français :** installez Git, VS Code (avec Claude Code), uv et Node.js ; clonez le dépôt dans `c:\git\Complice` ; définissez l'identité git du projet (étape 3) ; ouvrez le projet et tapez `bmad setup`. Ensuite : `git pull` avant de travailler, commit et push en fin de séance.
