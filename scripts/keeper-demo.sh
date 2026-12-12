#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
export PATH="/opt/homebrew/opt/postgresql@16/bin:$PATH"
if [[ -z "${JAVA_HOME:-}" ]]; then
  JAVA_HOME="$HOME/Library/Application Support/TheLightHouse-Demo/jdk21"
  if [[ ! -x "$JAVA_HOME/bin/java" ]]; then JAVA_HOME=$(/usr/libexec/java_home -v 21 2>/dev/null || true); fi
fi
export JAVA_HOME
[[ -x "$JAVA_HOME/bin/java" ]] || { echo "Set JAVA_HOME to a Java 21 JDK."; exit 1; }
store="${KEEPER_DATA:-$HOME/Library/Application Support/TheLightHouse-Demo}"
umask 077
mkdir -p "$store"
if [[ "${1:-}" == stop ]]; then
  pg_ctl -D "$store/db" stop -m fast
  exit
fi
if [[ ! -f "$store/credentials" ]]; then
  printf 'DATABASE_PASSWORD=%s\nJWT_SECRET=%s\n' "$(openssl rand -hex 24)" "$(openssl rand -hex 40)" > "$store/credentials"
fi
set -a
source "$store/credentials"
set +a
if [[ ! -f "$store/db/PG_VERSION" ]]; then
  initdb -D "$store/db" -U keeper --auth=scram-sha-256 --pwfile=<(echo "$DATABASE_PASSWORD") --encoding=UTF8 --locale=C
fi
if ! pg_ctl -D "$store/db" status >/dev/null; then
  pg_ctl -D "$store/db" -l "$store/postgres.log" -o "-h 127.0.0.1 -p 55438" start
fi
export DATABASE_USER=keeper DATABASE_URL=jdbc:postgresql://127.0.0.1:55438/postgres
if [[ "${1:-}" == records ]]; then
  PGPASSWORD="$DATABASE_PASSWORD" psql -h 127.0.0.1 -p 55438 -U keeper -d postgres -c 'SELECT username,jacket,sweater,trousers,boots,difficulty,updated_at FROM keeper_profiles JOIN players ON players.id=player_id ORDER BY updated_at DESC LIMIT 8'
  exit
fi
if [[ "${1:-}" == test ]]; then
  export SPRING_DATASOURCE_URL="$DATABASE_URL" SPRING_DATASOURCE_USERNAME=keeper SPRING_DATASOURCE_PASSWORD="$DATABASE_PASSWORD"
  exec mvn -f server/pom.xml -Dtest=KeeperProfileTest test
fi
mvn -q -f server/pom.xml -DskipTests package
exec "$JAVA_HOME/bin/java" -jar server/target/lighthouse-server-0.1.0.jar
