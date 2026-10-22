#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
DEPLOY_DIR="$ROOT_DIR/deploy/hetzner"
ENV_FILE="$DEPLOY_DIR/.env"
COMPOSE_FILE="$DEPLOY_DIR/docker-compose.yml"

if [[ ! -f "$ENV_FILE" ]]; then
  echo "Missing $ENV_FILE"
  echo "Run: cp deploy/hetzner/.env.example deploy/hetzner/.env"
  exit 1
fi

if ! grep -Eq '^APP_DOMAIN=[A-Za-z0-9.-]+$' "$ENV_FILE"; then
  echo "Set APP_DOMAIN in deploy/hetzner/.env"
  exit 1
fi

if ! grep -Eq '^WWW_DOMAIN=[A-Za-z0-9.-]+$' "$ENV_FILE"; then
  echo "Set WWW_DOMAIN in deploy/hetzner/.env"
  exit 1
fi

if ! grep -Eq '^SERVER_IP=([0-9]{1,3}\.){3}[0-9]{1,3}$' "$ENV_FILE"; then
  echo "Set SERVER_IP to the public Hetzner IPv4 address in deploy/hetzner/.env"
  exit 1
fi

if ! grep -Eq '^MSSQL_SA_PASSWORD=.{16,}$' "$ENV_FILE" || grep -q '^MSSQL_SA_PASSWORD=CHANGE_ME' "$ENV_FILE"; then
  echo "Set a strong MSSQL_SA_PASSWORD with at least 16 characters."
  exit 1
fi

if grep -Eq '^MSSQL_SA_PASSWORD=.*;' "$ENV_FILE"; then
  echo "MSSQL_SA_PASSWORD must not contain a semicolon."
  exit 1
fi

if ! grep -Eq '^SIMULATIONS_API_KEY=.{32,}$' "$ENV_FILE" || grep -q '^SIMULATIONS_API_KEY=CHANGE_ME' "$ENV_FILE"; then
  echo "Set SIMULATIONS_API_KEY to a random value with at least 32 characters."
  exit 1
fi

if grep -Eq '^STRIPE_ENABLED=true$' "$ENV_FILE"; then
  if ! grep -Eq '^STRIPE_SECRET_KEY=sk_(test|live)_.+$' "$ENV_FILE"; then
    echo "Set STRIPE_SECRET_KEY before enabling Stripe."
    exit 1
  fi

  if ! grep -Eq '^STRIPE_WEBHOOK_SECRET=whsec_.+$' "$ENV_FILE"; then
    echo "Set STRIPE_WEBHOOK_SECRET before enabling Stripe."
    exit 1
  fi
fi

cd "$ROOT_DIR"

docker compose --env-file "$ENV_FILE" -f "$COMPOSE_FILE" pull sqlserver redis caddy
docker compose --env-file "$ENV_FILE" -f "$COMPOSE_FILE" build --pull app simulations-api
docker compose --env-file "$ENV_FILE" -f "$COMPOSE_FILE" up -d --remove-orphans

echo "Waiting for the application health endpoint..."
for attempt in {1..30}; do
  if curl --fail --silent --show-error http://127.0.0.1:7860/api/health >/dev/null && \
     curl --fail --silent --show-error http://127.0.0.1:8081/api/v1/health >/dev/null; then
    echo "VR Academy and Simulations API are healthy."
    docker compose --env-file "$ENV_FILE" -f "$COMPOSE_FILE" ps
    exit 0
  fi

  if [[ "$attempt" -eq 30 ]]; then
    echo "Application health check failed. Recent logs:"
    docker compose --env-file "$ENV_FILE" -f "$COMPOSE_FILE" logs --tail=100 app simulations-api sqlserver redis
    exit 1
  fi

  sleep 5
done
