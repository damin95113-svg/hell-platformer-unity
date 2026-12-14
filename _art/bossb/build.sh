#!/bin/sh
# shoot the page (software GL: hardware composite fails to link on this machine) and pack strips + contact sheet
S="C:/Users/User/Documents/다민/_vendor/pixelcore/skills/pixelcore"
export CHROME="C:/Program Files/Google/Chrome/Application/chrome.exe" PX_PORT=8117 PX_GPU=swiftshader
cd "$(dirname "$0")/bosses" && node "$S/scripts/shot.mjs" index.html --out shots/cap.png --view final,depth --strict >../shot.log && tail -1 ../shot.log && cd .. && node pack.mjs bosses/shots/cap.png bosses/shots/cap_depth.png
