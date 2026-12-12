#!/bin/bash
# Renders every layer of the path-traced designs with Blender Cycles (pip install bpy) into $OUT (default ./out).
# Each layer takes about a minute on a CPU; run pack.py afterwards to turn them into src/Vitra.Render/Baked/<hero>/.
cd "$(dirname "$0")"; OUT=${OUT:-out}; mkdir -p "$OUT"
run() { python3 designs.py "$1" "$3" "$OUT/$1-$2.png" "$2" > "$OUT/log-$1-$2.txt" 2>&1; echo "$1 $2 $?"; }
for spec in "bourdon still 64" "ringthermo still 64" "attitude still 64" "bourdon base 64" "bourdon front 48" "bourdon needle 32" "ringthermo base 64" "ringthermo front 48" "ringthermo scale 32" "ringthermo mercury 32" "attitude base 64" "attitude front 48" "attitude ball 48" \
            "stirling base 64" "stirling wheel 48" "stirling flame 24" "jet base 64" "jet fan 48" "hdd base 64" "hdd platter 48" "hdd arm 32" "hdd led 16" "crt base 64" "crt led 16"; do
  set -- $spec; run $1 $2 $3
done
