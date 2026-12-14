// pack: page capture (final + depth) -> transparent strips (depth-keyed, hard alpha), manifest, 4x contact sheet.
// usage: node pack.mjs <final.png> <depth.png>
import fs from 'node:fs';
import path from 'node:path';
import { decodePNG, encodePNG } from 'file:///C:/Users/User/Documents/%EB%8B%A4%EB%AF%BC/_vendor/pixelcore/skills/pixelcore/scripts/lib/png.mjs';

import { fileURLToPath } from 'node:url';
const HERE = path.dirname(fileURLToPath(import.meta.url));
const ART = path.resolve(HERE, '../../Assets/Resources/Art');
const fin = decodePNG(fs.readFileSync(process.argv[2])), dep = decodePNG(fs.readFileSync(process.argv[3]));
const W = fin.width, CELL = 100, FOOT = 90;
const BOSSES = [['stolas', 64], ['barbatos', 64], ['gremory', 64], ['belial', 64], ['angel', 80]];
const on = (x, y) => { const i = (y * W + x) * 4; return dep.data[i] + dep.data[i + 1] + dep.data[i + 2] > 0; };

const strip = (n, C) => ({ width: C * n, height: C, data: new Uint8Array(C * n * C * 4) });
const manifest = ['# bossb sheets: name cellW cellH (bottom-centre pivot: feet on the bottom row, centred in x)'];
const rows = [];
let report = [];
for (let r = 0; r < BOSSES.length; r++) {
  const [id, C] = BOSSES[r];
  // one vertical offset for the whole boss: its lowest px across the 4 frames sits on the cell's bottom row
  let maxY = 0;
  for (let c = 0; c < 4; c++) for (let y = 0; y < CELL; y++) for (let x = 0; x < CELL; x++) if (on(c * CELL + x, r * CELL + y)) maxY = Math.max(maxY, y);
  // centred in x on the idle frames' drawn box (the attack frames may reach forward from there)
  let x0 = CELL, x1 = 0;
  for (let c = 0; c < 2; c++) for (let y = 0; y < CELL; y++) for (let x = 0; x < CELL; x++) if (on(c * CELL + x, r * CELL + y)) { x0 = Math.min(x0, x); x1 = Math.max(x1, x); }
  const top = maxY - C + 1, left = Math.round((x0 + x1 + 1) / 2 - C / 2);
  const idle = strip(2, C), atk = strip(2, C);
  let clipped = 0, strays = 0; const sides = new Set();
  for (let c = 0; c < 4; c++) {
    const out = c < 2 ? idle : atk, ox = (c % 2) * C;
    for (let y = 0; y < CELL; y++) for (let x = 0; x < CELL; x++) {
      const gx = c * CELL + x, gy = r * CELL + y;
      if (!on(gx, gy)) continue;
      const cx = x - left, cy = y - top;
      if (cx < 0 || cy < 0 || cx >= C || cy >= C) { clipped++; sides.add(`f${c}${cx < 0 ? 'L' : cx >= C ? 'R' : ''}${cy < 0 ? 'T' : cy >= C ? 'B' : ''}`); continue; }
      const si = (gy * W + gx) * 4, di = (cy * out.width + ox + cx) * 4;
      out.data.set(fin.data.subarray(si, si + 3), di); out.data[di + 3] = 255;
    }
    // stray px: an opaque px with no opaque 8-neighbour in its own cell
    for (let y = 0; y < C; y++) for (let x = 0; x < C; x++) {
      const a = (xx, yy) => xx >= 0 && yy >= 0 && xx < C && yy < C && out.data[(yy * out.width + ox + xx) * 4 + 3] > 0;
      if (a(x, y) && !a(x - 1, y) && !a(x + 1, y) && !a(x, y - 1) && !a(x, y + 1) && !a(x - 1, y - 1) && !a(x + 1, y - 1) && !a(x - 1, y + 1) && !a(x + 1, y + 1)) { out.data[(y * out.width + ox + x) * 4 + 3] = 0; strays++; }
    }
  }
  // lone px cleanup: an inner px whose colour none of its 8 neighbours shares takes the colour most of them have
  // (form-tone speckle from the light march); heaven/accent colours and the outline are kept as drawn
  const KEEP = new Set([0xffffff, 0xffe9a8, 0xf4c15a, 0xc89a48, 0x9be7ff, 0x14090e, 0xc0303a]);
  let lone = 0;
  for (const out of [idle, atk]) {
    const src = Uint8Array.from(out.data), w = out.width, col = (x, y) => (x < 0 || y < 0 || x >= w || y >= C || !src[(y * w + x) * 4 + 3]) ? -1 : (src[(y * w + x) * 4] << 16) | (src[(y * w + x) * 4 + 1] << 8) | src[(y * w + x) * 4 + 2];
    for (let y = 0; y < C; y++) for (let x = 0; x < w; x++) {
      const v = col(x, y); if (v < 0 || KEEP.has(v)) continue;
      const cnt = new Map(); let same = 0, empty = 0;
      for (let j = -1; j <= 1; j++) for (let i = -1; i <= 1; i++) { if (!i && !j) continue; const n = col(x + i, y + j); if (n < 0) empty++; else if (n === v) same++; else cnt.set(n, (cnt.get(n) || 0) + 1); }
      if (same || empty) continue;
      let best = -1, bn = 0; for (const [k, m] of cnt) if (m > bn && k !== 0x14090e) { best = k; bn = m; }
      if (bn >= 3) { const di = (y * w + x) * 4; out.data[di] = best >> 16; out.data[di + 1] = (best >> 8) & 255; out.data[di + 2] = best & 255; lone++; }
    }
  }
  fs.writeFileSync(path.join(ART, `boss_${id}_idle.png`), encodePNG(idle, { alpha: true }));
  fs.writeFileSync(path.join(ART, `boss_${id}_atk.png`), encodePNG(atk, { alpha: true }));
  manifest.push(`boss_${id}_idle ${C} ${C}`, `boss_${id}_atk ${C} ${C}`);
  report.push(`${id}: cell ${C}, ground row in work cell ${maxY} (expect ${FOOT}), idle width ${x1 - x0 + 1}, left ${left}, clipped ${clipped} px ${[...sides].join(' ')}, strays removed ${strays}, lone px smoothed ${lone}`);
  rows.push(idle, atk);
}
fs.writeFileSync(path.join(ART, 'sheets_bossb.txt'), manifest.join('\n') + '\n');

// contact sheet: each boss's idle + atk side by side (4 frames), 4x, dark wine ground, 4 px gaps (at 1x)
const S = 4, G = 4, cw = Math.max(...BOSSES.map(([, C]) => 4 * C + 3 * G)) + 2 * G;
const ch = BOSSES.reduce((s, [, C]) => s + C + G, G);
const sheet = { width: cw * S, height: ch * S, data: new Uint8Array(cw * S * ch * S * 4) };
for (let i = 0; i < sheet.data.length; i += 4) sheet.data.set([0x2a, 0x0f, 0x1c, 255], i);
let yy = G;
for (let r = 0; r < BOSSES.length; r++) {
  const C = BOSSES[r][1];
  for (let f = 0; f < 4; f++) {
    const src = rows[r * 2 + (f >> 1)], sx0 = (f & 1) * C, dx0 = G + f * (C + G);
    for (let y = 0; y < C; y++) for (let x = 0; x < C; x++) {
      const si = (y * src.width + sx0 + x) * 4;
      const col = src.data[si + 3] ? [src.data[si], src.data[si + 1], src.data[si + 2], 255] : ((x + y) % 2 ? null : null);
      if (!col) continue;
      for (let j = 0; j < S; j++) for (let k = 0; k < S; k++) sheet.data.set(col, (((yy + y) * S + j) * sheet.width + (dx0 + x) * S + k) * 4);
    }
    // cell frame: a faint line at the cell's bottom row and edges (outside the cell) so the feet line reads
    for (let x = -1; x <= C; x++) for (let k = 0; k < S; k++) sheet.data.set([0x5a, 0x18, 0x28, 255], (((yy + C) * S) * sheet.width + (dx0 + x) * S + k) * 4);
  }
  yy += C + G;
}
fs.writeFileSync(path.join(HERE, 'contact.png'), encodePNG(sheet));
console.log(report.join('\n'));
