<#
.SYNOPSIS
    Checks every page for accessibility (WCAG 2.2 AA), phone and tablet widths, and printing (roadmap #20).

.DESCRIPTION
    Builds the web app into a temporary folder (so a running dev app does not get in the way), creates a test
    business in the local database (employees, an adopted policy, a poster, a training record, a signing link),
    starts the app on https://localhost:5199 and runs tools/a11y/scan.mjs, which crawls the public pages and the
    signed-in pages in English and French. Then it stops the app and deletes the test business.

    Needs Node.js. The first run installs Playwright and axe-core in tools/a11y/node_modules (not in git) and uses
    the installed Chrome. Takes about 10 minutes. Exits with 1 when a page has a problem; the full findings are in
    tools/a11y/report.json.

.EXAMPLE
    .\scripts\a11y-check.ps1
#>
param(
    [string]$Server = '.\SQLEXPRESS',
    [string]$Database = 'Complice',
    [int]$Port = 5199
)

$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [Text.Encoding]::UTF8
$root = Resolve-Path (Join-Path $PSScriptRoot '..')
$toolDir = Join-Path $root 'tools/a11y'
$build = Join-Path $env:TEMP 'complice-a11y-build'
$base = "https://localhost:$Port"
$mail = Join-Path $env:LOCALAPPDATA 'Complice\mail'
$suffix = [guid]::NewGuid().ToString('N').Substring(0, 8)
$email = "a11y-check-$suffix@example.com"
$token = "a11ytoken$suffix"

function Invoke-Sql([string]$query) {
    $file = Join-Path $env:TEMP "complice-a11y-$suffix.sql"
    [IO.File]::WriteAllText($file, "SET NOCOUNT ON;`r`n$query", (New-Object Text.UTF8Encoding($true)))
    try { (sqlcmd -S $Server -d $Database -E -I -h -1 -W -b -i $file | Out-String).Trim() }
    finally { Remove-Item $file -ErrorAction SilentlyContinue }
}

if (-not (Test-Path (Join-Path $toolDir 'node_modules'))) {
    Write-Host 'Installing Playwright and axe-core in tools/a11y...' -ForegroundColor Cyan
    Push-Location $toolDir
    try { npm install --no-audit --no-fund | Out-Host } finally { Pop-Location }
}

Write-Host 'Building the web app...' -ForegroundColor Cyan
dotnet build (Join-Path $root 'src/Complice.Web') -o $build -v q -nologo | Select-String ' error ' | Out-Host
if ($LASTEXITCODE -ne 0) { throw 'The build failed.' }

Write-Host 'Creating the test business...' -ForegroundColor Cyan
$tenantId = Invoke-Sql @"
DECLARE @u INT; INSERT auth.AppUser (Email) VALUES ('$email'); SET @u = SCOPE_IDENTITY();
DECLARE @r TABLE (UserId INT, PublicId UNIQUEIDENTIFIER, Email NVARCHAR(256), DisplayName NVARCHAR(200), TenantId INT, PreferredCulture CHAR(2), Role VARCHAR(20));
INSERT @r EXEC tenant.Tenant_Create @UserId = @u, @JurisdictionCode = 'ON', @LegalName = N'Café Accès Test', @PreferredCulture = 'en',
  @AnswersJson = N'[{"q":"all_in_province","o":"yes"},{"q":"headcount","o":"n25_49"},{"q":"sector","o":"food"},{"q":"unionized","o":"no"},{"q":"ai_hiring","o":"yes"},{"q":"vehicles_equipment","o":"no"}]';
DECLARE @t INT = (SELECT TenantId FROM auth.AppUser WHERE UserId = @u);
EXEC sp_set_session_context N'TenantId', @t;
DECLARE @e TABLE (EmployeeId INT);
INSERT @e EXEC tenant.Employee_Save @TenantId = @t, @FullName = N'Dana Pelletier', @Email = 'a11y-check-emp-$suffix@example.com', @JobTitle = N'Cuisinière', @StartedOn = '2025-03-01';
DECLARE @emp INT = (SELECT EmployeeId FROM @e);
INSERT @e EXEC tenant.Employee_Save @TenantId = @t, @FullName = N'Sam Nguyen', @JobTitle = N'Server', @StartedOn = '2026-11-20';
DECLARE @today DATE = rules.fn_Today();
DECLARE @v INT = (SELECT cv.TemplateVersionId FROM rules.fn_CurrentTemplateVersion(@today) cv JOIN rules.Template t ON t.TemplateId = cv.TemplateId
                  WHERE t.TemplateCode = 'harassment_policy' AND t.JurisdictionCode = 'ON');
DECLARE @vals NVARCHAR(MAX) = (SELECT '{' + STRING_AGG('"' + FieldCode + '":"Test value"', ',') + '}' FROM rules.TemplateField WHERE TemplateVersionId = @v);
DECLARE @a TABLE (Id INT);
INSERT @a EXEC tenant.Policy_Adopt @TenantId = @t, @ActorUserId = @u, @TemplateVersionId = @v, @ValuesJson = @vals, @AdoptedOn = @today;
DECLARE @x TABLE (Id INT);
INSERT @x EXEC tenant.PosterRecord_Add @TenantId = @t, @ActorUserId = @u, @PosterCode = 'form_82', @IsPosted = 1, @PostedOn = @today, @Location = N'Kitchen';
INSERT @x EXEC tenant.TrainingRecord_Add @TenantId = @t, @ActorUserId = @u, @EmployeeId = @emp, @TrainingCode = 'awareness_worker', @CompletedOn = @today;
INSERT auth.SigningToken (TokenHash, TenantId, EmployeeId, AdoptedPolicyId, ExpiresUtc, CreatedByUserId)
VALUES (HASHBYTES('SHA2_256', CAST('$token' AS VARCHAR(100))), @t, @emp, (SELECT Id FROM @a), DATEADD(DAY, 7, SYSUTCDATETIME()), @u);
SELECT @t;
"@
if ($tenantId -notmatch '^\d+$') { throw "Could not create the test business: $tenantId" }

$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:ASPNETCORE_URLS = $base
$env:Operator__Emails__0 = $email   # the owner also sees the admin page
$app = Start-Process (Join-Path $build 'Complice.Web.exe') -WorkingDirectory $build -PassThru -WindowStyle Hidden
$exit = 1
try {
    for ($i = 0; $i -lt 60; $i++) { if (curl.exe -sk "$base/health") { break }; Start-Sleep -Milliseconds 500 }
    Write-Host "Checking pages on $base (about 10 minutes)..." -ForegroundColor Cyan
    Push-Location $toolDir
    try {
        node scan.mjs $base $email $token $mail (Join-Path $toolDir 'report.json') | Out-Host
        $exit = $LASTEXITCODE
    }
    finally { Pop-Location }
}
finally {
    Stop-Process -Id $app.Id -Force -ErrorAction SilentlyContinue
    Invoke-Sql @"
INSERT ops.TenantClosure (TenantId, TenantPublicId, PurgeAfterUtc) VALUES ($tenantId, NEWID(), DATEADD(DAY, -1, SYSUTCDATETIME()));
EXEC sp_set_session_context N'TenantId', $tenantId;
EXEC tenant.Tenant_Purge @TenantId = $tenantId;
DELETE FROM ops.TenantClosure WHERE TenantId = $tenantId;
DELETE FROM ops.EmailOutbox WHERE ToAddress LIKE 'a11y-check-%';
DELETE FROM auth.LoginCode WHERE Email LIKE 'a11y-check-%';
DELETE FROM auth.AppUser WHERE Email LIKE 'a11y-check-%';
"@ | Out-Null
}

if ($exit -eq 0) { Write-Host 'Every page passed.' -ForegroundColor Green }
else { Write-Host 'Some pages have problems: see above and tools/a11y/report.json.' -ForegroundColor Red }
exit $exit
