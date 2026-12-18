<#
.SYNOPSIS
  Sets up a Windows laptop for Complice in one run. Safe to run again: each step skips what is already done.

.DESCRIPTION
  1. Installs the tools with winget: Git, VS Code, .NET 10 SDK, Node.js LTS, uv, sqlcmd, GitHub CLI, Azure CLI.
  2. Makes sure a SQL Server instance named SQLEXPRESS exists (every script and the committed connection string use
     .\SQLEXPRESS). If the laptop has SQL Server under another name, SQL Server Express is installed next to it.
  3. Clones the repository into C:\git\Complice (or pulls when it is there) and sets the project's git identity.
  4. Installs SqlPackage, trusts the local HTTPS certificate, publishes the local database with test data.
  5. Builds the app to a temp folder (never stops a running app), creates the desktop shortcut "Build and run".
  6. With -Transfer <zip> (made by scripts\make-transfer.ps1 on the other laptop): puts the Claude Code history and
     memory of this project, and docs\private, in place, so the conversation continues where it stopped.
  Then it prints what only a person can do (sign-ins).

  First run on a new laptop, in PowerShell (no repository needed yet):
    irm https://raw.githubusercontent.com/michelfopa-arch/complice/main/scripts/setup-laptop.ps1 -OutFile $env:TEMP\setup-laptop.ps1
    powershell -ExecutionPolicy Bypass -File $env:TEMP\setup-laptop.ps1 -Transfer "$HOME\Downloads\complice-transfer.zip"
  Later runs, or with the transfer file:
    powershell -ExecutionPolicy Bypass -File C:\git\Complice\scripts\setup-laptop.ps1 -Transfer "$HOME\Downloads\complice-transfer.zip"

  Secrets (Stripe test keys, Gmail app password) are not copied: set them again with dotnet user-secrets if needed.
#>
param(
    [string]$Transfer = "",
    [string]$Root = "C:\git\Complice"
)
$ErrorActionPreference = "Stop"

function Write-Step([string]$text) { Write-Host "`n== $text" -ForegroundColor Cyan }
function Update-SessionPath {
    $env:Path = [Environment]::GetEnvironmentVariable("Path", "Machine") + ";" + [Environment]::GetEnvironmentVariable("Path", "User") +
        ";$env:USERPROFILE\.dotnet\tools;$env:USERPROFILE\.local\bin"
}
function Install-Tool([string]$id, [string]$command) {
    if ($command -and (Get-Command $command -ErrorAction SilentlyContinue)) { Write-Host "${command}: already installed" -ForegroundColor DarkGray; return }
    Write-Host "Installing $id..."
    winget install --id $id --exact --silent --accept-package-agreements --accept-source-agreements | Out-Host
    if ($LASTEXITCODE -ne 0 -and $LASTEXITCODE -ne -1978335189) { Write-Warning "winget could not install $id (exit $LASTEXITCODE). Install it by hand, then run this script again." }
    Update-SessionPath
}

if (-not (Get-Command winget -ErrorAction SilentlyContinue)) { throw "winget is missing: install 'App Installer' from the Microsoft Store, then run this again." }
Update-SessionPath

Write-Step "1. Tools"
Install-Tool "Git.Git" "git"
Install-Tool "Microsoft.VisualStudioCode" "code"
Install-Tool "Microsoft.DotNet.SDK.10" "dotnet"
Install-Tool "OpenJS.NodeJS.LTS" "node"
Install-Tool "astral-sh.uv" "uv"
Install-Tool "Microsoft.Sqlcmd" "sqlcmd"
Install-Tool "GitHub.cli" "gh"
Install-Tool "Microsoft.AzureCLI" "az"

Write-Step "2. SQL Server instance SQLEXPRESS"
$instances = (Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Microsoft SQL Server\Instance Names\SQL' -ErrorAction SilentlyContinue)
$names = if ($instances) { $instances.PSObject.Properties | Where-Object { $_.Name -notlike 'PS*' } | ForEach-Object Name } else { @() }
if ($names -contains 'SQLEXPRESS') {
    Write-Host "SQLEXPRESS found." -ForegroundColor DarkGray
} else {
    if ($names) { Write-Host "SQL Server found as: $($names -join ', '). Complice uses .\SQLEXPRESS on every laptop, so SQL Server Express is added next to it." }
    Install-Tool "Microsoft.SQLServer.2022.Express" ""
}
$service = Get-Service 'MSSQL$SQLEXPRESS' -ErrorAction SilentlyContinue
if (-not $service) { throw "The SQLEXPRESS instance is still missing. Install SQL Server Express (instance name SQLEXPRESS), then run this again." }
if ($service.Status -ne 'Running') { Start-Service 'MSSQL$SQLEXPRESS' }

Write-Step "3. Code"
if (Test-Path (Join-Path $Root ".git")) {
    git -C $Root pull --ff-only
} else {
    New-Item -ItemType Directory -Force (Split-Path $Root) | Out-Null
    git clone https://github.com/michelfopa-arch/complice.git $Root
    if ($LASTEXITCODE -ne 0) { throw "git clone failed." }
}
git -C $Root config user.name "michelfopa-arch"
git -C $Root config user.email "237788392+michelfopa-arch@users.noreply.github.com"

Write-Step "4. SqlPackage, HTTPS certificate, database"
if (-not (Get-Command sqlpackage -ErrorAction SilentlyContinue)) {
    dotnet tool install -g microsoft.sqlpackage | Out-Host
    Update-SessionPath
}
dotnet dev-certs https --trust | Out-Host
& (Join-Path $Root "scripts\db-publish.ps1")

Write-Step "5. Build check and desktop shortcut"
dotnet build (Join-Path $Root "src\Complice.Web") -o (Join-Path $env:TEMP "complice-setup-build") --nologo -v quiet
if ($LASTEXITCODE -ne 0) { throw "The app did not build." }
& powershell -ExecutionPolicy Bypass -File (Join-Path $Root "scripts\install-desktop-shortcut.ps1")

if ($Transfer) {
    Write-Step "6. Claude Code history, memory and private documents from the other laptop"
    if (-not (Test-Path $Transfer)) { throw "Transfer file not found: $Transfer" }
    $unzip = Join-Path $env:TEMP "complice-transfer"
    Remove-Item $unzip -Recurse -Force -ErrorAction SilentlyContinue
    Expand-Archive $Transfer $unzip
    # Claude Code keeps a project's conversations and memory under a folder named after its path: C:\git\Complice gives
    # c--git-Complice on every laptop, so the history opens as it was.
    $project = Join-Path $env:USERPROFILE ".claude\projects\c--git-Complice"
    New-Item -ItemType Directory -Force $project | Out-Null
    Copy-Item (Join-Path $unzip "claude-project\*") $project -Recurse -Force
    New-Item -ItemType Directory -Force (Join-Path $Root "docs\private") | Out-Null
    Copy-Item (Join-Path $unzip "private\*") (Join-Path $Root "docs\private") -Recurse -Force
    Remove-Item $unzip -Recurse -Force
    Write-Host "History, memory and docs\private are in place: in VS Code, Claude Code's past conversations list shows them." -ForegroundColor Green
}

Write-Step "7. History, memory and docs\private shared through OneDrive"
# Both laptops read and write OneDrive\Sync\Complice (scripts\onedrive-sync.ps1). The folders can only move while VS Code
# is closed, so a hidden helper waits for that (and for OneDrive to bring the folder from the other laptop) and switches.
$history = Join-Path $env:USERPROFILE ".claude\projects\c--git-Complice"
if ((Get-Item $history -Force -ErrorAction SilentlyContinue).LinkType -eq 'Junction') {
    Write-Host "Already shared through OneDrive." -ForegroundColor Green
}
else {
    Start-Process powershell -WindowStyle Hidden -ArgumentList @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File',
        (Join-Path $Root "scripts\onedrive-sync.ps1"), '-WaitForVSCode')
    Write-Host "The switch to OneDrive happens by itself the next time VS Code is closed (log: ~\Complice-backups\onedrive-sync.log)." -ForegroundColor Green
}

Write-Host "`nDone. What only you can do (each once on this laptop):" -ForegroundColor Green
Write-Host "  - VS Code: install the Claude Code extension and sign in; open C:\git\Complice; type: laptop"
Write-Host "  - GitHub: gh auth login   (needed to push and read CI)"
Write-Host "  - Azure:  az login        (only for the Azure scripts)"
Write-Host "  - Desktop: double-click Complice > Build and run to start the app on https://localhost:7180"
