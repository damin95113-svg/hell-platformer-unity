// Turns the engine capture (proj/shots/cap.png + cap_depth.png, scale 1) into transparent strips, the manifest and a 4x contact sheet.
// usage: node export.mjs   (after: shot.mjs index.html --out shots/cap.png --view final,depth --scale 1 --gpu swiftshader)
import path from 'node:path';
import fs from 'node:fs';
import { fileURLToPath } from 'node:url';
import { Img } from './lib.mjs';

const HERE = path.dirname(fileURLToPath(import.meta.url));
const ART = path.resolve(HERE, '../../Assets/Resources/Art');
const SLOT = 44;
const KINDS = [['imp', 24, 24], ['bat', 24, 24], ['archer', 24, 24], ['hound', 32, 24], ['mage', 24, 24], ['eye', 24, 24], ['brute', 40, 40], ['slime', 24, 24]];
const FLY = new Set(['bat', 'mage']);

const fin = Img.load(path.join(HERE, 'proj/shots/cap.png')), dep = Img.load(path.join(HERE, 'proj/shots/cap_depth.png'));
if (fin.w !== 308 || fin.h !== 352) throw new Error(`capture is ${fin.w}x${fin.h}, expected 308x352 (scale 1)`);
// depth-keyed alpha: sky (black depth) = transparent, every figure px opaque
const key = new Img(fin.w, fin.h), bg = [...dep.d.subarray(0, 3)];   // frame corner (0,0) is always backdrop
for (let i = 0; i < fin.w * fin.h * 4; i += 4) {
  if (dep.d[i] === bg[0] && dep.d[i + 1] === bg[1] && dep.d[i + 2] === bg[2]) continue;   // the backdrop's depth (or sky) = transparent
  key.d.set(fin.d.subarray(i, i + 3), i); key.d[i + 3] = 255;
}

const lines = ['# minions: name cellW cellH [c]; default pivot bottom-centre (feet on the bottom row). _move x4 loop, _atk x3 = wind-up, strike, recover.',
  '# bat and mage are flyers: bodies hover mid-cell with the same bottom-centre pivot. eye is stationary (its _move is an idle sway + blink).'];
const sheets = [];
let problems = 0;
KINDS.forEach(([k, cw, ch], row) => {
  for (const [mode, from, n] of [['move', 0, 4], ['atk', 4, 3]]) {
    const s = new Img(cw * n, ch);
    const stats = [];
    for (let f = 0; f < n; f++) {
      const x0 = (from + f) * SLOT + 2, y0 = row * SLOT + 2;
      // the slot margin must be empty, or the cell clips the figure
      for (let y = row * SLOT; y < row * SLOT + SLOT; y++) for (let x = (from + f) * SLOT; x < (from + f) * SLOT + SLOT; x++) {
        const inside = x >= x0 && x < x0 + cw && y >= y0 && y < y0 + ch;
        if (!inside && key.alpha(x, y)) { problems++; console.log(`CLIP ${k}_${mode}${f} px outside the cell at ${x - x0},${y - y0}`); break; }
      }
      let minx = 99, maxx = -1, miny = 99, maxy = -1;
      for (let y = 0; y < ch; y++) for (let x = 0; x < cw; x++) {
        const i = ((y0 + y) * fin.w + x0 + x) * 4;
        if (!key.d[i + 3]) continue;
        s.d.set(key.d.subarray(i, i + 4), (y * s.w + f * cw + x) * 4);
        minx = Math.min(minx, x); maxx = Math.max(maxx, x); miny = Math.min(miny, y); maxy = Math.max(maxy, y);
      }
      stats.push(`${f}:x${minx}-${maxx} y${miny}-${maxy}`);
      if (!FLY.has(k) && maxy !== ch - 1) { problems++; console.log(`FEET ${k}_${mode}${f} lowest px row ${maxy}, cell bottom ${ch - 1}`); }
    }
    console.log(`${k}_${mode} ${cw}x${ch} x${n}  ${stats.join(' ')}`);
    s.save(path.join(ART, `${k}_${mode}.png`));
    lines.push(`${k}_${mode} ${cw} ${ch}`);
    sheets.push([`${k}_${mode}`, s, cw, ch, n]);
  }
});
fs.writeFileSync(path.join(ART, 'sheets_minions.txt'), lines.join('\n') + '\n');

// contact: every strip at 4x on dark wine, one row per creature (move then atk), cell borders faint
const SC = 4, GAP = 4;
const rowsH = KINDS.map(([, , ch]) => ch * SC + GAP * 2);
const cw7 = Math.max(...KINDS.map(([, cw]) => cw * 7 * SC + GAP * 3));
const C = new Img(cw7, rowsH.reduce((a, b) => a + b, 0));
C.rect(0, 0, C.w, C.h, 0x2a0f1c);
let cy = 0;
KINDS.forEach(([k, cw, ch], row) => {
  let cx = GAP;
  for (const mode of ['move', 'atk']) {
    const [, s, , , n] = sheets.find((e) => e[0] === `${k}_${mode}`);
    for (let f = 0; f < n; f++) C.rect(cx + f * cw * SC, cy + GAP, cw * SC, ch * SC, (f & 1) ? 0x2e1020 : 0x260c1a);
    C.blit(s.scaled(SC), cx, cy + GAP);
    cx += n * cw * SC + GAP;
  }
  cy += rowsH[row];
});
C.save(path.join(HERE, 'contact.png'));
console.log(`export: ${sheets.length} strips -> ${ART}; contact ${C.w}x${C.h}; problems ${problems}`);
