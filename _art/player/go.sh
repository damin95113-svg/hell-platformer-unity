#!/bin/sh
# capture at 1x (final + depth) and cut; pass --deliver to write into Assets/Resources/Art
cd "$(dirname "$0")/sheet" && PX_PORT=8201 PX_GPU=swiftshader node "C:/Users/User/Documents/다민/_vendor/pixelcore/skills/pixelcore/scripts/shot.mjs" index.html --out shots/cap.png --view final,albedo,depth --strict | tail -2 && cd .. && node cut.mjs "$@"
