# SSH to AURIC VPS with local deploy key (never commit .deploy/)
param(
    [Parameter(ValueFromRemainingArguments = $true)]
    [string[]]$RemoteCommand
)
$Root = Split-Path (Split-Path $PSScriptRoot -Parent) -ErrorAction SilentlyContinue
if (-not $Root) { $Root = Resolve-Path (Join-Path $PSScriptRoot "..") }
# script lives in AuraComNext/scripts
$RepoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$Key = Join-Path $RepoRoot ".deploy\auric_deploy_ed25519"
if (-not (Test-Path $Key)) {
    Write-Error "Missing deploy key: $Key"
    exit 1
}
$sshArgs = @(
    "-i", $Key,
    "-o", "IdentitiesOnly=yes",
    "-o", "StrictHostKeyChecking=accept-new",
    "root@1.234.79.83"
)
if ($RemoteCommand -and $RemoteCommand.Count -gt 0) {
    $sshArgs += $RemoteCommand
}
& ssh @sshArgs
