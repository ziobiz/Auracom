#!/usr/bin/env bash
set -euo pipefail
mkdir -p /opt/auric/apps/api
rsync -a /tmp/auric-api-upload/ /opt/auric/apps/api/ --exclude node_modules --exclude start.sh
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
echo LOGIN: $(curl -sS -X POST https://api.auricism.com/v1/auth/login -H 'Content-Type: application/json' -d '{"loginId":"admin","password":"admin"}' | head -c 220)
echo
echo API deploy done
