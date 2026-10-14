#!/usr/bin/env bash
# ==============================================================================
# Automated Database Backup Script (Microsoft SQL Server)
# Performs a full database backup with timestamping and 30-day retention pruning.
# Usage: ./backup-database.sh [ContainerName] [DatabaseName] [BackupDir]
# ==============================================================================

set -euo pipefail

CONTAINER_NAME="${1:-bm-mssql}"
DB_NAME="${2:-BusinessManagementDb}"
BACKUP_DIR="${3:-./backups}"
TIMESTAMP=$(date +"%Y%m%d_%H%M%S")
BACKUP_FILE="${DB_NAME}_${TIMESTAMP}.bak"

echo "=== [$(date '+%Y-%m-%d %H:%M:%S')] Starting Full Database Backup ==="
echo "Target Container: ${CONTAINER_NAME}"
echo "Target Database:  ${DB_NAME}"
echo "Destination:      ${BACKUP_DIR}/${BACKUP_FILE}"

mkdir -p "${BACKUP_DIR}"

# Execute SQL Server BACKUP DATABASE command via docker exec
docker exec -i "${CONTAINER_NAME}" /opt/mssql-tools18/bin/sqlcmd \
    -S localhost \
    -U sa \
    -P "${MSSQL_SA_PASSWORD}" \
    -C \
    -Q "BACKUP DATABASE [${DB_NAME}] TO DISK = N'/var/opt/mssql/backup/${BACKUP_FILE}' WITH FORMAT, INIT, COMPRESSION, STATS = 10;"

# Copy backup file from container to host backup directory
docker cp "${CONTAINER_NAME}:/var/opt/mssql/backup/${BACKUP_FILE}" "${BACKUP_DIR}/${BACKUP_FILE}"

# Remove backup file from container temporary space
docker exec -i "${CONTAINER_NAME}" rm -f "/var/opt/mssql/backup/${BACKUP_FILE}"

# Calculate checksum
sha256sum "${BACKUP_DIR}/${BACKUP_FILE}" > "${BACKUP_DIR}/${BACKUP_FILE}.sha256"

echo "=== Backup completed successfully! Checksum: $(cat "${BACKUP_DIR}/${BACKUP_FILE}.sha256") ==="

# Retention management: Prune backups older than 30 days
echo "Pruning backups older than 30 days..."
find "${BACKUP_DIR}" -type f -name "${DB_NAME}_*.bak*" -mtime +30 -exec rm -f {} \;
echo "Pruning complete."
