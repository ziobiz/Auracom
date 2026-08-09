# Auricism Platform (Auric products)

| Name | Meaning |
|------|---------|
| **Auric** | Product / solution (desktop, AI, billing units) |
| **Auricism** | Web service brand (`www` / `ops` / `api`) |

Static Next.js apps + API for **auricism.com**.

## Apps

| App | Port (dev) | Deploy target |
|-----|------------|---------------|
| `apps/www` | 3000 | `/var/www/auric/www` |
| `apps/ops` | 3001 | `/var/www/auric/ops` |
| `apps/api` | 4000 | PM2 `auric-api` · `api.auricism.com` |

www/ops use `output: 'export'` → `out/`.

## Local

```powershell
cd auric-platform
npm install
npm run dev:www
npm run dev:ops
npm run dev:api
```

Ops demo login: `admin` / `admin`

## Deploy

```powershell
npm run build
.\scripts\deploy.ps1          # www + ops static
.\scripts\deploy-api.ps1      # API (PM2 + api.auricism.com)
```

API: `https://api.auricism.com` · Ops demo login: `admin` / `admin`

## Locales

ko, en, ja, zh, th, vi, hi, id
