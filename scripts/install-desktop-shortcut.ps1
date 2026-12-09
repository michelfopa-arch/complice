<#
.SYNOPSIS
  Creates a "Complice" folder on the desktop with a "Build and run" shortcut. Run once per laptop.

.DESCRIPTION
  The shortcut runs scripts/start-dev.ps1 from this repository: build, update the local database
  when needed, start the app and open the default browser. Also makes sure the local HTTPS
  certificate is trusted, so the browser shows no security warning.
#>
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$startScript = Join-Path $PSScriptRoot "start-dev.ps1"

# HTTPS certificate for https://localhost:7180 (Windows may ask you to confirm once).
dotnet dev-certs https --check --trust | Out-Null
if ($LASTEXITCODE -ne 0) {
    Write-Host "Trusting the local HTTPS development certificate (confirm the Windows prompt)..." -ForegroundColor Cyan
    dotnet dev-certs https --trust
}

$folder = Join-Path ([Environment]::GetFolderPath("Desktop")) "Complice"
New-Item -ItemType Directory -Force $folder | Out-Null

$shell = New-Object -ComObject WScript.Shell
$shortcut = $shell.CreateShortcut((Join-Path $folder "Build and run.lnk"))
$shortcut.TargetPath = Join-Path $env:SystemRoot "System32\WindowsPowerShell\v1.0\powershell.exe"
$shortcut.Arguments = "-NoExit -NoProfile -ExecutionPolicy Bypass -File `"$startScript`""
$shortcut.WorkingDirectory = $root
$shortcut.IconLocation = Join-Path $env:SystemRoot "System32\shell32.dll,137"
$shortcut.Description = "Build Complice, update the local database, start the app and open the browser"
$shortcut.Save()

Write-Host "Created: $folder\Build and run.lnk" -ForegroundColor Green
