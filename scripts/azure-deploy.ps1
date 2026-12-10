<#
.SYNOPSIS
  Tests, then publishes the database and the web app to Azure (after scripts/azure-provision.ps1).

.DESCRIPTION
  1. Runs the tests against this laptop's database (skip with -SkipTests).
  2. Publishes the database project to Azure SQL with your Microsoft Entra sign-in, without test data (SeedTestData=0).
     Your current public IP address is allowed through the SQL firewall for the publish.
  3. Gives the web app's managed identity access to the database (role AppExecutor: run procedures only).
  4. Publishes the web app (Release), deploys it as a zip and waits for /health to answer Healthy.

.EXAMPLE
  ./scripts/azure-deploy.ps1
  ./scripts/azure-deploy.ps1 -SkipTests
#>
param(
    [string]$Prefix = "complice-on",
    [switch]$SkipTests
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot "azure/AzureNames.ps1")

function Invoke-Az {
    $output = az @args --only-show-errors 2>&1
    if ($LASTEXITCODE -ne 0) { throw "az $($args -join ' ') failed:`n$output" }
    return ($output | Out-String).Trim()
}
function Write-Step([string]$text) { Write-Host "`n== $text" -ForegroundColor Cyan }

$n = Get-CompliceAzureNames -Prefix $Prefix
$rg = $n.ResourceGroup
$sqlHost = "$($n.SqlServer).database.windows.net"

if (-not $SkipTests) {
    Write-Step "Tests"
    dotnet test (Join-Path $root "tests/Complice.Tests") --nologo -v quiet
    if ($LASTEXITCODE -ne 0) { throw "Tests failed: nothing was deployed." }
}

Write-Step "Database: $sqlHost / $($n.Database)"
$ip = (Invoke-RestMethod "https://api.ipify.org").Trim()
Invoke-Az sql server firewall-rule create --server $n.SqlServer --resource-group $rg --name "deploy-$env:COMPUTERNAME" --start-ip-address $ip --end-ip-address $ip | Out-Null

dotnet build (Join-Path $root "src/Complice.Database/Complice.Database.sqlproj") -c Release --nologo -v quiet
if ($LASTEXITCODE -ne 0) { throw "Database project build failed." }
$dacpac = Join-Path $root "src/Complice.Database/bin/Release/Complice.Database.dacpac"
$token = Invoke-Az account get-access-token --resource https://database.windows.net/ --query accessToken -o tsv

sqlpackage /Action:Publish /SourceFile:"$dacpac" /TargetServerName:$sqlHost /TargetDatabaseName:$($n.Database) `
    /AccessToken:$token /Variables:SeedTestData=0 /p:BlockOnPossibleDataLoss=True
if ($LASTEXITCODE -ne 0) { throw "Database publish failed." }

Write-Step "Database access for the web app"
# The managed identity becomes a database user from its application id, so no directory lookup is needed.
$principalId = Invoke-Az webapp identity show --name $n.WebApp --resource-group $rg --query principalId -o tsv
$appId = Invoke-Az ad sp show --id $principalId --query appId -o tsv
$sid = "0x" + ((([Guid]$appId).ToByteArray() | ForEach-Object { $_.ToString("X2") }) -join "")
$grant = @"
IF DATABASE_PRINCIPAL_ID(N'$($n.WebApp)') IS NULL
    CREATE USER [$($n.WebApp)] WITH SID = $sid, TYPE = E;
IF IS_ROLEMEMBER(N'AppExecutor', N'$($n.WebApp)') = 0
    ALTER ROLE [AppExecutor] ADD MEMBER [$($n.WebApp)];
"@
$connection = New-Object System.Data.SqlClient.SqlConnection("Server=tcp:$sqlHost,1433;Database=$($n.Database);Encrypt=True;Connection Timeout=60")
$connection.AccessToken = $token
$connection.Open()
try {
    $command = $connection.CreateCommand()
    $command.CommandText = $grant
    [void]$command.ExecuteNonQuery()
} finally {
    $connection.Dispose()
}

Write-Step "Web app: $($n.WebApp)"
$out = Join-Path ([IO.Path]::GetTempPath()) "complice-publish"
$zip = "$out.zip"
Remove-Item $out, $zip -Recurse -Force -ErrorAction SilentlyContinue
dotnet publish (Join-Path $root "src/Complice.Web") -c Release -o $out --nologo -v quiet
if ($LASTEXITCODE -ne 0) { throw "Web app publish failed." }
# ZipFile writes "/" in entry names; Compress-Archive in Windows PowerShell 5.1 writes "\\", which breaks on Linux.
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::CreateFromDirectory($out, $zip)
Invoke-Az webapp deploy --name $n.WebApp --resource-group $rg --src-path $zip --type zip --clean true --restart true | Out-Null

$url = "https://$($n.WebApp).azurewebsites.net"
Write-Host "Waiting for $url/health ..." -ForegroundColor DarkGray
for ($i = 0; $i -lt 60; $i++) {
    try { if ((Invoke-WebRequest "$url/health" -UseBasicParsing -TimeoutSec 20).Content -eq "Healthy") { break } } catch { }
    Start-Sleep -Seconds 5
}
if ($i -ge 60) { throw "The site did not answer Healthy. Look at its log: az webapp log tail --name $($n.WebApp) --resource-group $rg" }

Write-Host "`nDeployed: $url" -ForegroundColor Green
