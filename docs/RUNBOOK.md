# BusinessManagement ERP Platform - Production Operations Runbook

## 1. Overview & Operational Principles
This document serves as the primary standard operating procedure (SOP) and incident response handbook for DevOps engineers, Site Reliability Engineers (SRE), and system administrators managing the BusinessManagement ERP platform in production.

---

## 2. Severity Levels & SLA Guidelines

| Severity | Definition | Response SLA | Target Resolution | Escalation Path |
|---|---|---|---|---|
| **P1 - Critical** | Full system outage, database unavailable, core financial transactions failing for all tenants. | < 15 minutes | < 2 hours | On-call SRE -> Lead Architect -> VP Engineering |
| **P2 - Major** | Impaired core feature (e.g. GST invoicing failing, payment gateway unreachable, mobile app login failing). | < 30 minutes | < 6 hours | On-call SRE -> Module Lead |
| **P3 - Minor** | Non-critical component error (e.g. scheduled report delayed, non-blocking UI styling glitch). | < 2 hours | < 24 hours | Assigned to Sprint Queue |

---

## 3. Incident Triage & Health Diagnostics

### Quick Health Check Command
```bash
# Check container statuses
docker compose ps

# Check API Liveness and Readiness
curl -s -i http://localhost:5000/health
curl -s http://localhost:5000/health/ready | jq .

# Check Web Frontend
curl -s -i http://localhost:80/nginx-health
```

### Log Inspection
```bash
# Tail last 100 lines of API logs
docker logs --tail=100 -f bm-api

# Filter for errors in API logs
docker logs bm-api 2>&1 | grep -iE "exception|error|fatal"

# Tail SQL Server logs
docker logs --tail=100 bm-mssql
```

---

## 4. Standard Operating Procedures (SOPs)

### SOP-01: Database Connection Pool Exhaustion
**Symptoms**: HTTP 500 errors with `Timeout expired. The timeout period elapsed prior to obtaining a connection from the pool`.
**Resolution**:
1. Check active database connections:
   ```sql
   SELECT DB_NAME(dbid) as DBName, COUNT(dbid) as NumberOfConnections, loginame
   FROM sys.sysprocesses
   WHERE dbid > 0
   GROUP BY dbid, loginame;
   ```
2. Identify long-running queries:
   ```sql
   SELECT r.session_id, r.start_time, r.status, r.command, t.text
   FROM sys.dm_exec_requests r
   CROSS APPLY sys.dm_exec_sql_text(r.sql_handle) t
   WHERE r.session_id != @@SPID;
   ```
3. If unkillable deadlocks occur, restart the API container to reset connection pools:
   ```bash
   docker compose restart api
   ```

### SOP-02: High CPU / Memory Utilization
**Symptoms**: Container CPU > 90% or RAM approaching container limit.
**Resolution**:
1. Identify high-resource container:
   ```bash
   docker stats --no-stream
   ```
2. If `bm-api` is consuming excessive memory, generate dotnet-dump or check garbage collection metrics.
3. Scale up resource limits in `docker-compose.yml`:
   ```yaml
   deploy:
     resources:
       limits:
         cpus: '4.0'
         memory: 4096M
   ```

### SOP-03: Zero-Downtime Rolling Update
1. Pre-pull / build the target release image:
   ```bash
   docker compose build api web
   ```
2. Re-create API with rolling container replacement:
   ```bash
   docker compose up -d --no-deps --build api
   ```
3. Confirm API `/health` responds with HTTP 200 within 15 seconds.
4. Re-create Web frontend container:
   ```bash
   docker compose up -d --no-deps --build web
   ```
5. Run automated smoke tests to verify transactional integrity.

### SOP-04: Emergency Rollback
If a deployment exhibits critical regressions:
1. Revert to the previous stable release tag:
   ```bash
   git checkout tags/v1.0.0
   docker compose up -d --build api web
   ```
2. Verify system health.
3. If database schema was altered incompatibly, restore the pre-deployment database backup using `infrastructure/scripts/restore-database.sh`.

### SOP-05: Secrets Rotation
1. **JWT Secret Key Rotation**:
   - Generate a new 256-bit cryptographically secure secret.
   - Update `JWT_SECRET_KEY` in `.env` / Key Vault.
   - Restart `bm-api`. Active user sessions will require re-login.
2. **SQL Server SA Password Rotation**:
   - Connect via `sqlcmd` and alter login:
     ```sql
     ALTER LOGIN sa WITH PASSWORD = 'NewStrongPassword!2026';
     ```
   - Update `MSSQL_SA_PASSWORD` in `.env` and restart containers.

### SOP-06: SSL / TLS Certificate Renewal
When using Certbot Let's Encrypt:
```bash
# Test renewal dry-run
certbot renew --dry-run

# Force renewal and reload Nginx
certbot renew && docker compose exec web nginx -s reload
```

---

## 5. Post-Mortem & Incident Review Template
Within 24 hours of resolving a P1 or P2 incident, complete the following post-mortem:
1. **Incident Summary**: Date, duration, impact (tenants affected, failed requests).
2. **Timeline of Events**: Chronological breakdown from trigger to detection, triage, and resolution.
3. **Root Cause Analysis (5 Whys)**: Underlying cause and why safeguards failed.
4. **Corrective & Preventative Actions**: Action items, assigned owners, and sprint deadlines.
