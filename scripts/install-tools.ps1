<#
.SYNOPSIS
  Installs the command-line tools the Stripe and Azure scripts use. Safe to run again.

.DESCRIPTION
  - Azure CLI (az) and its Communication Services and Application Insights extensions
  - Stripe CLI (stripe)
  - SqlPackage (publishes the database to Azure SQL)
  Close and reopen PowerShell afterwards so the new tools are on the PATH.

.EXAMPLE
  ./scripts/install-tools.ps1
#>
$ErrorActionPreference = "Stop"

function Install-WingetPackage([string]$id, [string]$command) {
    if (Get-Command $command -ErrorAction SilentlyContinue) {
        Write-Host "$command is already installed." -ForegroundColor DarkGray
        return
    }
    Write-Host "Installing $id..." -ForegroundColor Cyan
    winget install --id $id --exact --silent --accept-package-agreements --accept-source-agreements
    if ($LASTEXITCODE -ne 0) { throw "winget could not install $id." }
}

Install-WingetPackage "Microsoft.AzureCLI" "az"
Install-WingetPackage "Stripe.StripeCli" "stripe"

if (-not (Get-Command sqlpackage -ErrorAction SilentlyContinue)) {
    Write-Host "Installing SqlPackage..." -ForegroundColor Cyan
    dotnet tool install -g microsoft.sqlpackage --version 170.4.83
}

# az may not be on this window's PATH yet right after installing it.
$az = (Get-Command az -ErrorAction SilentlyContinue).Source
if (-not $az) { $az = "C:\Program Files\Microsoft SDKs\Azure\CLI2\wbin\az.cmd" }
if (Test-Path $az) {
    & $az extension add --name communication --upgrade --only-show-errors
    & $az extension add --name application-insights --upgrade --only-show-errors
}

Write-Host "`nDone. Close and reopen PowerShell, then sign in once:" -ForegroundColor Green
Write-Host "  az login       (Azure)"
Write-Host "  stripe login   (Stripe, optional: the scripts use your secret key)"
