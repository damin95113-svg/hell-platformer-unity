// Pixel helpers following PixelCore's style rules: whole-px clusters, ramps of 3-5 steps per material,
// light computed from a form (height from the mask's distance field) with the key at the top-left, palette snap.
import { encodePNG, decodePNG } from 'file:///C:/Users/User/Documents/%EB%8B%A4%EB%AF%BC/_vendor/pixelcore/skills/pixelcore/scripts/lib/png.mjs';
import fs from 'node:fs';
import path from 'node:path';

export const hex = (h) => [(h >> 16) & 255, (h >> 8) & 255, h & 255];

// ---- master palette: ramps dark -> light ----
export const R = {
  ink: [0x0a0508, 0x14090e, 0x2a1a24, 0x443446, 0x665070],
  burg: [0x14090e, 0x3b1220, 0x5e1a2e, 0x8a2a40, 0xb44a5c],
  felt: [0x0c2a1a, 0x164530, 0x1f5a3a, 0x2a7048, 0x3a8a5a],
  gold: [0x5a3c10, 0xa8822a, 0xe8c15a, 0xfaeaa8],
  cream: [0x8a7c66, 0xb8aa8e, 0xd8ccb0, 0xf4ead2, 0xfffaf0],
  red: [0x4a0a14, 0x8a1626, 0xd0283a, 0xf06070],
  steel: [0x22242c, 0x3e424c, 0x646a76, 0x9aa0ac, 0xd4d8e0],
  wood: [0x2a140c, 0x4a2616, 0x6e3c22, 0x94582e, 0xb87a44],
  blue: [0x0e1a3e, 0x1e3a7a, 0x3a64b8, 0x6a9ae0, 0xb8d4f8],
  purple: [0x24103a, 0x44206a, 0x7040a0, 0xa070d0],
  skin: [0x3a1c14, 0x7a4630, 0xc08060, 0xe8b890, 0xf8dcc0],
  grey: [0x3a3a40, 0x6a6a72, 0x9a9aa2, 0xcacad0, 0xf4f4f6],
  green: [0x0c2a1a, 0x1f5a3a, 0x3a9a5a, 0x7ad08a],
  cyan: [0x104048, 0x2a8a98, 0x6ad0d8, 0xc0f4f4],
};
export const WHITE = 0xffffff;
export const INK = 0x14090e;
export const PALETTE = [...new Set([...Object.values(R).flat(), WHITE, INK])];

// ---- image ----
export class Img {
  constructor(w, h) { this.w = w; this.h = h; this.d = new Uint8Array(w * h * 4); }
  in(x, y) { return x >= 0 && y >= 0 && x < this.w && y < this.h; }
  set(x, y, c, a = 255) {
    x |= 0; y |= 0; if (!this.in(x, y) || c == null) return;
    const i = (y * this.w + x) * 4, [r, g, b] = hex(c);
    this.d[i] = r; this.d[i + 1] = g; this.d[i + 2] = b; this.d[i + 3] = a;
  }
  get(x, y) { if (!this.in(x, y)) return null; const i = (y * this.w + x) * 4; if (!this.d[i + 3]) return null; return (this.d[i] << 16) | (this.d[i + 1] << 8) | this.d[i + 2]; }
  alpha(x, y) { return this.in(x, y) ? this.d[(y * this.w + x) * 4 + 3] : 0; }
  clear(x, y) { if (this.in(x, y)) this.d.fill(0, (y * this.w + x) * 4, (y * this.w + x) * 4 + 4); }
  rect(x, y, w, h, c, a) { for (let j = y; j < y + h; j++) for (let i = x; i < x + w; i++) this.set(i, j, c, a); }
  blit(src, dx, dy, flipX = false) {
    for (let y = 0; y < src.h; y++) for (let x = 0; x < src.w; x++) {
      const sx = flipX ? src.w - 1 - x : x, i = (y * src.w + sx) * 4;
      if (!src.d[i + 3]) continue;
      const tx = dx + x, ty = dy + y; if (!this.in(tx, ty)) continue;
      const j = (ty * this.w + tx) * 4;
      if (src.d[i + 3] === 255 || !this.d[j + 3]) { this.d.set(src.d.subarray(i, i + 4), j); continue; }
      const a = src.d[i + 3] / 255;                               // src over dst
      for (let k = 0; k < 3; k++) this.d[j + k] = Math.round(src.d[i + k] * a + this.d[j + k] * (1 - a));
      this.d[j + 3] = Math.max(this.d[j + 3], src.d[i + 3]);
    }
  }
  scaled(s) {
    const o = new Img(this.w * s, this.h * s);
    for (let y = 0; y < o.h; y++) for (let x = 0; x < o.w; x++) {
      const i = ((y / s | 0) * this.w + (x / s | 0)) * 4; o.d.set(this.d.subarray(i, i + 4), (y * o.w + x) * 4);
    }
    return o;
  }
  save(file) {
    fs.mkdirSync(path.dirname(file), { recursive: true });
    fs.writeFileSync(file, encodePNG({ width: this.w, height: this.h, data: this.d }, { alpha: true }));
  }
  static load(file) { const p = decodePNG(fs.readFileSync(file)); const o = new Img(p.width, p.height); o.d.set(p.data); return o; }
}

// ---- masks ----
export class Mask {
  constructor(w, h) { this.w = w; this.h = h; this.m = new Uint8Array(w * h); }
  has(x, y) { return x >= 0 && y >= 0 && x < this.w && y < this.h && this.m[y * this.w + x] === 1; }
  put(x, y, v = 1) { x = Math.round(x); y = Math.round(y); if (x >= 0 && y >= 0 && x < this.w && y < this.h) this.m[y * this.w + x] = v; return this; }
  rect(x, y, w, h, v = 1) { for (let j = y; j < y + h; j++) for (let i = x; i < x + w; i++) this.put(i, j, v); return this; }
  // ellipse by pixel centres: (cx, cy) may be half-integers for even sizes
  ellipse(cx, cy, rx, ry, v = 1) {
    for (let y = 0; y < this.h; y++) for (let x = 0; x < this.w; x++) {
      const dx = (x + 0.5 - cx) / rx, dy = (y + 0.5 - cy) / ry; if (dx * dx + dy * dy <= 1.0) this.m[y * this.w + x] = v;
    }
    return this;
  }
  poly(pts, v = 1) {
    for (let y = 0; y < this.h; y++) for (let x = 0; x < this.w; x++) {
      const px = x + 0.5, py = y + 0.5; let ins = false;
      for (let i = 0, j = pts.length - 1; i < pts.length; j = i++) {
        const [xi, yi] = pts[i], [xj, yj] = pts[j];
        if ((yi > py) !== (yj > py) && px < ((xj - xi) * (py - yi)) / (yj - yi) + xi) ins = !ins;
      }
      if (ins) this.m[y * this.w + x] = v;
    }
    return this;
  }
  rows(x0, y0, rows, ch = '#') { rows.forEach((r, j) => [...r].forEach((c, i) => { if (c === ch) this.put(x0 + i, y0 + j); })); return this; }
  each(f) { for (let y = 0; y < this.h; y++) for (let x = 0; x < this.w; x++) if (this.m[y * this.w + x]) f(x, y); }
  count() { let n = 0; for (const v of this.m) n += v; return n; }
  // distance to the outside (chamfer 3-4, in px)
  dist() {
    const W = this.w, H = this.h, INF = 1e9, d = new Float32Array(W * H);
    for (let i = 0; i < W * H; i++) d[i] = this.m[i] ? INF : 0;
    const g = (x, y) => (x < 0 || y < 0 || x >= W || y >= H ? 0 : d[y * W + x]);
    for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const i = y * W + x; if (!d[i]) continue;
      d[i] = Math.min(d[i], g(x - 1, y) + 1, g(x, y - 1) + 1, g(x - 1, y - 1) + 1.4, g(x + 1, y - 1) + 1.4); }
    for (let y = H - 1; y >= 0; y--) for (let x = W - 1; x >= 0; x--) { const i = y * W + x; if (!d[i]) continue;
      d[i] = Math.min(d[i], g(x + 1, y) + 1, g(x, y + 1) + 1, g(x + 1, y + 1) + 1.4, g(x - 1, y + 1) + 1.4); }
    return d;
  }
}

const LV = (() => { const v = [-0.55, -0.7, 0.75], l = Math.hypot(...v); return v.map((a) => a / l); })();

/**
 * Light a mask as a rounded form under the top-left key and paint it from a ramp (whole steps, no dither).
 * o.round: px over which the edge rolls off (bigger = rounder); o.bias: steps added; o.flat: 0..1 flattens the form;
 * o.pattern(x, y) -> step offset (material unit laid on the form).
 */
export function lit(img, mask, ramp, o = {}) {
  const W = mask.w, H = mask.h, d = mask.dist(), rr = o.round ?? 3, bulge = o.bulge ?? 1;
  const hgt = new Float32Array(W * H);
  for (let i = 0; i < W * H; i++) { if (!mask.m[i]) continue; const t = Math.min(d[i], rr) / rr; hgt[i] = Math.sqrt(1 - (1 - t) * (1 - t)) * rr * bulge; }
  const hh = (x, y) => (x < 0 || y < 0 || x >= W || y >= H ? 0 : hgt[y * W + x]);
  const n = ramp.length, mid = o.mid ?? (n - 1) * 0.55;
  mask.each((x, y) => {
    let gx = (hh(x + 1, y) - hh(x - 1, y)) / 2, gy = (hh(x, y + 1) - hh(x, y - 1)) / 2;
    gx *= 1 - (o.flat ?? 0); gy *= 1 - (o.flat ?? 0);
    const l = Math.hypot(gx, gy, 1), nx = -gx / l, ny = -gy / l, nz = 1 / l;
    const v = nx * LV[0] + ny * LV[1] + nz * LV[2];
    let s = mid + (v - LV[2]) * (n - 1) * (o.gain ?? 1.6) + (o.bias ?? 0) + (o.pattern ? o.pattern(x, y) : 0);
    s = Math.max(0, Math.min(n - 1, Math.round(s)));
    img.set((o.ox ?? 0) + x, (o.oy ?? 0) + y, ramp[s]);
  });
}

/** flat fill of a mask from one colour */
export function fill(img, mask, c, ox = 0, oy = 0) { mask.each((x, y) => img.set(ox + x, oy + y, c)); }

/** 1 px outline round every opaque px (4-neighbour), colour c; `sides` limits it (e.g. 'all') */
export function outline(img, c = INK, diag = false) {
  const add = [];
  for (let y = 0; y < img.h; y++) for (let x = 0; x < img.w; x++) {
    if (img.alpha(x, y)) continue;
    const nb = [[1, 0], [-1, 0], [0, 1], [0, -1], ...(diag ? [[1, 1], [-1, -1], [1, -1], [-1, 1]] : [])];
    if (nb.some(([a, b]) => img.alpha(x + a, y + b) === 255)) add.push([x, y]);
  }
  for (const [x, y] of add) img.set(x, y, c);
}

/** deterministic hash noise 0..1 */
export function hash(x, y, s = 0) {
  let h = (x * 374761393 + y * 668265263 + s * 2246822519) | 0;
  h = Math.imul(h ^ (h >>> 13), 1274126177); h ^= h >>> 16; return (h >>> 0) / 4294967296;
}

/** draw ASCII rows with a char->colour map ('.' or ' ' = skip) */
export function rows(img, x0, y0, lines, map) {
  lines.forEach((r, j) => [...r].forEach((ch, i) => { if (map[ch] != null) img.set(x0 + i, y0 + j, map[ch]); }));
}

/** palette check: every opaque px with alpha 255 must be in PALETTE; returns count of off-palette px */
export function offPalette(img) {
  const P = new Set(PALETTE); let n = 0;
  for (let i = 0; i < img.w * img.h; i++) {
    if (img.d[i * 4 + 3] !== 255) continue;
    const c = (img.d[i * 4] << 16) | (img.d[i * 4 + 1] << 8) | img.d[i * 4 + 2]; if (!P.has(c)) n++;
  }
  return n;
}

/** snap opaque px to the nearest palette colour (rgb distance, perceptual weights) */
export function snap(img) {
  const P = PALETTE.map(hex);
  for (let i = 0; i < img.w * img.h; i++) {
    if (!img.d[i * 4 + 3]) continue;
    const r = img.d[i * 4], g = img.d[i * 4 + 1], b = img.d[i * 4 + 2]; let best = 0, bd = 1e9;
    P.forEach((p, k) => { const dd = 2 * (p[0] - r) ** 2 + 4 * (p[1] - g) ** 2 + 3 * (p[2] - b) ** 2; if (dd < bd) { bd = dd; best = k; } });
    img.d[i * 4] = P[best][0]; img.d[i * 4 + 1] = P[best][1]; img.d[i * 4 + 2] = P[best][2];
  }
}

/** a strip sheet from cells */
export function strip(cells) {
  const w = cells[0].w, h = cells[0].h, o = new Img(w * cells.length, h);
  cells.forEach((c, i) => o.blit(c, i * w, 0)); return o;
}

/** shift an image by dx, dy (px) */
export function shifted(src, dx, dy) { const o = new Img(src.w, src.h); o.blit(src, dx, dy); return o; }

/** recolour every px of image through a map fn(c)->c */
export function recolor(src, f) {
  const o = new Img(src.w, src.h); o.d.set(src.d);
  for (let y = 0; y < o.h; y++) for (let x = 0; x < o.w; x++) { const c = o.get(x, y); if (c != null) o.set(x, y, f(c, x, y), o.alpha(x, y)); }
  return o;
}

/** step a colour along whichever ramp holds it */
export function step(c, k) {
  for (const r of Object.values(R)) { const i = r.indexOf(c); if (i >= 0) return r[Math.max(0, Math.min(r.length - 1, i + k))]; }
  return c;
}
