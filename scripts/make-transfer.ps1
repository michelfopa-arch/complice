<#
.SYNOPSIS
  Packs what git does not carry, for a new laptop: this project's Claude Code history and memory, and docs\private.

.DESCRIPTION
  Writes complice-transfer.zip to the Desktop (or -Out). On the new laptop, scripts\setup-laptop.ps1 -Transfer <zip>
  puts everything back, so Claude Code continues the same conversations with the same memory.
  Make it right before the move: the history grows during the day.
  Not included: secrets (dotnet user-secrets, Stripe keys, Gmail app password) and sign-ins (GitHub, Azure, Claude):
  they are set again by a person on the new laptop. Keep the zip private: it holds the full conversation history.
#>
param([string]$Out = (Join-Path ([Environment]::GetFolderPath("Desktop")) "complice-transfer.zip"))
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $env:USERPROFILE ".claude\projects\c--git-Complice"
if (-not (Test-Path $project)) { throw "No Claude Code history found at $project." }

$stage = Join-Path $env:TEMP "complice-transfer-stage"
Remove-Item $stage -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force (Join-Path $stage "claude-project"), (Join-Path $stage "private") | Out-Null
# The conversations (*.jsonl and their folders) and the memory; robocopy copies files that are open for writing.
robocopy $project (Join-Path $stage "claude-project") /E /R:1 /W:1 /NFL /NDL /NJH /NJS | Out-Null
$private = Join-Path $root "docs\private"
if (Test-Path $private) { robocopy $private (Join-Path $stage "private") /E /R:1 /W:1 /NFL /NDL /NJH /NJS | Out-Null }

Remove-Item $Out -Force -ErrorAction SilentlyContinue
Compress-Archive -Path (Join-Path $stage "*") -DestinationPath $Out -CompressionLevel Optimal
Remove-Item $stage -Recurse -Force
"{0} ({1:N0} MB)" -f $Out, ((Get-Item $Out).Length / 1MB)
