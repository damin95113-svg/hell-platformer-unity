// Cut the captured atlas (shots/atlas.png + atlas_depth.png) into strips: alpha from depth (0 = empty), hard 0/255,
// 1 px #14090e outline on sheets flagged in atlas.mjs, then strips + manifest to Assets/Resources/Art and a 4x contact sheet.
import fs from 'node:fs';
import path from 'node:path';
import { encodePNG, decodePNG } from '../../../../_vendor/pixelcore/skills/pixelcore/scripts/lib/png.mjs';
import { layout, GAP, HELL_IDS, CURSE_IDS, RELIC_IDS } from './atlas.mjs';

import { fileURLToPath } from 'node:url';
const here = path.dirname(fileURLToPath(import.meta.url));
const ART = path.resolve(here, '../../../Assets/Resources/Art');
const load = (f) => decodePNG(fs.readFileSync(path.join(here, f)));
const fin = load('shots/atlas.png'), dep = load('shots/atlas_depth.png'), L = layout();
if (fin.width !== L.w || fin.height !== L.h) throw new Error(`atlas is ${fin.width}x${fin.height}, layout says ${L.w}x${L.h}`);
const OUT = [0x14, 0x09, 0x0e];

fs.mkdirSync(ART, { recursive: true });
const made = [];
for (const s of L.sheets) {
  const w = s.cw * s.n, h = s.ch, d = new Uint8Array(w * h * 4);
  for (let f = 0; f < s.n; f++) {
    const ox = s.x + f * (s.cw + GAP);
    const on = (x, y) => { const i = ((s.y + y) * L.w + ox + x) * 4; return dep.data[i] + dep.data[i + 1] + dep.data[i + 2] > 0; };
    for (let y = 0; y < h; y++) for (let x = 0; x < s.cw; x++) {
      const o = (y * w + f * s.cw + x) * 4, i = ((s.y + y) * L.w + ox + x) * 4;
      if (on(x, y)) { d.set(fin.data.subarray(i, i + 3), o); d[o + 3] = 255; }
      else if (s.ol && [[1, 0], [-1, 0], [0, 1], [0, -1]].some(([a, b]) => x + a >= 0 && x + a < s.cw && y + b >= 0 && y + b < h && on(x + a, y + b))) { d.set(OUT, o); d[o + 3] = 255; }
    }
  }
  // self-check: nothing painted on a cell's border when it is outlined (the outline would be cut off)
  if (s.ol) for (let f = 0; f < s.n; f++) for (let y = 0; y < h; y++) for (let x = 0; x < s.cw; x++) {
    if ((x === 0 || y === 0 || x === s.cw - 1 || y === h - 1)) { const o = (y * w + f * s.cw + x) * 4; if (d[o + 3] && (d[o] !== OUT[0] || d[o + 1] !== OUT[1] || d[o + 2] !== OUT[2])) { console.warn(`edge px: ${s.name}[${f}] at ${x},${y}`); y = h; break; } }
  }
  fs.writeFileSync(path.join(ART, s.name + '.png'), encodePNG({ width: w, height: h, data: d }, { alpha: true }));
  made.push({ ...s, w, h, d });
}

const man = ['# sheets_items: name cellW cellH [c]  (c = centre pivot, else bottom-centre)',
  '# icon_relic order: ' + RELIC_IDS.join(' '),
  '# icon_hell order: ' + HELL_IDS.join(' '),
  '# icon_curse order: ' + CURSE_IDS.join(' '),
  ...made.map((s) => `${s.name} ${s.cw} ${s.ch}${s.c ? ' c' : ''}`)];
fs.writeFileSync(path.join(ART, 'sheets_items.txt'), man.join('\n') + '\n');

// contact sheet: 4x, dark wine ground, one sheet per row-shelf, thin gold tick between frames
const Z = 4, P = 8, MAXW = Math.max(1800, ...made.map((s) => s.w * Z + 2 * P)); let x = P, y = P, rowH = 0; const at = [];
for (const s of made) { if (x + s.w * Z + P > MAXW) { x = P; y += rowH + P; rowH = 0; } at.push([s, x, y]); x += s.w * Z + P; rowH = Math.max(rowH, s.h * Z); }
const CW = MAXW, CH = y + rowH + P, c = new Uint8Array(CW * CH * 4);
for (let i = 0; i < CW * CH; i++) c.set([0x3b, 0x12, 0x20, 255], i * 4);
for (const [s, px, py] of at) for (let j = 0; j < s.h * Z; j++) for (let i = 0; i < s.w * Z; i++) {
  const o = ((py + j) * CW + px + i) * 4, k = ((j / Z | 0) * s.w + (i / Z | 0)) * 4;
  if (s.d[k + 3]) c.set(s.d.subarray(k, k + 3), o); else if ((i / Z | 0) % s.cw === 0 && j % 8 < 2) c.set([0xa8, 0x74, 0x2a], o);
  else c.set((((i >> 4) + (j >> 4)) & 1) ? [0x2a, 0x0f, 0x1c] : [0x33, 0x10, 0x1e], o);
}
fs.writeFileSync(path.resolve(here, '../contact.png'), encodePNG({ width: CW, height: CH, data: c }, { alpha: true }));
console.log(`post: ${made.length} sheets, ${made.reduce((a, s) => a + s.n, 0)} frames -> ${ART}; contact ${CW}x${CH}`);
