// zoom.mjs <sheet> <frame> <cell> : 8x zoom of one frame to zoom.png
import fs from 'node:fs';
import { decodePNG, encodePNG } from 'file:///C:/Users/User/Documents/%EB%8B%A4%EB%AF%BC/_vendor/pixelcore/skills/pixelcore/scripts/lib/png.mjs';
const [, , sheet, fr, cell] = process.argv, C = +cell, a = decodePNG(fs.readFileSync(`../../Assets/Resources/Art/${sheet}.png`)), S = 8;
const o = { width: C * S, height: C * S, data: new Uint8Array(C * S * C * S * 4) };
for (let y = 0; y < C * S; y++) for (let x = 0; x < C * S; x++) { const i = ((y / S | 0) * a.width + (x / S | 0) + fr * C) * 4, j = (y * C * S + x) * 4; o.data.set(a.data[i + 3] ? a.data.subarray(i, i + 4) : [60, 30, 40, 255], j); }
fs.writeFileSync('zoom.png', encodePNG(o));
