#!/usr/bin/env bash
set -euo pipefail
umask 077

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
DEPLOY_DIR="$ROOT_DIR/deploy/hetzner"
ENV_FILE="$DEPLOY_DIR/.env"
COMPOSE_FILE="$DEPLOY_DIR/docker-compose.yml"
BACKUP_DIR="$DEPLOY_DIR/backups"
TIMESTAMP="$(date -u +%Y%m%d-%H%M%S)"
BACKUP_NAME="vracademy-$TIMESTAMP.bak"
CONTAINER_PATH="/var/opt/mssql/backups/$BACKUP_NAME"

if [[ ! -f "$ENV_FILE" ]]; then
  echo "Missing $ENV_FILE"
  exit 1
fi

mkdir -p "$BACKUP_DIR"
chmod 700 "$BACKUP_DIR"
exec 9>"$BACKUP_DIR/.backup.lock"
flock -n 9 || { echo "Another backup is running." >&2; exit 1; }
dc() { docker compose --env-file "$ENV_FILE" -f "$COMPOSE_FILE" "$@"; }

# Docker creates empty volumes owned by root, but SQL Server runs as mssql.
if ! dc exec -T --user mssql sqlserver test -w /var/opt/mssql/backups; then
  dc exec -T --user root sqlserver sh -ec 'chown mssql /var/opt/mssql/backups; chmod 700 /var/opt/mssql/backups'
fi
dc exec -T --user mssql sqlserver bash -eu -s -- "$CONTAINER_PATH" <<'SQL'
sqlcmd=/opt/mssql-tools18/bin/sqlcmd
[[ -x "$sqlcmd" ]] || sqlcmd=/opt/mssql-tools/bin/sqlcmd
export SQLCMDPASSWORD="$MSSQL_SA_PASSWORD"
"$sqlcmd" -C -S localhost -U sa -b -Q "
  BACKUP DATABASE [VRAcademyTraining] TO DISK = N'$1' WITH COPY_ONLY, CHECKSUM, INIT;
  RESTORE VERIFYONLY FROM DISK = N'$1' WITH CHECKSUM;"
SQL

partial="$(mktemp "$BACKUP_DIR/.partial.XXXXXX")"
trap 'rm -f -- "$partial"' EXIT
dc cp "sqlserver:$CONTAINER_PATH" "$partial"
chmod 600 "$partial"
source_hash="$(dc exec -T sqlserver sha256sum "$CONTAINER_PATH")"
echo "${source_hash%% *}  $partial" | sha256sum -c -
mv -n -- "$partial" "$BACKUP_DIR/$BACKUP_NAME"
[[ ! -e "$partial" ]] || { echo "Duplicate backup name." >&2; exit 1; }
dc exec -T --user mssql sqlserver rm -- "$CONTAINER_PATH"
find "$BACKUP_DIR" -maxdepth 1 -type f -name 'vracademy-*.bak' -mtime +14 -delete
echo "Backup verified: $BACKUP_DIR/$BACKUP_NAME"
