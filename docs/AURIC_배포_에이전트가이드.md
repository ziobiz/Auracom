# AURIC 서버 배포 (에이전트 직접 배포)

운영자가 수동 배포하지 않고, Cursor 에이전트가 SSH로 배포합니다.

## 서버

| 항목 | 값 |
|------|-----|
| Host | `1.234.79.83` |
| Domain | `auricism.com` |
| www | `/var/www/auric/www` · `auricism.com` / `www.auricism.com` |
| ops | `/var/www/auric/ops` · `ops.auricism.com` |
| Deploy tools | `/opt/auric/bin/auric-deploy-static`, `auric-health` |
| DB env | `/etc/auric/db.env` (서버 로컬만) |

## 로컬 자격 증명 (Git 제외)

경로: `AuraComNext/.deploy/` (`.gitignore` 처리)

- `auric_deploy_ed25519` — 개인키
- `auric_deploy_ed25519.pub` — 공개키 (서버 `authorized_keys`에 등록됨)

## 에이전트 배포 절차

1. 빌드 산출물(정적 또는 Node 앱)을 준비
2. `scp`/`rsync`로 서버 임시 경로에 업로드 (키 사용)
3. 원격 실행:
   - 정적: `auric-deploy-static www /path/to/dist`
   - 정적: `auric-deploy-static ops /path/to/dist`
4. `auric-health` 및 HTTP 확인

SSH 예시:

```bash
ssh -i .deploy/auric_deploy_ed25519 root@1.234.79.83
```

## DNS 권장

| 이름 | 타입 | 값 |
|------|------|-----|
| `@` / `auricism.com` | A | `1.234.79.83` |
| `www` | A 또는 CNAME | 서버 또는 `@` |
| `ops` | A | `1.234.79.83` |

SSL은 DNS 준비 후 `certbot`으로 발급합니다.

## 요청 방법

채팅에 **「www/ops 배포해줘」** 라고 요청하면, 에이전트가 위 키·스크립트로 배포합니다.
