#!/usr/bin/env bash
# MedicalDentaire — reset of the demo guide tenant ("Démo Guide", slug guide), run ON the VPS.
#
#   deploy/reset-demo.sh        back up the DB, then wipe and recreate the guide tenant (docs/recette/SCENARIO.md §0)
#
# Uses the images of the running deployment (state/current): no pull, no build, no migration. The "demo" tenant
# used by the end-to-end tests and every other tenant are left untouched. Needs GUIDE_PASSWORD in .env.prod.
set -euo pipefail

ROOT="${MD_ROOT:-/opt/medicaldentaire}"
APP="$ROOT/app"
ENV_FILE="$ROOT/.env.prod"
STATE="$ROOT/state"
BACKUPS="$ROOT/backups"
KEEP_DUMPS=10

log() { printf '[%s] %s\n' "$(date '+%F %T')" "$*"; }
die() { log "ERROR: $*"; exit 1; }

DOCKER=(docker)
docker info >/dev/null 2>&1 || DOCKER=(sudo docker)

[ -f "$ENV_FILE" ] || die "$ENV_FILE is missing (copy .env.prod.example and fill it in)"
# shellcheck disable=SC1090
set -a; . "$ENV_FILE"; set +a
[ -n "${GUIDE_PASSWORD:-}" ] || die "GUIDE_PASSWORD is not set in $ENV_FILE"
TAG=$(cat "$STATE/current" 2>/dev/null) || die "no deployment recorded in $STATE/current: run deploy/deploy.sh first"
mkdir -p "$BACKUPS"

compose() { "${DOCKER[@]}" compose --env-file "$ENV_FILE" -f "$APP/docker-compose.prod.yml" -p medicaldentaire "$@"; }

log "back up $DB_NAME"
DUMP="$BACKUPS/prereset_${DB_NAME}_$(date +%Y%m%d_%H%M%S)_${TAG}.dump"
if sudo -u postgres pg_dump -Fc -d "$DB_NAME" | sudo tee "$DUMP" >/dev/null && [ -s "$DUMP" ]; then
  sudo chmod 600 "$DUMP"
  # shellcheck disable=SC2012
  ls -1t "$BACKUPS"/prereset_*.dump 2>/dev/null | tail -n +$((KEEP_DUMPS + 1)) | xargs -r sudo rm -f --
else
  die "database dump failed: nothing reset"
fi

log "reset the guide tenant ($TAG)"
IMAGE_TAG="$TAG" compose run --rm --no-deps dbtool reset-demo || die "reset failed: the transaction was rolled back, the guide tenant is as before"
log "guide tenant ready: admin@md-guide.test (password: GUIDE_PASSWORD)"
