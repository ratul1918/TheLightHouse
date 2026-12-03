#!/bin/sh
set -eu

if [ "$#" -lt 2 ]; then
    printf 'Usage: %s PLAYER_EXECUTABLE OUTPUT_DIRECTORY [Unity arguments]\n' "$0" >&2
    exit 2
fi
player=$1
output=$2
shift 2
mkdir -p "$output"
output=$(cd "$output" && pwd)

console_lock_sample() {
    if sessions=$(ioreg -n Root -d1 2>/dev/null) && [ -n "$sessions" ]; then
        printf '%s\n' "$sessions" | awk '/CGSSessionScreenIsLocked"=Yes/ { locked=1 } END { print locked ? 1 : 0 }'
    else
        printf 'unknown\n'
    fi
}

console_lock_status() {
    case "$(console_lock_sample)" in
        1) printf 'macOS console: locked\n' ;;
        0) printf 'macOS console: no lock reported\n' ;;
        *) printf 'macOS console: unavailable\n' ;;
    esac
}

desktop_state() {
    locked=$(console_lock_sample)
    front=$(osascript -l JavaScript -e 'ObjC.import("AppKit"); $.NSWorkspace.sharedWorkspace.frontmostApplication.processIdentifier' 2>/dev/null || true)
    asleep=$(python3 -c 'import ctypes; q=ctypes.CDLL("/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics"); print(int(bool(q.CGDisplayIsAsleep(q.CGMainDisplayID()))))' 2>/dev/null || true)
    foreground=unknown
    if [ -n "$front" ]; then
        foreground=0
        if [ "$front" = "$pid" ]; then foreground=1; fi
    fi
    printf '%s,%s,%s,%s\n' "$elapsed" "$foreground" "$locked" "${asleep:-unknown}" >>"$output/desktop.csv"
}

{
    sw_vers
    sysctl hw.model hw.memsize hw.physicalcpu hw.logicalcpu
    system_profiler SPHardwareDataType SPDisplaysDataType |
        awk '/Model Name:|Chip:|Memory:|Total Number of Cores:|Metal Support:|Resolution:/'
    df -h "$output"
    pmset -g batt
    pmset -g therm
    console_lock_status
    vm_stat
    sysctl vm.swapusage
} >"$output/host-before.txt" 2>&1

printf 'elapsed_seconds,rss_kib,cpu_percent\n' >"$output/process.csv"
: >"$output/host-during.txt"
: >"$output/stages.csv"
: >"$output/player.log"
printf 'seconds_until_first_stage_observed\n' >"$output/startup.csv"
started=$(date +%s)
next_pressure_sample=60
waiting_for_stage=1
LIGHTHOUSE_PHASE8_PROBE="$output" caffeinate -di "$player" -screen-fullscreen 0 -logFile "$output/player.log" "$@" &
pid=$!
trap 'kill -TERM "$pid" 2>/dev/null || true' HUP INT TERM
if [ "${LIGHTHOUSE_VERIFY_FOREGROUND:-0}" = 1 ]; then
    printf 'elapsed_s,player_foreground,locked,display_asleep\n' >"$output/desktop.csv"
    case "$player" in
        *.app/Contents/MacOS/*)
            for attempt in 1 2 3 4 5 6 7 8 9 10; do
                if ! kill -0 "$pid" 2>/dev/null; then break; fi
                if grep -q 'Metal RecreateSurface' "$output/player.log" 2>/dev/null; then break; fi
                sleep 1
            done
            if kill -0 "$pid" 2>/dev/null; then
                open -a "${player%/Contents/MacOS/*}" || true
            fi
            ;;
    esac
fi
while kill -0 "$pid" 2>/dev/null; do
    elapsed=$(($(date +%s) - started))
    ps -p "$pid" -o rss=,pcpu= | awk -v elapsed="$elapsed" 'NF==2 { print elapsed "," $1 "," $2 }' >>"$output/process.csv"
    if [ "${LIGHTHOUSE_VERIFY_FOREGROUND:-0}" = 1 ]; then desktop_state; fi
    if [ "$waiting_for_stage" -eq 1 ] && [ -f "$output/stages.csv" ] &&
        [ "$(wc -l <"$output/stages.csv")" -gt 1 ]; then
        printf '%s\n' "$elapsed" >>"$output/startup.csv"
        waiting_for_stage=0
    fi
    if [ "$elapsed" -ge "$next_pressure_sample" ]; then
        {
            printf '\nElapsed seconds: %s\n' "$elapsed"
            pmset -g therm
            console_lock_status
            sysctl vm.swapusage
        } >>"$output/host-during.txt" 2>&1
        next_pressure_sample=$((elapsed + 60))
    fi
    sleep 2
done
exit_code=0
wait "$pid" || exit_code=$?
{
    pmset -g batt
    pmset -g therm
    console_lock_status
    vm_stat
    sysctl vm.swapusage
} >"$output/host-after.txt" 2>&1
exit "$exit_code"
