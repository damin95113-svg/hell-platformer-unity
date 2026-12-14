// Capture the pixelcore scenes, key by depth, cut the deliverables, write manifest, contact sheet and mocks.
//   node export.mjs [shoot]   (without "shoot" it reuses the captures in hell/shots/cap)
import fs from 'node:fs';
import path from 'node:path';
import { execFileSync } from 'node:child_process';
import { Img } from './lib.mjs';
import { fileURLToPath } from 'node:url';

const HERE = path.dirname(fileURLToPath(import.meta.url));
const S = path.resolve(HERE, '../../../_vendor/pixelcore/skills/pixelcore');
const PROJ = path.join(HERE, 'hell'), CAP = path.join(PROJ, 'shots', 'cap');
const OUT = path.resolve(HERE, '../../Assets/Resources/Art');
fs.mkdirSync(CAP, { recursive: true }); fs.mkdirSync(OUT, { recursive: true });

const shot = (q, name, views = 'final,depth') => {
  if (!process.argv.includes('shoot') && fs.existsSync(path.join(CAP, name + '.png'))) return;
  execFileSync('node', [path.join(S, 'scripts/shot.mjs'), `index.html?${q}`, '--out', path.join(CAP, name + '.png'), '--view', views, '--strict'],
    { cwd: PROJ, stdio: 'inherit', env: { ...process.env, PX_PORT: '8444', PX_GPU: 'gl' } });
};
const load = (n) => Img.load(path.join(CAP, n + '.png'));
/** crop, keyed by the depth view (black = sky = transparent) when keyed */
function cut(name, x, y, w, h, keyed) {
  const f = load(name), d = keyed ? load(name + '_depth') : null, o = new Img(w, h);
  for (let j = 0; j < h; j++) for (let i = 0; i < w; i++) {
    const k = ((y + j) * f.w + x + i) * 4, q = (j * w + i) * 4;
    if (d && d.d[k] + d.d[k + 1] + d.d[k + 2] === 0) continue;
    o.d[q] = f.d[k]; o.d[q + 1] = f.d[k + 1]; o.d[q + 2] = f.d[k + 2]; o.d[q + 3] = 255;
  }
  return o;
}
const notes = [];
/** the bg crop must continue across its own right edge: frame col 720 (what follows col 479) equals crop col 0 */
function seam(name, keyed) {
  const a = cut(name, 240, 0, 1, 270, keyed), b = cut(name, 720, 0, 1, 270, keyed);
  let bad = 0; for (let k = 0; k < a.d.length; k++) if (a.d[k] !== b.d[k]) bad++;
  notes.push(`${name}: seam mismatch ${bad} bytes`);
}

const sheets = [];
const save = (name, img, cw, ch) => { img.save(path.join(OUT, name + '.png')); sheets.push([name, img, cw, ch]); };

for (const n of [1, 2, 3]) {
  shot(`mode=bg&theme=${n}&only=0`, `bg${n}_0`, 'final');
  shot(`mode=bg&theme=${n}&only=1`, `bg${n}_1`);
  shot(`mode=bg&theme=${n}&only=2`, `bg${n}_2`);
  shot(`mode=tiles&theme=${n}`, `tiles${n}`);
  save(`bg_${n}_0`, cut(`bg${n}_0`, 240, 0, 480, 270, false), 480, 270); seam(`bg${n}_0`, false);
  for (const k of [1, 2]) { save(`bg_${n}_${k}`, cut(`bg${n}_${k}`, 240, 0, 480, 270, true), 480, 270); seam(`bg${n}_${k}`, true); }
  const t = new Img(256, 16);
  for (let i = 0; i < 16; i++) t.blit(cut(`tiles${n}`, 8 + i * 24, 40, 16, 16, true), i * 16, 0);
  save(`tiles_${n}`, t, 16, 16);
}
shot('mode=title', 'title', 'final');
save('title', cut('title', 0, 0, 480, 270, false), 480, 270);

fs.writeFileSync(path.join(OUT, 'sheets_world.txt'), [
  '# world art (pixelcore scenes, lit; tiles + parallax + title). tiles index: 0 fill,1 top,2 TL,3 TR,4 L,5 R,6 bottom,7 BL,8 BR,9 plat mid,10 plat L,11 plat R,12 spikes,13-14 fill var,15 top var',
  'tiles_1 16 16', 'tiles_2 16 16', 'tiles_3 16 16',
  ...[1, 2, 3].flatMap((n) => [0, 1, 2].map((k) => `bg_${n}_${k} 480 270`)), 'title 480 270', ''].join('\n'));

// ---- contact sheet 4x on dark wine ----
{
  const SC = 4, PAD = 16, rows = [];
  let w = 0, h = PAD;
  for (const [name, img] of sheets) { const sc = img.w > 300 ? 2 : SC; rows.push([img, sc, h]); h += img.h * sc + PAD; w = Math.max(w, img.w * sc + PAD * 2); }
  const c = new Img(w, h); c.rect(0, 0, w, h, 0x2a0f1c);
  for (const [img, sc, y] of rows) {
    for (let j = 0; j < img.h * sc; j++) for (let i = 0; i < img.w * sc; i++) if (((i >> 4) + (j >> 4)) & 1) c.set(PAD + i, y + j, 0x3b1220);
    c.blit(img.scaled(sc), PAD, y);
  }
  c.save(path.join(HERE, 'contact.png'));
}

// ---- test room mocks: 30x17 tiles over the three layers (shifted to show the wrap seam), at 2x ----
const ROOM = [
  '..............................',
  '..............................',
  '..............................',
  '..............................',
  '.......<==>...................',
  '.....................<===>....',
  '..............................',
  '[TTTU]...........<=>.......[TT',
  'LFFFFR.....................LFF',
  'LFaFFR.........[TTTTUT]....LFF',
  'lBBBBr.........LFFFFbFR....LaF',
  '...............lBBBBBBr....LFF',
  '..............................',
  '[TTTTTTUTT]^^^^^^[TTTTTTTUTTTT',
  'LFFFbFFFFFTTTTTTTFFFaFFFFFFbFF',
  'LFFaFFFFFFFFFFbFFFFFFFFFaFFFFF',
  'LFFFFFFbFFFFFFFFFFFFFFFFFFFFFF',
];
const MAP = { F: 0, T: 1, '[': 2, ']': 3, L: 4, R: 5, B: 6, l: 7, r: 8, '=': 9, '<': 10, '>': 11, '^': 12, a: 13, b: 14, U: 15 };
for (const n of [1, 2, 3]) {
  const m = new Img(480, 270), tiles = Img.load(path.join(OUT, `tiles_${n}.png`));
  [[0, 0], [1, 173], [2, 311]].forEach(([k, sh]) => { const b = Img.load(path.join(OUT, `bg_${n}_${k}.png`)); m.blit(b, -sh, 0); m.blit(b, 480 - sh, 0); });
  ROOM.forEach((row, j) => [...row].forEach((ch, i) => {
    const t = MAP[ch]; if (t === undefined) return;
    const cell = new Img(16, 16); cell.blit(tiles, -t * 16, 0); m.blit(cell, i * 16, j * 16 - 2);
  }));
  m.scaled(2).save(path.join(HERE, `mock_${n}.png`));
}
console.log(notes.join('\n'));
