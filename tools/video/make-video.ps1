<#
.SYNOPSIS
  Makes the marketing videos (roadmap #53) from their scripts: narration, slides, app recordings, subtitles, MP4,
  thumbnail. Optionally uploads them to the private Azure Storage container "media".

.DESCRIPTION
  For each script docs/marketing/videos/<video-id>.<lang>.md:
  - reads the Speech key from Azure with az (in memory only, never shown or saved; scripts/azure-speech.ps1 creates
    the resource);
  - starts a test copy of the app (built to a temp folder) on its own port and database, with its own mail and file
    folders, so the owner's dev app (port 7180) and database Complice are never touched; the recipes create a demo
    business ("Café Beaubien", made-up people, example.com addresses) and film it on the Québec site;
  - runs make.mjs; the files go to %USERPROFILE%\Videos\Complice\<video-id>\<lang>\ (a work area, never Git).
  With -Upload, sends the MP4, the subtitles and the thumbnail to media/videos/<video-id>/<lang>/ (signed in with az).

  Needs Node.js, ffmpeg (winget install --id Gyan.FFmpeg -e --scope user), az signed in, and the database created
  once: ./scripts/db-publish.ps1 -Database Complice_Dev7

.EXAMPLE
  ./tools/video/make-video.ps1 -Video 01-quebec-employer-obligations -Language fr
  ./tools/video/make-video.ps1 -Video 01-quebec-employer-obligations,02-harassment-policy-5-minutes -Language fr,en -Upload
  ./tools/video/make-video.ps1 -Video 01-quebec-employer-obligations -Language en -Scenes 12,13 -SkipBuild
#>
param(
    [Parameter(Mandatory)] [string[]]$Video,
    [string[]]$Language = @("fr", "en"),
    [string]$Database = "Complice_Dev7",
    [string]$Server = ".\SQLEXPRESS",
    [int]$Port = 5277,
    [int[]]$Scenes,
    [switch]$SkipBuild,
    [switch]$Upload,
    [string]$Prefix = "complice-on"
)

$ErrorActionPreference = "Stop"
[Console]::OutputEncoding = [Text.Encoding]::UTF8
$env:Path = [Environment]::GetEnvironmentVariable("Path", "Machine") + ";" + [Environment]::GetEnvironmentVariable("Path", "User")
if ($Database -eq "Complice") { throw "The videos are filmed on a database of their own, never on Complice." }
if ($Port -eq 7180) { throw "Port 7180 is the owner's dev app: pick another port." }

$root = Resolve-Path (Join-Path $PSScriptRoot "../..")
$tool = $PSScriptRoot
. (Join-Path $root "scripts/azure/AzureNames.ps1")
foreach ($cmd in "node", "ffmpeg", "az") { if (-not (Get-Command $cmd -ErrorAction SilentlyContinue)) { throw "$cmd is missing (see tools/video/README.md)." } }
if (-not (Test-Path (Join-Path $tool "node_modules"))) { Push-Location $tool; try { npm install --no-audit --no-fund | Out-Host } finally { Pop-Location } }

$names = Get-CompliceAzureNames -Prefix $Prefix
$outRoot = Join-Path $env:USERPROFILE "Videos\Complice"
$work = Join-Path $env:LOCALAPPDATA "Complice\video-$Database"
$mail = Join-Path $work "mail"
$files = Join-Path $work "files"
New-Item -ItemType Directory -Force $mail, $files | Out-Null
# Remove-TestData (shared with the browser checks): deletes the previous demo business and its owner's account.
. (Join-Path $root "scripts/lib/TestApp.ps1")
$script:FileRoot = $files
function Remove-DemoBusiness { Remove-TestData $Server $Database 'Café Beaubien' 'julie.tremblay@example.com' }

# The Speech key, in this process's memory only (passed to node through its environment).
$env:COMPLICE_SPEECH_KEY = az cognitiveservices account keys list --name $names.Speech --resource-group $names.ResourceGroup --query key1 -o tsv --only-show-errors
if ($LASTEXITCODE -ne 0 -or -not $env:COMPLICE_SPEECH_KEY) { throw "Could not read the Speech key: run ./scripts/azure-speech.ps1 and az login." }
$env:COMPLICE_SPEECH_REGION = $names.Location

$build = Join-Path ([IO.Path]::GetTempPath()) "complice-$($Database.ToLower())-build"
if ($Database -eq "Complice_Dev7") { $build = Join-Path ([IO.Path]::GetTempPath()) "complice-dev7-build" }
if (-not $SkipBuild) {
    Write-Host "Building the web app to $build..." -ForegroundColor Cyan
    dotnet build (Join-Path $root "src/Complice.Web") -o $build -v q -nologo | Select-String " error " | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "The build failed." }
}

$app = $null
$saved = @{}
$settings = @{
    ASPNETCORE_ENVIRONMENT               = "Development"
    ASPNETCORE_URLS                      = "https://localhost:$Port"
    ConnectionStrings__Complice          = "Server=$Server;Database=$Database;Trusted_Connection=True;TrustServerCertificate=True"
    Jurisdictions__BaseUrls__ON          = "https://localhost:$Port"
    Jurisdictions__BaseUrls__QC          = "https://quebec.dev.localhost:$Port"
    Email__FileFolder                    = $mail
    Storage__LocalRoot                   = $files
    RateLimits__RequestsPerMinute        = "10000"
    RateLimits__SignInPerMinute          = "1000"
    RateLimits__ToolsPerMinute           = "1000"
    Authentication__Google__ClientId     = " "
    Authentication__Microsoft__ClientId  = " "
}
try {
    foreach ($k in $settings.Keys) { $saved[$k] = [Environment]::GetEnvironmentVariable($k); Set-Item "env:$k" $settings[$k] }
    $app = Start-Process -FilePath (Join-Path $build "Complice.Web.exe") -WorkingDirectory $build -WindowStyle Hidden -PassThru
    $ready = $false
    for ($i = 0; $i -lt 120 -and -not $ready; $i++) {
        if (curl.exe -sk "https://localhost:$Port/health") { $ready = $true } else { Start-Sleep -Milliseconds 500 }
        if ($app.HasExited) { throw "The app stopped while starting (exit code $($app.ExitCode))." }
    }
    if (-not $ready) { throw "The app did not answer on port $Port." }
    Write-Host "Test app on https://quebec.dev.localhost:$Port (database $Database)." -ForegroundColor DarkGray

    foreach ($id in $Video) {
        foreach ($lang in $Language) {
            $script = Join-Path $root "docs/marketing/videos/$id.$lang.md"
            $out = Join-Path $outRoot "$id\$lang"
            $nodeArgs = @("make.mjs", $script, "--out", $out, "--base", "https://quebec.dev.localhost:$Port", "--mail", $mail)
            if ($Scenes) { $nodeArgs += @("--scenes", ($Scenes -join ",")) }
            Remove-DemoBusiness
            Push-Location $tool
            try { $ErrorActionPreference = "Continue"; node @nodeArgs 2>&1 | ForEach-Object { "$_" } | Out-Host; $ErrorActionPreference = "Stop"; if ($LASTEXITCODE -ne 0) { throw "make.mjs failed for $id.$lang." } }
            finally { Pop-Location }
        }
    }
}
finally {
    if ($app) { Stop-Process -Id $app.Id -Force -ErrorAction SilentlyContinue }
    foreach ($k in $settings.Keys) { if ($null -eq $saved[$k]) { Remove-Item "env:$k" -ErrorAction SilentlyContinue } else { Set-Item "env:$k" $saved[$k] } }
    Remove-Item env:COMPLICE_SPEECH_KEY -ErrorAction SilentlyContinue
}

if ($Upload) {
    foreach ($id in $Video) {
        foreach ($lang in $Language) {
            $out = Join-Path $outRoot "$id\$lang"
            foreach ($file in "$id.$lang.mp4", "$id.$lang.srt", "thumbnail.png") {
                $path = Join-Path $out $file
                $blob = "videos/$id/$lang/$file"
                az storage blob upload --auth-mode login --account-name $names.Storage --container-name media --name $blob --file $path --overwrite --only-show-errors -o none
                if ($LASTEXITCODE -ne 0) { throw "Upload of $blob refused (the Storage Blob Data Contributor role on media is set by azure-provision.ps1)." }
                Write-Host "Uploaded media/$blob" -ForegroundColor Green
            }
        }
    }
}
