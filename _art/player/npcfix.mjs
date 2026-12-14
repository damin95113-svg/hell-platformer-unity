// NPC strips must stay as delivered in pass 1 (cut from the final view): re-cut them from round 7's capture.
import { Img } from './lib.mjs';
import { CELLS } from './sheet/layout.js';
const fin = Img.load('sheet/shots/rounds/r07/final.png'), dep = Img.load('sheet/shots/rounds/r07/depth.png');
const cur = Img.load('sheet/shots/cap_depth.png');
const key = (im, x, y) => { const i = (y * im.w + x) * 4; return im.d[i] === im.d[0] && im.d[i + 1] === im.d[1] && im.d[i + 2] === im.d[2]; };
for (const name of ['npc_broker', 'npc_orobas']) {
  const cs = CELLS.filter((c) => c.sheet === name), c0 = cs[0], W = c0.w * cs.length + 4 * (cs.length - 1);
  // find where this strip's mask sits in the old capture
  let best = null;
  for (let oy = 0; oy + c0.h <= dep.h && !best; oy++) for (let ox = 0; ox + W <= dep.w && !best; ox++) {
    let ok = true;
    for (let y = 0; y < c0.h && ok; y += 1) for (let x = 0; x < W; x += 1) if (key(dep, ox + x, oy + y) !== key(cur, c0.x + x, c0.y + y)) { ok = false; break; }
    if (ok) best = [ox, oy];
  }
  if (!best) { console.log(name, 'NOT FOUND'); continue; }
  const out = new Img(c0.w * cs.length, c0.h);
  cs.forEach((c, k) => { for (let y = 0; y < c.h; y++) for (let x = 0; x < c.w; x++) { const sx = best[0] + k * (c.w + 4) + x, sy = best[1] + y; if (key(dep, sx, sy)) continue; const i = (sy * fin.w + sx) * 4, j = (y * out.w + k * c.w + x) * 4; out.d.set(fin.d.subarray(i, i + 3), j); out.d[j + 3] = 255; } });
  out.save(`out/${name}_p1.png`); if (process.argv.includes('--deliver')) out.save(`../../Assets/Resources/Art/${name}.png`);
  console.log(name, 'found at', best);
}
