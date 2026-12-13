#!/usr/bin/env bash
set -euo pipefail

# Run on a spare Docker host. No production password, volume or network is used.
[[ $# == 1 && -s "$1" && -f "$1" ]] || { echo "Usage: bash restore-check.sh FILE.bak" >&2; exit 1; }
export MSSQL_SA_PASSWORD="Drill!9$(openssl rand -hex 24)"
container="$(docker run -d --rm --network none -e ACCEPT_EULA=Y -e MSSQL_PID=Express \
  -e MSSQL_SA_PASSWORD mcr.microsoft.com/mssql/server:2022-latest)"
trap 'docker rm -f "$container" >/dev/null 2>&1 || true' EXIT
docker cp "$1" "$container:/tmp/restore-check.bak"
docker exec --user root "$container" chown mssql /tmp/restore-check.bak
docker exec -i "$container" bash -eu <<'SQL'
sqlcmd=/opt/mssql-tools18/bin/sqlcmd
[[ -x "$sqlcmd" ]] || sqlcmd=/opt/mssql-tools/bin/sqlcmd
export SQLCMDPASSWORD="$MSSQL_SA_PASSWORD"
query() { "$sqlcmd" -C -S localhost -U sa -b -l 3 -Q "$1"; }
for i in {1..60}; do
  if query 'SELECT 1' >/dev/null 2>&1; then break; fi
  sleep 2
done
query "RESTORE DATABASE [VRAcademyTraining] FROM DISK = N'/tmp/restore-check.bak' WITH CHECKSUM;"
query "DBCC CHECKDB ([VRAcademyTraining]) WITH NO_INFOMSGS;
  IF OBJECT_ID(N'VRAcademyTraining.dbo.Users', N'U') IS NULL THROW 50001, 'Missing Users table', 1;"
SQL
echo "Isolated restore and integrity check passed."
