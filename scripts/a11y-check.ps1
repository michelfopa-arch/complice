<#
.SYNOPSIS
    Checks every page for accessibility (WCAG 2.2 AA), phone and tablet widths, and printing (roadmap #20).

.DESCRIPTION
    Builds the web app into a temporary folder (so a running dev app does not get in the way), creates a test
    business in the local database (employees, an adopted policy, a poster, a training record, a signing link),
    starts the app on https://localhost:5199 and runs tools/browser/scan.mjs, which crawls the public pages and the
    signed-in pages in English and French. Then it stops the app and deletes the test business.

    Needs Node.js. The first run installs Playwright and axe-core in tools/browser/node_modules (not in git) and uses
    the installed Chrome. Takes about 10 minutes. Exits with 1 when a page has a problem; the full findings are in
    tools/browser/report.json. Part of scripts/release-check.ps1.

.EXAMPLE
    .\scripts\a11y-check.ps1
#>
param(
    [string]$Server = '.\SQLEXPRESS',
    [string]$Database = 'Complice',
    [int]$Port = 5199,
    [switch]$SkipBuild
)

$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [Text.Encoding]::UTF8
. "$PSScriptRoot/lib/TestApp.ps1"
$root = Resolve-Path (Join-Path $PSScriptRoot '..')
$base = "https://localhost:$Port"
$suffix = [guid]::NewGuid().ToString('N').Substring(0, 8)
$email = "a11y-check-$suffix@example.com"
$token = "a11ytoken$suffix"
$business = 'A11y check'   # every test business starts with this, so a crashed run is cleaned up next time

Install-BrowserTools
if (-not $SkipBuild) { Build-TestApp $root }
Remove-TestData $Server $Database $business 'a11y-check-'

Write-Host 'Creating the test business...' -ForegroundColor Cyan
$tenantId = Invoke-TestSql $Server $Database @"
DECLARE @u INT; INSERT auth.AppUser (Email) VALUES ('$email'); SET @u = SCOPE_IDENTITY();
DECLARE @r TABLE (UserId INT, PublicId UNIQUEIDENTIFIER, Email NVARCHAR(256), DisplayName NVARCHAR(200), TenantId INT, PreferredCulture CHAR(2), Role VARCHAR(20), ClientName NVARCHAR(200), HasPractice BIT, SessionVersion INT);
INSERT @r EXEC tenant.Tenant_Create @UserId = @u, @JurisdictionCode = 'ON', @LegalName = N'A11y check — Café Accès', @PreferredCulture = 'en',
  @AnswersJson = N'[{"q":"all_in_province","o":"yes"},{"q":"headcount","o":"n25_49"},{"q":"sector","o":"food"},{"q":"unionized","o":"no"},{"q":"ai_hiring","o":"yes"},{"q":"vehicles_equipment","o":"no"},{"q":"subcontractors","o":"no"}]';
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
-- Roadmap #87, slice G: an expired per-person link, whose page offers "Ask for a new link".
INSERT auth.SigningToken (TokenHash, TenantId, EmployeeId, AdoptedPolicyId, ExpiresUtc, CreatedByUserId, Channel, SentTo)
VALUES (HASHBYTES('SHA2_256', CAST('${token}exp' AS VARCHAR(100))), @t, @emp, NULL, DATEADD(DAY, -1, SYSUTCDATETIME()), @u, 'email', 'a11y-check-emp-$suffix@example.com');
-- Roadmap #24: the owner is also an accountant with one client, so the Clients page and the client bar are scanned.
EXEC sp_set_session_context N'TenantId', NULL;
INSERT auth.Practice (OwnerUserId, Name) VALUES (@u, N'A11y check — Cabinet Comptable');
DELETE @r;
INSERT @r EXEC tenant.Tenant_Create @UserId = @u, @JurisdictionCode = 'ON', @LegalName = N'A11y check — Client Boulangerie', @PreferredCulture = 'fr', @AsClient = 1,
  @AnswersJson = N'[{"q":"all_in_province","o":"yes"},{"q":"headcount","o":"n6_9"},{"q":"sector","o":"retail"},{"q":"unionized","o":"no"},{"q":"ai_hiring","o":"no"},{"q":"vehicles_equipment","o":"no"},{"q":"subcontractors","o":"no"}]';
UPDATE auth.AppUser SET CurrentClientTenantId = NULL WHERE UserId = @u;
SELECT @t;
"@
if ($tenantId -notmatch '^\d+$') { throw "Could not create the test business: $tenantId" }

$app = $null
$exit = 1
try {
    $app = Start-TestApp $Port @($email)   # the owner also sees the admin page
    Write-Host "Checking pages on $base (about 10 minutes)..." -ForegroundColor Cyan
    Push-Location $BrowserTools
    try {
        node scan.mjs $base $email $token $MailFolder (Join-Path $BrowserTools 'report.json') | Out-Host
        $exit = $LASTEXITCODE
    }
    finally { Pop-Location }
}
finally {
    Stop-TestApp $app
    Remove-TestData $Server $Database $business 'a11y-check-'
}

if ($exit -eq 0) { Write-Host 'Every page passed.' -ForegroundColor Green }
else { Write-Host 'Some pages have problems: see above and tools/browser/report.json.' -ForegroundColor Red }
exit $exit
