<#
.SYNOPSIS
    Automated Database Backup Script for BusinessManagement SQL Server.
.DESCRIPTION
    Creates a full compressed database backup inside SQL Server, extracts to local directory,
    generates SHA-256 integrity hash, and prunes older backups past retention window.
#>
param (
    [string]$ContainerName = "bm-mssql",
    [string]$DbName = "BusinessManagementDb",
    [string]$BackupDir = "./backups",
    [int]$RetentionDays = 30
)

$ErrorActionPreference = "Stop"

if (-not (Test-Path $BackupDir)) {
    New-Item -ItemType Directory -Path $BackupDir -Force | Out-Null
}

$Timestamp = Get-Date -Format "yyyyMMdd_HHmmss"
$BackupFileName = "${DbName}_${Timestamp}.bak"
$LocalBackupPath = Join-Path $BackupDir $BackupFileName

Write-Host "=== Starting SQL Server Database Backup ===" -ForegroundColor Cyan
Write-Host "Container: $ContainerName"
Write-Host "Database:  $DbName"
Write-Host "File:      $BackupFileName"

$SaPassword = $env:MSSQL_SA_PASSWORD
if ([string]::IsNullOrWhiteSpace($SaPassword)) {
    $SaPassword = "Str0ng_P@ssw0rd!2026"
}

# Run backup inside container
$BackupSql = "BACKUP DATABASE [$DbName] TO DISK = N'/var/opt/mssql/backup/$BackupFileName' WITH FORMAT, INIT, COMPRESSION, STATS = 10;"
docker exec -i $ContainerName /opt/mssql-tools18/bin/sqlcmd `
    -S localhost `
    -U sa `
    -P "$SaPassword" `
    -C `
    -Q $BackupSql

# Copy out to host
docker cp "${ContainerName}:/var/opt/mssql/backup/$BackupFileName" $LocalBackupPath
docker exec -i $ContainerName rm -f "/var/opt/mssql/backup/$BackupFileName"

# Compute checksum
$Hash = Get-FileHash -Path $LocalBackupPath -Algorithm SHA256
$Hash.Hash | Out-File -FilePath "${LocalBackupPath}.sha256" -Encoding utf8

Write-Host "Backup completed successfully! SHA256: $($Hash.Hash)" -ForegroundColor Green

# Retention cleanup
$Cutoff = (Get-Date).AddDays(-$RetentionDays)
Get-ChildItem -Path $BackupDir -Filter "${DbName}_*.bak*" | Where-Object { $_.LastWriteTime -lt $Cutoff } | ForEach-Object {
    Write-Host "Pruning expired backup: $($_.Name)" -ForegroundColor Yellow
    Remove-Item $_.FullName -Force
}
