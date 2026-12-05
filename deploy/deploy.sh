#!/usr/bin/env bash
# MedicalDentaire — deployment of the recette stack, run ON the VPS.
#
#   deploy/deploy.sh            pull develop, build, back up the DB, migrate, start, health-check (rollback on failure)
#   deploy/deploy.sh --seed     same, then load the idempotent demo data (first install)
#   deploy/deploy.sh rollback   start the images of the previous successful deployment again
#   deploy/deploy.sh status     show the running tags and container health
#
# Layout (see docs/DEPLOY.md):
#   /opt/medicaldentaire/app        git clone (branch develop)
#   /opt/medicaldentaire/.env.prod  settings and secrets (mode 600, never in git)
#   /opt/medicaldentaire/storage    uploaded files (owned by uid 1654)
#   /opt/medicaldentaire/state      current / previous image tags
#   /opt/medicaldentaire/backups    pre-deployment database dumps
set -euo pipefail

ROOT="${MD_ROOT:-/opt/medicaldentaire}"
APP="$ROOT/app"
ENV_FILE="$ROOT/.env.prod"
STATE="$ROOT/state"
BACKUPS="$ROOT/backups"
BRANCH="${MD_BRANCH:-develop}"
HEALTH_TIMEOUT="${MD_HEALTH_TIMEOUT:-180}"
KEEP_DUMPS=10

log() { printf '[%s] %s\n' "$(date '+%F %T')" "$*"; }
die() { log "ERROR: $*"; exit 1; }

DOCKER=(docker)
docker info >/dev/null 2>&1 || DOCKER=(sudo docker)

[ -f "$ENV_FILE" ] || die "$ENV_FILE is missing (copy .env.prod.example and fill it in)"
# shellcheck disable=SC1090
set -a; . "$ENV_FILE"; set +a
# Row-level security: the API runs as the application role, the dbtool as the migration role (docs/DEPLOY.md §11).
[ -n "${DB_APP_USER:-}" ] && [ -n "${DB_APP_PASSWORD:-}" ] || die "DB_APP_USER / DB_APP_PASSWORD missing: provision the application role first (deploy/db/provision-app-role.sql)"
[ "${DB_APP_USER}" != "${DB_USER:-}" ] || die "DB_APP_USER must differ from DB_USER (the migration role bypasses row-level security)"
mkdir -p "$STATE" "$BACKUPS"

compose() { "${DOCKER[@]}" compose --env-file "$ENV_FILE" -f "$APP/docker-compose.prod.yml" -p medicaldentaire "$@"; }

# Waits until both containers report "healthy" and answer on their loopback ports.
wait_healthy() {
  local deadline=$((SECONDS + HEALTH_TIMEOUT)) api web
  while [ $SECONDS -lt $deadline ]; do
    api=$("${DOCKER[@]}" inspect -f '{{.State.Health.Status}}' medicaldentaire-api-1 2>/dev/null || echo missing)
    web=$("${DOCKER[@]}" inspect -f '{{.State.Health.Status}}' medicaldentaire-web-1 2>/dev/null || echo missing)
    if [ "$api" = healthy ] && [ "$web" = healthy ] \
       && curl -fsS -o /dev/null "http://127.0.0.1:${API_PORT}/health" \
       && curl -fsS -o /dev/null "http://127.0.0.1:${WEB_PORT}/login"; then
      return 0
    fi
    sleep 5
  done
  log "health: api=$api web=$web"
  return 1
}

start_tag() { IMAGE_TAG="$1" compose up -d --no-build --remove-orphans api web; }

case "${1:-deploy}" in
  status)
    log "current=$(cat "$STATE/current" 2>/dev/null || echo none) previous=$(cat "$STATE/previous" 2>/dev/null || echo none)"
    compose ps
    exit 0 ;;
  rollback)
    PREV=$(cat "$STATE/previous" 2>/dev/null) || die "no previous deployment recorded"
    CUR=$(cat "$STATE/current" 2>/dev/null || echo none)
    log "rollback $CUR -> $PREV (the database is NOT rolled back: restore a dump from $BACKUPS if a migration must be undone)"
    start_tag "$PREV"
    wait_healthy || die "previous images are not healthy either: check 'docker logs medicaldentaire-api-1'"
    echo "$PREV" > "$STATE/current"; echo "$CUR" > "$STATE/previous"
    log "rollback done"
    exit 0 ;;
  deploy|--seed) ;;
  *) die "usage: $0 [--seed|rollback|status]" ;;
esac

SEED=0; [ "${1:-}" = "--seed" ] && SEED=1

log "pull $BRANCH"
git -C "$APP" fetch --quiet origin "$BRANCH"
git -C "$APP" checkout --quiet "$BRANCH"
git -C "$APP" merge --ff-only --quiet "origin/$BRANCH"
TAG=$(git -C "$APP" rev-parse --short=12 HEAD)
PREV=$(cat "$STATE/current" 2>/dev/null || echo "")
log "deploying $TAG (previous: ${PREV:-none})"

log "build images"
IMAGE_TAG="$TAG" compose --profile tools build --quiet api web dbtool

log "back up $DB_NAME"
DUMP="$BACKUPS/predeploy_${DB_NAME}_$(date +%Y%m%d_%H%M%S)_${TAG}.dump"
if sudo -u postgres pg_dump -Fc -d "$DB_NAME" | sudo tee "$DUMP" >/dev/null && [ -s "$DUMP" ]; then
  sudo chmod 600 "$DUMP"
  # shellcheck disable=SC2012
  ls -1t "$BACKUPS"/predeploy_*.dump 2>/dev/null | tail -n +$((KEEP_DUMPS + 1)) | xargs -r sudo rm -f --
else
  die "database dump failed: nothing deployed"
fi

log "migrate"
IMAGE_TAG="$TAG" compose run --rm --no-deps dbtool migrate || die "migration failed: the running version is untouched"
if [ "$SEED" = 1 ]; then
  log "seed demo data"
  IMAGE_TAG="$TAG" compose run --rm --no-deps dbtool seed || die "seed failed"
fi

log "start $TAG"
start_tag "$TAG"
if wait_healthy; then
  [ -n "$PREV" ] && [ "$PREV" != "$TAG" ] && echo "$PREV" > "$STATE/previous"
  echo "$TAG" > "$STATE/current"
  log "deployed $TAG — healthy"
  # Keep only this project's current and previous images (each deployment adds ~1 GB; the disk is shared with
  # other projects, whose images are never touched).
  keep="$TAG${PREV:+|$PREV}"
  "${DOCKER[@]}" images --format '{{.Repository}}:{{.Tag}}' | grep -E '^medicaldentaire-(api|web|dbtool):'     | grep -vE ":($keep)\$" | xargs -r "${DOCKER[@]}" rmi >/dev/null 2>&1 || true
else
  if [ -n "$PREV" ] && [ "$PREV" != "$TAG" ]; then
    log "health check failed: rolling back to $PREV"
    start_tag "$PREV"
    wait_healthy && log "rolled back to $PREV" || log "rollback unhealthy too: investigate now"
  fi
  die "deployment of $TAG failed (logs: docker logs medicaldentaire-api-1 / medicaldentaire-web-1)"
fi
