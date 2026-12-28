#!/usr/bin/env bash
# Run from the source directory. The artist proof overwrites preview PNGs only.
set -eu
out=$(mktemp -d)
trap 'rm -rf "$out"' EXIT
g++ -std=c++17 -O3 -march=native -ffast-math -fopenmp Art/Proof.cpp -o "$out/proof" -l:libembree4.so.4 -lz
export OMP_NUM_THREADS=7
for job in "suit 2304 30" "hands 1536 22" "detail 1536 24" "sheet 2368 18" "patrol 1536 20" "clothes 1536 21"; do
 set -- $job
 opts=()
 if [ "$1" != "suit" ]; then opts+=("--$1"); fi
 blender -b -t 7 --python-exit-code 1 --python Art/BuildModels.py -- --preview --render-only --stage --pixels "$2" "${opts[@]}"
 "$out/proof" "$1.stage" "$1.png" "$3" 4
done
python3 Art/Close.py
"$out/proof" close.stage close.png 22 4
python3 Art/Studies.py
for k in sleeve knee collar spine trouser seat elbow hinge bend mask tab glass yoke bone lace heel;do
 "$out/proof" "$k.stage" "$k.png" 17 3 1000
done

python3 Art/Shoulders.py
"$out/proof" shoulders.stage shoulders.png 24 4 2080
