#!/usr/bin/env bash
# Four fixed size atlases, identical tile boundaries. Independent channels for packed data.
set -euo pipefail
cd "$(dirname "$0")/../Assets"
for level in 1 2 3;do
 n=$((4096>>level))
 dir=Distance/$level
 mkdir -p "$dir"
 magick noc-albedo.tga -alpha off -colorspace RGB -filter Box -resize "${n}x${n}" -colorspace sRGB -alpha on -depth 8 -type TrueColorAlpha -flip -orient BottomLeft -compress None "$dir/noc-albedo.tga"
 for key in normal finish;do
  magick "noc-$key.tga" -channel RGBA -separate -filter Box -resize "${n}x${n}" -channel RGBA -combine -depth 8 -type TrueColorAlpha -flip -orient BottomLeft -compress None "$dir/noc-$key.tga"
 done
done
