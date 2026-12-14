// @ts-check
// Tile recipes: tileFn(theme, index) -> (x, y) => { c, nx, ny, unlit? } | null, x, y in 0..15.
// Every pattern is periodic in 16 px and aligned to the cell, so fill sits next to fill, top next to top, and the
// edge trims (top moulding, side pilaster, bottom corbel) are the same on every tile that has that open side.
// Index: 0 fill, 1 top, 2 TL, 3 TR, 4 L wall, 5 R wall, 6 bottom, 7 BL, 8 BR, 9 platform mid, 10 platform L, 11 platform R,
// 12 spikes, 13 fill variant, 14 fill variant, 15 top variant. Normals point AWAY from the surface (y down = faces down).
import { rampFrom } from './engine/pixelcore.js';

export const WINE = [0x14090e, 0x2a0f1c, 0x3b1220, 0x52182c, 0x6a2238];
export const CRIM = [0x3b1220, 0x7a1830, 0xa02434, 0xc0303a, 0xe8643c];
export const EMBER = [0xc0303a, 0xe8643c, 0xf49a4a, 0xf4c15a, 0xffe9a8];
export const ASH = rampFrom([0x231a1e, 0x4a3c3e, 0x7a6a66, 0xb0a096, 0xd8cabc], 6);
export const OBS = rampFrom([0x0e0810, 0x1e1220, 0x34203a, 0x4e3458, 0x6e5280], 6);
export const STONE = rampFrom([0x1c0b12, 0x3a1822, 0x5c2a34, 0x84424a, 0xb06a64], 6);
export const WOOD = rampFrom([0x1e0e0c, 0x3e1e16, 0x6a3422, 0x94522e], 4);
export const IRON = rampFrom([0x16121a, 0x2e2834, 0x4e4656, 0x7e7488, 0xb0a8b8], 5);
export const MARB = rampFrom([0x16121c, 0x2a2232, 0x3e3448, 0x584a60, 0x7a6a82, 0xa898b0], 6);
export const GOLD = rampFrom([0x4a2a10, 0x7a4e1a, 0xb07e2a, 0xf4c15a, 0xffe9a8], 5);

const hh = (/** @type {number} */ a, b = 0, s = 0) => {
  let n = (Math.imul(a | 0, 374761393) + Math.imul(b | 0, 668265263) + Math.imul(s | 0, 1013904223)) | 0;
  n = Math.imul(n ^ (n >>> 13), 1274126177); return ((n ^ (n >>> 16)) >>> 0) / 4294967296;
};
const r = (/** @type {number[]} */ ramp, /** @type {number} */ i) => ramp[Math.max(0, Math.min(ramp.length - 1, i))];
/** @typedef {{ c: number, nx: number, ny: number, unlit?: boolean } | null} Px */
const P = (/** @type {number} */ c, nx = 0, ny = 0, unlit = false) => ({ c, nx, ny, unlit });
const OPEN = /** @type {Record<number, string>} */ ({ 0: '', 1: 't', 2: 'tl', 3: 'tr', 4: 'l', 5: 'r', 6: 'b', 7: 'bl', 8: 'br', 13: '', 14: '', 15: 't' });

// ---- theme 1: rough-cut obsidian facets (periodic Voronoi), ash crust, hanging drips ----
const VOR = Array.from({ length: 5 }, (_, i) => [hh(i, 1, 5) * 16, hh(i, 2, 5) * 16]);
const vor = (/** @type {number} */ x, /** @type {number} */ y) => {
  let a = 1e9, b = 1e9, id = 0;
  VOR.forEach(([px, py], i) => { for (const ox of [-16, 0, 16]) for (const oy of [-16, 0, 16]) {
    const d = Math.hypot(x + 0.5 - px - ox, y + 0.5 - py - oy); if (d < a) { b = a; a = d; id = i; } else if (d < b) b = d; } });
  return { id, edge: b - a };
};
const drip = (/** @type {number} */ x) => [1, 2, 4, 3, 1, 0, 1, 3, 5, 4, 2, 1, 0, 1, 2, 2][x];
const bump = (/** @type {number} */ x) => [0, 0, 1, 1, 0, 0, 0, 0, 1, 0, 0, 0, 1, 1, 1, 0][x];
/** @param {number} x @param {number} y @param {number} v */
function base1(x, y, v) {
  const { id, edge } = vor(x, y);
  if (v === 1) { // an ember seam through the rock (unlit glow)
    const t = (x - 3) / 9, cy = 4 + t * 7 + (x & 2 ? 1 : 0);
    if (x >= 3 && x <= 12 && Math.abs(y - cy) < 0.8) return P(x > 5 && x < 10 ? EMBER[3] : EMBER[1], 0, 0, true);
    if (x >= 3 && x <= 12 && Math.abs(y - cy) < 1.6) return P(CRIM[1], 0, 0);
  }
  if (v === 2 && x >= 4 && x <= 11 && y >= 4 && y <= 11) { // a carved shrine stone fragment set into the rock
    const e = x === 4 || y === 4 ? -0.6 : x === 11 || y === 11 ? 0.6 : 0;
    const eye = (Math.abs(x - 7.5) <= 2 && (y === 7 || y === 8)) || ((x === 7 || x === 8) && y >= 6 && y <= 9);
    if (eye) return P(r(ASH, 0), 0, 0.5);
    return P(r(ASH, 2 + (e < 0 ? 1 : 0)), x === 4 ? e : x === 11 ? e : 0, y === 4 ? e : y === 11 ? e : 0);
  }
  // rough-cut obsidian ashlar: courses 7 + 9 px, joints at x 10 / x 3, chipped arrises, facets inside each block
  const row = y < 7 ? 0 : 1, jx = row ? 3 : 10, by = row ? y - 7 : y, bh = row ? 9 : 7;
  const bx = ((x - jx - 1) % 16 + 16) % 16;                 // 0 right after the joint
  if (x === jx || by === bh - 1) return P(OBS[0]);
  if ((bx === 0 || bx === 14) && (by === 0 || by === bh - 2)) return P(OBS[1], bx ? 0.5 : -0.5, by ? 0.5 : -0.5);   // chipped corners
  if (row === 1 && by > 2 && by < 7 && Math.abs(bx - 6 - (by >> 1)) < 0.6) return P(OBS[1], 0.4, 0);               // a hairline crack
  const nx = bx === 0 ? -0.6 : bx === 14 ? 0.6 : (hh(id, 3, 7) - 0.5) * 0.5, ny = by === 0 ? -0.6 : by === bh - 2 ? 0.6 : (hh(id, 4, 7) - 0.5) * 0.4;
  return P(r(OBS, 2 + (row ? 0 : 1) + (edge < 1 ? -1 : 0) + (bx === 0 || by === 0 ? 1 : 0)), nx, ny);
}

// ---- theme 2: cathedral masonry, 16x8 courses offset by 8 ----
/** @param {number} x @param {number} y @param {number} v */
function base2(x, y, v) {
  const row = y >> 3, by = y & 7, bx = (x + (row ? 8 : 0)) & 15;
  if (by === 7 || bx === 15) return P(STONE[0]);
  if (v === 1 && row === 0) { // carved horned sigil, engraved
    const d = Math.hypot(x - 7.5, by - 3.2);
    if ((d > 1.6 && d < 2.8) || ((x === 4 || x === 11) && by <= 1)) return P(STONE[1], 0, by < 3 ? 0.6 : -0.6);
  }
  if (v === 2 && row === 1) { // a crack through the lower course
    const cy = 8 + 1 + ((x * 5) % 7) / 2.2;
    if (x > 1 && x < 14 && Math.abs(y - cy) < 0.7) return P(STONE[0], 0, 0.6);
  }
  const tone = 3 + (row ? 0 : -1) + (hh(x >> 1, y, 21) < 0.07 ? -1 : 0);
  const nx = bx === 0 ? -0.55 : bx === 14 ? 0.55 : 0, ny = by === 0 ? -0.55 : by === 6 ? 0.55 : 0;
  return P(r(STONE, tone + (by === 0 || bx === 0 ? 1 : 0)), nx, ny);
}

// ---- theme 3: black marble slabs, gold inlay at the joints, veins ----
/** @param {number} x @param {number} y @param {number} v */
function base3(x, y, v) {
  if (y === 0) return P(GOLD[2], 0, 0);
  if (x === 0) return P(MARB[0], 0, 0);
  if (v === 1) { const m = Math.abs(x - 8) + Math.abs(y - 8); if (m === 4) return P(GOLD[3], x < 8 ? -0.4 : 0.4, y < 8 ? -0.4 : 0.4); if (m <= 1) return P(CRIM[4], -0.3, -0.3); }
  if (v === 2) { const d = Math.hypot(x - 8, y - 8); if (d > 3 && d < 4.2) return P(GOLD[3], (x - 8) / 4, (y - 8) / 4); if (d < 1.5) return P(GOLD[2]); }
  const vein = Math.abs(Math.sin(x * 0.55 + y * 0.3 + 2.2 * Math.sin(y * 0.45 + (v === 2 ? 2 : 0))));
  const nx = x === 1 ? -0.55 : x === 15 ? 0.55 : 0, ny = y === 1 ? -0.55 : y === 15 ? 0.55 : 0;
  if (vein < 0.12 && x > 1 && y > 1 && x < 15 && y < 15) return P(MARB[4], nx, ny);
  return P(r(MARB, 2 + (x === 1 || y === 1 ? 1 : 0) + (vein < 0.3 ? 1 : 0) - (x === 15 || y === 15 ? 1 : 0)), nx, ny);
}

/** top trim, side trim, bottom trim per theme; v 3 = the top variant */
function trims(/** @type {number} */ th, /** @type {number} */ x, /** @type {number} */ y, /** @type {any} */ o, /** @type {number} */ v, /** @type {Px} */ p) {
  if (th === 1) {
    if (o.T) {
      const cr = 3 + bump(x);
      if (y < cr) {
        if (v === 3 && y === cr - 2 && (x === 5 || x === 6 || x === 11)) return P(x === 6 ? EMBER[3] : EMBER[1], 0, 0, true);
        return P(r(ASH, y === 0 ? 4 : y === 1 ? 3 : 2), 0, y <= 1 ? -1 : -0.4);
      }
      if (y === cr) return P(ASH[0], 0, 0.3);
    }
    if (o.L && x <= 1) return P(r(OBS, x === 0 ? 4 : 3), -0.85, 0);
    if (o.R && x >= 14) return P(r(OBS, x === 15 ? 1 : 2), 0.85, 0);
    if (o.B && y >= 15 - drip(x) - 1) return P(r(OBS, 1), 0, 0.8);
    return p;
  }
  if (th === 2) {
    if (o.T && y <= 4) {
      if (v === 3 && y >= 1 && y <= 3 && x >= 6 && x <= 9) return P(y === 2 && (x === 7 || x === 8) ? CRIM[3] : STONE[4], x < 8 ? -0.5 : 0.5, y === 1 ? -0.6 : 0.4);
      if (y === 0) return P(STONE[5], 0, -1);
      if (y === 1) return P(STONE[4], 0, -0.5);
      if (y === 2) return P(STONE[3], 0, 0.4);
      if (y === 3) return P(STONE[0], 0, 0.7);
      return P((x & 3) < 2 ? STONE[3] : STONE[1], (x & 3) === 0 ? -0.4 : 0, 0.3);
    }
    if (o.L && x <= 2) return x === 0 ? P(STONE[5], -0.9, 0) : x === 1 ? P(STONE[4], -0.3, 0) : P(STONE[0]);
    if (o.R && x >= 13) return x === 15 ? P(STONE[2], 0.9, 0) : x === 14 ? P(STONE[3], 0.3, 0) : P(STONE[0]);
    if (o.B && y >= 12) {
      if (y === 12) return P(STONE[0], 0, 0.6);
      if (y === 13) return P(STONE[3], 0, -0.2);
      if (y === 14) return P(STONE[2], 0, 0.7);
      return (x & 3) < 2 ? P(STONE[1], 0, 0.9) : null;   // hanging dentils
    }
    return p;
  }
  if (o.T && y <= 4) {
    if (v === 3 && y >= 1 && y <= 4 && x >= 6 && x <= 9) return P(y === 2 && x >= 7 && x <= 8 ? CRIM[4] : GOLD[3], x < 8 ? -0.5 : 0.5, y <= 2 ? -0.6 : 0.4);
    if (y <= 1) return P(GOLD[y === 0 ? 4 : 3], 0, -1);
    if (y === 2) return P(GOLD[1], 0, 0.5);
    if (y === 3) return P(MARB[0], 0, 0.6);
    return P(x % 3 === 1 ? GOLD[3] : MARB[1], x % 3 === 1 ? -0.4 : 0, 0.2);
  }
  if (o.L && x <= 2) return x <= 1 ? P(GOLD[x === 0 ? 4 : 3], -0.9, 0) : P(MARB[0]);
  if (o.R && x >= 13) return x >= 14 ? P(GOLD[x === 15 ? 1 : 2], 0.9, 0) : P(MARB[0]);
  if (o.B && y >= 13) return y === 13 ? P(MARB[0]) : P(GOLD[y === 14 ? 2 : 1], 0, 0.8);
  return p;
}

/** @param {number} th @param {number} idx @returns {(x: number, y: number) => Px} */
export function tileFn(th, idx) {
  if (idx >= 9 && idx <= 11) return platform(th, idx);
  if (idx === 12) return spikes(th);
  const s = OPEN[idx], o = { T: s.includes('t'), L: s.includes('l'), R: s.includes('r'), B: s.includes('b') };
  const v = idx === 13 ? 1 : idx === 14 ? 2 : idx === 15 ? 3 : 0;
  const base = th === 1 ? base1 : th === 2 ? base2 : base3;
  return (x, y) => {
    if (th === 1 && o.T && y < bump(x) * 0 + (x === 2 || x === 13 ? 0 : 0) - 1) return null;
    if (th === 1 && o.B && y > 15 - drip(x)) return null;
    // corners close the shape with a chamfer
    if (o.T && o.L && x + y < 2) return null;
    if (o.T && o.R && 15 - x + y < 2) return null;
    if (o.B && o.L && x + 15 - y < (th === 1 ? 3 : 2)) return null;
    if (o.B && o.R && 30 - x - y < (th === 1 ? 3 : 2)) return null;
    let p = base(x, y, v === 3 ? 0 : v);
    p = trims(th, x, y, o, v, p);
    // a corner keeps both trims: the top trim wins on its rows, the side trim below them
    return p;
  };
}

/** one-way ledges: rows 0..6 or so, transparent below; ends get a bracket */
function platform(/** @type {number} */ th, /** @type {number} */ idx) {
  const L = idx === 10, R = idx === 11;
  return (x, y) => {
    const ex = L ? x : R ? 15 - x : 99;   // distance from the open end
    if (th === 1) {
      const taper = [2, 1, 0, 0, 0, 1, 3, 6][y] ?? 99;
      if (y > 7 || ex < taper) return null;
      if (y === 7 && ((x * 7) % 5 > 1 || ex < 8)) return null;
      if (y <= 1) return P(r(ASH, y === 0 ? 4 : 3), 0, -1);
      if (ex === taper) return P(r(OBS, L ? 4 : 1), L ? -0.8 : 0.8, 0);
      const { id, edge } = vor(x, y + 5);
      return edge < 0.9 ? P(OBS[0]) : P(r(OBS, y >= 6 ? 1 : 2 + (hh(id, 5, 7) > 0.6 ? 1 : 0)), 0, y >= 6 ? 0.8 : 0);
    }
    if (th === 2) {
      if (y <= 5 && ex >= 0) {
        if (ex <= 2) return P(r(IRON, y === 0 ? 4 : ex === 0 ? (L ? 3 : 1) : 2), ex === 0 ? (L ? -0.8 : 0.8) : 0, y === 0 ? -1 : y === 5 ? 0.7 : 0);
        if ((x & 15) >= 6 && (x & 15) <= 8) return P(r(IRON, y === 0 ? 4 : y === 2 && x === 7 ? 4 : 2), 0, y === 0 ? -1 : 0);
        if (y === 0) return P(WOOD[3], 0, -1);
        if (y === 5) return P(WOOD[0], 0, 0.8);
        return P((x * 3 + y * 5) % 11 === 0 ? WOOD[1] : WOOD[2], 0, 0);
      }
      if ((L || R) && y >= 6 && y <= 11 && ex >= 2 && ex <= 2 + (11 - y)) return P(r(STONE, ex === 2 ? 2 : 3), ex === 2 ? (L ? -0.6 : 0.6) : 0, 0.5); // corbel
      return null;
    }
    if (y <= 5 && ex >= 0) {
      if (ex === 0 && y > 0) return P(GOLD[L ? 3 : 1], L ? -0.8 : 0.8, 0);
      if (y <= 1) return P(GOLD[y === 0 ? 4 : 3], 0, -1);
      if (y === 5) return P(x % 3 === 1 ? GOLD[2] : MARB[0], 0, 0.6);
      return P(r(MARB, y === 2 ? 3 : 2), 0, 0);
    }
    if ((L || R) && y >= 6 && y <= 11) { // gold scroll bracket
      const cx = 4, cy = 9, d = Math.hypot(ex - cx, y - cy);
      if ((d > 1.4 && d < 2.6) || (ex === 2 && y <= 9)) return P(GOLD[3], (ex - cx) / 3 * (L ? 1 : -1), (y - cy) / 3);
    }
    return null;
  };
}

/** spikes standing on a base, transparent above */
function spikes(/** @type {number} */ th) {
  const S = [[3, 11], [8, 13], [13, 10]];
  return (x, y) => {
    if (y >= 13) {
      if (th === 1) return P(r(ASH, y === 13 ? 3 : 2), 0, y === 13 ? -1 : 0);
      if (th === 2) return P(y === 13 ? STONE[4] : STONE[2], 0, y === 13 ? -1 : 0.3);
      return P(y === 13 ? GOLD[3] : MARB[2], 0, y === 13 ? -1 : 0.3);
    }
    for (const [cx, h] of S) {
      const t = (13 - y) / h; if (t < 0 || t > 1) continue;
      const hw = 2.8 * (1 - t), dx = x + 0.5 - (cx + 0.5);
      if (Math.abs(dx) > hw + 0.01 && !(t > 0.9 && dx === 0)) continue;
      const tip = t > 0.72, side = dx < 0 ? -0.7 : 0.7;
      if (th === 1) return tip ? P(t > 0.86 ? ASH[5] : ASH[4], side, -0.4) : P(dx < 0 ? OBS[5] : OBS[2], side, 0);
      if (th === 2) return tip ? P(t > 0.86 ? CRIM[4] : CRIM[3], side, -0.4) : P(dx < 0 ? IRON[3] : IRON[1], side, 0);
      return tip ? P(GOLD[4], side, -0.4) : P(dx < 0 ? GOLD[3] : GOLD[1], side, 0);
    }
    return null;
  };
}
