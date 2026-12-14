// Level device sprites (moving platform, crumbling platform, flame nozzle, flame column) -> Assets/Resources/Art.
// Pure Node: zlib PNG encoder, no deps. Run: node _art/devices/make.mjs
import fs from 'node:fs';
import path from 'node:path';
import zlib from 'node:zlib';
import { fileURLToPath } from 'node:url';

const HERE = path.dirname(fileURLToPath(import.meta.url));
const OUT = path.join(HERE, '../../Assets/Resources/Art');
const META = path.join(OUT, 'altar.png.meta'); // import settings template (point filter, no mips)

const C = {
  ink: 0x14090e, iron0: 0x22242c, iron1: 0x3e424c, iron2: 0x646a76,
  crim0: 0x3b1220, crim1: 0x5e1a2e, crim2: 0x8a2a40, crim3: 0xb44a5c,
  gold0: 0xa8822a, gold1: 0xe8c15a, gold2: 0xfaeaa8,
  red: 0xd0283a, orange: 0xf08020, yellow: 0xffd040, white: 0xfff4c0,
};

function img(w, h) { return { w, h, d: new Uint8Array(w * h * 4) }; }
function set(m, x, y, c) {
  if (x < 0 || y < 0 || x >= m.w || y >= m.h || c == null) return;
  const i = (y * m.w + x) * 4; m.d[i] = c >> 16 & 255; m.d[i + 1] = c >> 8 & 255; m.d[i + 2] = c & 255; m.d[i + 3] = 255;
}
function clear(m, x, y) { if (x >= 0 && y >= 0 && x < m.w && y < m.h) m.d[(y * m.w + x) * 4 + 3] = 0; }
function strip(frames) { // frames side by side
  const fw = frames[0].w, s = img(fw * frames.length, frames[0].h);
  frames.forEach((f, k) => { for (let y = 0; y < f.h; y++) for (let x = 0; x < fw; x++) { const i = (y * fw + x) * 4, j = (y * s.w + k * fw + x) * 4; s.d.set(f.d.subarray(i, i + 4), j); } });
  return s;
}

const CRC = new Int32Array(256).map((_, n) => { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; return c; });
const crc = (b) => { let c = -1; for (const v of b) c = CRC[(c ^ v) & 255] ^ (c >>> 8); return (c ^ -1) >>> 0; };
function chunk(type, data) {
  const t = Buffer.from(type), len = Buffer.alloc(4), cr = Buffer.alloc(4);
  len.writeUInt32BE(data.length); cr.writeUInt32BE(crc(Buffer.concat([t, data])));
  return Buffer.concat([len, t, data, cr]);
}
function png(m) {
  const hdr = Buffer.alloc(13); hdr.writeUInt32BE(m.w, 0); hdr.writeUInt32BE(m.h, 4); hdr[8] = 8; hdr[9] = 6;
  const raw = Buffer.alloc((m.w * 4 + 1) * m.h);
  for (let y = 0; y < m.h; y++) Buffer.from(m.d.buffer, y * m.w * 4, m.w * 4).copy(raw, y * (m.w * 4 + 1) + 1);
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', hdr), chunk('IDAT', zlib.deflateSync(raw)), chunk('IEND', Buffer.alloc(0))]);
}
function save(name, m) {
  fs.writeFileSync(path.join(OUT, name + '.png'), png(m));
  const meta = path.join(OUT, name + '.png.meta');
  if (!fs.existsSync(meta)) { // copy the house import settings with a fresh guid
    const guid = [...crypto.getRandomValues(new Uint8Array(16))].map((b) => b.toString(16).padStart(2, '0')).join('');
    fs.writeFileSync(meta, fs.readFileSync(META, 'utf8').replace(/guid: [0-9a-f]+/, 'guid: ' + guid));
  }
  console.log(name, m.w + 'x' + m.h);
}

// iron slab with crimson lip and gold rivets (y = 0 is the top row in PNG space)
function slab(w) {
  const m = img(w, 8);
  const rows = [C.crim3, C.crim2, C.iron2, C.iron1, C.iron1, C.iron0, C.crim0, C.ink];
  for (let y = 0; y < 8; y++) for (let x = 0; x < w; x++) set(m, x, y, rows[y]);
  for (let y = 1; y < 8; y++) { set(m, 0, y, C.ink); set(m, w - 1, y, C.ink); }
  for (let x = 4; x < w - 2; x += 8) { set(m, x, 3, C.gold1); set(m, x, 4, C.gold0); set(m, x - 1, 3, C.gold2); }
  return m;
}

// moving platform 48x8
save('dev_plat', slab(48));

// crumbling platform 16x8: intact, cracked, breaking
const c0 = slab(16), c1 = slab(16), c2 = slab(16);
[[7, 1], [7, 2], [8, 3], [8, 4], [7, 5], [6, 6]].forEach(([x, y]) => { set(c1, x, y, C.ink); set(c2, x, y, C.ink); });
[[3, 2], [3, 3], [2, 4], [12, 3], [13, 4], [13, 5]].forEach(([x, y]) => set(c2, x, y, C.ink));
[[0, 0], [1, 0], [15, 0], [15, 1], [0, 7], [1, 7], [2, 7], [14, 7], [15, 7], [9, 7]].forEach(([x, y]) => clear(c2, x, y));
save('dev_crumble', strip([c0, c1, c2]));

// flame nozzle 16x16: frame 0 cold, frame 1 glowing (warning)
function nozzle(hot) {
  const m = img(16, 16);
  for (let y = 4; y < 16; y++) for (let x = 1; x < 15; x++) set(m, x, y, y < 6 ? C.iron2 : y > 13 ? C.iron0 : C.iron1);
  for (let y = 4; y < 16; y++) { set(m, 1, y, C.ink); set(m, 14, y, C.ink); }
  for (let x = 4; x < 12; x++) { set(m, x, 2, C.ink); set(m, x, 3, C.iron2); } // muzzle
  for (let x = 5; x < 11; x++) set(m, x, 2, hot ? (x % 2 ? C.yellow : C.orange) : C.crim1); // vent slot
  for (let x = 4; x < 12; x++) set(m, x, 8, C.crim2);
  for (let x = 4; x < 12; x++) set(m, x, 9, hot ? C.red : C.crim0);
  [[3, 6], [12, 6], [3, 12], [12, 12]].forEach(([x, y]) => { set(m, x, y, C.gold1); set(m, x - 1, y - 1, C.gold2); });
  return m;
}
save('dev_nozzle', strip([nozzle(false), nozzle(true)]));

// flame column 16x48, 4 looping frames: white-yellow core, orange body, red fringe, tapered tip
const fl = [];
for (let f = 0; f < 4; f++) {
  const m = img(16, 48);
  for (let y = 0; y < 48; y++) {
    const up = 1 - y / 47; // 0 at the base, 1 at the tip
    const half = Math.max(0, 7 * (1 - up * up * .7) + 1.2 * Math.sin(y * .55 + f * 1.6));
    const cx = 7.5 + Math.sin(y * .3 + f * 1.1) * up * 1.5;
    for (let x = 0; x < 16; x++) {
      const d = Math.abs(x - cx) / Math.max(half, .01);
      if (d > 1) continue;
      set(m, x, y, d < .3 && up < .6 ? C.white : d < .55 ? C.yellow : d < .8 ? C.orange : C.red);
    }
  }
  fl.push(m);
}
save('dev_flame', strip(fl));
