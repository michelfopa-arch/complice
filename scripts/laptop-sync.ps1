<#
.SYNOPSIS
    Keeps this project's Claude Code history and memory, and docs\private, the same on both laptops through Google Drive.

.DESCRIPTION
    The folders stay where they are on each laptop. Every run copies, file by file, whichever side is newer:
        %USERPROFILE%\.claude\projects\c--git-Complice  <->  <Google Drive>\My Drive\Complice\claude-history
        C:\git\Complice\docs\private                    <->  <Google Drive>\My Drive\Complice\docs-private
    Nothing is ever deleted on either side (a file deleted on one laptop comes back from the other). Nothing happens
    when Google Drive is not running: the next run catches up, and Claude Code never depends on it.

    -Install registers the Windows task "Complice laptop sync": at sign-in, then every 5 minutes, without a window.
    -Uninstall removes it. Without a switch: one sync now.

    State: %USERPROFILE%\Complice-backups\laptop-sync.log, and one file per laptop in the Drive folder with the time of
    its last sync. The Drive folder is private: never share it. One laptop at a time: if the same conversation or memory
    file is changed on both between two syncs, the newer one wins (Google Drive keeps the older version for 30 days).
    See docs/SETUP.md, "Two laptops".
#>
param(
    [string]$Repo = 'C:\git\Complice',
    [string]$Cloud = '',         # the shared folder; empty: "Complice" in this laptop's Google Drive, on any letter
    [string]$History = (Join-Path $HOME '.claude\projects\c--git-Complice'),
    [string]$LogFolder = (Join-Path $HOME 'Complice-backups'),
    [switch]$Install,
    [switch]$Uninstall
)
$ErrorActionPreference = 'Stop'
$taskName = 'Complice laptop sync'

if ($Uninstall) {
    Unregister-ScheduledTask -TaskName $taskName -Confirm:$false -ErrorAction SilentlyContinue
    Write-Host "Removed the task '$taskName'."
    exit 0
}

function Find-GoogleDrive {
    foreach ($disk in Get-CimInstance Win32_LogicalDisk | Where-Object VolumeName -eq 'Google Drive') {
        foreach ($name in 'My Drive', 'Mon disque', 'Mon Drive') {
            $path = "$($disk.DeviceID)\$name"
            if (Test-Path $path) { return $path }
        }
    }
}

New-Item -ItemType Directory -Force -Path $LogFolder | Out-Null
$log = Join-Path $LogFolder 'laptop-sync.log'
function Write-Log([string]$text) {
    $line = "$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss') $text"
    $kept = @(Get-Content $log -Tail 300 -ErrorAction SilentlyContinue)
    try { Set-Content -Path $log -Value ($kept + $line) -Encoding utf8 -ErrorAction Stop } catch { }   # another run may be writing it: the line still shows below
    Write-Host $line
}

if ($Install) {
    # conhost --headless: no window flashes every 5 minutes.
    $action = New-ScheduledTaskAction -Execute 'conhost.exe' -Argument "--headless powershell.exe -NoProfile -ExecutionPolicy Bypass -File `"$PSCommandPath`""
    $repeat = New-ScheduledTaskTrigger -Once -At (Get-Date).AddMinutes(1) -RepetitionInterval (New-TimeSpan -Minutes 5)
    $signIn = New-ScheduledTaskTrigger -AtLogOn -User "$env:USERDOMAIN\$env:USERNAME"
    $settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -StartWhenAvailable `
        -MultipleInstances IgnoreNew -ExecutionTimeLimit (New-TimeSpan -Minutes 30)
    $triggers = @($repeat)
    try { Register-ScheduledTask -TaskName $taskName -Action $action -Trigger @($repeat, $signIn) -Settings $settings -Force | Out-Null }
    catch { Register-ScheduledTask -TaskName $taskName -Action $action -Trigger $triggers -Settings $settings -Force | Out-Null }   # a sign-in trigger can need administrator rights
    Write-Host "Installed the task '$taskName': a sync every 5 minutes." -ForegroundColor Green
}

if (-not $Cloud) {
    $drive = Find-GoogleDrive
    if (-not $drive) { Write-Log 'Google Drive is not available: nothing synced (install or start Google Drive for desktop and sign in).'; exit 0 }
    $Cloud = Join-Path $drive 'Complice'
}

# Newer wins, both ways. /XO skips older files; /FFT compares times within 2 seconds (the Google Drive disk is FAT32),
# so a file just copied is not copied back; nothing is deleted (no /MIR, no /PURGE).
# Conversations (*.jsonl) are never opened by robocopy: Claude Code writes the open one every few seconds, and
# robocopy reading it, or any exclusive open, makes Claude Code fail to save ("another program had its file open").
# They are copied by Copy-Conversations instead, which reads with full sharing (the writer is never blocked), and only
# once a file has been quiet for $QuietMinutes minutes, so the open conversation (over 150 MB) is not re-uploaded
# every 5 minutes; it goes up on the first run after VS Code closes. Nothing here opens a file to test it.
$QuietMinutes = 3
function Get-Active([string]$folder) {
    if (-not (Test-Path $folder)) { return @() }
    $since = (Get-Date).AddMinutes(-$QuietMinutes)
    Get-ChildItem $folder -Recurse -File -Filter *.jsonl -ErrorAction SilentlyContinue | Where-Object LastWriteTime -gt $since | ForEach-Object Name
}

function Copy-Conversations([string]$from, [string]$to) {
    if (-not (Test-Path $from)) { return 0 }
    $quiet = (Get-Date).AddMinutes(-$QuietMinutes); $copied = 0
    foreach ($file in Get-ChildItem $from -Recurse -File -Filter *.jsonl -ErrorAction SilentlyContinue) {
        if ($file.LastWriteTime -gt $quiet) { continue }
        $target = Join-Path $to $file.FullName.Substring($from.Length).TrimStart("\")
        $existing = Get-Item -LiteralPath $target -ErrorAction SilentlyContinue
        if ($existing -and $existing.LastWriteTime -ge $file.LastWriteTime.AddSeconds(-2)) { continue }
        try {
            New-Item -ItemType Directory -Force -Path (Split-Path $target) | Out-Null
            $in = [IO.File]::Open($file.FullName, "Open", "Read", "ReadWrite, Delete")
            try { $out = [IO.File]::Create($target); try { $in.CopyTo($out) } finally { $out.Close() } } finally { $in.Close() }
            (Get-Item -LiteralPath $target).LastWriteTime = $file.LastWriteTime
            $copied++
        } catch { Write-Log "Could not copy $($file.Name) ($($_.Exception.Message)); tried again next time." }
    }
    return $copied
}

function Copy-Newer([string]$from, [string]$to, [string[]]$skip) {
    if (-not (Test-Path $from)) { return 0 }
    New-Item -ItemType Directory -Force -Path $to | Out-Null
    $exclude = @("desktop.ini") + @($skip)
    $out = robocopy $from $to /E /XO /FFT /XJ /R:1 /W:2 /NDL /NJH /NJS /NP /XF @exclude
    if ($LASTEXITCODE -ge 8) { Write-Log "Some files could not be copied from $from (robocopy $LASTEXITCODE); tried again next time." }
    return @($out | Where-Object { $_ -match "\S" }).Count
}

$historyShared = Join-Path $Cloud "claude-history"
$privateShared = Join-Path $Cloud "docs-private"
$privateLocal = Join-Path $Repo "docs\private"
$active = @(Get-Active $History | Select-Object -Unique)
$received = 0; $sent = 0
# Received: the other laptop's newer conversations too, but never over one being written here.
$received += Copy-Newer $historyShared $History $active
$sent += Copy-Newer $History $historyShared @("*.jsonl")
$sent += Copy-Conversations $History $historyShared
$received += Copy-Newer $privateShared $privateLocal @()
$sent += Copy-Newer $privateLocal $privateShared @()
if ($active.Count) { Write-Log "Waiting for $($active.Count) conversation file(s) in use to be quiet for $QuietMinutes minutes." }
Set-Content -Path (Join-Path $Cloud "last-sync-$env:COMPUTERNAME.txt") -Encoding utf8 -Value "$env:COMPUTERNAME synced at $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss zzz')"

$readme = Join-Path $Cloud 'START-HERE.txt'
if (-not (Test-Path $readme)) {
    Set-Content -Path $readme -Encoding utf8 -Value @'
Complice: what the two laptops share, copied by the Windows task "Complice laptop sync" every 5 minutes.
Private: never share this folder.

claude-history   Claude Code's conversations and memory for C:\git\Complice
docs-private     the repository's docs\private (Director's reports, security findings, owner notes)
last-sync-*.txt  when each laptop last synced

Switching laptops:
 1. On the laptop you leave: let Claude finish and push, close VS Code, and leave it on until the Google Drive icon
    near the clock says everything is up to date (about 5 to 10 minutes).
 2. On the other laptop: check that Google Drive is up to date, wait 5 minutes, then open VS Code.
Use one laptop at a time.

A new laptop: install Google Drive for desktop and sign in, then type "laptop" in Claude Code.
Details: docs\SETUP.md, section "Two laptops".
'@
}
Write-Log "Synced with $Cloud : $received received, $sent sent."
exit 0
