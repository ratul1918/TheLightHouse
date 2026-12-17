#!/bin/sh
# Run at the project root. Pass the path to the Sculta checkout.
set -eu
for part in aperture eyelid crown tongue sclera iris reflection; do
    out=$(mktemp -d)
    node "$1/bin/sculta.mjs" eval --strict --out "$out/$part.obj" < "tools/actor-performance/$part.sculta"
    cp "$out/$part.obj" "Assets/_Project/Scripts/Editor/$part.obj.txt"
    rm "$out/$part.obj"
    rmdir "$out"
done
