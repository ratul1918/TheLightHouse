#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
export PATH="/opt/homebrew/opt/postgresql@16/bin:$PATH"
# PostgreSQL refuses to start on macOS when the shell has no locale.
export LC_ALL="${LC_ALL:-en_US.UTF-8}"
if [[ -z "${JAVA_HOME:-}" ]]; then
  JAVA_HOME="$HOME/Library/Application Support/TheLightHouse-Demo/jdk21"
  if [[ ! -x "$JAVA_HOME/bin/java" ]]; then JAVA_HOME=$(/usr/libexec/java_home -v 21 2>/dev/null || true); fi
fi
export JAVA_HOME
[[ -x "$JAVA_HOME/bin/java" ]] || { echo "Set JAVA_HOME to a Java 21 JDK."; exit 1; }
store="${KEEPER_DATA:-$HOME/Library/Application Support/TheLightHouse-Demo}"
if [[ "${1:-}" == test ]]; then
  # Keep integration fixtures out of the keeper's persistent database.
  unset SPRING_DATASOURCE_URL SPRING_DATASOURCE_USERNAME SPRING_DATASOURCE_PASSWORD
  exec mvn -f server/pom.xml verify
fi
umask 077
mkdir -p "$store"
if [[ "${1:-}" == stop ]]; then
  if [[ -f "$store/server.pid" ]]; then
    pid=$(cat "$store/server.pid")
    if [[ "$pid" =~ ^[0-9]+$ ]] && [[ "$(ps -p "$pid" -o command= || true)" == *" -jar $store/game-server.jar" ]]; then
      kill -TERM "$pid"
      for i in {1..60}; do
        kill -0 "$pid" 2>/dev/null || break
        sleep .5
      done
      if kill -0 "$pid" 2>/dev/null; then echo "Spring is still stopping. Retry shortly."; exit 1; fi
    fi
    rm "$store/server.pid"
  fi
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
if [[ "${1:-}" == start ]]; then
  if lsof -nP -iTCP:"${PORT:-8080}" -sTCP:LISTEN >/dev/null; then echo "Server port already in use."; exit 1; fi
  mvn -q -f server/pom.xml -DskipTests package
  cp server/target/lighthouse-server-0.1.0.jar "$store/game-server.jar"
  # Detach from the launching terminal's process group while preserving the tracked PID.
  /usr/bin/perl -MPOSIX -e 'POSIX::setsid() >= 0 or die $!; exec @ARGV or die $!' -- "$JAVA_HOME/bin/java" -jar "$store/game-server.jar" </dev/null >>"$store/game-server.log" 2>&1 &
  pid=$!
  echo "$pid" > "$store/server.pid"
  for i in {1..60}; do
    kill -0 "$pid" 2>/dev/null || break
    if curl --max-time 2 -fs "http://127.0.0.1:${PORT:-8080}/actuator/health" | grep -q '"UP"'; then
      echo "The Lighthouse is ready on port ${PORT:-8080}."
      exit 0
    fi
    sleep .5
  done
  echo "Startup failed or timed out. Check $store/game-server.log."
  exit 1
fi
mvn -q -f server/pom.xml -DskipTests package
exec "$JAVA_HOME/bin/java" -jar server/target/lighthouse-server-0.1.0.jar
