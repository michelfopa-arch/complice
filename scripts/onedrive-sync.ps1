<#
.SYNOPSIS
    Keeps this project's Claude Code history and memory, and docs\private, in OneDrive so both laptops share them.

.DESCRIPTION
    Run once on each laptop, with VS Code CLOSED (Claude Code writes to the history while a session is open).
    Moves two folders into OneDrive\Sync\Complice and leaves a link (directory junction) at the old place, so Claude
    Code and the repository find them where they always were:
        %USERPROFILE%\.claude\projects\c--git-Complice  ->  OneDrive\Sync\Complice\claude-history
        C:\git\Complice\docs\private                    ->  OneDrive\Sync\Complice\docs-private
    If the other laptop already switched, its copy in OneDrive is kept and this laptop's files only fill the gaps
    (a newer file in OneDrive is never overwritten). The local folders are kept as a backup under
    %USERPROFILE%\Complice-backups\<date>. Safe to run again: a folder already linked is skipped.
    The folders are marked "Always keep on this device" so OneDrive never leaves them online-only.

    Rule after the switch: close VS Code on one laptop and wait for OneDrive's green check before opening it on the
    other (docs/SETUP.md, "Two laptops").
#>
param(
    [string]$Repo = 'C:\git\Complice',
    [string]$Root = (Join-Path $HOME 'OneDrive\Sync\Complice'),
    [string]$History = (Join-Path $HOME '.claude\projects\c--git-Complice'),
    [string]$BackupRoot = (Join-Path $HOME 'Complice-backups'),
    [switch]$FirstLaptop,        # this laptop creates the OneDrive folder (the other one has not switched yet)
    [switch]$WaitForVSCode,      # run hidden: wait until VS Code is closed (and, unless -FirstLaptop, until OneDrive
                                 # has brought the other laptop's folder), then switch; see Start-OneDriveSwitch below
    [switch]$Schedule,           # register a Windows task that tries every 5 minutes until the switch is done
    [switch]$FromTask,           # set by that task: quiet when VS Code is open, and the task removes itself when done
    [switch]$SkipProcessCheck    # tests only
)
$ErrorActionPreference = 'Stop'
$taskName = 'Complice OneDrive switch'

if ($Schedule) {
    # A process started from a Claude Code session may end with VS Code; a scheduled task does not.
    $arguments = "-NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -File `"$PSCommandPath`" -FromTask" + $(if ($FirstLaptop) { ' -FirstLaptop' } else { '' })
    $action = New-ScheduledTaskAction -Execute 'powershell.exe' -Argument $arguments
    $trigger = New-ScheduledTaskTrigger -Once -At (Get-Date).AddMinutes(1) -RepetitionInterval (New-TimeSpan -Minutes 5) -RepetitionDuration (New-TimeSpan -Days 14)
    $settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -StartWhenAvailable
    Register-ScheduledTask -TaskName $taskName -Action $action -Trigger $trigger -Settings $settings -Force | Out-Null
    Write-Host "Scheduled '$taskName': the switch happens within 5 minutes after VS Code is closed." -ForegroundColor Green
    exit 0
}
if ($FromTask) {
    New-Item -ItemType Directory -Force -Path $BackupRoot | Out-Null
    $busyNow = -not $SkipProcessCheck -and [bool](Get-Process -Name 'Code', 'claude' -ErrorAction SilentlyContinue)
    if ($busyNow -or (-not $FirstLaptop -and -not (Test-Path (Join-Path $Root 'claude-history')))) { exit 0 }   # try again in 5 minutes
    Start-Transcript -Path (Join-Path $BackupRoot 'onedrive-sync.log') -Append | Out-Null
}

function Test-Busy { -not $SkipProcessCheck -and [bool](Get-Process -Name 'Code', 'claude' -ErrorAction SilentlyContinue) }

if ($WaitForVSCode) {
    # Started by Claude (scripts\onedrive-sync.ps1 is launched hidden from a session): the owner only closes VS Code.
    New-Item -ItemType Directory -Force -Path $BackupRoot | Out-Null
    Start-Transcript -Path (Join-Path $BackupRoot 'onedrive-sync.log') -Append | Out-Null
    $deadline = (Get-Date).AddDays(7)
    while ((Test-Busy) -or (-not $FirstLaptop -and -not (Test-Path (Join-Path $Root 'claude-history')))) {
        if ((Get-Date) -gt $deadline) { Write-Host 'Gave up after 7 days.'; Stop-Transcript | Out-Null; exit 1 }
        Start-Sleep -Seconds 20
    }
    Start-Sleep -Seconds 10   # let VS Code finish writing
}
elseif (Test-Busy) {
    Write-Host "Close VS Code (and any Claude Code window) first, then run this again." -ForegroundColor Yellow
    exit 1
}

$pairs = @(
    @{ Local = $History; Cloud = (Join-Path $Root 'claude-history') },
    @{ Local = (Join-Path $Repo 'docs\private'); Cloud = (Join-Path $Root 'docs-private') }
)

if (-not (Test-Path (Join-Path $Root 'claude-history')) -and -not $FirstLaptop) {
    Write-Host "OneDrive has no Complice history yet ($Root). Wait for OneDrive's green check after the other laptop" -ForegroundColor Yellow
    Write-Host "switched, or run with -FirstLaptop on the first laptop to switch."
    exit 1
}
New-Item -ItemType Directory -Force -Path $Root | Out-Null

$backup = Join-Path $BackupRoot ((Get-Date -Format 'yyyy-MM-dd-HHmm'))
foreach ($pair in $pairs) {
    $local = $pair.Local; $cloud = $pair.Cloud
    $item = Get-Item $local -Force -ErrorAction SilentlyContinue
    if ($item -and $item.LinkType -eq 'Junction') {
        Write-Host "Already linked: $local -> $($item.Target)" -ForegroundColor Green
        continue
    }
    New-Item -ItemType Directory -Force -Path $cloud | Out-Null
    if ($item) {
        # Fill the gaps only: /XO never replaces a newer file already in OneDrive.
        robocopy $local $cloud /E /XO /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
        if ($LASTEXITCODE -ge 8) { throw "Copy failed for $local (robocopy $LASTEXITCODE): nothing was moved." }
        New-Item -ItemType Directory -Force -Path $backup | Out-Null
        Move-Item $local (Join-Path $backup (Split-Path $local -Leaf))
    }
    else {
        New-Item -ItemType Directory -Force -Path (Split-Path $local -Parent) | Out-Null
    }
    New-Item -ItemType Junction -Path $local -Target $cloud | Out-Null
    Write-Host "Linked: $local -> $cloud" -ForegroundColor Green
}

# "Always keep on this device" (OneDrive Files On-Demand): pinned, never online-only.
attrib +P -U $Root /S /D 2>$null | Out-Null

$readme = Join-Path $Root 'START-HERE.txt'
if (-not (Test-Path $readme)) {
    Set-Content -Path $readme -Encoding utf8 -Value @'
Complice: shared between the two laptops by OneDrive. Private: never share this folder.

claude-history  Claude Code's conversations and memory for C:\git\Complice
docs-private    the repository's docs\private (Director's reports, security findings, owner notes)

Switching laptops:
 1. On the laptop you leave: let Claude finish and push, then close VS Code.
 2. Wait until OneDrive shows the green check (synced).
 3. On the other laptop: open VS Code on C:\git\Complice. Claude starts with git pull.
Never have VS Code open on both laptops at the same time.

A new laptop: Claude runs scripts\setup-laptop.ps1, which starts scripts\onedrive-sync.ps1 -WaitForVSCode; the
switch happens by itself the next time VS Code is closed.
Details: docs\SETUP.md, section "Two laptops".
'@
}
if (Test-Path $backup) { Write-Host "Backup of the old local folders: $backup" }
Write-Host "`nDone. Open VS Code again; this laptop now uses OneDrive\Sync\Complice." -ForegroundColor Green
if ($FromTask) { Unregister-ScheduledTask -TaskName $taskName -Confirm:$false -ErrorAction SilentlyContinue }
if ($WaitForVSCode -or $FromTask) { Stop-Transcript | Out-Null }
