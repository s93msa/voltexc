#!/bin/bash
# Återställer databasen från backupfilen om den inte redan finns.
# Körs av db-init i docker-compose.yml. Backupfilen läses av SQL Server-containern (db),
# så BACKUP_FILE är en sökväg i den containern.
set -euo pipefail

SQLCMD=(/opt/mssql-tools18/bin/sqlcmd -C -S "$DB_HOST" -U sa -P "$MSSQL_SA_PASSWORD" -b)

exists=$("${SQLCMD[@]}" -h -1 -W -Q "SET NOCOUNT ON; SELECT COUNT(*) FROM sys.databases WHERE name = N'$DB_NAME'")
if [ "$exists" -ne 0 ]; then
    echo "Databasen $DB_NAME finns redan, ingen återställning."
    exit 0
fi

echo "Återställer $DB_NAME från $BACKUP_FILE ..."

# Filen kan innehålla flera backuper; använd den senaste
position=$("${SQLCMD[@]}" -h -1 -W -i /scripts/last-position.sql -v BackupFile="$BACKUP_FILE")

# Flytta varje datafil/loggfil till Linux-sökvägar (backupen har Windows-sökvägar)
move=""
while IFS='|' read -r logical type; do
    [ -z "$logical" ] && continue
    if [ "$type" = "L" ]; then ext="_log.ldf"; else ext=".mdf"; fi
    move+="MOVE N'$logical' TO N'/var/opt/mssql/data/${DB_NAME}_${logical}${ext}', "
done < <("${SQLCMD[@]}" -h -1 -W -s '|' -i /scripts/filelist.sql -v BackupFile="$BACKUP_FILE" Position="$position")

"${SQLCMD[@]}" -Q "RESTORE DATABASE [$DB_NAME] FROM DISK = N'$BACKUP_FILE' WITH FILE = $position, ${move} RECOVERY, STATS = 25"

echo "Klart."
