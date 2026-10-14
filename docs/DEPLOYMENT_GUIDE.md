# BusinessManagement ERP Platform - Production & Staging Deployment Guide

## 1. Architecture & Topology Overview

```
                      ┌─────────────────────────────────────────┐
                      │    Public Internet / Client Browsers    │
                      └────────────────────┬────────────────────┘
                                           │ HTTPS (Port 443)
                                           ▼
                      ┌─────────────────────────────────────────┐
                      │    Reverse Proxy / Ingress Controller   │
                      │       (Nginx / Cloudflare / Traefik)    │
                      └─────────────┬───────────────────────────┘
                                    │
           ┌────────────────────────┴────────────────────────┐
           │                                                 │
           ▼                                                 ▼
┌───────────────────────────────┐         ┌─────────────────────────────────┐
│     Angular SPA Frontend      │         │     ASP.NET Core 10 Web API     │
│   (Nginx unprivileged:8080)   │ ──────> │      (Kestrel non-root:8080)    │
│    Container: bm-web          │  /api   │       Container: bm-api         │
└───────────────────────────────┘         └────────────────┬────────────────┘
                                                           │
                                                           │ TDS Protocol (Port 1433)
                                                           ▼
                                          ┌─────────────────────────────────┐
                                          │   Microsoft SQL Server 2022     │
                                          │      (Container: bm-mssql)      │
                                          │  or Azure SQL / AWS RDS MSSQL   │
                                          └────────────────┬────────────────┘
                                                           │
                                                           ▼
                                          ┌─────────────────────────────────┐
                                          │    Automated Backup Volume      │
                                          │     (/backups with SHA-256)     │
                                          └─────────────────────────────────┘
```

---

## 2. Prerequisites

| Component | Minimum Version | Recommended |
|---|---|---|
| Host Operating System | Ubuntu 22.04 LTS / Debian 12 / Windows Server 2022 | Ubuntu 24.04 LTS |
| Docker Engine | 24.0+ | Latest CE |
| Docker Compose | v2.20+ | Latest |
| CPU / RAM | 2 vCPU, 4 GB RAM | 4 vCPU, 8 GB RAM |
| Disk Storage | 30 GB SSD | 100 GB NVMe |

---

## 3. Configuration & Secrets Management

Configuration follows 12-factor principles. Never commit production secrets to Git.

### Step 1: Initialize Environment Secrets
```bash
cp .env.example .env
chmod 600 .env
```

### Key Secret Parameters
- **`MSSQL_SA_PASSWORD`**: High-entropy password (min 16 chars with mixed case, digits, and symbols).
- **`JWT_SECRET_KEY`**: 256-bit cryptographically random key (min 32 chars).
- **`ASPNETCORE_ENVIRONMENT`**: Set to `Staging` or `Production`.
- **`CORS_ALLOWED_ORIGINS`**: Full domain list, e.g., `https://app.yourdomain.com`.

### Production Cloud Secrets Integration
- **Azure**: Store in **Azure Key Vault** and bind to App Service / Container Apps environment variables.
- **AWS**: Store in **AWS Secrets Manager** and pull via ECS task definition or IAM instance profile.
- **Kubernetes**: Mount as Kubernetes `Secret` resources injected via `envFrom: secretRef`.

---

## 4. Single-Command Staging Deployment with Docker Compose

### 1. Build and Launch
```bash
# Pull and build the full stack in background
docker compose up -d --build
```

### 2. Verify Container Health
```bash
docker compose ps
```
All services (`bm-mssql`, `bm-api`, `bm-web`) will report healthy.

### 3. Verify Health Endpoints
- **Web Frontend**: `curl -I http://localhost:80/nginx-health` -> `HTTP/1.1 200 OK`
- **Backend API Liveness**: `curl http://localhost:5000/health` -> `{"status":"Healthy","check":"liveness",...}`
- **Backend API Readiness**: `curl http://localhost:5000/health/ready` -> Detailed database connectivity report.

---

## 5. Automated Database Migration & Seeding

When the API container boots up in `Staging` or `Production` with `Database__AutoMigrate=true`:
1. Relational tables across all 12 modules (`Tenancy`, `Identity`, `Audit`, `MasterData`, `Inventory`, `Purchase`, `Sales`, `Payment`, `Finance`, `Tax`, `Documents`, `Notifications`) are verified.
2. Standard system permissions catalog (35 standard permissions across trading, accounting, and tenancy) is seeded automatically if empty.

---

## 6. Backup & Disaster Recovery Runbook

### Automated Nightly Backup
The script in `infrastructure/scripts/backup-database.sh` performs a full compressed backup, extracts the `.bak` archive with SHA-256 integrity checksums, and prunes backups older than 30 days.

```bash
# Add to crontab for daily execution at 02:00 AM UTC
0 2 * * * /opt/business-management/infrastructure/scripts/backup-database.sh bm-mssql BusinessManagementDb /var/backups/erp >> /var/log/erp-backup.log 2>&1
```

### Disaster Recovery Drill (Restore Verification)
To test point-in-time recovery without disrupting the production database:
```bash
# Linux
chmod +x infrastructure/scripts/restore-database.sh
./infrastructure/scripts/restore-database.sh /var/backups/erp/BusinessManagementDb_20261014_020000.bak bm-mssql BusinessManagementDb_Drill

# Windows PowerShell
.\infrastructure\scripts\restore-database.ps1 -BackupFilePath .\backups\BusinessManagementDb_20261014_020000.bak -TargetDb BusinessManagementDb_Drill
```

---

## 7. Zero-Downtime Rolling Update & Rollback

### Blue/Green Update Strategy
1. Build the new container images:
   ```bash
   docker compose build api web
   ```
2. Re-create containers with zero downtime:
   ```bash
   docker compose up -d --no-deps --build api
   docker compose up -d --no-deps --build web
   ```
3. Immediate health validation:
   ```bash
   curl -f http://localhost:5000/health || (echo "Rollback initiated!" && docker compose rollback)
   ```

---

## 8. SSL / TLS Termination

Recommended setup with Nginx reverse proxy or Cloudflare:
```nginx
server {
    listen 443 ssl http2;
    server_name app.yourdomain.com;

    ssl_certificate /etc/letsencrypt/live/app.yourdomain.com/fullchain.pem;
    ssl_certificate_key /etc/letsencrypt/live/app.yourdomain.com/privkey.pem;
    ssl_protocols TLSv1.2 TLSv1.3;
    ssl_ciphers HIGH:!aNULL:!MD5;

    location / {
        proxy_pass http://localhost:80;
        proxy_set_header Host $host;
        proxy_set_header X-Real-IP $remote_addr;
        proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
        proxy_set_header X-Forwarded-Proto https;
    }
}
```
