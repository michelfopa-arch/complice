<#
    Shared by the browser checks (a11y-check.ps1, e2e-check.ps1, release-check.ps1): builds the web app into a
    temporary folder (so a running dev app does not get in the way), starts and stops it on a spare port, runs SQL
    against the local database and deletes what a check created. Dot-source it: . "$PSScriptRoot/lib/TestApp.ps1"

    On a laptop nothing needs setting: Windows sign-in to .\SQLEXPRESS, mail and files under %LOCALAPPDATA%.
    Elsewhere (the GitHub Actions run on Linux, .github/workflows/ci.yml) these environment variables apply:
      COMPLICE_SQL_USER, COMPLICE_SQL_PASSWORD   a SQL login instead of Windows sign-in (sqlcmd, db-publish.ps1);
      Email__FileFolder, Storage__LocalRoot      where the app writes its emails and files (the app reads them too);
      COMPLICE_TEST_APP_LOGS                     a folder for the app's console output (Linux has no hidden window).
      COMPLICE_TEST_BUILD                        the build folder, when several worktrees run checks at once.
#>

$script:OnWindows = [Environment]::OSVersion.Platform -eq 'Win32NT'
# COMPLICE_TEST_BUILD: another build folder, for a developer working in a git worktree beside others.
$script:TestBuild = if ($env:COMPLICE_TEST_BUILD) { $env:COMPLICE_TEST_BUILD } else { Join-Path ([IO.Path]::GetTempPath()) 'complice-check-build' }
$script:BrowserTools = Resolve-Path (Join-Path $PSScriptRoot '../../tools/browser')
$script:MailFolder = if ($env:Email__FileFolder) { $env:Email__FileFolder } else { Join-Path $env:LOCALAPPDATA 'Complice\mail' }
$script:FileRoot = if ($env:Storage__LocalRoot) { $env:Storage__LocalRoot } else { Join-Path $env:LOCALAPPDATA 'Complice\files' }

function Invoke-TestSql([string]$Server, [string]$Database, [string]$Query) {
    $file = Join-Path ([IO.Path]::GetTempPath()) "complice-check-$([guid]::NewGuid().ToString('N')).sql"
    [IO.File]::WriteAllText($file, "SET NOCOUNT ON;`r`n$Query", (New-Object Text.UTF8Encoding($true)))
    # Windows sign-in on a laptop; elsewhere a SQL login, its password passed in SQLCMDPASSWORD, never on the command line.
    $auth = @(if ($env:COMPLICE_SQL_USER) { '-U', $env:COMPLICE_SQL_USER, '-C' } else { '-E' })
    $savedPassword = $env:SQLCMDPASSWORD
    if ($env:COMPLICE_SQL_USER) { $env:SQLCMDPASSWORD = $env:COMPLICE_SQL_PASSWORD }
    try {
        $out = (sqlcmd -S $Server -d $Database @auth -I -h -1 -W -b -i $file | Out-String).Trim()
        if ($LASTEXITCODE -ne 0) { throw "SQL failed: $out" }
        $out
    }
    finally {
        $env:SQLCMDPASSWORD = $savedPassword
        Remove-Item $file -ErrorAction SilentlyContinue
    }
}

function Install-BrowserTools {
    if (Test-Path (Join-Path $script:BrowserTools 'node_modules')) { return }
    Write-Host 'Installing Playwright and axe-core in tools/browser...' -ForegroundColor Cyan
    Push-Location $script:BrowserTools
    try { npm install --no-audit --no-fund | Out-Host } finally { Pop-Location }
}

function Build-TestApp([string]$Root) {
    Write-Host 'Building the web app...' -ForegroundColor Cyan
    dotnet build (Join-Path $Root 'src/Complice.Web') -o $script:TestBuild -v q -nologo | Select-String ' error ' | Out-Host
    if ($LASTEXITCODE -ne 0) { throw 'The build failed.' }
}

# Starts the built app in Development (file email, local files, dev sign-in code) and waits for /health.
# $Operators get the admin page.
function Start-TestApp([int]$Port, [string[]]$Operators = @()) {
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    $env:ASPNETCORE_URLS = "https://localhost:$Port"
    $env:Jurisdictions__BaseUrls__ON = "https://localhost:$Port"   # links in reminder and newsletter emails
    $env:Jurisdictions__BaseUrls__QC = "https://quebec.dev.localhost:$Port"
    $env:RateLimits__RequestsPerMinute = '10000'   # every path and page check comes from this one address
    $env:RateLimits__SignInPerMinute = '1000'      # the paths sign in many test people from this one address
    $env:RateLimits__ToolsPerMinute = '1000'      # the paths open every free tool page in both languages
    # No "Continue with Google / Microsoft", even when this laptop's user secrets configure them: a blank client id
    # (a space, since Windows drops an empty variable) turns a provider off. The browser paths never reach a real provider.
    $env:Authentication__Google__ClientId = ' '
    $env:Authentication__Microsoft__ClientId = ' '
    for ($i = 0; $i -lt $Operators.Count; $i++) { Set-Item "env:Operator__Emails__$i" $Operators[$i] }
    $start = @{ WorkingDirectory = $script:TestBuild; PassThru = $true }
    if ($script:OnWindows) {
        $start.FilePath = Join-Path $script:TestBuild 'Complice.Web.exe'
        $start.WindowStyle = 'Hidden'
    }
    else { $start.FilePath = Join-Path $script:TestBuild 'Complice.Web' }
    if ($env:COMPLICE_TEST_APP_LOGS) {
        New-Item -ItemType Directory -Force -Path $env:COMPLICE_TEST_APP_LOGS | Out-Null
        $log = Join-Path $env:COMPLICE_TEST_APP_LOGS "app-$Port-$(Get-Date -Format 'HHmmss')"
        $start.RedirectStandardOutput = "$log.out.txt"
        $start.RedirectStandardError = "$log.err.txt"
    }
    $app = Start-Process @start
    $curl = if ($script:OnWindows) { 'curl.exe' } else { 'curl' }
    for ($i = 0; $i -lt 120; $i++) {
        if (& $curl -sk "https://localhost:$Port/health") { return $app }
        if ($app.HasExited) { throw "The app stopped while starting (exit code $($app.ExitCode))." }
        Start-Sleep -Milliseconds 500
    }
    Stop-Process -Id $app.Id -Force -ErrorAction SilentlyContinue
    throw "The app did not answer on port $Port."
}

function Stop-TestApp($App) {
    if ($App) { Stop-Process -Id $App.Id -Force -ErrorAction SilentlyContinue }
    Remove-Item env:Jurisdictions__BaseUrls__ON -ErrorAction SilentlyContinue
    Remove-Item env:Jurisdictions__BaseUrls__QC -ErrorAction SilentlyContinue
    Remove-Item env:RateLimits__RequestsPerMinute -ErrorAction SilentlyContinue
    Remove-Item env:RateLimits__SignInPerMinute -ErrorAction SilentlyContinue
    Remove-Item env:RateLimits__ToolsPerMinute -ErrorAction SilentlyContinue
    Get-ChildItem env:Operator__Emails__* -ErrorAction SilentlyContinue | ForEach-Object { Remove-Item "env:$($_.Name)" }
}

# Deletes every business whose name starts with $BusinessPrefix (rows and uploaded files, as the retention worker
# does), then every user, email, sign-in code, newsletter subscriber, contact message and pilot application whose address starts
# with $EmailPrefix, and the question suggestions that start with $BusinessPrefix.
function Remove-TestData([string]$Server, [string]$Database, [string]$BusinessPrefix, [string]$EmailPrefix) {
    $tenants = Invoke-TestSql $Server $Database @"
EXEC sp_set_session_context N'Operator', 1;
SELECT CONCAT(TenantId, ' ', PublicId) FROM tenant.Tenant WHERE LegalName LIKE N'$BusinessPrefix%';
"@
    foreach ($line in ($tenants -split "`r?`n" | Where-Object { $_ -match '^\d+ [0-9A-Fa-f-]{36}$' })) {
        $id, $publicId = $line -split ' '
        Invoke-TestSql $Server $Database @"
DELETE FROM ops.TenantClosure WHERE TenantId = $id;   -- closed by the check: purge now, not in 30 days
INSERT ops.TenantClosure (TenantId, TenantPublicId, PurgeAfterUtc) VALUES ($id, '$publicId', DATEADD(DAY, -1, SYSUTCDATETIME()));
EXEC sp_set_session_context N'TenantId', $id;
EXEC tenant.Tenant_Purge @TenantId = $id;
DELETE FROM ops.TenantClosure WHERE TenantId = $id;
"@ | Out-Null
        $folder = Join-Path (Join-Path $script:FileRoot 'tenants') $publicId.Replace('-', '').ToLowerInvariant()
        if (Test-Path $folder) { Remove-Item $folder -Recurse -Force }
    }
    Invoke-TestSql $Server $Database @"
-- Purchase acceptances of an accountant plan have no business: only the operator sees them (RLS).
EXEC sp_set_session_context N'Operator', 1;
DELETE FROM billing.PurchaseAcceptance WHERE UserId IN (SELECT UserId FROM auth.AppUser WHERE Email LIKE '$EmailPrefix%');
-- Terms of use accepted before having a business (Director decision 2026-12-16): no tenant either.
DELETE FROM auth.TermsAcceptance WHERE UserId IN (SELECT UserId FROM auth.AppUser WHERE Email LIKE '$EmailPrefix%');
DELETE FROM ops.EmailOutbox WHERE ToAddress LIKE '$EmailPrefix%';
DELETE FROM auth.LoginCode WHERE Email LIKE '$EmailPrefix%';
DELETE FROM news.Subscriber WHERE Email LIKE '$EmailPrefix%';
DELETE FROM ops.ContactMessage WHERE Email LIKE '$EmailPrefix%';
DELETE FROM ops.PilotApplication WHERE Email LIKE '$EmailPrefix%';
DELETE FROM ops.QuestionSuggestion WHERE Question LIKE N'$BusinessPrefix%';
DELETE FROM auth.EmailChange WHERE UserId IN (SELECT UserId FROM auth.AppUser WHERE Email LIKE '$EmailPrefix%');
DELETE FROM auth.Invitation WHERE Email LIKE '$EmailPrefix%';
DELETE s FROM billing.PracticeSubscription s JOIN auth.Practice p ON p.PracticeId = s.PracticeId JOIN auth.AppUser u ON u.UserId = p.OwnerUserId WHERE u.Email LIKE '$EmailPrefix%';
DELETE pc FROM auth.PracticeClient pc JOIN auth.Practice p ON p.PracticeId = pc.PracticeId JOIN auth.AppUser u ON u.UserId = p.OwnerUserId WHERE u.Email LIKE '$EmailPrefix%';
DELETE p FROM auth.Practice p JOIN auth.AppUser u ON u.UserId = p.OwnerUserId WHERE u.Email LIKE '$EmailPrefix%';
UPDATE auth.AppUser SET CurrentClientTenantId = NULL WHERE Email LIKE '$EmailPrefix%';
DELETE FROM auth.AppUser WHERE Email LIKE '$EmailPrefix%';
"@ | Out-Null
    $left = Invoke-TestSql $Server $Database "SELECT COUNT(*) FROM auth.AppUser WHERE Email LIKE '$EmailPrefix%';"
    if ($left -ne '0') { Write-Warning "$left test users could not be deleted." }
}
