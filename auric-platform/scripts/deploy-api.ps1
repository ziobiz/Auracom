# Deploy @auric/api to Cafe24 VPS + nginx api.auricism.com
param(
  [string]$HostName = "1.234.79.83",
  [string]$User = "root"
)

$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent $PSScriptRoot
$Key = Join-Path (Split-Path -Parent $Root) ".deploy\auric_deploy_ed25519"
$Api = Join-Path $Root "apps\api"

if (-not (Test-Path $Key)) { Write-Error "SSH key not found: $Key" }
if (-not (Test-Path (Join-Path $Api "dist\index.js"))) {
  Write-Error "Build missing. Run: npm run build:api"
}

Write-Host "==> Prepare remote upload dir"
ssh -i $Key -o StrictHostKeyChecking=accept-new "${User}@${HostName}" "rm -rf /tmp/auric-api-upload && mkdir -p /tmp/auric-api-upload/dist /tmp/auric-api-upload/sql"

Write-Host "==> Upload package.json, dist, sql"
scp -i $Key "$Api\package.json" "${User}@${HostName}:/tmp/auric-api-upload/package.json"
scp -i $Key -r "$Api\dist\*" "${User}@${HostName}:/tmp/auric-api-upload/dist/"
scp -i $Key -r "$Api\sql\*" "${User}@${HostName}:/tmp/auric-api-upload/sql/"

Write-Host "==> Install, migrate, pm2, nginx, ssl"
ssh -i $Key "${User}@${HostName}" "bash -s" @'
set -euo pipefail
mkdir -p /opt/auric/apps/api
rsync -a --delete /tmp/auric-api-upload/ /opt/auric/apps/api/
rm -rf /tmp/auric-api-upload
cd /opt/auric/apps/api
npm install --omit=dev --no-fund --no-audit

if [ ! -f /etc/auric/api.env ]; then
  umask 077
  SECRET=$(openssl rand -hex 32)
  printf 'JWT_SECRET=%s\nPORT=4000\nHOST=127.0.0.1\nSEED_ADMIN_PASSWORD=admin\n' "$SECRET" > /etc/auric/api.env
  chmod 600 /etc/auric/api.env
  echo "Created /etc/auric/api.env"
fi

set -a
. /etc/auric/db.env
. /etc/auric/api.env
set +a
node dist/migrate.js

cat > /opt/auric/apps/api/start.sh <<'EOF'
#!/usr/bin/env bash
set -a
. /etc/auric/db.env
. /etc/auric/api.env
set +a
exec node /opt/auric/apps/api/dist/index.js
EOF
chmod +x /opt/auric/apps/api/start.sh

pm2 delete auric-api >/dev/null 2>&1 || true
pm2 start /opt/auric/apps/api/start.sh --name auric-api --interpreter bash
pm2 save

if ! grep -q 'server_name api.auricism.com' /etc/nginx/sites-enabled/auricism.com; then
  cat >> /etc/nginx/sites-enabled/auricism.com <<'NGX'

server {
    listen 80;
    listen [::]:80;
    server_name api.auricism.com;
    location / {
        proxy_pass http://127.0.0.1:4000;
        proxy_http_version 1.1;
        proxy_set_header Host $host;
        proxy_set_header X-Real-IP $remote_addr;
        proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
        proxy_set_header X-Forwarded-Proto $scheme;
    }
}
NGX
fi
nginx -t && systemctl reload nginx

if [ ! -d /etc/letsencrypt/live/api.auricism.com ]; then
  certbot --nginx -d api.auricism.com --non-interactive --agree-tos --register-unsafely-without-email --redirect
fi

sleep 1
echo LOCAL: $(curl -sS http://127.0.0.1:4000/healthz)
echo PUBLIC: $(curl -sS https://api.auricism.com/healthz || curl -sS http://api.auricism.com/healthz)
echo LOGIN: $(curl -sS -X POST https://api.auricism.com/v1/auth/login -H 'Content-Type: application/json' -d '{"loginId":"admin","password":"admin"}' | head -c 200)
echo
echo API deploy done
'@

Write-Host "Done."
