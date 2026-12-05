#!/bin/sh
# Launch one of the disposable matched players and record its resident memory.
set -eu
app=$1
out=$2
mkdir -p "$out/meal"
out=$(cd "$out" && pwd)
binary="$app/Contents/MacOS/The LightHouse Living Native Campaign QA"
export LIGHTHOUSE_PHASE8_CAMPAIGN_CSV="$out/frames.csv"
export LIGHTHOUSE_PHASE8B_EVIDENCE="$out" LIGHTHOUSE_PHASE8B_SCREENSHOTS=1
export LIGHTHOUSE_MEAL_FRAMES="$out/meal"
export LIGHTHOUSE_API_URL=https://127.0.0.1:65432 LIGHTHOUSE_WS_URL=wss://127.0.0.1:65432/ws
caffeinate -di "$binary" -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile "$out/player.log" &
job=$!
while kill -0 "$job" 2>/dev/null; do
    ps -Ao rss=,comm= | awk -v now="$(date +%s)" -v exe="$binary" 'index($0,exe) {print now,$1}' >> "$out/rss-kib.txt"
    sleep 2
done
wait "$job"
# The player can exit cleanly when its window closes mid-route.
rg -q '^PHASE7 CONTINUOUS SUMMARY ' "$out/player.log"
if test "${LIGHTHOUSE_PHASE7_CONNECTED_PURSUIT:-0}" != 1; then
    rg -q 'normal credits button returns to the real Main Menu' "$out/player.log"
fi
