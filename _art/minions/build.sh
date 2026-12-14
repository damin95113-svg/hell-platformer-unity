#!/bin/sh
# capture the engine page at 1x (final + depth) and export strips, manifest and contact sheet
S="C:/Users/User/Documents/다민/_vendor/pixelcore/skills/pixelcore"
export CHROME="C:/Program Files/Google/Chrome/Application/chrome.exe" PX_PORT=8557
cd "$(dirname "$0")/proj" && node "$S/scripts/serve.mjs" --port $PX_PORT --detach >/dev/null && \
node "$S/scripts/shot.mjs" index.html --out shots/cap.png --view final,depth --scale 1 --gpu swiftshader --strict | tail -2 && \
cd .. && node export.mjs
