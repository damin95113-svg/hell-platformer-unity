// node zoom.mjs out.png scale a.png b.png ...: strips side by side (stacked), scaled, on dark wine, for looking
import fs from 'node:fs';
import { encodePNG, decodePNG } from '../../../../_vendor/pixelcore/skills/pixelcore/scripts/lib/png.mjs';
const [out, sc, ...files] = process.argv.slice(2), Z = +sc;
const imgs = files.map((f) => decodePNG(fs.readFileSync(f)));
const W = Math.max(...imgs.map((i) => i.width)) * Z, H = imgs.reduce((a, i) => a + i.height * Z + 4, 0);
const d = new Uint8Array(W * H * 4); for (let i = 0; i < W * H; i++) d.set([0x3b, 0x12, 0x20, 255], i * 4);
let y0 = 0;
for (const im of imgs) { for (let y = 0; y < im.height * Z; y++) for (let x = 0; x < im.width * Z; x++) { const k = ((y / Z | 0) * im.width + (x / Z | 0)) * 4; if (im.data[k + 3]) d.set(im.data.subarray(k, k + 3), ((y0 + y) * W + x) * 4); } y0 += im.height * Z + 4; }
fs.writeFileSync(out, encodePNG({ width: W, height: H, data: d }));
