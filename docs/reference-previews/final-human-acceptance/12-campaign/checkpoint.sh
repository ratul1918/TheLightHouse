#!/bin/sh
set -eu

profile="$HOME/Library/Application Support/DefaultCompany/The LightHouse Final Human Review QA"
snapshots="$profile/Review checkpoints"
if [ "$#" -eq 0 ]; then
    printf '%s\n' 'Earned checkpoints available on this Mac'
    for file in "$snapshots"/A?-B??.json; do
        [ -f "$file" ] || continue
        name=${file##*/}
        printf '%s\n' "${name%.json}"
    done
    exit 0
fi

case "$1" in
    A[1-5]-B[0-9][0-9]) ;;
    *) printf '%s\n' 'Supply a checkpoint ID such as A5-B04.' >&2; exit 2 ;;
esac
[ "$#" -eq 1 ] || exit 2
if [ ! -f "$snapshots/$1.json" ]; then
    printf 'Checkpoint %s has no local snapshot. Earn it in the review profile.\n' "$1" >&2
    exit 1
fi

if [ -f "$profile/thelighthouse-save.json" ] || [ -f "$profile/thelighthouse-save.json.bak" ]; then
    backup=$(mktemp -d "$profile/Review progress.XXXXXX")
    for name in thelighthouse-save.json thelighthouse-save.json.bak; do
        if [ -f "$profile/$name" ]; then cp -p "$profile/$name" "$backup/$name"; fi
    done
    printf 'Previous review progress saved to %s\n' "$backup"
fi

umask 077
temporary=$(mktemp "$profile/Checkpoint.XXXXXX")
trap 'if [ -f "$temporary" ]; then unlink "$temporary"; fi' EXIT
cp "$snapshots/$1.json" "$temporary"
mv "$temporary" "$profile/thelighthouse-save.json"
printf 'Checkpoint %s is ready. Open the dedicated Unity review profile and choose Continue.\n' "$1"
