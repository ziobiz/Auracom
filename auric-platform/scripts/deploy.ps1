# Deploy static www/ops to Cafe24 VPS (auricism.com)
param(
  [ValidateSet("all", "www", "ops")]
  [string]$Target = "all",
  [string]$HostName = "1.234.79.83",
  [string]$User = "root"
)

$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent $PSScriptRoot
$Key = Join-Path (Split-Path -Parent $Root) ".deploy\auric_deploy_ed25519"

if (-not (Test-Path $Key)) {
  Write-Error "SSH key not found: $Key"
}

function Deploy-App([string]$Name) {
  $Out = Join-Path $Root "apps\$Name\out"
  if (-not (Test-Path $Out)) {
    Write-Error "Build output missing: $Out (run npm run build first)"
  }
  $RemoteTmp = "/tmp/auric-deploy-$Name"
  Write-Host "==> Upload $Name -> ${User}@${HostName}:$RemoteTmp"
  ssh -i $Key -o StrictHostKeyChecking=accept-new "${User}@${HostName}" "rm -rf $RemoteTmp && mkdir -p $RemoteTmp"
  scp -i $Key -o StrictHostKeyChecking=accept-new -r "$Out\*" "${User}@${HostName}:${RemoteTmp}/"
  Write-Host "==> auric-deploy-static $Name"
  ssh -i $Key "${User}@${HostName}" "/opt/auric/bin/auric-deploy-static $Name $RemoteTmp && rm -rf $RemoteTmp"
  Write-Host "==> $Name done"
}

if ($Target -eq "all" -or $Target -eq "www") { Deploy-App "www" }
if ($Target -eq "all" -or $Target -eq "ops") { Deploy-App "ops" }

Write-Host "Deploy complete."
