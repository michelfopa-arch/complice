<#
.SYNOPSIS
  Builds Complice, updates the local database when needed, starts the app and opens the default browser.

.DESCRIPTION
  One-click development run, no Visual Studio needed. Started by the desktop shortcut
  "Complice - Build and run" (see scripts/install-desktop-shortcut.ps1).
  This window shows the app's log, including sign-in codes. Close it (or press Ctrl+C) to stop the app.

.EXAMPLE
  ./scripts/start-dev.ps1               # normal run
  ./scripts/start-dev.ps1 -PublishDb    # force a database publish
#>
param(
    [switch]$PublishDb
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$url = "https://localhost:7180"
$Host.UI.RawUI.WindowTitle = "Complice (dev) - close this window to stop the app"
Set-Location $root

function Write-Step([string]$text) { Write-Host "`n== $text" -ForegroundColor Cyan }

# 1. Stop a copy that is still running (it would lock the build output and the port). Only the copy built in this
#    repository: the release check runs its own copy from the temp folder, and stopping it fails the check.
$devBuild = Join-Path $root 'src\Complice.Web\bin'
Get-Process Complice.Web -ErrorAction SilentlyContinue |
    Where-Object { $_.Path -and $_.Path.StartsWith($devBuild, [StringComparison]::OrdinalIgnoreCase) } |
    Stop-Process -Force

# 2. Build everything.
Write-Step "Building the solution"
dotnet build (Join-Path $root "Complice.slnx") --nologo -v quiet
if ($LASTEXITCODE -ne 0) { throw "Build failed. See the errors above." }

# 3. Publish the database only when its files changed since the last publish on this laptop (or when asked).
$dbFolder = Join-Path $root "src/Complice.Database"
$stateFile = Join-Path $env:LOCALAPPDATA "Complice\db-published.hash"
$fileHashes = Get-ChildItem $dbFolder -Recurse -File -Include *.sql, *.sqlproj |
    Where-Object FullName -notmatch '\\(bin|obj)\\' | Sort-Object FullName |
    Get-FileHash -Algorithm SHA256 | ForEach-Object Hash
$sha = [Security.Cryptography.SHA256]::Create()
$hash = [BitConverter]::ToString($sha.ComputeHash([Text.Encoding]::UTF8.GetBytes(($fileHashes -join ""))))
$dbExists = (sqlcmd -S ".\SQLEXPRESS" -E -C -h -1 -W -Q "SET NOCOUNT ON; SELECT COUNT(*) FROM sys.databases WHERE name = 'Complice'" 2>$null |
    Select-Object -First 1) -eq "1"

if ($PublishDb -or -not $dbExists -or -not (Test-Path $stateFile) -or (Get-Content $stateFile -Raw).Trim() -ne $hash) {
    Write-Step "Database changed: publishing to .\SQLEXPRESS"
    & (Join-Path $PSScriptRoot "db-publish.ps1")
    New-Item -ItemType Directory -Force (Split-Path $stateFile) | Out-Null
    Set-Content -Path $stateFile -Value $hash -Encoding ascii
} else {
    Write-Step "Database is up to date"
}

# 4. Open the default browser as soon as the app answers.
Start-Job -ArgumentList $url -ScriptBlock {
    param($url)
    for ($i = 0; $i -lt 120; $i++) {
        try { if ((curl.exe -sk "$url/health") -eq "Healthy") { break } } catch { }
        Start-Sleep -Milliseconds 500
    }
    Start-Process $url
} | Out-Null

# 5. Stripe test events to this laptop, once scripts/stripe-setup.ps1 saved a key in user secrets.
$stripeLine = dotnet user-secrets list --project (Join-Path $root "src/Complice.Web") 2>$null | Where-Object { $_ -like "Stripe:SecretKey = *" } | Select-Object -First 1
$listener = $null
if ($stripeLine -and (Get-Command stripe -ErrorAction SilentlyContinue)) {
    $stripeKey = $stripeLine.Substring("Stripe:SecretKey = ".Length)
    $listener = Start-Process stripe -PassThru -WindowStyle Hidden -ArgumentList @(
        "listen", "--forward-to", "$url/stripe/webhook", "--skip-verify", "--api-key", $stripeKey,
        "--events", "customer.subscription.created,customer.subscription.updated,customer.subscription.deleted,customer.subscription.paused,customer.subscription.resumed,checkout.session.completed,checkout.session.async_payment_succeeded,charge.refunded")
    Write-Step "Stripe test events are forwarded to $url/stripe/webhook"
}

# 6. Run the app in this window. Its log (including sign-in codes) appears below.
Write-Step "Starting Complice on $url (your browser opens when it is ready)"
Write-Host "Sign-in codes appear in this log and in $env:LOCALAPPDATA\Complice\mail" -ForegroundColor DarkGray
Write-Host "Close this window or press Ctrl+C to stop the app.`n" -ForegroundColor DarkGray
try {
    dotnet run --project (Join-Path $root "src/Complice.Web") --no-build --launch-profile https
} finally {
    if ($listener) { Stop-Process -Id $listener.Id -Force -ErrorAction SilentlyContinue }
}
