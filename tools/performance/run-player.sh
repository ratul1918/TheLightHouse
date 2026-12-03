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

console_lock_status() {
    ioreg -n Root -d1 | awk '
        /CGSSessionScreenIsLocked"=Yes/ { locked=1 }
        END { print locked ? "macOS console: locked" : "macOS console: no lock reported" }'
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
printf 'seconds_until_first_stage_observed\n' >"$output/startup.csv"
started=$(date +%s)
next_pressure_sample=60
waiting_for_stage=1
LIGHTHOUSE_PHASE8_PROBE="$output" "$player" -screen-fullscreen 0 -logFile "$output/player.log" "$@" &
pid=$!
trap 'kill -TERM "$pid" 2>/dev/null || true' HUP INT TERM
while kill -0 "$pid" 2>/dev/null; do
    elapsed=$(($(date +%s) - started))
    ps -p "$pid" -o rss=,pcpu= | awk -v elapsed="$elapsed" 'NF==2 { print elapsed "," $1 "," $2 }' >>"$output/process.csv"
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
