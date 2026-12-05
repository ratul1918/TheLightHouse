#!/bin/bash
set -u
stage=$1
out=$2
app=$3
mkdir -p "$out"
binary=$(/usr/libexec/PlistBuddy -c 'Print CFBundleExecutable' "$app/Contents/Info.plist")
exe="$app/Contents/MacOS/$binary"
file -b "$exe" >"$out/architecture.txt"
export LIGHTHOUSE_PHASE8B_EVIDENCE="$out"
export LIGHTHOUSE_API_URL=https://127.0.0.1:65432
export LIGHTHOUSE_WS_URL=wss://127.0.0.1:65432/ws
if [ "${LIGHTHOUSE_PHASE8B_RUN_STAGED:-0}" = 1 ]; then
    export LIGHTHOUSE_PHASE8_PROBE="$out"
else
    export LIGHTHOUSE_PHASE8_CAMPAIGN_CSV="$out/frames.csv"
fi
{
    sw_vers
    sysctl hw.model hw.memsize vm.swapusage
    pmset -g batt
    pmset -g therm
    memory_pressure -Q
} >"$out/host-before.txt"
caffeinate -di "$exe" -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -logFile "$out/player.log" >"$out/launch.log" 2>&1 &
pid=$!
started=$(date +%s)
next=0
trap 'kill "$pid" 2>/dev/null || true' INT TERM
printf 'elapsed_s,rss_kib,cpu_pct,foreground,locked,display_asleep\n' >"$out/host-process.csv"
for attempt in 1 2 3 4 5 6 7 8 9 10; do
    if grep -Eq 'NATIVE QA START|Metal RecreateSurface' "$out/player.log" 2>/dev/null; then break; fi
    sleep 1
done
open -a "$app"
while ps -p "$pid" >/dev/null 2>&1; do
    elapsed=$(($(date +%s)-started))
    front=$(osascript -l JavaScript -e 'ObjC.import("AppKit"); $.NSWorkspace.sharedWorkspace.frontmostApplication.processIdentifier' 2>/dev/null || true)
    foreground=0
    if [ "$front" = "$pid" ]; then foreground=1; fi
    lock=$(ioreg -n Root -d1 | awk '/CGSSessionScreenIsLocked"=Yes/{s=1} END{print s?1:0}')
    display=$(python3 "$stage/display-state.py" 2>/dev/null || true)
    ps -p "$pid" -o rss=,pcpu= | awk -v t="$elapsed" -v f="$foreground" -v l="$lock" -v d="$display" 'NF==2{print t "," $1 "," $2 "," f "," l "," d}' >>"$out/host-process.csv"
    if [ "$elapsed" -ge "$next" ]; then
        { printf '\nElapsed seconds %s\n' "$elapsed"; pmset -g therm; sysctl vm.swapusage; memory_pressure -Q; } >> "$out/host-during.txt"
        next=$((elapsed+60))
    fi
    sleep 3
done
wait "$pid"; result=$?
{ pmset -g therm; sysctl vm.swapusage; memory_pressure -Q; } >"$out/host-after.txt"
exit "$result"
