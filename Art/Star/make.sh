#!/bin/bash
# Ilias from the first step to the last: bash Art/Star/make.sh [body|dress|things|paint|worn]   (starts at the step that is named)
# Q=1 bakes at a quarter of the size for a quick look. Everything goes to Artifacts/star, which is not kept in git.
B=${BLENDER:-/e/10-TOOLS-UTILITIES/farangi-tools/blender-4.5.18-windows-x64/blender.exe}; O=Artifacts/star; H=Art/Star; mkdir -p $O; set -o pipefail
run() { local f=""; case "$1" in *.blend) f=$1; shift;; esac; local p=$1; shift; "$B" --background --factory-startup $f --python-exit-code 3 --python $H/$p.py -- "$@" 2>&1 | { grep -E "Error|error|line [0-9]|BAKED|SHEET|DRAPED|TRIS|SAVED" || true; } | cut -c1-220; }
from=${1:-body}; go=0; step() { [ "$from" = "$1" ] && go=1; [ $go = 1 ]; }
step body && run ilias_body $O
step dress && run ilias_dress $O
step things && run ilias_things $O
if step paint; then
  run $O/ilias_3_things.blend ilias_paint $O join; d=$((${Q:-0} ? 2 : 1)); J=$O/ilias_4_joined.blend; export BAKE_THREADS=${BAKE_THREADS:-4}
  bake() { run $J ilias_paint $O bake $1 $3 $(($2 / d)); }
  # the cloth is the slow one: it runs beside the small ones, never more than four at a time
  { bake Cloth 4096 colour & bake Cloth 4096 mask & { for w in colour mask normal; do bake Skin 2048 $w; bake Hair 1024 $w; done; } & { for w in colour mask normal; do bake Things 2048 $w; bake Lamps 1024 $w; done; bake Cloth 4096 normal; } & wait; }
fi
step worn && run $O/ilias_4_joined.blend ilias_worn $O
if [ "$from" = nook ]; then
  run nook $O; run $O/nook_1.blend ilias_paint $O nook; d=$((${Q:-0} ? 2 : 1)); J=$O/nook_2.blend; export BAKE_THREADS=${BAKE_THREADS:-4}
  bake() { run $J ilias_paint $O bake $1 $3 $(($2 / d)); }
  { bake NookWood 4096 colour & bake NookWood 4096 mask & { bake NookThings 2048 colour; bake NookThings 2048 mask; bake NookThings 2048 normal; bake NookLamps 2048 colour; } & { for w in colour mask normal; do bake NookRock 2048 $w; done; bake NookWood 4096 normal; bake NookLamps 2048 mask; bake NookLamps 2048 normal; } & wait; }
  run $J ilias_worn $O nook
fi
# models and filled pictures for Unity
if [ "$from" = unity ] || [ "$from" = nook ] || [ $go = 1 ]; then
  M=Client/Assets/Star/Made; mkdir -p $M; run $O/ilias_5_worn.blend ilias_stand $O
  run $O/ilias_6_stand.blend export $M/Ilias.fbx person & run $O/nook_3.blend export $M/Nook.fbx place &
  for f in $O/ilias_*_colour.png $O/ilias_*_mask.png $O/ilias_*_normal.png $O/Nook*_*.png; do python $H/fill.py $f $M/$(basename $f | sed 's/^ilias_//') & [ $(jobs -r | wc -l) -ge 6 ] && wait -n; done; wait; ls -la $M | awk '{print $5,$9}'
fi
true
