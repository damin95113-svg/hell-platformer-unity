// @ts-check
// Hell Coup world art: one lit pixelcore scene per theme, captured plane by plane.
//   ?mode=bg&theme=n&only=all|0|1|2   960x270 frame, content periodic every 480 px (crop x 240..720 = a seamless bg)
//   ?mode=tiles&theme=n              the 16 tiles of a theme, lit, on a 24 px grid (depth-keyed + cropped in Node)
//   ?mode=title                      480x270 key art
// Every mass: a mask (shape), normals from its own distance to the edge (form), a ramp + a pattern (material);
// the engine lights it (key top-left, fill, haze per plane, bloom on the few emitters).
import { createApp, setFrame, withUrlEnv, mergeEnv, bakeScene, layerStack, keyLight, rampFrom, buildPalette,
  registerPalette, hexToLinear, mixRamps, OCC_CAST } from './engine/pixelcore.js';
import { tileFn, WINE, CRIM, EMBER, ASH, OBS, STONE, WOOD, IRON, MARB, GOLD } from './tiles.js';

const Q = new URLSearchParams(globalThis.location?.search ?? '');
const MODE = Q.get('mode') || 'bg', TH = MODE === 'title' ? 1 : +(Q.get('theme') || 1), ONLY = Q.get('only') || 'all';
const W = MODE === 'bg' ? 960 : 480, H = 270, PER = 480;
setFrame(W, H);
const show = (/** @type {string} */ k) => ONLY === 'all' || ONLY === k;

// ---- deterministic noise, periodic in x (PER) ----
const hh = (/** @type {number} */ a, b = 0, s = 0) => {
  let n = (Math.imul(a | 0, 374761393) + Math.imul(b | 0, 668265263) + Math.imul(s | 0, 1013904223)) | 0;
  n = Math.imul(n ^ (n >>> 13), 1274126177); return ((n ^ (n >>> 16)) >>> 0) / 4294967296;
};
const wrap = (/** @type {number} */ x) => ((Math.round(x) % PER) + PER) % PER;
/** 1D smooth noise, periodic in PER (cell must divide PER) */
const n1 = (/** @type {number} */ x, /** @type {number} */ cell, s = 0) => {
  const N = PER / cell, xf = (((x % PER) + PER) % PER) / cell, i = Math.floor(xf), f = xf - i, t = f * f * (3 - 2 * f);
  const a = hh(i % N, 0, s), b = hh((i + 1) % N, 0, s); return a + (b - a) * t;
};
const n2 = (/** @type {number} */ x, /** @type {number} */ y, /** @type {number} */ cell, s = 0) => {
  const N = PER / cell, xf = (((x % PER) + PER) % PER) / cell, yf = y / cell, i = Math.floor(xf), j = Math.floor(yf);
  const fx = xf - i, fy = yf - j, tx = fx * fx * (3 - 2 * fx), ty = fy * fy * (3 - 2 * fy);
  const v = (/** @type {number} */ a, /** @type {number} */ b) => hh(a % N, b, s);
  const a = v(i, j) + (v(i + 1, j) - v(i, j)) * tx, b = v(i, j + 1) + (v(i + 1, j + 1) - v(i, j + 1)) * tx;
  return a + (b - a) * ty;
};

/** signed periodic distance from x to c (PER-wrapped) */
const pd = (/** @type {number} */ x, /** @type {number} */ c) => ((((x - c) % PER) + PER * 1.5) % PER) - PER / 2;
/** scene lights (real point lights, soft), repeated every PER so the seam sees the same light on both sides */
const LIGHTS = /** @type {any[]} */ ([]);
const lightP = (/** @type {number} */ x, /** @type {number} */ y, /** @type {number} */ radius, /** @type {number} */ hex, /** @type {number} */ intensity) => {
  for (const k of MODE === 'bg' ? [-1, 0, 1, 2] : [0]) LIGHTS.push({ name: `l${LIGHTS.length}`, x: x + k * PER, y, radius, color: hexToLinear(hex), intensity, kind: 'point', soft: true });
};

// ---- palette (art bible) ----
const GLASS = [0x5a1aa0, 0x8a3ad0, 0x2a6ad0, 0x4ab0e8];
const HEAVEN = [0x9be7ff, 0xd8f6ff, 0xffffff, 0xffe9a8];
const PINK = [0xff3d8a, 0xff9cc2, 0xc02060];

const KEY = hexToLinear(0xffc8a0), KEYI = 1.15;
const FILL = TH === 1 ? [0.10, 0.04, 0.05] : TH === 2 ? [0.09, 0.03, 0.05] : [0.06, 0.04, 0.08];
const HAZE = TH === 1 ? 0x5a1a26 : TH === 2 ? 0x1e0a14 : 0x1c1428;
const MAT = TH === 1 ? [ASH, OBS] : TH === 2 ? [STONE, WOOD, IRON] : [MARB, GOLD];
const lit = mixRamps(MAT, [KEY.map((c) => c * KEYI * 1.4)], { fill: FILL, steps: 7 });
registerPalette('hell', buildPalette({ ramps: [WINE, CRIM, EMBER, ASH, OBS, ...(TH === 2 ? [STONE, WOOD, IRON, GLASS] : []),
  ...(TH === 3 ? [MARB, GOLD] : []), HEAVEN, PINK, ...lit] }));

// ---- planes ----
const STACK = layerStack({ planes: [{ name: 'near', z: 0.68 }, { name: 'mid', z: 0.8 }, { name: 'far', z: 0.92 }], near: 0, sky: true,
  haze: { color: HAZE, near: FILL, to: TH === 3 ? 0.5 : TH === 2 ? 0.66 : 0.58 }, quiet: true });
const PL = Object.fromEntries(STACK.planes.map((p) => [p.name, p]));

// ---- the mass painter: shape (mask) -> form (normals from the mask's own edge) -> material (albedo fn) ----
/**
 * @param {any} L layer PixelBuf @param {number} z
 * @param {(x: number, y: number) => boolean} inside   in PER-periodic x
 * @param {number[]} box [x0, y0, x1, y1] (x may run past 0..PER, it wraps)
 * @param {(x: number, y: number, d: number, nx: number, ny: number) => number | null} color  d = px to the edge
 * @param {{ r?: number, occ?: number, emis?: (x: number, y: number) => number, round?: number, wrapX?: boolean }} [o]
 */
function mass(L, z, inside, box, color, o = {}) {
  const r = o.r ?? 3, wx = o.wrapX ?? MODE === 'bg';
  const [x0, y0, x1, y1] = box;
  const ins = (/** @type {number} */ x, /** @type {number} */ y) => y >= 0 && y < H && inside(wx ? wrap(x) : x, y);
  for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) {
    if (!ins(x, y)) continue;
    let sx = 0, sy = 0, d = r + 1;
    for (let dy = -r; dy <= r; dy++) for (let dx = -r; dx <= r; dx++) {
      if ((dx || dy) && !ins(x + dx, y + dy)) {
        const q = dx * dx + dy * dy; if (q > r * r) continue;
        sx += dx / q; sy += dy / q; d = Math.min(d, Math.sqrt(q));
      }
    }
    const len = Math.hypot(sx, sy), k = len > 1e-4 ? Math.min(1, len / (o.round ?? 1.2)) / len : 0;
    // material normal: a soft periodic relief inside every mass (chisel marks, strata), so the key models the flat faces too
    // material normal: each dressed block of the surface (12 x 6, rows offset) leans a little its own way, so the key
    // models flat faces in whole clusters that follow the masonry (no noise blobs)
    const tx = o.tex ?? 0.3, xx = wx ? wrap(x) : x, row = Math.floor(y / 6), col = Math.floor((xx + (row & 1) * 6) / 12);
    const nx = sx * k + tx * (hh(col, row, 77) - 0.5), ny = sy * k + tx * (hh(col, row, 78) - 0.6);
    const c = color(wx ? wrap(x) : x, y, d, nx, ny);
    if (c === null || c === undefined) continue;
    L.brush({ z, nx, ny, occ: o.occ ?? 0, emis: o.emis ? o.emis(wx ? wrap(x) : x, y) : 0 });
    if (wx) { const xm = wrap(x); L.put(xm, y, c); L.put(xm + PER, y, c); } else L.put(x, y, c);
  }
}
/** a ramp step from a 0..1 value, dithered on a 2x2 checker at the seam (clusters stay 2 px) */
const step = (/** @type {number[]} */ ramp, /** @type {number} */ v, x = 0, y = 0) => {
  const f = Math.max(0, Math.min(0.999, v)) * ramp.length, i = Math.floor(f), fr = f - i;
  const ck = (((x >> 1) + (y >> 1)) & 1) ? 0.62 : 0.38;
  return ramp[Math.min(ramp.length - 1, fr > 0.93 && ck > 0.5 ? i + 1 : i)];
};
/** paint unlit sky px (z 1) on the sky layer: colour per px */
function skyPaint(/** @type {any} */ L, /** @type {(x: number, y: number) => number} */ f) {
  L.brush({ z: 1, nx: 0, ny: 0, occ: 0, emis: 0 });
  for (let y = 0; y < H; y++) for (let x = 0; x < PER; x++) { const c = f(x, y); L.put(x, y, c); if (MODE === 'bg') L.put(x + PER, y, c); }
}
/** banded vertical gradient with a 2-row checker seam: stops [[y, colour], ...] */
const bands = (/** @type {Array<[number, number]>} */ st) => (/** @type {number} */ x, /** @type {number} */ y) => {
  let c = st[0][1];
  for (let i = 0; i < st.length; i++) if (y >= st[i][0]) c = st[i][1];
  for (let i = 1; i < st.length; i++) if (y >= st[i][0] && y < st[i][0] + 2 && (((x >> 1) + (y >> 1)) & 1)) c = st[i - 1][1];
  return c;
};

// ---- an island: flat-ish top, a hanging pointed underside (theme 1, title) ----
/** @param {any} L @param {number} z @param {number} cx @param {number} top @param {number} w @param {number} depth @param {number} s @param {number} detail */
function island(L, z, cx, top, w, depth, s, detail, o = {}) {
  const hw = w / 2;
  const topY = (/** @type {number} */ x) => top + Math.round((n1(x * 3 + s * 37, 24, s) - 0.5) * 3 * detail);
  const bot = (/** @type {number} */ x) => { const u = (x - cx) / hw; const sh = Math.max(0, 1 - Math.abs(u) ** 1.6);
    return top + 3 + Math.round(depth * sh * (0.75 + 0.5 * n1(x * 4 + s * 91, 16, s + 1))); };
  const ins = (/** @type {number} */ x, /** @type {number} */ y) => {
    let dx = x - cx; if (MODE === 'bg') dx = ((dx + PER * 1.5) % PER) - PER / 2; const xx = cx + dx;
    return Math.abs(dx) <= hw - (y < top + 2 ? 1 : 0) && y >= topY(xx) && y <= bot(xx);
  };
  const crust = 2 + Math.round(2 * detail);
  mass(L, z, ins, [Math.floor(cx - hw - 2), top - 3, Math.ceil(cx + hw + 2), top + depth + 8], (x, y, d, nx, ny) => {
    let dx = x - cx; if (MODE === 'bg') dx = ((dx + PER * 1.5) % PER) - PER / 2; const xx = cx + dx;
    const fromTop = y - topY(xx);
    if (fromTop < crust - (n1(xx * 5, 8, s + 3) > 0.6 ? 0 : 1)) return step(ASH, 0.55 + 0.2 * n2(xx, y, 8, s), xx, y);
    // obsidian: vertical facets (strata of glassy rock), a glint band per facet
    const f = Math.floor((xx + 0.6 * (y - top)) / (6 + 4 * detail)), g = hh(f, 0, s);
    return step(OBS, 0.25 + 0.45 * g + (n2(xx, y, 12, s + 7) - 0.5) * 0.2, xx, y);
  }, { r: o.r ?? 3, occ: o.occ ?? 0, emis: o.emis });
}

// ---- tiles on a play layer ----
/** @param {any} L @param {number} idx @param {number} ox @param {number} oy */
function putTile(L, idx, ox, oy) {
  const f = tileFn(TH, idx);
  for (let y = 0; y < 16; y++) for (let x = 0; x < 16; x++) {
    const p = f(x, y); if (!p) continue;
    L.brush({ z: 0.42, nx: p.nx, ny: p.ny, occ: OCC_CAST, emis: p.emis ?? 0, mat: p.unlit ? { unlit: true } : null });
    L.put(ox + x, oy + y, p.c);
  }
}

// ======================= THEMES =======================
/** @param {any} ctx */
function theme1(ctx) {
  const { sky, far, mid, near } = ctx.layers;
  if (show('0')) {
    // red sky: wine at the top to ember at the horizon, long smoke bars
    const sb = bands([[0, WINE[1]], [34, WINE[2]], [70, WINE[3]], [104, CRIM[1]], [138, CRIM[2]], [168, CRIM[3]], [196, CRIM[4]], [214, EMBER[2]]]);
    skyPaint(sky, (x, y) => {
      // smoke strata in three values: dark cores, lit undersides toward the horizon glow
      const smoke = n2(x, y * 3.5, 40, 5), lift = n2(x, (y + 3) * 3.5, 40, 5);
      const c = sb(x, y);
      if (y <= 30 || y >= 204) return c;
      if (smoke > 0.74) return y < 110 ? WINE[1] : CRIM[0];
      if (smoke > 0.64) return y < 110 ? WINE[2] : CRIM[1];
      if (lift > 0.7 && smoke < 0.6) return y < 90 ? WINE[4] : CRIM[3];
      return c;
    });
    // far: a low ridge of ash dunes + distant floating islands
    const ridge = (/** @type {number} */ x) => 196 + Math.round(20 * n1(x, 80, 11) + 8 * n1(x, 24, 12));
    mass(far, PL.far.z, (x, y) => y >= ridge(x), [0, 180, PER - 1, H - 1], (x, y) => step(OBS, 0.2 + 0.25 * n2(x, y, 16, 3), x, y), { r: 4 });
    // a distant cathedral on the horizon: spires, a nave roof, one rose window glowing
    // a distant cathedral on the horizon: two west towers, a pitched nave with buttresses, a crossing spire, an apse
    const towersC = [[262, 112, 8], [292, 124, 7], [346, 132, 4], [104, 170, 4], [118, 176, 3]];
    const cath = (/** @type {number} */ x, /** @type {number} */ y) => {
      const u = wrap(x);
      if (u >= 270 && u <= 372 && y >= 186 - Math.min(12, Math.min(u - 270, 372 - u) >> 1) && y < 226) return true;   // nave + roof
      if (u > 372 && u <= 386 && Math.hypot(u - 372, y - 200) <= 14 && y < 226) return true;                           // apse
      const bu = (u - 274) % 18; if (u > 274 && u < 370 && bu < 3 && y >= 196 - bu * 2 && y < 226) return true;        // buttresses
      if (u >= 96 && u <= 126 && y >= 196 - (u > 104 && u < 118 ? 6 : 0) && y < 226) return true;                     // a small chapel
      for (const [c, top, hw] of towersC) { const a = Math.abs(pd(x, c)); if (y >= top + hw * 4 && a <= hw && y < 226) return true;
        const t = top + hw * 4 - y; if (t >= 0 && a <= hw * (1 - t / (hw * 4.5))) return true;
        if (t >= 0 && t < 5 && Math.abs(a - hw) <= 0 && (t & 1) === 0) return true; }                                  // pinnacles
      return false;
    };
    mass(far, PL.far.z - 0.008, cath, [0, 100, PER - 1, 226], (x, y, d, nx, ny) => {
      const u = wrap(x);
      if (d <= 1 && (ny < -0.2 || nx < -0.2)) return step(OBS, 0.7, x, y);                                          // lit edges toward the key
      if (u >= 270 && u <= 372 && y < 186) return step(OBS, 0.55, x, y);                                              // the roof catches the key
      if ((u - 274) % 18 < 3 && u > 274 && u < 370) return step(OBS, 0.48, x, y);                                     // buttress faces
      return step(OBS, 0.26 + 0.1 * (((u >> 1) + (y >> 3)) & 1), x, y);
    }, { r: 2 });
    far.brush({ z: PL.far.z - 0.012, nx: 0, ny: 0, emis: 110 });
    for (let y = 184; y < 194; y++) for (let x = 254; x < 270; x++) { const r2 = Math.hypot(x - 262, y - 189); if (r2 < 4.6) { const c = r2 < 1.5 ? EMBER[3] : (x + y) & 1 ? CRIM[4] : CRIM[3]; far.put(x, y, c); far.put(x + PER, y, c); } }
    for (let i = 0; i < 5; i++) for (let j = 0; j < 6; j++) for (const xx of [281 + i * 18, 281 + i * 18 + PER]) far.put(xx, 202 + j, j < 2 ? EMBER[2] : CRIM[3]);
    for (const [x, y] of [[260, 140], [292, 150], [110, 204]]) for (let j = 0; j < 4; j++) { far.put(x, y + j, EMBER[2]); far.put(x + PER, y + j, EMBER[2]); }
    for (let i = 0; i < 10; i++) {
      const cx = 20 + i * 48 + Math.round(hh(i, 1, 9) * 24), w = 16 + Math.round(hh(i, 2, 9) * 30), top = 70 + Math.round(hh(i, 3, 9) * 100);
      island(far, PL.far.z, cx, top, w, Math.round(w * 0.6), 20 + i, 0.4, { r: 2 });
    }
    // distant embers: small emissive clusters (2 px), few
    far.brush({ z: PL.far.z, nx: 0, ny: 0, occ: 0, emis: 120 });
    for (let i = 0; i < 26; i++) {
      const x = Math.floor(hh(i, 7, 4) * PER), y = 30 + Math.floor(hh(i, 8, 4) * 160), c = i % 3 ? EMBER[1] : EMBER[3];
      for (const xx of [x, x + PER]) { far.put(xx, y, c); if (i % 2) far.put(xx, y + 1, c); else far.put(xx + 1, y, c); }
    }
  }
  if (show('1')) {
    // mid: four floating islands, ash tops, glassy undersides, an ember crack on two
    const isl = [[60, 120, 92, 46], [190, 150, 70, 38], [300, 96, 110, 56], [420, 160, 64, 34]];
    isl.forEach(([cx, top, w, d], i) => island(mid, PL.mid.z, cx, top, w, d, 40 + i, 0.75, {
      r: 4, emis: (x, y) => 0 }));
    // ember seams in two islands: unlit-bright clusters with a real glow
    mid.brush({ z: PL.mid.z - 0.004, nx: 0, ny: 0, occ: 0, emis: 110 });
    for (const [cx, top] of [[60, 120], [300, 96]]) for (let k = 0; k < 9; k++) {
      const x = cx - 8 + k + (k >> 2), y = top + 10 + k * 2;
      for (const xx of [x, x + PER]) { if (mid.has(xx, y)) mid.put(xx, y, EMBER[1]); if (mid.has(xx + 1, y)) mid.put(xx + 1, y, EMBER[2]); }
    }
    // ruined shrine fragments: a broken pointed arch on the big island, toppled columns, a fallen block
    const archC = 300, archBase = 96;
    mass(mid, PL.mid.z - 0.006, (x, y) => {
      const dx = pd(x, archC), t = archBase - y;
      if (t < 0 || t > 50) return false;
      if (t <= 28) return Math.abs(Math.abs(dx) - 16) <= 3;                                           // the two legs
      const e = 16 * (1 - ((t - 28) / 22) ** 1.6);                                                    // the pointed curve
      return Math.abs(Math.abs(dx) - e) <= 3 - (t > 44 ? 1 : 0) && t < (dx <= 0 ? 47 : 40);             // the keystone fell: a gap at the crown
    }, [archC - 30, archBase - 54, archC + 30, archBase], (x, y, d) => {
      const t = archBase - y; return (t % 7 === 0) ? ASH[1] : step(ASH, d <= 1 ? 0.5 : 0.32, x, y);
    }, { r: 3, round: 1.4 });
    for (const [bx, by, h, tilt] of [[44, 120, 22, 0], [76, 120, 12, 0], [200, 150, 14, 1]]) {
      mass(mid, PL.mid.z - 0.006, (x, y) => { const dx = pd(x, bx), t = by - y; if (t < 0 || t > h) return false;
        return Math.abs(dx - (tilt ? Math.round(t * 0.3) : 0)) <= 3 + (t < 2 || t > h - 2 ? 1 : 0) && !(t > h - 3 && dx > 0 && (dx + t) % 3 === 0); },
        [bx - 6, by - h - 1, bx + 10, by], (x, y) => { const dx = pd(x, bx); return Math.abs(dx) === 1 ? ASH[1] : step(ASH, 0.38, x, y); }, { r: 3, round: 1.6 });
    }
    mass(mid, PL.mid.z - 0.006, (x, y) => { const dx = pd(x, 424), t = 160 - y; return t >= 0 && t < 7 && dx >= -8 && dx <= 7 - (t > 4 ? 2 : 0); },
      [414, 152, 434, 160], (x, y) => step(ASH, 0.36, x, y), { r: 2 });
  }
  if (show('2')) {
    // near: jagged obsidian spires and ash heaps rising from the bottom third, darker
    const top = (/** @type {number} */ x) => {
      let t = 224 - Math.round(16 * n1(x, 60, 21) + 6 * n1(x, 20, 22));
      for (let i = 0; i < 6; i++) { const cx = 20 + i * 80 + Math.round(hh(i, 0, 23) * 40), hw = 6 + Math.round(hh(i, 1, 23) * 6), ht = 30 + Math.round(hh(i, 2, 23) * 34);
        let dx = Math.abs(((x - cx + PER * 1.5) % PER) - PER / 2); if (dx < hw) t = Math.min(t, H - 20 - Math.round(ht * (1 - dx / hw))); }
      return t;
    };
    mass(near, PL.near.z, (x, y) => y >= top(x), [0, 180, PER - 1, H - 1], (x, y, d) => {
      const f = Math.floor((x + 0.5 * y) / 7);
      return d <= 1.5 && y < top(x) + 2 ? step(ASH, 0.3, x, y) : step(OBS, 0.08 + 0.22 * hh(f, 0, 24), x, y);
    }, { r: 6, round: 1, tex: 0.9 });
  }
}

/** @param {any} ctx */
function theme2(ctx) {
  const { sky, far, mid, near } = ctx.layers;
  // per 480: three vault bays of 160; the rose window in the middle bay (pos 240), triple lancets at 80 and 400
  if (show('0')) {
    skyPaint(sky, bands([[0, WINE[0]], [90, WINE[1]]]));
    const ROSE = [240, 104, 46];
    const lancet = (/** @type {number} */ x, /** @type {number} */ y) => {   // -> local [u, v] in the window or null
      for (const c of [80, 400]) {
        const dx = pd(x, c), hw = 17, top = 62, bot = 206;
        if (Math.abs(dx) > hw || y > bot || y < top) continue;
        const sp = top + hw * 1.6;
        if (y < sp) { const ay = sp - y, R = hw * 1.9; if ((Math.abs(dx) + (R - hw)) ** 2 + ay * ay > R * R) continue; }
        return [dx, y - top];
      }
      return null;
    };
    const rose = (/** @type {number} */ x, /** @type {number} */ y) => Math.hypot(pd(x, ROSE[0]), y - ROSE[1]);
    const vaultY = (/** @type {number} */ x) => { const u = Math.abs(pd(x, 80 + 160 * Math.floor(wrap(x) / 160))) / 80; return 8 + Math.round(58 * u ** 1.7); };
    mass(far, PL.far.z, (x, y) => !lancet(x, y) && rose(x, y) > ROSE[2], [0, 0, PER - 1, H - 1], (x, y, d, nx, ny) => {
      const rr = rose(x, y);
      if (rr <= ROSE[2] + 6) return step(STONE, 0.42 + (rr > ROSE[2] + 4 ? -0.15 : 0), x, y);           // the rose's moulded frame
      const lc = lancet(x, y + 0) === null && (lancet(x - 2, y) || lancet(x + 2, y) || lancet(x, y + 3) || lancet(x, y - 3));
      if (lc) return step(STONE, 0.4, x, y);                                                            // lancet jambs
      const vy = vaultY(x);
      if (y < vy) {                                                                                      // the vault web, coursed toward the crown
        const ribD = Math.abs(y - vy);
        return ribD <= 2 ? step(STONE, 0.45, x, y) : step(STONE, 0.12 + 0.08 * ((Math.floor(y / 6) + Math.floor(wrap(x) / 18)) & 1), x, y);
      }
      if (y >= vy && y < vy + 3) return step(STONE, 0.5, x, y);                                         // the rib itself
      if (y >= 214) { const t = ((x >> 3) + (y >> 2)) & 1; return step(STONE, 0.16 + 0.1 * t, x, y); }    // the far floor
      const row = Math.floor(y / 9), col = Math.floor((wrap(x) + (row & 1) * 10) / 20);
      if (y % 9 === 8 || (wrap(x) + (row & 1) * 10) % 20 === 19) return STONE[0];
      return step(STONE, 0.14 + 0.12 * hh(col, row, 31), x, y);
    }, { r: 2 });
    // the far colonnade: thin shafts with capitals at the bay borders, standing in front of the wall
    for (const c of [0, 160, 320]) mass(far, PL.far.z - 0.012, (x, y) => { const a = Math.abs(pd(x, c)); return y >= 60 && y < 214 && (a <= 5 || (y < 72 && a <= 8) || (y > 204 && a <= 8)); },
      [c - 9, 58, c + 9, 214], (x, y) => step(STONE, 0.32 + 0.1 * (Math.abs(pd(x, c)) % 3 === 0 ? 1 : 0), x, y), { r: 3, round: 1.6 });
    // the altar steps under the rose
    mass(far, PL.far.z - 0.012, (x, y) => { const a = Math.abs(pd(x, 240)); return (y >= 200 && a <= 40 + (y - 200) * 2) || (y >= 186 && y < 200 && a <= 16); },
      [190, 184, 290, 214], (x, y) => step(STONE, 0.3 + ((y - 200) % 4 === 0 ? 0.2 : 0), x, y), { r: 2 });
    // the glass: lead lines, panes emissive, the rose in rings of 12 petals
    for (let y = 0; y < H; y++) for (let x = 0; x < PER; x++) {
      let c = -1, e = 85;
      const L = lancet(x, y), rr = rose(x, y);
      if (L) {
        const [u, v] = L, mull = Math.abs(u) <= 0 || Math.abs(Math.abs(u) - 9) <= 0;
        const pane = Math.floor((u + 20) / 5) + 9 * Math.floor(v / 7), lead = (u + 20) % 5 === 0 || v % 7 === 0;
        const k = hh(pane, x < 240 ? 1 : 2, 33);
        if (mull) { c = STONE[2]; e = 0; } else if (lead) { c = WINE[0]; e = 0; }
        else c = k < 0.5 ? CRIM[3] : k < 0.68 ? CRIM[2] : k < 0.82 ? EMBER[3] : k < 0.92 ? GLASS[1] : EMBER[1];
      } else if (rr <= ROSE[2]) {
        const a = Math.atan2(y - ROSE[1], pd(x, ROSE[0])), seg = ((a + Math.PI) / (2 * Math.PI)) * 12, sf = seg % 1;
        const ring = rr < 9 ? 0 : rr < 22 ? 1 : rr < 36 ? 2 : 3;
        const lead = Math.abs(rr - 9) < 0.8 || Math.abs(rr - 22) < 0.8 || Math.abs(rr - 36) < 0.8 || (ring > 0 && (sf < 0.07 || sf > 0.93)) || (ring === 2 && Math.abs(sf - 0.5) < 0.06);
        if (lead) { c = WINE[0]; e = 0; }
        else c = ring === 0 ? EMBER[4] : ring === 1 ? (Math.floor(seg) & 1 ? CRIM[4] : EMBER[3]) : ring === 2 ? CRIM[3] : (Math.floor(seg) % 3 ? CRIM[2] : GLASS[1]);
        if (ring === 3 && !lead) e = 70;
      }
      if (c < 0) continue;
      far.brush({ z: PL.far.z, nx: 0, ny: 0, occ: 0, emis: e });
      far.put(x, y, c); far.put(x + PER, y, c);
    }
    // the glass spills its colour on the stone round it (real soft lights)
    lightP(240, 104, 120, 0xe8443a, 0.55); lightP(80, 140, 80, 0xe8643c, 0.4); lightP(400, 140, 80, 0xe8643c, 0.4);
  }
  if (show('1')) {
    // the nave arcade: clustered piers at 120 and 360, pointed arches with a moulded soffit, a gallery band above
    const piers = [120, 360], pw = 15, spring = 150;
    const pier = (/** @type {number} */ x) => Math.min(...piers.map((c) => Math.abs(pd(x, c))));
    const archOpen = (/** @type {number} */ x, /** @type {number} */ y) => {
      const a = pier(x); if (a <= pw) return false;
      const span = 240 - 2 * pw, hw = span / 2, cdx = Math.abs(a - 120);                 // distance from the arch centre
      if (y >= spring) return true;
      const R = span * 0.55, ay = spring - y; return (cdx + (R - hw)) ** 2 + ay * ay <= R * R;
    };
    const ins = (/** @type {number} */ x, /** @type {number} */ y) => y < 40 || !archOpen(x, y);
    mass(mid, PL.mid.z, ins, [0, 0, PER - 1, H - 1], (x, y, d, nx, ny) => {
      const a = pier(x);
      if (a <= pw) {                                                                       // the pier: three shafts, a capital, a base
        if (y >= spring - 10 && y < spring) return step(STONE, 0.42 + ((y & 1) ? 0.12 : 0), x, y);
        if (y >= 236) return step(STONE, 0.38, x, y);
        const sh = a <= 5 ? 0 : a <= 11 ? 1 : 2;
        return step(STONE, 0.22 + (sh === 1 ? 0.06 : 0) + (a === 5 || a === 11 ? -0.12 : 0), x, y);
      }
      if (y < 40) {                                                                        // the triforium band: little blind arches
        const u = ((wrap(x) % 20) + 20) % 20;
        if (y >= 20 && y < 34 && u >= 4 && u <= 15 && !(y < 24 && Math.abs(u - 9.5) > (y - 19) * 1.6)) return STONE[0];
        return step(STONE, y === 35 || y === 36 || y === 16 ? 0.45 : 0.22, x, y);
      }
      // the arch's moulded soffit: rings along the edge
      return step(STONE, d <= 1.5 ? 0.55 : d <= 3 ? 0.2 : 0.32, x, y);
    }, { r: 4, round: 1.8 });
    // demon statues on corbels at the piers: a seated horned figure, chunky, ~26 px
    const DEMON = [
      '..x.......x..', '..xx.....xx..', '...xxxxxxx...', '..xxxxxxxxx..', '..xxeexxeexx.', '..xxxxxxxxx..', '...xxxxxxx...',
      '.xxxxxxxxxxx.', 'xxxxxxxxxxxxx', 'xx.xxxxxxx.xx', 'xx.xxxxxxx.xx', 'xx.xxxxxxx.xx', '...xxxxxxx...', '..xxxxxxxxx..',
      '..xxx...xxx..', '.xxxx...xxxx.', 'xxxxxxxxxxxxx', '.xxxxxxxxxxx.'];
    for (const c of piers) {
      const x0 = c - 13, y0 = spring - 10 - DEMON.length * 2;
      const at = (/** @type {number} */ x, /** @type {number} */ y) => { const i = Math.floor(pd(x, x0) / 2), j = Math.floor((y - y0) / 2);
        return pd(x, x0) >= 0 && j >= 0 && j < DEMON.length && i < 13 ? DEMON[j][i] : '.'; };
      mass(mid, PL.mid.z - 0.01, (x, y) => at(x, y) !== '.', [x0 - 1, y0 - 1, x0 + 27, spring - 9],
        (x, y, d) => at(x, y) === 'e' ? EMBER[2] : step(STONE, d <= 1 ? 0.5 : 0.34, x, y),
        { r: 3, round: 1.4, tex: 0, emis: (x, y) => (at(x, y) === 'e' ? 110 : 0) });
      // its corbel
      mass(mid, PL.mid.z - 0.008, (x, y) => { const a = Math.abs(pd(x, c)); return y >= spring - 10 && y < spring - 4 && a <= 16 - (y - spring + 10); }, [c - 17, spring - 11, c + 17, spring - 3],
        (x, y) => step(STONE, 0.45, x, y), { r: 2 });
    }
    // censers on chains from the arch crowns (pos 0 and 240), ember slits glowing
    for (const [c, len] of [[0, 92], [240, 70]]) {
      const top = 40, cy = top + len;
      mass(mid, PL.mid.z - 0.006, (x, y) => {
        const dx = pd(x, c), k = Math.floor((y - top) / 4), ly = (y - top) % 4;
        if (y < top || y > cy + 14) return false;
        if (y < cy) return k & 1 ? dx === 0 : (Math.abs(dx) === 1 && ly > 0) || (ly === 0 && dx === 0);
        const t = y - cy; if (t < 3) return Math.abs(dx) <= 1 + t;                         // the lid
        if (t < 11) return Math.abs(dx) <= 6 - (t > 8 ? t - 8 : 0);                        // the bowl
        return Math.abs(dx) <= 1;                                                          // the drop finial
      }, [c - 8, top, c + 8, cy + 15], (x, y) => {
        const dx = pd(x, c), t = y - cy;
        if (t >= 5 && t <= 7 && Math.abs(dx) <= 4 && (dx & 1) === 0) return EMBER[2];
        return step(GOLD, t >= 3 ? 0.35 : 0.5, x, y);
      }, { r: 2, round: 1.2, emis: (x, y) => { const dx = pd(x, c), t = y - cy; return t >= 5 && t <= 7 && Math.abs(dx) <= 4 && (dx & 1) === 0 ? 120 : 0; } });
      lightP(c, cy + 7, 30, 0xf49a4a, 0.5);
    }
  }
  if (show('2')) {
    // near: candle banks on tiered iron racks (each candle a small emitter, each bank a real light) and pew ends
    const banks = [[70, 64], [300, 80]];
    for (const [c, bw] of banks) {
      const hw = bw / 2;
      mass(near, PL.near.z, (x, y) => { const dx = Math.abs(pd(x, c)); return (y >= 228 && y < 231 && dx <= hw) || (y >= 242 && y < 245 && dx <= hw - 8) || (y >= 256 && y < 259 && dx <= hw - 16) || (y >= 228 && (dx === hw || dx === hw - 1) ) || (y >= 259 && dx <= hw - 14); },
        [c - hw - 1, 226, c + hw + 1, H - 1], (x, y) => step(IRON, 0.35, x, y), { r: 2 });
      // candles: varied heights, tiers stepping back
      for (const [ty, tw] of [[228, hw - 2], [242, hw - 10], [256, hw - 18]]) {
        for (let dx = -tw; dx <= tw; dx += 4) {
          const ht = 4 + Math.floor(hh(dx + 99, ty, c) * 7), x = c + dx;
          near.brush({ z: PL.near.z - 0.006, nx: -0.4, ny: 0, occ: 0, emis: 0 });
          for (let j = 1; j <= ht; j++) for (const xx of [wrap(x), wrap(x) + PER]) { near.put(xx, ty - j, j === ht ? 0xe8d8c0 : 0xc8b49c); near.brush({ nx: 0.4 }); near.put(xx + 1, ty - j, 0xa89480); near.brush({ nx: -0.4 }); }
          near.brush({ z: PL.near.z - 0.008, nx: 0, ny: 0, emis: 125 });
          for (const xx of [wrap(x), wrap(x) + PER]) { near.put(xx, ty - ht - 1, EMBER[3]); near.put(xx, ty - ht - 2, EMBER[4]); if (hh(dx, ty, 5) > 0.5) near.put(xx + 1, ty - ht - 1, EMBER[2]); }
        }
      }
      lightP(c, 236, 70, 0xf4a04a, 0.75);
    }
    // pew ends with carved poppy-heads, dark wood
    for (const c of [170, 205, 420, 455]) mass(near, PL.near.z + 0.004, (x, y) => { const dx = Math.abs(pd(x, c)); return y >= 236 && dx <= 5 || (y >= 228 && y < 236 && dx <= 3 - ((y - 228) >> 2) + 1); },
      [c - 6, 226, c + 6, H - 1], (x, y) => step(WOOD, 0.4, x, y), { r: 2 });
    mass(near, PL.near.z + 0.008, (x, y) => { const u = wrap(x); return y >= 246 && ((u > 160 && u < 215) || (u > 410 && u < 465)); }, [0, 244, PER - 1, H - 1],
      (x, y) => step(WOOD, y === 246 ? 0.6 : 0.2, x, y), { r: 2 });
  }
}

/** @param {any} ctx */
function theme3(ctx) {
  const { sky, far, mid, near } = ctx.layers;
  if (show('0')) {
    // dark violet sky; a crack leaking pale heaven light (emissive, on the far layer so it blooms)
    skyPaint(sky, (x, y) => bands([[0, 0x0e0a14], [50, 0x161020], [120, 0x22182e], [180, 0x2e2038]])(x, y));
    const crackX = (/** @type {number} */ y) => 336 + Math.round(8 * Math.sin(y * 0.11) + 6 * (n1(y * 5, 40, 61) - 0.5) * 2);
    const crackW = (/** @type {number} */ y) => Math.max(0, Math.round(5 * Math.sin(Math.PI * Math.min(1, y / 150))));
    for (let y = 0; y < 150; y++) {
      const cx = crackX(y), w = crackW(y);
      for (let dx = -w - 2; dx <= w + 2; dx++) {
        const a = Math.abs(dx); const core = a <= w - 1, edge = a <= w;
        if (!edge && !(a <= w + 2 && ((x2(y) + dx) & 3) === 0 && y % 3 === 0)) continue;
        far.brush({ z: PL.far.z, nx: 0, ny: 0, emis: core ? 130 : 95 });
        const c = core ? HEAVEN[2] : HEAVEN[edge ? 1 : 0];
        far.put(cx + dx, y, c); far.put(cx + dx + PER, y, c);
      }
    }
    function x2(/** @type {number} */ y) { return y * 7; }
    // far palace: towers and domes, gold edged
    const towers = [[22, 96, 14], [296, 136, 18], [404, 100, 20], [456, 130, 14]];
    const sil = (/** @type {number} */ x, /** @type {number} */ y) => {
      if (y >= 214 - Math.round(8 * n1(x, 60, 62))) return true;
      for (const [cx, top, hw] of towers) {
        const dx = Math.abs(((x - cx + PER * 1.5) % PER) - PER / 2);
        if (dx <= hw && y >= top) return true;
        const sp = top - y; if (sp >= 0 && sp < hw * 2.2 && dx <= hw * (1 - sp / (hw * 2.2)) * 0.7) return true;   // spire
      }
      return false;
    };
    mass(far, PL.far.z, sil, [0, 0, PER - 1, H - 1], (x, y, d, nx, ny) => {
      if (d <= 1 && ny < -0.3) return step(GOLD, 0.5, x, y);
      if (y < 210 && (y % 24 === 0)) return step(GOLD, 0.3, x, y);                               // gold string courses
      return step(MARB, 0.28 + 0.1 * hh(Math.floor(x / 6), Math.floor(y / 14), 63), x, y);
    }, { r: 3, tex: 0 });
    // a branch of the crack, and the pale light it leaks onto the palace
    for (let t = 0; t < 40; t++) { const x = 336 + 6 + Math.round(t * 0.4), y = 54 + Math.round(t * 0.6 + 2 * Math.sin(t * 0.5)); far.brush({ z: PL.far.z, nx: 0, ny: 0, emis: t < 30 ? 120 : 90 });
      for (const xx of [x, x + PER]) { far.put(xx, y, t < 26 ? HEAVEN[2] : HEAVEN[0]); if (t < 16) far.put(xx, y + 1, HEAVEN[1]); } }
    lightP(336, 70, 150, 0x9be7ff, 0.55);
    // the great altar of the sanctum: three tiers of black marble with gold inlay, a horned reredos, two obelisks
    const AC = 192;
    const altar = (/** @type {number} */ x, /** @type {number} */ y) => {
      const a = Math.abs(pd(x, AC));
      if (y >= 196 && a <= 70) return true;
      if (y >= 182 && a <= 54) return true;
      if (y >= 168 && a <= 38) return true;
      if (y >= 150 && y < 168 && a <= 26) return true;                                     // the altar table
      if (y >= 70 && y < 150 && a <= 22 - (y < 90 ? 0 : 0)) {                              // the reredos with a pointed top
        if (y < 100) { const t = 100 - y; return a <= 22 * (1 - t / 34); } return true; }
      const hx = a - 22, hy = 104 - y; if (hx >= 0 && hx < 18 && hy >= 0 && Math.abs(hy - hx * 1.4) <= 3) return true;   // horns
      if (Math.abs(a - 60) <= 4 && y >= 110 && y < 196) return true;                         // obelisks
      if (Math.abs(a - 60) <= 4 - (110 - y) / 3 && y >= 98 && y < 110) return true;
      return false;
    };
    mass(far, PL.far.z - 0.01, altar, [AC - 80, 60, AC + 80, 214], (x, y, d, nx, ny) => {
      const a = Math.abs(pd(x, AC));
      if (d <= 1 && ny < -0.3) return step(GOLD, 0.6, x, y);
      if ((y === 196 || y === 182 || y === 168 || y === 150) && a <= 70) return step(GOLD, 0.5, x, y);
      if (y >= 104 && y < 146 && a <= 22 && (a === 16 || ((y - 104) % 14 === 0 && a < 16))) return step(GOLD, 0.45, x, y);   // inlay panels
      if (Math.abs(a - 60) <= 4 && y < 104) return step(GOLD, 0.6, x, y);
      return step(MARB, 0.22 + 0.1 * (((y >> 3) + (a >> 3)) & 1), x, y);
    }, { r: 3, round: 1.5 });
    far.brush({ z: PL.far.z - 0.014, nx: 0, ny: 0, emis: 115 });
    for (const dx of [-14, -6, 6, 14]) for (const xx of [wrap(AC + dx), wrap(AC + dx) + PER]) { far.put(xx, 148, EMBER[3]); far.put(xx, 147, EMBER[4]); }
    for (let y = 112; y < 126; y++) for (let dx = -4; dx <= 4; dx++) if (Math.abs(dx) + Math.abs(y - 119) <= 5) for (const xx of [wrap(AC + dx), wrap(AC + dx) + PER]) far.put(xx, y, Math.abs(dx) + Math.abs(y - 119) <= 2 ? CRIM[4] : CRIM[3]);
    lightP(AC, 140, 60, 0xf4a04a, 0.45);
    far.brush({ z: PL.far.z - 0.004, nx: 0, ny: 0, emis: 100 });
    for (const [cx, top, hw] of towers) for (let k = 0; k < 3; k++) {
      const wx = cx - 2 + (k - 1) * Math.max(4, hw >> 1), wy = top + 14 + k * 22;
      if (hw < 15 && k !== 1) continue;
      for (const xx of [wrap(wx), wrap(wx) + PER]) for (let j = 0; j < 5; j++) { far.put(xx, wy + j, EMBER[3]); far.put(xx + 1, wy + j, EMBER[3]); }
    }
  }
  if (show('1')) {
    // mid: black marble columns with gold capitals and bases; crimson banners between them
    const P = 120, cw = 18;
    const col = (/** @type {number} */ x, /** @type {number} */ y) => {
      const u = ((x % P) + P) % P;
      if (y < 14) return true;                                                       // entablature
      if (y < 20 && u < cw + 8) return true;
      return u >= 4 && u < cw + 4 && y < H;                                          // shaft
    };
    mass(mid, PL.mid.z, col, [0, 0, PER - 1, H - 1], (x, y, d, nx, ny) => {
      const u = ((x % P) + P) % P;
      if (y < 4 || (y >= 10 && y < 14) || (y >= 14 && y < 20) || (y > 228 && y < 236)) return step(GOLD, 0.35 + 0.25 * ((y & 1) ? 0 : 1), x, y);
      if (y < 14) return step(MARB, 0.35, x, y);
      const flute = ((u - 4) % 5 === 4);
      return flute ? MARB[1] : step(MARB, 0.34, x, y);
    }, { r: 9, round: 3, tex: 0 });
    // banners: hung from the entablature, swallow-tailed, a gold horned emblem
    for (let i = 0; i < 4; i++) {
      if (i === 1) continue;                                                       // the altar shows through this bay
      const cx = 4 + cw + (P - cw - 4) / 2 + i * P, hw = 15, bot = 120 + (i & 1) * 18;
      mass(mid, PL.mid.z - 0.004, (x, y) => {
        const dx = ((x - cx + PER * 1.5) % PER) - PER / 2;
        if (Math.abs(dx) > hw || y < 14) return false;
        return y <= bot - Math.round(10 * (1 - Math.abs(dx) / hw)) || (Math.abs(dx) > hw - 6 && y <= bot);
      }, [cx - hw - 1, 12, cx + hw + 1, bot + 1], (x, y, d) => {
        let dx = ((x - cx + PER * 1.5) % PER) - PER / 2;
        if (d <= 1.5 && Math.abs(dx) >= hw - 1) return step(GOLD, 0.5, x, y);
        const ey = y - 50, adx = Math.abs(dx);
        if ((adx <= 3 && ey >= 0 && ey < 10) || (ey >= -6 && ey < 2 && adx >= 4 && adx <= 6 && adx - 4 >= -ey / 3)) return step(GOLD, 0.6, x, y);
        return step(CRIM, 0.35 + 0.15 * ((Math.floor((x + 2) / 5)) & 1), x, y);
      }, { r: 3, tex: 0 });
    }
  }
  if (show('2')) {
    // near: a gold balustrade on a marble plinth along the bottom
    const bal = (/** @type {number} */ x, /** @type {number} */ y) => {
      if (y >= 250) return true;                                                   // plinth
      if (y >= 222 && y < 226) return true;                                          // rail
      const u = ((x % 12) + 12) % 12, t = y - 226;
      if (y >= 226 && y < 250) { const prof = t < 4 ? 2 : t < 14 ? 3 + Math.round(1.5 * Math.sin((t - 4) / 10 * Math.PI)) : 2; return Math.abs(u - 6) <= prof - 1; }
      const pu = ((x % 96) + 96) % 96; return pu < 8 && y >= 212;                    // posts
    };
    mass(near, PL.near.z, bal, [0, 208, PER - 1, H - 1], (x, y, d, nx, ny) => (y >= 250 ? step(MARB, 0.3 + (y < 252 ? 0.3 : 0), x, y) : step(GOLD, 0.3 + 0.2 * (ny < 0 ? 1 : 0), x, y)), { r: 2 });
  }
}

// ---- title: theme 1 world, a cracked sky with one beam, the little demon on an island ----
/** @param {any} ctx */
function title(ctx) {
  const { sky, far, mid, near } = ctx.layers, P = ctx.layers.surface;
  const sb = bands([[0, WINE[0]], [30, WINE[1]], [64, WINE[2]], [100, WINE[3]], [136, CRIM[1]], [170, CRIM[2]], [198, CRIM[3]], [222, CRIM[4]]]);
  const beam = (/** @type {number} */ x, /** @type {number} */ y) => { const cx = 298 - (y - 38) * 0.42; return y > 38 && Math.abs(x - cx) < 6 + (y - 38) * 0.07; };
  skyPaint(sky, (x, y) => (beam(x, y) && y > 14 ? (y < 120 ? WINE[4] : CRIM[3]) : n2(x, y * 3.5, 40, 5) > 0.7 && y > 40 && y < 200 ? WINE[2] : sb(x, y)));
  // the crack in the sky: a jagged split, white core, pale cyan lips, two branches (emissive)
  const bolt = (/** @type {number[][]} */ pts, /** @type {number} */ w) => {
    for (let k = 0; k < pts.length - 1; k++) { const [x0, y0] = pts[k], [x1, y1] = pts[k + 1], n = Math.max(Math.abs(x1 - x0), Math.abs(y1 - y0));
      for (let t = 0; t <= n; t++) { const x = Math.round(x0 + (x1 - x0) * t / n), y = Math.round(y0 + (y1 - y0) * t / n), ww = Math.max(0, w - Math.floor(k / 2));
        for (let d = -ww - 1; d <= ww + 1; d++) { far.brush({ z: PL.far.z, nx: 0, ny: 0, emis: Math.abs(d) <= ww ? 130 : 95 }); far.put(x + d, y, Math.abs(d) <= ww - 1 ? HEAVEN[2] : Math.abs(d) <= ww ? HEAVEN[1] : HEAVEN[0]); } } }
  };
  bolt([[262, 0], [276, 8], [270, 14], [290, 22], [284, 28], [300, 36], [296, 40]], 2);
  bolt([[276, 8], [300, 4], [322, 10], [344, 6]], 1);
  bolt([[290, 22], [268, 30], [256, 40]], 1);
  // far ridge + far islands
  const ridge = (/** @type {number} */ x) => 214 + Math.round(18 * n1(x, 80, 11) + 8 * n1(x, 24, 12));
  mass(far, PL.far.z, (x, y) => y >= ridge(x), [0, 200, PER - 1, H - 1], (x, y) => step(OBS, 0.2 + 0.25 * n2(x, y, 16, 3), x, y), { r: 4 });
  for (let i = 0; i < 5; i++) island(far, PL.far.z, 30 + i * 100 + Math.round(hh(i, 1, 9) * 30), 120 + Math.round(hh(i, 3, 9) * 60), 16 + Math.round(hh(i, 2, 9) * 22), 12, 20 + i, 0.4, { r: 2 });
  far.brush({ z: PL.far.z, nx: 0, ny: 0, emis: 120 });
  for (let i = 0; i < 30; i++) { const x = Math.floor(hh(i, 7, 4) * PER), y = 30 + Math.floor(hh(i, 8, 4) * 170); far.put(x, y, i % 3 ? EMBER[1] : EMBER[3]); far.put(x + (i & 1), y + 1 - (i & 1), EMBER[1]); }
  // the infernal cathedral on the horizon: two west towers with spires, the nave, a flying-buttress row, the rose glowing
  const cath = (/** @type {number} */ x, /** @type {number} */ y) => {
    if (x >= 40 && x <= 200 && y >= 150 && y < 236) return true;                                         // nave
    if (x >= 40 && x <= 200 && y >= 130 && y < 150 && Math.abs(x - 120) <= 80 - (150 - y) * 1.2 * 0 && y >= 150 - Math.max(0, 20 - Math.abs(x - 120) / 4)) return true; // roof ridge
    for (const [c, top, hw] of [[70, 70, 14], [170, 64, 14], [120, 96, 10], [24, 150, 6], [216, 144, 6]]) {
      const a = Math.abs(x - c); if (a <= hw && y >= top + hw * 3 && y < 236) return true;
      const t = top + hw * 3 - y; if (t >= 0 && a <= hw * (1 - t / (hw * 4)) + 0.5) return true;
      if (Math.abs(a - hw) <= 1 && t >= 0 && t < hw * 1.2 && (t & 3) < 2 && a <= hw + 1) return true;    // pinnacles
    }
    const bx = ((x - 40) % 32 + 32) % 32; if (x > 40 && x < 200 && y >= 150 - Math.max(0, 10 - bx) && y < 160 && bx < 10) return true;
    return false;
  };
  mass(far, PL.far.z - 0.01, cath, [10, 40, 230, 236], (x, y, d, nx, ny) => {
    if (d <= 1 && ny < -0.2) return step(OBS, 0.6, x, y);
    if (y > 160 && y < 220 && (x - 44) % 16 < 3 && x < 196) return OBS[0];                               // buttress shadows
    return step(OBS, 0.2 + 0.08 * (((x >> 2) + (y >> 3)) & 1), x, y);
  }, { r: 2 });
  far.brush({ z: PL.far.z - 0.014, nx: 0, ny: 0, emis: 115 });
  for (let y = 96; y < 128; y++) for (let x = 104; x < 137; x++) {
    const r2 = Math.hypot(x - 120, y - 112); if (r2 > 13) continue;
    const a = Math.atan2(y - 112, x - 120), seg = ((a + Math.PI) / (2 * Math.PI)) * 8 % 1;
    far.put(x, y, r2 < 3 ? EMBER[4] : r2 > 11.8 || seg < 0.12 || Math.abs(r2 - 7) < 0.7 ? WINE[0] : r2 < 7 ? EMBER[3] : CRIM[3]);
  }
  for (const [x, y] of [[66, 120], [74, 120], [166, 114], [174, 114], [60, 190], [90, 190], [150, 190], [180, 190]])
    for (let j = 0; j < 7; j++) { far.put(x, y + j, j < 2 ? EMBER[3] : CRIM[3]); far.put(x + 1, y + j, CRIM[3]); }
  lightP(120, 112, 70, 0xe8443a, 0.5);
  // mid islands either side
  island(mid, PL.mid.z, 40, 170, 70, 40, 41, 0.75, { r: 4 });
  island(mid, PL.mid.z, 430, 120, 84, 46, 42, 0.75, { r: 4 });
  // the hero island on the play plane, lit where the beam lands
  island(P, 0.42, 236, 186, 150, 70, 44, 1, { r: 4, occ: OCC_CAST });
  // beam light on the island top: a soft real light where it lands (added in render) + the beam's own pale px in the air
  near.brush({ z: PL.near.z, nx: 0, ny: 0, emis: 0 });
  const nearTop = (/** @type {number} */ x) => 252 - Math.round(12 * n1(x, 60, 21) + 6 * n1(x, 20, 22));
  mass(near, PL.near.z, (x, y) => y >= nearTop(x) && (x < 130 || x > 360), [0, 230, PER - 1, H - 1], (x, y) => step(OBS, 0.12, x, y), { r: 3 });
  figure(P, 232, 186);
}

// The little demon, ~34 px tall, facing right: a figure (form tones painted, flat in the light views; 1 px ink outline)
const FIG = [
  '..........kk........',
  '.........kHHk.......',
  '........kHHHk.......',
  '.......kHHHHk.......',
  '......kHHHHHHk......',
  '......kHHPPHHk......',
  '.....kHHHHHHHHk.....',
  '..kkkHHHHHHHHHHkkk..',
  '.kHHHHHHHHHHHHHHHHk.',
  '..kkBBBBpppppppkkk..',
  '...kBBBBppppppppk...',
  '...kBBBkGGkpGGkpk...',
  '...kBBkGssGkGssGk...',
  '...kBBkGssGGGssGk...',
  '...kBBBkGGkskGGkk...',
  '...kBBBBssssssskk...',
  '....kBBsssmmssk.....',
  '....kkCCCCCCCCkk....',
  '...kCCcCcCcCcCCCk...',
  '..kCCCcCcCcCCCCCwk..',
  '..kCCcCcCcCCCCCwWwk.',
  '..kCCCCCCCCCCCCkwk..',
  '...kCCCCCCCCCCCk....',
  '...kcCcCcCcCcCck....',
  '....kkkkLLkLLkkk....',
  '.......kLLkLLk......',
  '......kOOOkOOOk.....',
  '......kOOOOkOOOOk...',
  '.......kkkk.kkkk....',
];
const FIGC = { k: 0x14090e, H: 0x2a1a30, P: 0xff3d8a, B: 0x1a1220, p: 0xff3d8a, G: 0xff9cc2, s: 0xf4d8c8, m: 0xc0303a,
  C: 0x3b2a40, c: 0xff9cc2, w: 0xffe9a8, W: 0xffffff, L: 0x2a1a20, O: 0x3a2430 };
/** @param {any} P @param {number} fx @param {number} feetY */
function figure(P, fx, feetY) {
  const h = FIG.length, w = FIG[0].length, x0 = fx - (w >> 1), y0 = feetY - h;
  FIG.forEach((row, j) => [...row].forEach((ch, i) => {
    if (ch === '.') return;
    const shade = (ch === 'H' || ch === 'C' || ch === 'B') && i > w * 0.62;   // form tone on the shade side, painted (figure kit rule)
    let c = /** @type {any} */ (FIGC)[ch];
    if (shade) c = ch === 'H' ? 0x1e1226 : ch === 'C' ? 0x2a1e30 : 0x120c18;
    P.brush({ z: 0.36, nx: 0, ny: 0, occ: 0, emis: ch === 'W' || ch === 'w' ? 110 : 0 });
    P.put(x0 + i, y0 + j, c);
  }));
}

// ---- tiles mode: the 16 tiles on a 24 px grid; plus a test row of ground in bg mode ----
/** @param {any} ctx */
function tiles(ctx) {
  const P = ctx.layers.surface;
  for (let i = 0; i < 16; i++) putTile(P, i, 8 + i * 24, 40);
  // a small proof room: ground with corners, a platform, spikes, fill variants
  const room = [
    '..........................',
    '..........................',
    '.......<==>...............',
    '..........................',
    '[TTUT].........[TTTTTUT]..',
    'LFFFR..........LFFaFFbR...',
    'LFaFR^^^^^[TTTTFFFFFFFR...',
    'LFFFFTTTTTFFbFFFFFaFFFR...',
    'lBBBBBBBBBBBBBBBBBBBBBr...',
  ];
  const map = { F: 0, T: 1, '[': 2, ']': 3, L: 4, R: 5, B: 6, l: 7, r: 8, '=': 9, '<': 10, '>': 11, '^': 12, a: 13, b: 14, U: 15 };
  room.forEach((row, j) => [...row].forEach((ch, i) => { const k = /** @type {any} */ (map)[ch]; if (k !== undefined) putTile(P, k, 40 + i * 16, 96 + j * 16); }));
}
/** @param {any} ctx */
function groundStrip(ctx) {
  const P = ctx.layers.surface;
  for (let x = 0; x < W; x += 16) {
    const c = x / 16;
    putTile(P, c % 7 === 3 ? 15 : 1, x, 238);
    for (let y = 254; y < H; y += 16) putTile(P, c % 5 === 2 ? 13 : c % 9 === 4 ? 14 : 0, x, y);
  }
  for (let x = 560; x < 660; x += 16) putTile(P, x === 560 ? 10 : x + 16 >= 660 ? 11 : 9, x, 180);
}

// ---- env ----
const KEYPATCH = keyLight({ azimuth: 135, elevation: 38, color: KEY, intensity: KEYI, caster: 0, throw: 0 });
const ENV = withUrlEnv(STACK.apply(mergeEnv({
  palette: 'hell', grade: { dither: 0 }, lights: { dither: 0.02 },
  ambient: { near: FILL, far: FILL.map((c) => c * 1.6) },
  bloom: { threshold: 0.92, intensity: 1.4, halo: 0.05, radius: 8 },
  gi: { sky: [0, 0, 0], emissiveGain: 1.4 },
  emissiveGain: 0.6,
  litClamp: 0.85,
}, KEYPATCH)));

const STAGES = [
  { name: 'world', paint(/** @type {any} */ ctx) {
    if (MODE === 'tiles') return tiles(ctx);
    if (MODE === 'title') return title(ctx);
    (TH === 1 ? theme1 : TH === 2 ? theme2 : theme3)(ctx);
    if (ONLY === 'all' && Q.get('ground') !== '0') groundStrip(ctx);
  } },
];

/** @param {any} app */
const scene = (app) => ({
  camera: { x: 0, y: 0 },
  enter() {
    const baked = bakeScene({ layers: STACK.layers, stages: STAGES, view: [W, H], size: [W, H], seed: 7 });
    app.renderer.setEnvironment(ENV);
    app.renderer.preloadPalette('hell');
    app.setLayers(baked);
    // the title's beam lands on the island: a soft light where it touches down
  },
  /** @param {any} r */
  render(r) {
    for (const l of LIGHTS) r.addLight(l);
    if (MODE === 'title') r.addLight({ name: 'beam', x: 250, y: 178, radius: 70, color: hexToLinear(0xd8f6ff), intensity: 0.9, kind: 'point', soft: true });
  },
  inspect: () => ({ mode: MODE, theme: TH, only: ONLY, layers: STACK.layers.map((l) => l.name).join(',') }),
  boxes: () => (MODE === 'title' ? [{ name: 'demon', x: 222, y: 157, w: 20, h: 29 }] : []),
});

const app = await createApp({ canvas: /** @type {HTMLCanvasElement} */ (document.getElementById('view')), width: W, height: H,
  seed: 7, rendererOptions: { depth: STACK.depth }, scenes: { main: scene }, initial: 'main' });
app.start();
