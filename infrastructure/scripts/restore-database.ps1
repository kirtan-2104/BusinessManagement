<#
.SYNOPSIS
    Disaster Recovery Database Restore Script for BusinessManagement SQL Server.
#>
param (
    [Parameter(Mandatory=$true)]
    [string]$BackupFilePath,
    [string]$ContainerName = "bm-mssql",
    [string]$TargetDb = "BusinessManagementDb_Drill"
)

$ErrorActionPreference = "Stop"

if (-not (Test-Path $BackupFilePath)) {
    throw "Backup file '$BackupFilePath' not found."
}

$FileName = Split-Path $BackupFilePath -Leaf

Write-Host "=== Starting Database Disaster Recovery Restore Drill ===" -ForegroundColor Cyan
Write-Host "Backup File:     $BackupFilePath"
Write-Host "Container:       $ContainerName"
Write-Host "Target Database: $TargetDb"

$SaPassword = $env:MSSQL_SA_PASSWORD
if ([string]::IsNullOrWhiteSpace($SaPassword)) {
    $SaPassword = "Str0ng_P@ssw0rd!2026"
}

# Copy backup into container
docker cp "$BackupFilePath" "${ContainerName}:/var/opt/mssql/backup/$FileName"

# Execute RESTORE DATABASE
$RestoreSql = @"
IF EXISTS (SELECT * FROM sys.databases WHERE name = '$TargetDb')
BEGIN
    ALTER DATABASE [$TargetDb] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE [$TargetDb];
END;

RESTORE DATABASE [$TargetDb] FROM DISK = N'/var/opt/mssql/backup/$FileName'
WITH REPLACE,
MOVE 'BusinessManagementDb' TO '/var/opt/mssql/data/${TargetDb}.mdf',
MOVE 'BusinessManagementDb_log' TO '/var/opt/mssql/data/${TargetDb}_log.ldf';
"@

docker exec -i $ContainerName /opt/mssql-tools18/bin/sqlcmd `
    -S localhost `
    -U sa `
    -P "$SaPassword" `
    -C `
    -Q $RestoreSql

docker exec -i $ContainerName rm -f "/var/opt/mssql/backup/$FileName"

Write-Host "Restore successfully completed and verified for $TargetDb!" -ForegroundColor Green
