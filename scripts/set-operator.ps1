<#
.SYNOPSIS
    Says who may open the admin page (/en/admin) on this laptop: the sign-in emails of the people who run Complice.

.DESCRIPTION
    Saves Operator:Emails in the web app's user secrets (never in git). Run it again to change the list; it replaces
    the previous one. On Azure the same setting goes in the app settings (Operator__Emails__0, ...).

.EXAMPLE
    .\scripts\set-operator.ps1 -Emails you@example.com
    .\scripts\set-operator.ps1            # asks for the email
#>
param(
    [string[]]$Emails
)

$ErrorActionPreference = 'Stop'
$webProject = Join-Path $PSScriptRoot '..\src\Complice.Web'

if (-not $Emails -or $Emails.Count -eq 0) {
    $answer = Read-Host 'Sign-in email(s) of the operator, separated by commas'
    $Emails = $answer -split ',' | ForEach-Object { $_.Trim() } | Where-Object { $_ }
}

$Emails = @($Emails | ForEach-Object { $_.Trim().ToLowerInvariant() } | Where-Object { $_ } | Select-Object -Unique)
if ($Emails.Count -eq 0) { throw 'No email given.' }
foreach ($email in $Emails) {
    if ($email -notmatch '^[^@\s]+@[^@\s]+\.[^@\s]+$') { throw "Not an email address: $email" }
}

# Remove the previous list, then save the new one.
$existing = dotnet user-secrets list --project $webProject 2>$null | Where-Object { $_ -like 'Operator:Emails:*' }
foreach ($line in $existing) {
    $name = ($line -split ' = ', 2)[0]
    dotnet user-secrets remove $name --project $webProject | Out-Null
}
for ($i = 0; $i -lt $Emails.Count; $i++) {
    dotnet user-secrets set "Operator:Emails:$i" $Emails[$i] --project $webProject | Out-Null
}

Write-Host "Admin page access set for $($Emails.Count) address(es). Restart the app, sign in with that email and open /en/admin."
