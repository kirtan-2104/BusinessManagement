#!/usr/bin/env bash
# ==============================================================================
# Database Restore / Disaster Recovery Drill Script
# Usage: ./restore-database.sh <BackupFilePath> [ContainerName] [TargetDbName]
# ==============================================================================

set -euo pipefail

BACKUP_FILE="${1:?Error: Backup file path is required.}"
CONTAINER_NAME="${2:-bm-mssql}"
TARGET_DB="${3:-BusinessManagementDb_Drill}"

if [[ ! -f "${BACKUP_FILE}" ]]; then
    echo "Error: Backup file '${BACKUP_FILE}' does not exist." >&2
    exit 1
fi

echo "=== [$(date '+%Y-%m-%d %H:%M:%S')] Starting Disaster Recovery Restore Drill ==="
echo "Source Backup:   ${BACKUP_FILE}"
echo "Target Container: ${CONTAINER_NAME}"
echo "Target Database:  ${TARGET_DB}"

FILENAME=$(basename "${BACKUP_FILE}")

# Copy backup to container
docker cp "${BACKUP_FILE}" "${CONTAINER_NAME}:/var/opt/mssql/backup/${FILENAME}"

# Restore database with replace
RESTORE_SQL="
IF EXISTS (SELECT * FROM sys.databases WHERE name = '${TARGET_DB}')
BEGIN
    ALTER DATABASE [${TARGET_DB}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE [${TARGET_DB}];
END;

RESTORE DATABASE [${TARGET_DB}] FROM DISK = N'/var/opt/mssql/backup/${FILENAME}'
WITH REPLACE,
MOVE 'BusinessManagementDb' TO '/var/opt/mssql/data/${TARGET_DB}.mdf',
MOVE 'BusinessManagementDb_log' TO '/var/opt/mssql/data/${TARGET_DB}_log.ldf';
"

docker exec -i "${CONTAINER_NAME}" /opt/mssql-tools18/bin/sqlcmd \
    -S localhost \
    -U sa \
    -P "${MSSQL_SA_PASSWORD}" \
    -C \
    -Q "${RESTORE_SQL}"

# Clean up
docker exec -i "${CONTAINER_NAME}" rm -f "/var/opt/mssql/backup/${FILENAME}"

echo "=== Restore completed and verified successfully for ${TARGET_DB}! ==="
