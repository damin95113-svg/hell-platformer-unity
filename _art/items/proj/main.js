// @ts-check
// Item atlas: every prop, pickup, icon, shot and fx frame of the items sheets, each composed from surfaces
// (shape x form x material), lit by one top-left key (sheetEnv), palette-snapped. No backdrop: the depth view keys alpha.
// post.mjs cuts the cells (atlas.mjs layout), keys alpha from depth and adds the 1 px #14090e outline.
import { createApp, setFrame, withUrlEnv, bakeScene, buildPalette, registerPalette, sheetEnv, paintSurface,
  shapeEllipse, shapeRect, shapePoly, shapeCurve, shapeOp, shapeEdge, shapeLobes,
  formRound, formFlat, formBevel, formRidged, formRelief } from './engine/pixelcore.js';
import { layout, HELL_IDS, CURSE_IDS, RELIC_IDS, GAP } from './atlas.mjs';

const L = layout(), W = L.w, H = L.h;
setFrame(W, H);
const KEY = /** @type {[number, number]} */ ([-0.55, -0.83]);

// ramps dark -> light (art bible: wine shadows, crimson/ember mids, lamp highlights; heaven = white, gold, pale cyan)
const WINE = [0x14090e, 0x2a0f1c, 0x3b1220, 0x5a1e30, 0x7a2e40];
const CRIM = [0x2a0f1c, 0x7a1830, 0xc0303a, 0xe8643c, 0xf4a070];
const EMBER = [0x3b1220, 0x8a2a18, 0xe8643c, 0xf4c15a, 0xffe9a8];
const GOLD = [0x5a3410, 0xa8742a, 0xf4c15a, 0xffe9a8, 0xffffff];
const CYAN = [0x1e4a6a, 0x4a90b8, 0x9be7ff, 0xd8f6ff, 0xffffff];
const HEAV = [0x8a8aa8, 0xc4c8dc, 0xeef0f8, 0xffffff];
const STONE = [0x2a1f2c, 0x4a3a4a, 0x6e5c68, 0x9a8890, 0xc8b8b8];
const PALE = [0x4a4a60, 0x7a7a90, 0xaeb0c0, 0xdadbe6, 0xf6f6fa];
const WOOD = [0x2a120e, 0x4e2418, 0x7a3c20, 0xa8603a, 0xd08a50];
const IRON = [0x14090e, 0x2c2630, 0x4c4650, 0x7a7480, 0xb0a8b0];
const BONE = [0x5a4a3a, 0x9a8468, 0xcfbf9a, 0xf2e8cc];
const PURP = [0x1e0f2e, 0x3e2060, 0x6a40a0, 0xa070d0, 0xc9a6ff];
const GREEN = [0x0c2a1a, 0x1f5a3a, 0x3aa05a, 0x7be07b, 0xc0f4b0];
const BLUE = [0x14183e, 0x24387a, 0x3a64c8, 0x5aa9ff, 0xb0d8ff];
const RUST = [0x3a1a10, 0x6e3418, 0xa85a28, 0xd08a40];
const BLOOD = [0x14090e, 0x4a0a18, 0x8a1226, 0xc3122f, 0xff4a5a];
const HOT = [0x3b1220, 0xa02010, 0xff4a1a, 0xff8a3a, 0xffd08a];
const HST = [0x14090e, 0x2a1220, 0x43192e, 0x63263e, 0x8a3a50]; // hell stone: wine-purple masonry of the cathedral tiles
const RAMPS = [WINE, CRIM, EMBER, GOLD, CYAN, HEAV, STONE, PALE, WOOD, IRON, BONE, PURP, GREEN, BLUE, RUST, BLOOD, HOT, HST];
registerPalette('items', buildPalette({ ramps: RAMPS }));
const ENV = withUrlEnv({ palette: 'items', ...sheetEnv({ key: KEY, ambient: 0.26, intensity: 0.85 }), bloom: { threshold: 2, intensity: 0, radius: 3 }, lights: { dither: 0 }, grade: { dither: 0 } });

// ---- cell-local drawing kit: shapes in cell px, each part one surface, later parts nearer ----
/** @type {any} */ let P; let OX = 0, OY = 0, ZC = 0.54, DZ = 0.004, COUNT = 0;
const E = (cx, cy, rx, ry = rx) => shapeEllipse(OX + cx, OY + cy, rx, ry);
const R = (x, y, w, h) => shapeRect(OX + x, OY + y, w, h);
/** @param {number[][]} pts */
const Pg = (pts) => shapePoly(pts.map(([x, y]) => [OX + x, OY + y]));
/** @param {number[][]} pts @param {number | ((t: number) => number)} w */
const Cv = (pts, w, closed = false) => shapeCurve(pts.map(([x, y]) => [OX + x, OY + y]), { width: w, closed });
/** @param {any[]} s */
const OR = (...s) => s.reduce((a, b) => shapeOp(a, b, 'or'));
const SUB = (a, b) => shapeOp(a, b, 'sub');
const AND = (a, b) => shapeOp(a, b, 'and');
const RING = (cx, cy, rx, ry, t) => SUB(E(cx, cy, rx, ry), E(cx, cy, rx - t, ry - t));
const box = (s) => [s.x, s.y, s.w, s.h];
const sph = (s) => formRound({ of: 'sphere', box: box(s), light: KEY });
const cyl = (s) => formRound({ of: 'cylinder', box: box(s), light: KEY });
const cylX = (s) => formRound({ of: 'cylinderX', box: box(s), light: KEY });
const bev = (s, w = 1) => formBevel(s, { width: w, profile: 'round' });
const rel = (s) => formRelief({ shape: s, round: 3 });
const flat = () => formFlat();
/** a surface: shape, form ('s' sphere, 'c' cylinder, 'x' cylinderX, 'b' bevel, 'B' wide bevel, 'r' relief, 'f' flat, or a form), ramp, body, extra */
function S(shape, form, ramp, body, o = {}) {
  if (!shape || !shape.w) return;
  if (COUNT) { COUNT++; return; }
  const fm = typeof form === 'string' ? ({ s: sph, c: cyl, x: cylX, b: bev, B: (q) => bev(q, 2), r: rel, f: flat })[form](shape) : form;
  paintSurface(P, shape, fm, { ramp, body, occ: 0, ...o }, { z: ZC }); ZC -= DZ;
}
const glow = (e) => ({ emis: Math.round(e * 0.3) });  // emission only lifts a lit thing off the key; more snaps every light to one tone

// ---------------- props ----------------
const props = {
  chest(f) {
    S(R(2, 11, 28, 12), 'b', WOOD, 2, { pattern: null });
    S(R(2, 15, 28, 1), 'f', WOOD, 1);
    if (f === 2) { S(R(3, 10, 26, 3), 'f', GOLD, 3, glow(120)); S(OR(E(10, 10, 3, 1.5), E(17, 9, 3, 2), E(23, 10, 3, 1.5)), 's', GOLD, 2, glow(60)); }
    for (const x of [6, 23]) S(R(x, 11, 3, 12), 'c', GOLD, 1);
    S(R(14, 13, 4, 5), 'b', GOLD, 2);
    S(R(15, 15, 2, 2), 'f', WINE, 0);
    if (f === 0) { const lid = AND(E(16, 11, 14, 7), R(2, 4, 28, 7)); S(lid, 'x', WOOD, 3); for (const x of [6, 23]) S(AND(lid, R(x, 0, 3, 24)), 'x', GOLD, 1); }
    if (f === 1) { S(R(3, 9, 26, 2), 'f', GOLD, 3, glow(110)); const lid = AND(E(16, 8, 14, 6), R(2, 2, 28, 6)); S(lid, 'x', WOOD, 3); for (const x of [6, 23]) S(AND(lid, R(x, 0, 3, 24)), 'x', GOLD, 1); }
    if (f === 2) { const lid = R(3, 1, 26, 8); S(lid, formRidged(flat(), { along: 'u', period: 7, profile: 'round' }), WOOD, 1); for (const x of [6, 23]) S(R(x, 1, 3, 8), 'f', GOLD, 0); }
  },
  altar(f) {
    S(Pg([[8, 30], [40, 30], [37, 14], [11, 14]]), 'B', STONE, 2);
    S(R(5, 11, 38, 4), 'b', STONE, 3);
    S(RING(24, 22, 5, 5, 1), 'f', f ? BLOOD : WINE, f ? 4 : 2, f ? glow(110) : {});
    S(R(23, 19, 2, 7), 'f', f ? BLOOD : WINE, f ? 4 : 2, f ? glow(110) : {});
    S(E(24, 11, 10, 2.5), 'f', WINE, 0);
    S(E(24, 11, 8, 1.5), 's', BLOOD, f ? 4 : 2, f ? glow(100) : {});
    for (const x of [7, 38]) {
      S(R(x, 5, 3, 6), 'c', BONE, 2);
      if (f) S(Pg([[x - 0.5, 5], [x + 1.5, 0.5], [x + 3.5, 5]]), 'f', EMBER, 3, glow(120)); else S(R(x + 1, 3, 1, 2), 'f', WINE, 0);
    }
  },
  circle(f) {
    S(E(32, 9, 30, 5), 'f', STONE, 1);
    S(SUB(E(32, 9, 30, 5), E(32, 10, 30, 5)), 'f', STONE, 3);
    S(SUB(E(32, 9, 30, 5), E(32, 8, 30, 5)), 'f', STONE, 0);
    S(RING(32, 9, 28, 4, 1), 'f', f >= 1 ? BLOOD : WINE, f >= 1 ? 3 : 1, f >= 3 ? glow(110) : {});
    if (f >= 2) {
      S(RING(32, 9, 18, 2.5, 1), 'f', BLOOD, 3, f >= 3 ? glow(110) : {});
      for (const [x, y] of [[8, 8], [56, 8], [22, 12], [42, 12], [32, 5]]) S(R(x - 1, y, 3, 1), 'f', BLOOD, 4, f >= 3 ? glow(120) : {});
    } else for (const [x, y] of [[8, 8], [56, 8], [22, 12], [42, 12], [32, 5]]) S(R(x - 1, y, 3, 1), 'f', WINE, 2);
    if (f >= 3) S(E(32, 9, 14, 1.5), 'f', BLOOD, 4, glow(90));
  },
  rift(f) {
    // a jagged vertical crack; its zigzag walks one step per frame (period 4) so the loop closes
    const left = [], right = [];
    for (let y = 2; y <= 93; y += 6) {
      const t = (y - 2) / 91, w = 2 + 9 * Math.sin(Math.PI * Math.min(1, t * 1.05)) ** 0.8;
      const j = [0, 2, 0, -2][(Math.floor(y / 6) + f) % 4], c = 24 + [0, 2, -1, 1, -2][Math.floor(y / 6) % 5];
      left.push([c - w + j * 0.5, y]); right.push([c + w + j * 0.5, y]);
    }
    const outer = Pg([...left, ...right.reverse()]);
    S(outer, 'r', GOLD, 3, glow(90));
    const mid = Pg([...left.map(([x, y]) => [x + 3, y]), ...right.map(([x, y]) => [x - 3, y])]);
    S(AND(mid, outer), 'f', CYAN, 3, glow(120));
    S(AND(Pg([...left.map(([x, y]) => [x + 6, y]), ...right.map(([x, y]) => [x - 6, y])]), outer), 'f', HEAV, 3, glow(140));
    for (let k = 0; k < 4; k++) {
      const y = 6 + ((k * 24 + 90 - f * 6) % 96 + 96) % 96 * 0.9, x = [12, 36, 16, 33][k];
      if (y > 2 && y < 90) S(R(x, Math.round(y), 2, 2), 'f', k % 2 ? CYAN : GOLD, 3, glow(120));
    }
  },
  door(f) {
    const frame = OR(R(1, 10, 30, 37), E(16, 12, 15, 11));
    const hole = OR(R(6, 15, 20, 32), E(16, 15, 10, 8));
    S(SUB(frame, hole), formRidged(bev(SUB(frame, hole), 2), { along: 'v', period: 8, profile: 'step' }), STONE, f === 2 ? 1 : 2);
    if (f === 0) {
      S(hole, formRidged(flat(), { along: 'u', period: 5, profile: 'vee' }), WOOD, 2);
      for (const y of [20, 38]) S(R(6, y, 20, 2), 'c', IRON, 2);
      S(E(16, 29, 4, 4), 's', BLOOD, 3, glow(90));
      S(R(15, 26, 2, 6), 'f', WINE, 1); S(R(13, 28, 6, 2), 'f', WINE, 1);
    } else {
      S(hole, 'f', WINE, 0, { light: { unlit: true } });
      if (f === 1) S(AND(hole, E(16, 47, 12, 6)), 'f', EMBER, 1, glow(50));
      if (f === 2) S(AND(hole, E(16, 47, 12, 4)), 'f', WINE, 2);
    }
    S(E(16, 4, 3, 3), 's', f === 0 ? BLOOD : f === 1 ? GOLD : IRON, f === 2 ? 2 : 3, f === 1 ? glow(110) : {});
  },
  brazier(f) {
    S(Pg([[3, 30], [13, 30], [9, 25], [7, 25]]), 'b', IRON, 2);
    S(R(7, 18, 2, 10), 'c', IRON, 2);
    S(Pg([[1, 14], [15, 14], [12, 19], [4, 19]]), 'b', IRON, 3);
    S(E(8, 14, 6, 1.5), 'f', EMBER, 2, glow(100));
    const dx = [0, 1, 0, -1][f], h = [10, 12, 11, 9][f];
    S(Pg([[2, 14], [4, 10], [8 + dx, 14 - h], [12, 9], [14, 14]]), 'f', EMBER, 2, glow(110));
    S(Pg([[5, 14], [8 + dx, 14 - h + 4], [11, 14]]), 'f', EMBER, 3, glow(130));
    S(R([5, 10, 7, 9][f], [2, 4, 0, 3][f], 1, 2), 'f', EMBER, 3, glow(120));
  },
  statue() {
    S(R(9, 52, 30, 11), formRidged(bev(R(9, 52, 30, 11), 2), { along: 'v', period: 4, profile: 'step' }), STONE, 2);
    for (const s of [-1, 1]) {
      const wing = Pg([[24 + s * 4, 30], [24 + s * 19, 17], [24 + s * 21, 28], [24 + s * 16, 40], [24 + s * 6, 44]].map(([x, y]) => [x, y]));
      S(wing, formRidged(rel(wing), { along: 'v', period: 4, profile: 'round' }), PALE, 1, { wear: 0.2 });
    }
    const robe = Pg([[16, 52], [32, 52], [28, 27], [20, 27]]);
    S(robe, formRidged(cyl(robe), { along: 'u', period: 3, profile: 'round' }), PALE, 3, { wear: 0.25 });
    S(E(24, 33, 3, 2), 's', PALE, 3);
    S(E(24, 22, 5, 5), 's', PALE, 3);
    S(RING(24, 13, 6, 2, 1), 'f', GOLD, 2, glow(60));
  },
  barrel() { // charred staves, iron hoops with rivets, a bung that weeps blood
    const b = OR(R(2.5, 3, 11, 15), E(8, 10.5, 6, 7));
    const body = AND(b, R(0, 2, 16, 17));
    S(body, formRidged(cyl(body), { along: 'u', period: 3, profile: 'vee' }), WOOD, 2, { wear: 0.3 });
    for (const y of [5, 14]) { S(AND(b, R(0, y, 16, 2)), 'x', IRON, 3); for (const x of [4, 8, 12]) S(R(x, y + 0.5, 1, 1), 'f', IRON, 4); }
    S(E(8, 2.5, 5, 1.5), 'f', WOOD, 1);
    S(R(9, 9, 2, 2), 'b', WOOD, 0);
    S(R(9.5, 11, 1, 3), 'f', BLOOD, 3); S(R(9.5, 16, 1, 1), 'f', BLOOD, 3);
  },
  sign(f) {
    S(E(8, 8, 6.5, 6.5), 's', WINE, 3);
    [() => { S(Cv([[4, 4], [12, 12]], 1.5), 'f', IRON, 4); S(Cv([[12, 4], [4, 12]], 1.5), 'f', IRON, 4); S(R(3, 11, 3, 2), 'f', GOLD, 2); S(R(10, 11, 3, 2), 'f', GOLD, 2); },
      () => { S(R(4, 7, 8, 5), 'b', WOOD, 3); S(AND(E(8, 7, 4, 2.5), R(4, 4, 8, 3)), 'x', WOOD, 3); S(R(7, 8, 2, 2), 'f', GOLD, 3); },
      () => { S(E(8, 10, 4, 3.5), 's', BONE, 2); S(Pg([[6, 7], [10, 7], [11, 4], [5, 4]]), 'f', BONE, 1); S(R(7, 9, 2, 3), 'f', GOLD, 2, glow(40)); },
      () => { S(OR(E(8, 10, 3, 3), Pg([[5, 9], [8, 3], [11, 9]])), 's', BLOOD, 3, glow(40)); },
      () => { S(Pg([[8, 2], [10, 6], [8, 9], [10, 14], [6, 9], [8, 6], [6, 3]]), 'f', CYAN, 3, glow(120)); },
      () => { S(R(4, 4, 8, 8), 'b', BONE, 3); for (const [x, y] of [[5, 5], [7, 7], [9, 9]]) S(R(x, y, 2, 2), 'f', WINE, 0); },
      () => { S(E(8, 8, 4, 4), 's', BONE, 3); S(Pg([[4, 7], [2, 2], [6, 5]]), 'f', CRIM, 2); S(Pg([[12, 7], [14, 2], [10, 5]]), 'f', CRIM, 2); S(R(6, 8, 1, 2), 'f', WINE, 0); S(R(9, 8, 1, 2), 'f', WINE, 0); S(R(7, 11, 2, 1), 'f', WINE, 0); },
      () => { S(R(5, 3, 1, 10), 'f', IRON, 4); S(Pg([[6, 3], [12, 5], [6, 8]]), 'f', CRIM, 3); },
    ][f]();
  },
};

// ---------------- props, hell-cathedral pass (replaces the first versions above) ----------------
/** a lancet (pointed gothic) arch: spring line `spring`, apex `top`, half width `hw`, down to `bot` */
const lancet = (cx, top, spring, hw, bot) => {
  const L = [], Rr = [];
  for (let i = 0; i <= 8; i++) { const t = i / 8, y = spring - (spring - top) * t, h = hw * Math.sqrt(1 - t ** 1.7); L.push([cx - h, y]); Rr.push([cx + h, y]); }
  return Pg([[cx - hw, bot], ...L, ...Rr.reverse(), [cx + hw, bot]]);
};
const tongue = (cx, base, h, w, lean) => Pg([[cx - w, base], [cx - w * 0.7, base - h * 0.45], [cx + lean, base - h], [cx + w * 0.7, base - h * 0.45], [cx + w, base]]);
const props2 = {
  chest(f) { // reliquary coffer: black-lacquered body, gabled lid, gold fittings
    for (const x of [3, 26]) S(R(x, 20, 3, 2.5), 'b', GOLD, 2);
    const body = R(3, 11, 26, 10);
    S(body, 'b', WINE, 3);
    for (const x of [6, 13, 20]) S(lancet(x + 3, 13, 15, 2.5, 19), 'f', WINE, 1);
    for (const y of [11, 19]) S(R(3, y, 26, 1.5), 'x', GOLD, 2);
    for (const s of [0, 1]) { const x = s ? 29 : 3, d = s ? -1 : 1; S(OR(R(s ? 27 : 3, 11, 2, 4), R(s ? 27 : 3, 17, 2, 4), Pg([[x, 15], [x + d * 2, 15], [x + d * 3, 16], [x + d * 2, 17], [x, 17]])), 'b', GOLD, 2); }
    S(Pg([[14.5, 13.5], [17.5, 13.5], [17.5, 16], [16, 17.5], [14.5, 16]]), 'b', GOLD, 3);
    S(R(15.5, 14.5, 1, 1.5), 'f', WINE, 0);
    const lidAt = (dy) => {
      const lid = Pg([[2, 11.5 + dy], [30, 11.5 + dy], [27, 5.5 + dy], [5, 5.5 + dy]]);
      S(lid, formRidged(bev(lid), { along: 'u', period: 4, profile: 'step' }), WINE, 3);
      S(R(2, 10 + dy, 28, 1.5), 'x', GOLD, 2);
      S(R(5, 4.5 + dy, 22, 1.5), 'x', GOLD, 3);
      for (const x of [5, 27]) S(E(x, 4 + dy, 1.2, 1.2), 's', GOLD, 3);
      S(OR(R(15.5, 2 + dy, 1, 3), R(14, 3 + dy, 4, 1)), 'f', GOLD, 3, glow(40));
      for (const x of [10, 22]) S(E(x, 8 + dy, 1.2, 1.2), 's', BLOOD, 4, { light: { gloss: 0.7 } });
    };
    if (f === 0) lidAt(0);
    if (f === 1) { S(R(4, 9.5, 24, 2), 'f', GOLD, 3, glow(120)); lidAt(-1); }
    if (f === 2) {
      const back = Pg([[4, 2], [28, 2], [30, 10], [2, 10]]);
      S(back, formRidged(flat(), { along: 'u', period: 4, profile: 'step' }), WINE, 1);
      S(R(2, 9, 28, 1.5), 'x', GOLD, 1);
      S(R(4, 10, 24, 2.5), 'f', GOLD, 3, glow(120));
      S(E(16, 9, 3.5, 3.5), 's', HEAV, 3, glow(130));
      S(E(16, 9, 1.5, 1.5), 'f', CYAN, 3, glow(130));
    }
  },
  altar(f) { // carved blood altar: block courses, horned skull relief, runes, overflowing basin, candle clusters
    const base = Pg([[6, 30.5], [42, 30.5], [40, 16], [8, 16]]);
    S(base, formRidged(formRidged(bev(base, 2), { along: 'u', period: 7, profile: 'step' }), { along: 'v', period: 5, profile: 'step' }), STONE, 2, { wear: 0.3 });
    S(R(5, 28, 38, 3), 'b', STONE, 3);
    const panel = lancet(24, 18, 21, 7, 28);
    S(panel, 'f', STONE, 0);
    S(E(24, 24, 3.5, 3), 's', BONE, 2);
    S(R(22.5, 26, 3, 2), 'f', BONE, 1);
    for (const s of [-1, 1]) S(Cv([[24 + s * 3, 22.5], [24 + s * 6, 21], [24 + s * 6.5, 18.5]], (t) => 2 - t), 'r', CRIM, 2);
    for (const x of [22.5, 25]) S(R(x, 23.5, 1, 1.5), 'f', f ? BLOOD : WINE, f ? 4 : 0, f ? glow(130) : {});
    for (const [x, g] of [[11, 0], [35, 1]]) {
      S(R(x - 2, 19, 5, 8), 'f', STONE, 1);
      const rune = g ? OR(R(x, 20, 1, 6), R(x - 1, 21, 3, 1), R(x - 1, 24, 1, 1), R(x + 1, 24, 1, 1)) : OR(R(x, 20, 1, 6), R(x - 1, 22, 3, 1), R(x + 1, 20, 1, 2));
      S(rune, 'f', f ? BLOOD : WINE, f ? 4 : 2, f ? glow(120) : {});
    }
    S(R(4, 13, 40, 4), formRidged(bev(R(4, 13, 40, 4)), { along: 'u', period: 9, profile: 'step' }), STONE, 3);
    S(R(4, 16, 40, 1), 'x', GOLD, 1);
    const bowl = AND(E(24, 10, 10, 4), R(14, 10, 20, 3.5));
    S(bowl, 'x', STONE, 3);
    S(E(24, 10.5, 8.5, 1.3), 'f', BLOOD, f ? 4 : 3, f ? glow(70) : { light: { gloss: 0.6 } });
    for (const [x, l] of [[17, 4], [30, 7], [26, 3]]) S(R(x, 12, 1, l), 'f', BLOOD, 3);
    for (const [x, h] of [[5, 6], [8, 9], [11, 5], [36, 5], [39, 9], [42, 6]]) {
      S(R(x, 13 - h, 2, h), 'c', BONE, 2);
      S(R(x, 13 - h, 2, 1), 'f', BONE, 3);
      if (f) { S(tongue(x + 1, 13 - h, 3, 1.2, 0), 'f', EMBER, 3, glow(120)); S(R(x + 0.5, 12 - h, 1, 1), 'f', GOLD, 4, glow(140)); }
      else S(R(x + 0.5, 12 - h, 1, 1), 'f', WINE, 0);
    }
  },
  rift(f) { // a crack of heaven light: torn dark rim, gold, cyan, white core; branch cracks; rising motes; period 4
    const left = [], right = [];
    for (let y = 2; y <= 93; y += 4) {
      const t = (y - 2) / 91, w = 1.5 + 10 * Math.sin(Math.PI * t) ** 0.9;
      const k = Math.floor(y / 4), j = [0, 1.5, 0, -1.5][(k + f) % 4], c = 24 + [0, 2, -1, 1.5, -2, 1][k % 6] + 2 * Math.sin(t * 6);
      left.push([c - w + j - (k % 3 === 0 ? 1.5 : 0), y]); right.push([c + w + j + (k % 3 === 1 ? 1.5 : 0), y]);
    }
    const band = (d) => Pg([...left.map(([x, y], i) => [Math.min(x + d, (x + right[i][0]) / 2 - 0.3), y]), ...right.map(([x, y], i) => [Math.max(x - d, (x + left[i][0]) / 2 + 0.3), y]).reverse()]);
    const rim = Pg([...left.map(([x, y]) => [x - 2, y]), ...right.map(([x, y]) => [x + 2, y]).reverse()]);
    S(rim, 'r', PURP, 1);
    for (const [pts, w] of [[[[18, 30], [10, 24], [6, 25]], 1.4], [[[30, 46], [38, 40], [42, 41]], 1.4], [[[19, 62], [12, 70], [9, 69]], 1.2], [[[29, 18], [35, 12]], 1.2], [[[28, 76], [35, 82]], 1.2]]) {
      S(Cv(pts, w + 2), 'f', PURP, 1); S(Cv(pts, w), 'f', GOLD, 3, glow(110));
    }
    S(band(0), 'r', GOLD, 2, glow(60));
    S(band(3), 'f', CYAN, 2, glow(60));
    S(band(6), 'f', HEAV, 3, glow(100));
    // motes rise 4 px a frame in short lanes, two per lane 16 px apart: the set of positions repeats every 4 frames
    for (const [k, [x, y0]] of [[11, 18], [37, 28], [14, 58], [35, 56], [8, 40], [40, 50]].entries()) for (const j of [0, 1]) {
      const y = y0 + ((j * 16 - f * 4) % 32 + 32) % 32;
      S(R(x, y, k % 3 ? 1 : 2, k % 3 ? 1 : 2), 'f', k % 2 ? CYAN : GOLD, 3, glow(130));
    }
  },
  door(f) { // cathedral gate: columns, stepped lancet archivolts, demon-face keystone
    const out = lancet(16, 2, 20, 14.5, 46.5);
    S(out, formRidged(bev(out, 2), { along: 'v', period: 6, profile: 'step' }), STONE, f === 2 ? 1 : 2, { wear: 0.25 });
    S(SUB(lancet(16, 5, 21, 11.5, 46.5), lancet(16, 8, 22, 9.5, 46.5)), formRidged(bev(lancet(16, 5, 21, 11.5, 46.5)), { along: 'u', period: 3, profile: 'round' }), STONE, f === 2 ? 0 : 1);
    const hole = lancet(16, 8, 22, 9.5, 46.5);
    if (f === 0) {
      S(hole, formRidged(flat(), { along: 'u', period: 3, profile: 'vee' }), WOOD, 1);
      S(R(15.5, 9, 1, 38), 'f', WINE, 0);
      for (const y of [22, 33, 42]) { S(AND(hole, R(0, y, 32, 2)), 'x', IRON, 3); for (const x of [9, 13, 18, 22]) S(R(x, y + 0.5, 1, 1), 'f', GOLD, 3); }
      S(E(16, 28, 3.5, 3.5), 's', BLOOD, 3, glow(80));
      S(OR(R(15.5, 26, 1, 4), R(14, 27.5, 4, 1)), 'f', BLOOD, 4, glow(130));
    } else {
      S(hole, 'f', WINE, 0, { light: { unlit: true } });
      S(AND(hole, R(0, 40, 32, 1)), 'f', WINE, 1, { light: { unlit: true } });
      S(AND(hole, R(0, 43, 32, 1)), 'f', WINE, 1, { light: { unlit: true } });
      if (f === 1) { S(AND(hole, E(16, 47, 9, 5)), 'f', EMBER, 1, glow(60)); S(AND(hole, E(16, 47, 5, 2)), 'f', EMBER, 2, glow(90)); }
    }
    for (const x of [1.5, 26.5]) {
      S(R(x, 20, 4, 25), formRidged(cyl(R(x, 20, 4, 25)), { along: 'u', period: 2, profile: 'round' }), STONE, 3);
      S(R(x - 0.5, 18, 5, 2.5), 'b', STONE, 3); S(R(x - 0.5, 43.5, 5, 3), 'b', STONE, 2);
    }
    // the keystone: a horned demon face, its eyes lit by the gate's state
    for (const s of [-1, 1]) S(Pg([[16 + s * 2.5, 4], [16 + s * 6, 0.8], [16 + s * 4.5, 5.5]]), 'f', CRIM, 2);
    S(E(16, 6, 4, 3.5), 's', STONE, 3);
    S(Pg([[13.5, 8.5], [18.5, 8.5], [16, 10.5]]), 'f', STONE, 2);
    S(R(14.5, 8.5, 3, 1), 'f', WINE, 0);
    for (const x of [13.5, 17.5]) S(R(x, 5, 1, 1), 'f', f === 2 ? WINE : f === 1 ? EMBER : BLOOD, f === 2 ? 0 : 4, f === 2 ? {} : glow(140));
  },
  brazier(f) { // wrought iron: scrolled tripod, barred bowl with claws, layered flame
    for (const s of [-1, 1]) { S(Cv([[8, 19], [8 + s * 2, 24], [8 + s * 4.5, 28], [8 + s * 5.5, 29.5]], 1.4), 'f', IRON, 3); S(RING(8 + s * 5, 28.5, 1.6, 1.6, 0.9), 'f', IRON, 3); }
    S(R(7.5, 18, 1, 12), 'c', IRON, 2);
    S(R(5, 30, 6, 1), 'f', IRON, 2);
    S(E(8, 18.5, 2, 1.2), 's', IRON, 3);
    for (const s of [-1, 1]) S(Pg([[8 + s * 6, 13], [8 + s * 6.8, 9], [8 + s * 5, 12]]), 'f', IRON, 4);
    const bowl = Pg([[1.5, 13], [14.5, 13], [11.5, 18], [4.5, 18]]);
    S(bowl, formRidged(bev(bowl), { along: 'u', period: 2, profile: 'round' }), IRON, 3);
    S(R(1.5, 12, 13, 1.5), 'x', IRON, 4);
    S(E(8, 12, 5.5, 1.3), 'f', EMBER, 2, glow(110));
    const H = [[8, 11, 9, 7], [10, 7, 11, 8], [9, 9, 10, 6], [7, 10, 8, 9]][f], Ln = [[1, -1, 0], [0, 1, -1], [-1, 0, 1], [0, -1, 1]][f];
    S(tongue(5, 12, H[1], 2.5, Ln[0]), 'f', EMBER, 2, glow(110));
    S(tongue(11, 12, H[3], 2.5, Ln[2]), 'f', EMBER, 2, glow(110));
    S(tongue(8, 12, H[0], 3.5, Ln[1]), 'f', EMBER, 3, glow(120));
    S(tongue(8, 12, H[2] - 4, 2, Ln[1]), 'f', GOLD, 3, glow(130));
    S(R([4, 11, 6, 10][f], [2, 1, 3, 0.5][f], 1, 1), 'f', EMBER, 4, glow(130));
  },
  statue() { // gothic angel: tiered pedestal, upswept feathered wings, bowed veiled head, praying hands, blood tear
    S(R(7, 56, 34, 6.5), formRidged(bev(R(7, 56, 34, 6.5), 2), { along: 'u', period: 6, profile: 'step' }), STONE, 2, { wear: 0.3 });
    S(R(10, 49, 28, 7), 'b', STONE, 3);
    for (const x of [13, 21, 29]) S(lancet(x + 3, 50, 52, 2.5, 55), 'f', STONE, 1);
    S(R(8, 46.5, 32, 3), 'b', STONE, 3);
    for (const s of [-1, 1]) {
      const m = (pts) => pts.map(([x, y]) => [24 + s * x, y]);
      const wing = Pg(m([[3, 28], [7, 20], [12, 11], [17, 4], [21, 1.5], [21.5, 9], [20.5, 18], [18, 28], [14, 37], [9, 43], [4, 42]]));
      S(wing, formRidged(rel(wing), { along: 'v', period: 4, profile: 'round' }), PALE, 1, { wear: 0.2 });
      const cov = Pg(m([[3, 28], [8, 19], [13, 12], [16, 13], [14, 22], [10, 31], [5, 34]]));
      S(cov, formRidged(rel(cov), { along: 'u', period: 3, profile: 'round' }), PALE, 2);
      for (const k of [0, 1, 2]) S(Cv(m([[19 - k * 0.5, 14 + k * 8], [14 - k * 2, 24 + k * 7]]), 1), 'f', PALE, 1);
    }
    const robe = Pg([[16, 47], [32, 47], [30, 33], [28, 25], [20, 25], [18, 33]]);
    S(robe, formRidged(cyl(robe), { along: 'u', period: 2.5, profile: 'round' }), PALE, 3, { wear: 0.25 });
    S(Pg([[19, 26], [29, 26], [27, 31], [21, 31]]), 'r', PALE, 3);
    // folded sleeves over the chest, then the bowed, veiled head: closed eyes, one blood tear
    for (const s of [-1, 1]) S(Pg([[24 + s * 6, 27], [24 + s * 4, 34], [24 + s * 0.5, 35], [24 + s * 1, 31]]), 'r', PALE, 2);
    S(Pg([[22.5, 29], [25.5, 29], [25, 35], [23, 35]]), 'c', PALE, 4);
    S(Pg([[24, 13.5], [29.5, 19], [30, 27], [18, 27], [18.5, 19]]), formRidged(rel(Pg([[24, 13.5], [29.5, 19], [30, 27], [18, 27], [18.5, 19]])), { along: 'u', period: 3, profile: 'round' }), STONE, 3);
    S(E(23.5, 21.5, 3.5, 4), 's', PALE, 4);
    S(R(21, 21, 2, 1), 'f', STONE, 1); S(R(25, 21, 2, 1), 'f', STONE, 1);
    S(R(23, 23.5, 1, 1), 'f', PALE, 1);
    S(R(21.5, 22, 1, 3), 'f', BLOOD, 3);
    S(Cv([[28, 37], [26, 41], [27, 45]], 1), 'f', PALE, 0);
    S(SUB(RING(24, 11.5, 6, 2.5, 1), R(27, 8, 1, 2)), 'x', GOLD, 3, glow(70));
  },
};

// ---------------- props, grand pass (2026-12-13): special-room monuments at ~2.5-3x ----------------
// Repeated small marks (studs, candles, links, bottles) are ONE shape each (OR), so a cell stays under ~60 parts
// and the per-part z step stays above the relief depth.
const sag = (x0, y0, x1, y1, s, n = 10) => Array.from({ length: n + 1 }, (_, i) => { const t = i / n; return [x0 + (x1 - x0) * t, y0 + (y1 - y0) * t + s * 4 * t * (1 - t)]; });
/** chain links along a polyline: light links and dark gaps alternating every 1.5 px */
const chain = (pts, ramp = IRON) => {
  const lit = [], dark = []; let k = 0;
  for (let i = 0; i < pts.length - 1; i++) {
    const [ax, ay] = pts[i], [bx, by] = pts[i + 1], n = Math.max(1, Math.round(Math.hypot(bx - ax, by - ay) / 1.5));
    for (let j = 0; j < n; j++, k++) { const t = j / n; (k % 3 === 2 ? dark : lit).push(R(Math.round(ax + (bx - ax) * t), Math.round(ay + (by - ay) * t), 1, 1)); }
  }
  if (lit.length) S(OR(...lit), 'f', ramp, 3);
  if (dark.length) S(OR(...dark), 'f', ramp, 1);
};
const candles = (list, lit = true, f = 0) => { // [x, baseY, h] each; one body shape, one flame shape, one core shape
  S(OR(...list.map(([x, y, h]) => R(x, y - h, 2, h))), 'c', BONE, 2);
  if (!lit) { S(OR(...list.map(([x, y, h]) => R(x + 0.5, y - h - 1, 1, 1))), 'f', WINE, 0); return; }
  S(OR(...list.map(([x, y, h], i) => tongue(x + 1, y - h, 3 + ((i + f) % 3 === 0 ? 1 : 0), 1.3, [0, 0.5, -0.5][(i + f) % 3]))), 'f', EMBER, 3, glow(120));
  S(OR(...list.map(([x, y, h]) => R(x + 0.5, y - h - 1, 1, 1))), 'f', GOLD, 4, glow(140));
};
const props3 = {
  coffer: (f) => props2.chest(f),
  door(f) { // 56x88 cathedral gate: buttress columns with spires, stepped archivolts, rose-window tympanum, demon keystone
    const dim = f === 2;
    const out = lancet(28, 3, 32, 25.5, 86.5);
    S(out, formRidged(bev(out, 2), { along: 'v', period: 6, profile: 'step' }), HST, dim ? 2 : 3, { wear: 0.25 });
    const a1 = lancet(28, 7, 34, 20.5, 86.5), a2 = lancet(28, 11, 36, 17, 86.5), hole = lancet(28, 12.5, 37, 15.5, 86.5);
    S(SUB(a1, a2), formRidged(bev(a1), { along: 'u', period: 3, profile: 'round' }), HST, dim ? 1 : 2);
    S(SUB(a2, hole), 'f', GOLD, dim ? 1 : 2);
    if (f === 0) {
      const tym = AND(hole, R(0, 0, 56, 33));
      S(tym, formRidged(flat(), { along: 'v', period: 4, profile: 'step' }), HST, 1);
      S(RING(28, 24, 6.5, 6.5, 1.5), 'x', GOLD, 2);
      S(E(28, 24, 5, 5), 'f', BLOOD, 3, glow(90));
      S(OR(R(27.5, 19, 1, 10), R(23, 23.5, 10, 1), Cv([[24.5, 20.5], [31.5, 27.5]], 1), Cv([[31.5, 20.5], [24.5, 27.5]], 1)), 'f', GOLD, 2);
      const leaf = AND(hole, R(0, 33, 56, 55));
      S(leaf, formRidged(flat(), { along: 'u', period: 4, profile: 'vee' }), WOOD, 1);
      S(R(27.5, 33, 1, 53), 'f', WINE, 0);
      S(OR(...[42, 58, 74].map((y) => AND(hole, R(0, y, 56, 2)))), 'x', IRON, 3);
      S(OR(...[42, 58, 74].flatMap((y) => [15, 20, 25, 31, 36, 41].map((x) => R(x, y + 0.5, 1, 1)))), 'f', GOLD, 3);
      S(R(12, 32, 32, 2), 'x', GOLD, 2);
      S(OR(RING(24.5, 51, 2.2, 2.2, 0.9), RING(31.5, 51, 2.2, 2.2, 0.9)), 'f', GOLD, 3);
    } else {
      S(hole, 'f', WINE, 0, { light: { unlit: true } });
      S(OR(AND(hole, R(0, 77, 56, 1)), AND(hole, R(0, 81, 56, 1)), AND(hole, R(0, 84, 56, 1))), 'f', WINE, 1, { light: { unlit: true } });
      if (f === 1) {
        S(AND(hole, R(0, 13, 56, 5)), 'f', IRON, 1);
        S(OR(...[16, 20, 24, 28, 32, 36, 40].map((x) => AND(hole, Pg([[x - 0.5, 13], [x + 1.5, 13], [x + 1.5, 19], [x + 0.5, 21], [x - 0.5, 19]])))), 'f', IRON, 3);
        S(AND(hole, E(28, 87, 13, 8)), 'f', EMBER, 1, glow(60));
        S(AND(hole, E(28, 87, 7, 3.5)), 'f', EMBER, 2, glow(100));
      }
    }
    for (const x of [3, 46]) {
      S(Pg([[x + 0.5, 30], [x + 3.5, 15], [x + 6.5, 30]]), formRidged(bev(Pg([[x + 0.5, 30], [x + 3.5, 15], [x + 6.5, 30]])), { along: 'v', period: 4, profile: 'step' }), HST, dim ? 2 : 3);
      S(R(x + 3, 12, 1, 3), 'f', GOLD, 3, dim ? {} : glow(60));
      const shaft = R(x, 34, 7, 46);
      S(shaft, formRidged(cyl(shaft), { along: 'u', period: 2, profile: 'round' }), HST, dim ? 2 : 3);
      S(R(x - 1, 30, 9, 4), 'b', HST, 3); S(R(x - 1, 33, 9, 1), 'f', GOLD, 2);
      S(R(x - 1, 79, 9, 4), 'b', HST, 2);
    }
    S(R(6, 83, 44, 4), formRidged(bev(R(6, 83, 44, 4)), { along: 'u', period: 11, profile: 'step' }), HST, 2);
    S(R(6, 83, 44, 1), 'f', GOLD, 1);
    // the keystone: a horned demon face whose eyes and jaw show the gate's state
    for (const s of [-1, 1]) S(Cv([[28 + s * 3.5, 8], [28 + s * 8, 4], [28 + s * 12, 2]], (t) => 2.6 - 1.6 * t), 'r', CRIM, 2);
    S(E(28, 9, 5, 4.5), 's', HST, 4);
    S(Pg([[24, 12], [32, 12], [28, 16]]), 'f', HST, 2);
    S(OR(R(26, 12.5, 1, 2), R(29, 12.5, 1, 2)), 'f', BONE, 3);
    S(OR(R(25, 8, 2, 1), R(29, 8, 2, 1)), 'f', dim ? WINE : f === 1 ? EMBER : BLOOD, dim ? 0 : 4, dim ? {} : glow(140));
  },
  chest(f) { // 80x72 vault reliquary: three-step dais, twisted obsidian columns, gabled canopy, velvet back, the coffer
    S(R(13, 17, 54, 34), formRidged(flat(), { along: 'u', period: 4, profile: 'round' }), CRIM, 1);
    if (f === 2) S(Pg([[33, 31], [47, 31], [56, 18], [24, 18]]), 'f', HEAV, 2, glow(80));
    for (const [x, y, w, h] of [[14, 50, 52, 6], [8, 56, 64, 7], [2, 63, 76, 8]]) {
      S(R(x, y, w, h), formRidged(bev(R(x, y, w, h)), { along: 'u', period: 9, profile: 'step' }), HST, 3, { wear: 0.25 });
      S(R(x, y, w, 1), 'f', GOLD, 2);
    }
    for (const x of [8, 66]) {
      const shaft = R(x, 18, 6, 38);
      S(shaft, formRidged(cyl(shaft), { along: 'v', period: 3, profile: 'vee' }), PURP, 1);
      S(OR(...[24, 32, 40, 48].map((y) => Cv([[x, y], [x + 6, y - 3]], 1))), 'f', GOLD, 2);
      S(R(x - 1, 15, 8, 3), 'b', GOLD, 2); S(R(x - 1, 54, 8, 2), 'b', GOLD, 1);
    }
    // the coffer itself (the fight-reward chest), standing on the top step
    const ox = OX, oy = OY; OX += 24; OY += 27; props2.chest(f); OX = ox; OY = oy;
    S(R(39.5, 17, 1, 4), 'f', IRON, 3);
    S(Pg([[38, 21], [42, 21], [41, 25], [39, 25]]), 'b', GOLD, 2);
    S(R(39.5, 22, 1, 2), 'f', EMBER, 3, glow(110));
    S(R(4, 11.5, 72, 5), formRidged(bev(R(4, 11.5, 72, 5)), { along: 'u', period: 6, profile: 'step' }), HST, 3);
    S(R(4, 16, 72, 1), 'f', GOLD, 2);
    const gable = Pg([[4, 12], [76, 12], [40, 4]]);
    S(gable, formRidged(bev(gable), { along: 'v', period: 3, profile: 'step' }), HST, 2);
    S(Pg([[18, 11], [62, 11], [40, 6]]), 'f', WINE, 1);
    S(RING(40, 9, 4, 2.5, 1), 'f', GOLD, 3);
    S(R(39, 8.5, 2, 1), 'f', BLOOD, 4, glow(100));
    S(OR(...[8, 14, 20, 26, 32].flatMap((x) => [R(x, Math.round(12 - (x - 4) * 8 / 36) - 1, 1, 1), R(80 - x - 1, Math.round(12 - (x - 4) * 8 / 36) - 1, 1, 1)])), 'f', GOLD, 3);
    S(OR(R(39.5, 1, 1, 4), R(38, 2, 4, 1)), 'f', GOLD, 3, glow(50));
    candles([[3, 63, 5], [6, 63, 8], [71, 63, 7], [74, 63, 4]], true, f);
  },
  altar(f) { // 128x112 blood shrine: horned idol behind a carved mensa, thorn crown, chained fire pillars, three steps, candles
    const paid = !!f, eyes = paid ? [BLOOD, 4, glow(140)] : [WINE, 0, {}];
    S(RING(64, 21, 19, 17, 1.5), 'f', GOLD, 1);
    S(OR(...Array.from({ length: 12 }, (_, i) => { const a = (i / 12) * Math.PI * 2, x = 64 + Math.cos(a) * 19, y = 21 + Math.sin(a) * 17; return Pg([[x - 1, y], [x + Math.cos(a) * 4, y + Math.sin(a) * 4], [x + 1, y]]); })), 'f', GOLD, 1);
    const torso = Pg([[42, 62], [86, 62], [81, 36], [74, 30], [54, 30], [47, 36]]);
    S(torso, rel(torso), PURP, 1);
    S(OR(E(57, 38, 6, 4), E(71, 38, 6, 4)), 's', PURP, 2);
    S(OR(R(63.5, 43, 1, 13), Cv([[52, 46], [58, 48]], 1), Cv([[76, 46], [70, 48]], 1), Cv([[52, 51], [58, 52]], 1), Cv([[76, 51], [70, 52]], 1)), 'f', PURP, 0);
    S(OR(...[0, 1, 2, 3, 4].map((i) => R(56 + i * 3.5, 31 + (i === 2 ? 1 : 0), 2, 2))), 's', GOLD, 2);
    for (const s of [-1, 1]) {
      S(Pg([[64 + s * 14, 33], [64 + s * 25, 24], [64 + s * 19, 36]]), 'b', BONE, 1);
      S(Cv([[64 + s * 17, 35], [64 + s * 22, 46], [64 + s * 15, 56]], (t) => 5 - 1.5 * t), 'r', PURP, 2);
    }
    S(E(64, 22, 9, 10), 's', PURP, 2);
    S(R(56, 19, 16, 2), 'f', PURP, 0);
    S(OR(R(58.5, 21, 3, 1.5), R(66.5, 21, 3, 1.5)), 'f', eyes[0], eyes[1], eyes[2]);
    S(Pg([[59, 27], [69, 27], [64, 31.5]]), 'f', WINE, 0);
    S(OR(R(60.5, 27, 1, 2), R(66.5, 27, 1, 2)), 'f', BONE, 3);
    for (const s of [-1, 1]) {
      const h = Cv([[64 + s * 6, 15], [64 + s * 13, 8], [64 + s * 22, 6], [64 + s * 28, 10], [64 + s * 29, 16]], (t) => 4.5 - 3.2 * t);
      S(h, formRidged(rel(h), { along: 'u', period: 3, profile: 'round' }), BONE, 2);
      S(Cv([[64 + s * 3.5, 14], [64 + s * 5.5, 7], [64 + s * 4.5, 2.5]], (t) => 2.6 - 1.8 * t), 'r', CRIM, 2);
    }
    // fire pillars and the chains they hold the idol by
    for (const x of [4, 113]) {
      const shaft = R(x, 42, 10, 60);
      S(shaft, formRidged(cyl(shaft), { along: 'u', period: 3, profile: 'round' }), HST, 3, { wear: 0.2 });
      S(OR(R(x - 1, 56, 12, 1.5), R(x - 1, 80, 12, 1.5)), 'x', GOLD, 2);
      S(R(x - 1, 40, 12, 3), 'b', HST, 3);
      const bowl = Pg([[x - 3, 35], [x + 13, 35], [x + 10, 40], [x, 40]]);
      S(bowl, formRidged(bev(bowl), { along: 'u', period: 3, profile: 'round' }), IRON, 3);
      S(E(x + 5, 35, 7, 1.3), 'f', EMBER, 2, glow(110));
      const k = x < 64 ? 0 : 1;
      S(OR(tongue(x + 2, 35, 7 + k, 2.5, -1), tongue(x + 8, 35, 8 - k, 2.5, 1)), 'f', EMBER, 2, glow(110));
      S(tongue(x + 5, 35, 12, 3.5, k ? -1 : 1), 'f', EMBER, 3, glow(120));
      S(tongue(x + 5, 35, 7, 1.8, 0), 'f', GOLD, 3, glow(130));
    }
    chain(sag(15, 42, 49, 44, 7)); chain(sag(112, 42, 79, 44, 7));
    chain(sag(15, 52, 46, 56, 4)); chain(sag(112, 52, 82, 56, 4));
    // the mensa: coursed block, skull relief, rune panels, slab, blood basin
    const block = R(30, 62, 68, 24);
    S(block, formRidged(formRidged(bev(block, 2), { along: 'u', period: 11, profile: 'step' }), { along: 'v', period: 6, profile: 'step' }), HST, 2, { wear: 0.3 });
    S(lancet(64, 64, 68, 10, 85), 'f', HST, 0);
    for (const s of [-1, 1]) S(Cv([[64 + s * 4, 72], [64 + s * 9, 70], [64 + s * 10, 66]], (t) => 2.4 - 1.4 * t), 'r', CRIM, 2);
    S(E(64, 74, 5, 4.5), 's', BONE, 2);
    S(R(61.5, 77, 5, 3), 'f', BONE, 1);
    S(OR(R(61.5, 73, 2, 2), R(64.5, 73, 2, 2)), 'f', eyes[0], eyes[1], eyes[2]);
    for (const x of [36, 82]) {
      S(R(x, 66, 10, 16), 'f', HST, 1);
      const rune = x < 64 ? OR(R(x + 4.5, 68, 1, 12), R(x + 2, 71, 6, 1), R(x + 2, 76, 1, 3), R(x + 7, 76, 1, 3)) : OR(R(x + 4.5, 68, 1, 12), R(x + 2, 73, 6, 1), R(x + 7, 68, 1, 4), R(x + 2, 78, 2, 1));
      S(rune, 'f', paid ? BLOOD : WINE, paid ? 4 : 2, paid ? glow(120) : {});
    }
    S(R(26, 58, 76, 5), formRidged(bev(R(26, 58, 76, 5)), { along: 'u', period: 9, profile: 'step' }), HST, 3);
    S(R(26, 62, 76, 1), 'f', GOLD, 2);
    const bowl = AND(E(64, 56, 14, 5), R(50, 56, 28, 5));
    S(bowl, 'x', HST, 3);
    S(R(49, 55, 30, 1), 'x', GOLD, 2);
    S(E(64, 55.5, 12, 1.4), 'f', BLOOD, paid ? 4 : 3, paid ? glow(80) : { light: { gloss: 0.6 } });
    S(OR(R(52, 58, 1, 6), R(75, 58, 1, 9), R(71, 58, 1, 4)), 'f', BLOOD, 3);
    for (const [x, y, w, h] of [[18, 86, 92, 8], [10, 94, 108, 8], [2, 102, 124, 8]]) {
      S(R(x, y, w, h), formRidged(bev(R(x, y, w, h)), { along: 'u', period: 11, profile: 'step' }), HST, 3, { wear: 0.25 });
      S(R(x, y, w, 1), 'f', GOLD, 1);
    }
    if (paid) { S(OR(R(62, 86, 4, 24), E(64, 109, 11, 1.5)), 'f', BLOOD, 3, { light: { gloss: 0.7 }, ...glow(50) }); S(R(63, 86, 1, 22), 'f', BLOOD, 4, glow(90)); }
    else S(R(63, 86, 2, 23), 'f', WINE, 2);
    candles([[20, 86, 6], [23, 86, 9], [26, 86, 5], [100, 86, 5], [103, 86, 9], [106, 86, 6], [14, 94, 7], [17, 94, 4], [109, 94, 4], [112, 94, 7]], true, f);
  },
  circle(f) { // 144x16 ritual ring on the floor before the altar: only lines, so the steps show through; it fills in 4 stages
    const on = f >= 1, hot = f >= 3;
    S(RING(72, 8, 69, 6.5, 1.2), 'f', on ? BLOOD : WINE, on ? 3 : 2, hot ? glow(110) : {});
    const marks = Array.from({ length: 10 }, (_, i) => { const a = (i / 10) * Math.PI * 2; return [72 + Math.cos(a) * 60, 8 + Math.sin(a) * 5]; });
    S(OR(...marks.map(([x, y], i) => i % 2 ? R(Math.round(x) - 1, Math.round(y), 3, 1) : R(Math.round(x), Math.round(y) - 1, 1, 2))), 'f', f >= 2 ? BLOOD : WINE, f >= 2 ? 4 : 1, f >= 2 ? glow(120) : {});
    if (f >= 2) S(RING(72, 8, 47, 4.5, 1), 'f', BLOOD, 3, hot ? glow(110) : {});
    if (hot) {
      const pts = Array.from({ length: 5 }, (_, i) => { const a = -Math.PI / 2 + (i / 5) * Math.PI * 2; return [72 + Math.cos(a) * 47, 8 + Math.sin(a) * 4.5]; });
      S(OR(...[0, 1, 2, 3, 4].map((i) => Cv([pts[i], pts[(i + 2) % 5]], 1))), 'f', BLOOD, 4, glow(120));
    }
  },
  rift(f) { // 96x144 towering torn gate: broken pillars and arch, heaven light tearing through, gold seams, rising motes; period 4
    const bob = [0, 1, 1, 0][f];
    for (const [x, top, h] of [[6, 30, 106], [76, 58, 78]]) {
      const p = shapeEdge(R(x, top, 14, h), { kind: 'step', amp: 4, cell: 3, sides: 'top', seed: x });
      S(p, formRidged(bev(p, 2), { along: 'v', period: 8, profile: 'step' }), HST, 3, { wear: 0.3 });
      S(R(x - 1, 126, 16, 10), 'b', HST, 2);
    }
    const arch = Cv([[13, 34], [18, 22], [28, 13], [40, 9]], (t) => 7 - 2 * t);
    S(arch, formRidged(rel(arch), { along: 'u', period: 5, profile: 'step' }), HST, 3);
    const stub = Cv([[83, 60], [84, 50], [79, 43]], 6);
    S(stub, formRidged(rel(stub), { along: 'u', period: 5, profile: 'step' }), HST, 3);
    chain(sag(40, 10, 41, 36, 1, 6), GOLD);
    // the crack: walks one 2-px step a frame (period 4)
    const left = [], right = [];
    for (let y = 6; y <= 136; y += 4) {
      const t = (y - 6) / 130, w = 2 + 20 * Math.sin(Math.PI * t) ** 0.9;
      const k = Math.floor(y / 4), j = [0, 2, 0, -2][(k + f) % 4], c = 48 + [0, 3, -2, 2, -3, 1][k % 6] + 3 * Math.sin(t * 6);
      left.push([c - w + j - (k % 3 === 0 ? 2 : 0), y]); right.push([c + w + j + (k % 3 === 1 ? 2 : 0), y]);
    }
    const band = (d) => Pg([...left.map(([x, y], i) => [Math.min(x + d, (x + right[i][0]) / 2 - 0.3), y]), ...right.map(([x, y], i) => [Math.max(x - d, (x + left[i][0]) / 2 + 0.3), y]).reverse()]);
    S(Pg([...left.map(([x, y]) => [x - 3, y]), ...right.map(([x, y]) => [x + 3, y]).reverse()]), 'r', PURP, 1);
    const branches = [[[[36, 40], [22, 30], [14, 32]], 2], [[[60, 62], [74, 52], [80, 54]], 2], [[[38, 96], [26, 106], [20, 104]], 1.6], [[[58, 28], [68, 18]], 1.6], [[[57, 110], [70, 120]], 1.6], [[[13, 60], [10, 80]], 1.2], [[[82, 80], [84, 100]], 1.2]];
    S(OR(...branches.map(([pts, w]) => Cv(pts, w + 2))), 'f', PURP, 1);
    S(OR(...branches.map(([pts, w]) => Cv(pts, w))), 'f', GOLD, 3, glow(110));
    S(band(0), 'r', GOLD, 2, glow(60));
    S(band(4), 'f', CYAN, 2, glow(70));
    S(band(9), 'f', HEAV, 3, glow(110));
    S(band(14), 'f', HEAV, 3, glow(140));
    // torn stones hang in the light, bobbing a px
    S(OR(Pg([[24, 52 + bob], [30, 50 + bob], [31, 55 + bob], [25, 57 + bob]]), Pg([[66, 92 - bob], [72, 91 - bob], [71, 96 - bob], [65, 95 - bob]]), Pg([[70, 30 + bob], [74, 29 + bob], [74, 33 + bob], [70, 33 + bob]])), 'b', HST, 3);
    S(OR(...[[14, 137], [30, 139], [64, 139], [82, 138], [46, 140]].map(([x, y], i) => E(x, y, [8, 6, 7, 9, 5][i], 2.5))), 's', HST, 2);
    // motes rise 8 px a frame in lanes, two per lane 32 px apart: the set repeats every 4 frames
    const motes = [[], []];
    for (const [k, [x, y0]] of [[22, 30], [74, 40], [28, 80], [70, 76], [16, 56], [80, 66], [40, 20], [56, 100]].entries()) for (const j of [0, 1]) {
      const y = y0 + ((j * 32 - f * 8) % 64 + 64) % 64;
      if (y < 136) motes[k % 2].push(R(x, y, k % 3 ? 1 : 2, k % 3 ? 1 : 2));
    }
    S(OR(...motes[0]), 'f', GOLD, 3, glow(130)); S(OR(...motes[1]), 'f', CYAN, 3, glow(130));
  },
  statue() { // 64x112 colossal weeping angel: tiered pedestal with plaque, wings over the whole height, sword held point down, chains
    const m = (s, pts) => pts.map(([x, y]) => [32 + s * x, y]);
    for (const s of [-1, 1]) {
      const wing = Pg(m(s, [[4, 42], [9, 30], [16, 18], [23, 9], [29, 3], [30, 14], [29, 27], [26, 41], [21, 54], [14, 66], [6, 66]]));
      S(wing, formRidged(rel(wing), { along: 'v', period: 4, profile: 'round' }), PALE, 1, { wear: 0.2 });
      const cov = Pg(m(s, [[4, 42], [10, 29], [17, 19], [22, 20], [20, 33], [14, 45], [7, 50]]));
      S(cov, formRidged(rel(cov), { along: 'u', period: 3, profile: 'round' }), PALE, 2);
      S(OR(...[0, 1, 2, 3].map((k) => Cv(m(s, [[27 - k, 14 + k * 11], [20 - k * 3, 28 + k * 10]]), 1))), 'f', PALE, 0);
    }
    const robe = Pg([[21, 83], [43, 83], [41, 62], [39, 46], [36, 39], [28, 39], [25, 46], [23, 62]]);
    S(robe, formRidged(cyl(robe), { along: 'u', period: 3, profile: 'round' }), PALE, 2, { wear: 0.25 });
    S(Pg([[24, 40], [40, 40], [38, 47], [26, 47]]), 'r', PALE, 2);
    const veil = Pg([[32, 19], [39, 25], [41, 39], [23, 39], [25, 25]]);
    S(veil, formRidged(rel(veil), { along: 'u', period: 3, profile: 'round' }), PALE, 2);
    S(E(32, 29, 4, 5), 's', PALE, 4);
    S(OR(R(29, 28, 2, 1), R(33, 28, 2, 1)), 'f', STONE, 1);
    S(R(29.5, 29, 1, 6), 'f', BLOOD, 3);
    S(SUB(RING(32, 16, 8, 3, 1.2), R(35, 12, 2, 5)), 'x', GOLD, 3, glow(70));
    S(Pg([[30.5, 49], [33.5, 49], [33.5, 78], [32, 81], [30.5, 78]]), 'b', IRON, 3);
    S(R(31.5, 50, 1, 27), 'f', IRON, 4);
    S(R(26, 47, 12, 2), 'x', GOLD, 2); S(R(31, 42, 2, 5), 'c', GOLD, 2);
    S(E(32, 45, 3.5, 2.5), 's', PALE, 3);
    S(OR(Cv([[36, 52], [38, 60], [36, 68]], 1), Cv([[27, 58], [25, 66]], 1), Cv([[50, 24], [47, 34]], 1)), 'f', STONE, 1);
    chain(sag(9, 88, 26, 68, -2, 8)); chain(sag(55, 88, 38, 70, -2, 8));
    S(R(5, 82, 54, 4), 'b', HST, 3); S(R(5, 85, 54, 1), 'f', GOLD, 2);
    S(R(9, 86, 46, 18), formRidged(bev(R(9, 86, 46, 18)), { along: 'v', period: 6, profile: 'step' }), HST, 2, { wear: 0.3 });
    S(R(14, 89, 36, 11), 'f', HST, 1);
    S(OR(...[17, 22, 27, 33, 38, 43].map((x, i) => R(x, 93 + (i % 2), i % 3 ? 3 : 2, 1))), 'f', GOLD, 2);
    S(OR(RING(9, 90, 2, 2, 0.9), RING(55, 90, 2, 2, 0.9)), 'f', IRON, 3);
    S(R(3, 104, 58, 7), formRidged(bev(R(3, 104, 58, 7)), { along: 'u', period: 10, profile: 'step' }), HST, 3);
    S(R(3, 104, 58, 1), 'f', GOLD, 1);
  },
  colossus(f) { // 160x208 the rift room: one fallen-angel colossus; frames 0-3 = crack shimmer loop, 4 = sealed (crack dark)
    const sealed = f === 4, cx = 80, m = (s, pts) => pts.map(([x, y]) => [cx + s * x, y]);
    /** heavy chain: 2x2 links, every third a dark gap */
    const bigChain = (pts) => {
      const lit = [], dark = []; let k = 0;
      for (let i = 0; i < pts.length - 1; i++) {
        const [ax, ay] = pts[i], [bx, by] = pts[i + 1], n = Math.max(1, Math.round(Math.hypot(bx - ax, by - ay) / 2));
        for (let j = 0; j < n; j++, k++) { const t = j / n; (k % 3 === 2 ? dark : lit).push(R(Math.round(ax + (bx - ax) * t), Math.round(ay + (by - ay) * t), 2, 2)); }
      }
      S(OR(...lit), 's', IRON, 3); S(OR(...dark), 'f', IRON, 1);
    };
    // wings: heavy, folded, the wrists peak above the head, primaries hang down to the pedestal
    for (const s of [-1, 1]) {
      const top = [[14, 62], [20, 42], [32, 22], [46, 8], [57, 2], [64, 8], [70, 22], [74, 46], [75, 70], [74, 96], [71, 120], [67, 140]];
      const tips = [];
      for (let i = 0; i < 6; i++) { const t = i / 6, u = t + 1 / 12; tips.push([64 - 40 * t, 155 - 66 * t], [66 - 40 * u - 3, 155 - 66 * u - 9]); }
      const wing = Pg(m(s, [...top, ...tips, [22, 80]]));
      S(wing, formRidged(rel(wing), { along: 'v', period: 5, profile: 'round' }), PALE, 1, { wear: 0.2 });
      // covert rows: three scalloped tiers, each a shade lighter toward the leading edge
      const rows = [[[14, 62], [24, 72], [40, 68], [56, 58], [70, 52], [74, 46]], [[17, 50], [28, 58], [44, 52], [58, 42], [70, 34], [72, 30]], [[22, 38], [32, 42], [46, 34], [58, 24], [66, 20], [70, 24]]];
      rows.forEach((edge, r) => {
        const sc = []; // the lower edge in scallops: a dip every 5 px
        for (let i = 0; i < edge.length - 1; i++) {
          const [ax, ay] = edge[i], [bx, by] = edge[i + 1], n = Math.max(1, Math.round(Math.hypot(bx - ax, by - ay) / 5));
          for (let j = 0; j < n; j++) { const t = j / n; sc.push([ax + (bx - ax) * t, ay + (by - ay) * t], [ax + (bx - ax) * (t + 0.5 / n), ay + (by - ay) * (t + 0.5 / n) + 2.5]); }
        }
        sc.push(edge[edge.length - 1]);
        const band = Pg(m(s, [...top.slice(0, 7).filter(([, y]) => y <= edge[0][1]), ...sc.reverse()]));
        S(band, formRidged(flat(), { along: 'v', period: 3, profile: 'round' }), PALE, [1, 3, 3][r]); // PALE 2 flat snaps to a beige here
        S(Cv(m(s, sc), 1), 'f', PALE, 0);
      });
      S(Cv(m(s, [[20, 42], [32, 22], [46, 8], [57, 2]]), 2), 'r', PALE, 4);
      // primary separations: covert edge down to each tip
      S(OR(...[0, 1, 2, 3, 4, 5].map((i) => { const t = i / 6; return Cv(m(s, [[70 - 44 * t, 56 + 16 * t], [64 - 40 * t, 155 - 66 * t - 4]]), 1); })), 'f', PALE, 0);
      // weathering: a split feather, a chipped edge
      S(OR(Cv(m(s, [[44, 26], [48, 34], [46, 40]]), 1), Cv(m(s, [[58, 96], [62, 108]]), 1)), 'f', STONE, 1);
    }
    // chains from iron shackles on the wings down to rings on the pedestal
    for (const s of [-1, 1]) {
      S(Pg(m(s, [[63, 84], [72, 82], [73, 86], [64, 88]])), 'x', IRON, 3);
      bigChain(sag(cx + s * 67, 87, cx + s * 58, 165, 5, 12).map(([x, y]) => [x - 1, y]));
      bigChain(sag(cx + s * 30, 70, cx + s * 66, 84, 6, 8).map(([x, y]) => [x - 1, y]));
    }
    // broken halo behind the hood, a shard of it hanging off (bobs a px)
    S(SUB(RING(80, 25, 20, 6, 2), Pg([[90, 15], [98, 15], [95, 34], [88, 34]])), 'x', GOLD, 2);
    const bob = [0, 0, 1, 1, 0][f];
    S(Cv([[96, 30 + bob], [100, 33 + bob], [102, 38 + bob]], 2), 'x', GOLD, 1);
    // robe: vertical folds, a dark seam between the wings and the body
    const robe = Pg([[62, 60], [98, 60], [104, 90], [108, 128], [112, 158], [48, 158], [52, 128], [56, 90]]);
    S(Pg([[60, 60], [100, 60], [106, 90], [110, 128], [114, 158], [46, 158], [50, 128], [54, 90]]), 'f', PALE, 0);
    S(robe, formRidged(cyl(robe), { along: 'v', period: 6, profile: 'round' }), PALE, 1, { wear: 0.25 });
    S(OR(Cv([[64, 100], [58, 156]], 1), Cv([[96, 100], [102, 156]], 1), Cv([[70, 104], [67, 156]], 1), Cv([[90, 104], [93, 156]], 1)), 'f', PALE, 0);
    S(Cv([[100, 112], [104, 122], [102, 130]], 1), 'f', STONE, 1);
    // cape: two halves off the shoulders, open in a V over the chest
    for (const s of [-1, 1]) {
      const cape = Pg(m(s, [[7, 53], [16, 52], [25, 58], [27, 70], [24, 84], [19, 94], [15, 86], [11, 70]]));
      S(Pg(m(s, [[7, 54], [17, 53], [26, 59], [28, 71], [25, 85], [19, 96], [14, 87], [10, 71]])), 'f', PALE, 0);
      S(cape, formRidged(bev(cape, 2), { along: 'v', period: 3, profile: 'round' }), PALE, 2, { wear: 0.2 });
    }
    const chest = Pg([[73, 56], [87, 56], [86, 80], [80, 86], [74, 80]]);
    S(chest, 'c', PALE, 2);
    // the rift: a crack of heaven-light down the chest and on down the robe; the bright core walks down a step each frame
    const crack = [[80, 56], [79, 60], [82, 64], [78, 69], [81, 73], [79, 78], [80, 82]];
    const low = [[80, 82], [80, 83]];
    const twigs = [[[79, 60], [75, 58]], [[82, 64], [86, 61]], [[78, 69], [75, 72]], [[81, 73], [85, 76]]];
    if (sealed) { S(OR(Cv(crack, 2), Cv(low, 1)), 'f', STONE, 0); S(OR(...twigs.map((p) => Cv(p, 1))), 'f', STONE, 1); }
    else {
      S(OR(Cv(crack, 5), Cv(low, 3)), 'f', CYAN, 1, glow(60));
      S(OR(...twigs.map((p) => Cv(p, 1))), 'f', GOLD, 3, glow(110));
      S(OR(Cv(crack, 3), Cv(low, 1)), 'f', CYAN, 3, glow(110));
      const hot = [], cool = [];
      for (const path of [crack, low]) for (let i = 0; i < path.length - 1; i++) {
        const [ax, ay] = path[i], [bx, by] = path[i + 1];
        for (let y = ay; y < by; y++) { const x = Math.round(ax + (bx - ax) * (y - ay) / (by - ay)); ((Math.floor(y / 3) - f) & 3) < 2 ? hot.push(R(x, y, 1, 1)) : cool.push(R(x, y, 1, 1)); }
      }
      S(OR(...cool), 'f', CYAN, 4, glow(140)); S(OR(...hot), 'f', HEAV, 3, glow(150));
    }
    // hood bowed forward, the face low in its shadow, weeping
    const hood = Pg([[80, 28], [88, 31], [93, 40], [95, 52], [90, 58], [80, 56], [70, 58], [65, 52], [67, 40], [72, 31]]);
    S(Pg([[81, 29], [89, 32], [94, 41], [96, 53], [91, 59], [81, 57], [71, 59], [66, 53], [68, 41], [73, 32]]), 'f', PALE, 0);
    S(hood, formRidged(sph(hood), { along: 'v', period: 4, profile: 'round' }), PALE, 1, { wear: 0.15 });
    S(Pg([[80, 39], [86, 42], [89, 50], [86, 57], [80, 58], [74, 57], [71, 50], [74, 42]]), 'f', WINE, 0, { light: { unlit: true } });
    S(AND(E(80, 51, 4.5, 6), R(70, 46, 20, 12)), 's', PALE, 3);
    S(Pg([[72, 43], [75, 40], [80, 39], [85, 40], [88, 43], [85, 44], [80, 43], [75, 44]]), 'r', PALE, 2);
    S(R(75, 46, 10, 1), 'f', PALE, 1);
    S(OR(R(76, 48, 3, 1), R(81, 48, 3, 1)), 'f', PALE, 0);
    S(OR(R(77, 49, 1, 5), R(82, 49, 1, 4)), 'f', PALE, 1);
    if (!sealed) S(R(77, 56, 6, 1), 'f', CYAN, 2, glow(80)); // the crack lights the chin from below
    // the great sword planted point-down into the pedestal, hands resting on the pommel
    const blade = Pg([[75, 96], [85, 96], [84, 152], [80, 162], [76, 152]]);
    S(Pg([[74, 96], [86, 96], [85, 152], [80, 163], [75, 152]]), 'f', STONE, 0);
    S(blade, 'b', STONE, 3, { wear: 0.2 });
    S(R(79.5, 98, 1, 50), 'f', STONE, 1);
    const guard = Pg([[60, 94], [64, 91], [96, 91], [100, 94], [100, 98], [96, 95], [64, 95], [60, 98]]);
    S(guard, 'x', STONE, 3);
    S(OR(R(66, 92, 28, 1), R(79, 95, 2, 2)), 'f', GOLD, 2);
    S(R(78, 80, 4, 11), 'c', STONE, 2);
    S(E(80, 79, 3.5, 3), 's', STONE, 3);
    S(OR(E(74, 87, 7, 5.5), E(86, 87, 7, 5.5)), 'f', PALE, 0);
    S(OR(E(74, 86, 6.5, 5), E(86, 86, 6.5, 5)), 's', PALE, 3);
    S(OR(R(70, 87, 1, 3), R(73, 88, 1, 3), R(76, 88, 1, 3), R(84, 88, 1, 3), R(87, 88, 1, 3), R(90, 87, 1, 3)), 'f', PALE, 1);
    // tiered hell-stone pedestal: cap, coursed body with lancet niches and plaque, two plinths, gold trim, chain rings
    S(R(22, 156, 116, 6), formRidged(bev(R(22, 156, 116, 6)), { along: 'u', period: 12, profile: 'step' }), HST, 3, { wear: 0.25 });
    S(R(22, 156, 116, 1), 'f', GOLD, 2);
    S(OR(Cv([[76, 157], [72, 161]], 1), Cv([[84, 157], [89, 160]], 1)), 'f', HST, 0);
    S(R(28, 162, 104, 3), 'x', HST, 2);
    const body = R(30, 165, 100, 24);
    S(body, formRidged(formRidged(bev(body, 2), { along: 'u', period: 12, profile: 'step' }), { along: 'v', period: 6, profile: 'step' }), HST, 2, { wear: 0.3 });
    S(OR(lancet(42, 168, 173, 5, 186), lancet(118, 168, 173, 5, 186)), 'f', HST, 0);
    S(OR(R(41, 176, 2, 6), R(117, 176, 2, 6)), 'f', BLOOD, 2);
    S(R(56, 168, 48, 17), 'b', HST, 3);
    S(R(58, 170, 44, 13), 'f', HST, 1);
    S(SUB(R(58, 170, 44, 13), R(59, 171, 42, 11)), 'f', GOLD, 2);
    S(OR(...[62, 67, 71, 76, 82, 87, 92, 96].map((x, i) => R(x, 173 + (i % 2), i % 3 ? 3 : 2, 1)), ...[64, 70, 75, 85, 90, 94].map((x, i) => R(x, 178, i % 2 ? 2 : 3, 1))), 'f', GOLD, 3);
    S(OR(RING(cx - 58, 167, 3, 3, 1.2), RING(cx + 58, 167, 3, 3, 1.2)), 'f', IRON, 3);
    for (const [x, y, w, h] of [[18, 189, 124, 8], [8, 197, 144, 10]]) {
      S(R(x, y, w, h), formRidged(bev(R(x, y, w, h)), { along: 'u', period: 13, profile: 'step' }), HST, 3, { wear: 0.25 });
      S(R(x, y, w, 1), 'f', GOLD, x === 18 ? 2 : 1);
    }
    S(OR(Cv([[36, 190], [40, 196]], 1), Cv([[124, 198], [120, 205]], 1)), 'f', HST, 0);
    if (sealed) return;
    // motes rise 6 px a frame out of the crack; two per lane 12 px apart, so the set repeats every 4 frames
    const gold = [], white = [];
    for (const [k, [x, y0]] of [[73, 62], [87, 56], [69, 48], [91, 66], [77, 40], [84, 46]].entries()) for (const j of [0, 1]) {
      const y = y0 - ((f * 6 + j * 12) % 24);
      (k % 2 ? gold : white).push(R(x + (j ? 1 : 0), y, 1, 1));
    }
    S(OR(...white), 'f', HEAV, 3, glow(140)); S(OR(...gold), 'f', GOLD, 3, glow(130));
  },
  stall() { // 144x104 the broker's wagon: tarp roof with sign, striped valance, shelves of vials, lanterns, counter of wares, wheels
    const roof = AND(E(72, 28, 68, 24), R(3, 4, 138, 24));
    S(roof, formRidged(rel(roof), { along: 'u', period: 7, profile: 'round' }), PURP, 1);
    S(R(12, 24, 120, 40), formRidged(flat(), { along: 'u', period: 6, profile: 'step' }), WINE, 1);
    S(OR(R(14, 36, 116, 2), R(14, 50, 116, 2)), 'x', WOOD, 2);
    const bot = (shelf, xs, h) => xs.map((x, i) => OR(R(x, shelf - h[i % h.length], 3, h[i % h.length]), R(x + 1, shelf - h[i % h.length] - 2, 1, 2)));
    S(OR(...bot(36, [16, 30, 58, 92, 120], [6, 5])), 's', BLOOD, 3, glow(40));
    S(OR(...bot(36, [22, 44, 72, 100, 126], [5, 7])), 's', CYAN, 2, glow(60));
    S(OR(...bot(50, [18, 40, 66, 96, 114], [5, 6])), 's', GREEN, 2, glow(40));
    S(OR(...bot(50, [28, 54, 84, 108, 124], [7, 5])), 's', PURP, 3, glow(50));
    S(OR(E(37, 32.5, 3, 3), E(84, 32.5, 3, 3), E(110, 46.5, 3, 3), E(48, 46.5, 3, 3)), 's', BONE, 2);
    S(OR(R(35.5, 32, 1, 1), R(37.5, 32, 1, 1), R(82.5, 32, 1, 1), R(84.5, 32, 1, 1), R(108.5, 46, 1, 1), R(110.5, 46, 1, 1), R(46.5, 46, 1, 1), R(48.5, 46, 1, 1)), 'f', WINE, 0);
    for (const x of [4, 136]) S(R(x, 20, 4, 44), formRidged(cyl(R(x, 20, 4, 44)), { along: 'v', period: 5, profile: 'step' }), WOOD, 2);
    const val = shapeEdge(R(3, 18, 138, 11), { kind: 'scallop', amp: 3, cell: 8, sides: 'bottom' });
    S(AND(val, OR(...Array.from({ length: 9 }, (_, i) => R(3 + i * 16, 0, 8, 40)))), formRidged(flat(), { along: 'u', period: 4, profile: 'round' }), CRIM, 2);
    S(AND(val, OR(...Array.from({ length: 9 }, (_, i) => R(11 + i * 16, 0, 8, 40)))), formRidged(flat(), { along: 'u', period: 4, profile: 'round' }), WINE, 2);
    S(R(3, 18, 138, 1.5), 'x', GOLD, 2);
    for (const x of [30, 114]) {
      S(R(x, 27, 1, 5), 'f', IRON, 3);
      S(Pg([[x - 2.5, 32], [x + 3.5, 32], [x + 2.5, 39], [x - 1.5, 39]]), 'b', GOLD, 2);
      S(R(x - 1, 33, 3, 5), 'f', EMBER, 3, glow(120));
    }
    S(OR(Cv([[52, 27], [52, 33]], 1), Cv([[92, 27], [92, 31]], 1)), 'f', BONE, 1);
    S(OR(E(52, 35, 2, 2), Pg([[90, 31], [94, 31], [92, 35]])), 's', BONE, 3);
    // sign plaque on the roof: a gold-rimmed eye between little horns
    for (const s of [-1, 1]) S(Cv([[72 + s * 17, 5], [72 + s * 21, 2.5], [72 + s * 22, 1.5]], (t) => 2 - t), 'r', CRIM, 2);
    S(R(54, 2, 36, 10), 'b', WOOD, 2);
    S(SUB(R(54, 2, 36, 10), R(55, 3, 34, 8)), 'f', GOLD, 3);
    S(E(72, 7, 6, 2.5), 's', BONE, 3);
    S(E(72, 7, 2, 2), 'f', BLOOD, 4, glow(100));
    // wagon body, counter and wares
    const body = R(6, 64, 132, 26);
    S(body, formRidged(bev(body), { along: 'u', period: 5, profile: 'vee' }), WOOD, 1, { wear: 0.25 });
    S(OR(R(6, 67, 132, 1.5), R(6, 87, 132, 1.5)), 'x', GOLD, 2);
    S(OR(...[16, 40, 96, 120].map((x) => lancet(x, 70, 74, 5, 85))), 'f', WOOD, 0);
    S(R(2, 59, 140, 5), formRidged(bev(R(2, 59, 140, 5)), { along: 'u', period: 12, profile: 'step' }), WOOD, 2);
    S(R(2, 63, 140, 1), 'f', GOLD, 2);
    S(OR(R(12, 53, 4, 6), R(13, 51, 2, 2), R(20, 55, 3, 4), R(122, 54, 4, 5), R(123, 52, 2, 2)), 's', BLOOD, 3, { light: { gloss: 0.6 } });
    S(E(30, 55, 3.5, 3.5), 's', CYAN, 3, glow(80));
    S(R(27, 58, 7, 1), 'f', GOLD, 2);
    S(OR(E(42, 56, 3.5, 3), E(104, 56, 3.5, 3)), 's', BONE, 3);
    S(OR(R(40.5, 55, 1, 1), R(42.5, 55, 1, 1), R(102.5, 55, 1, 1), R(104.5, 55, 1, 1)), 'f', WINE, 0);
    S(OR(R(110, 56, 8, 3), R(128, 55, 6, 4)), 'x', BONE, 2);
    S(OR(R(112, 55, 1, 5), R(131, 54, 1, 6)), 'f', CRIM, 2);
    for (const cx of [26, 118]) {
      const spokes = OR(...[0, 1, 2, 3, 4, 5].map((i) => { const a = (i / 6) * Math.PI; return Cv([[cx + Math.cos(a) * 11, 89 + Math.sin(a) * 11], [cx - Math.cos(a) * 11, 89 - Math.sin(a) * 11]], 1.5); }));
      S(spokes, 'f', WOOD, 2);
      S(RING(cx, 89, 13, 13, 3), formRidged(bev(RING(cx, 89, 13, 13, 3)), { along: 'u', period: 4, profile: 'round' }), WOOD, 3);
      S(RING(cx, 89, 13, 13, 1), 'f', IRON, 3);
      S(E(cx, 89, 3, 3), 's', IRON, 3);
      S(R(cx - 0.5, 88.5, 1, 1), 'f', GOLD, 3);
    }
  },
  dtable() { // 128x28 Orobas's gaming table: crimson felt, gilded rim, carved apron with a blood medallion, claw-foot legs, dice, chips
    for (const x of [40, 88]) S(Cv([[x, 15], [x - 2, 21], [x + 1, 25], [x - 1, 26]], 3), 'f', WOOD, 1);
    for (const x of [12, 116]) {
      S(Cv([[x, 15], [x + (x < 64 ? -3 : 3), 21], [x, 25]], (t) => 4 - 1.5 * t), 'c', WOOD, 2);
      S(E(x + (x < 64 ? -1 : 1), 25.5, 3.5, 1.5), 's', GOLD, 3);
    }
    S(Pg([[6, 8], [122, 8], [117, 2], [11, 2]]), formRidged(flat(), { along: 'v', period: 3, profile: 'round' }), BLOOD, 2);
    S(SUB(Pg([[30, 7], [98, 7], [95, 3.5], [33, 3.5]]), Pg([[31, 6], [97, 6], [95, 4.5], [33, 4.5]])), 'f', GOLD, 2);
    S(R(4, 7, 120, 3), 'x', GOLD, 2);
    const apron = R(8, 10, 112, 6);
    S(apron, formRidged(bev(apron), { along: 'u', period: 7, profile: 'vee' }), WOOD, 1);
    S(R(8, 15, 112, 1), 'f', GOLD, 2);
    S(E(64, 13, 4, 3), 's', GOLD, 3);
    S(E(64, 13, 1.5, 1.5), 'f', BLOOD, 4, glow(110));
    S(OR(R(20, 1, 3, 4), R(25, 2, 3, 3), R(102, 1, 3, 4), R(107, 2, 3, 3)), 'c', GOLD, 3);
    S(OR(R(28, 2, 3, 3), R(98, 1, 3, 4)), 'c', CRIM, 3);
    S(OR(R(48, 2, 4, 4), R(76, 3, 4, 4)), 'b', BONE, 3);
    S(OR(R(49, 3, 1, 1), R(50.5, 4.5, 1, 1), R(77, 4, 1, 1), R(78, 5, 1, 1)), 'f', BLOOD, 3);
  },
  chandelier(f) { // 96x56 iron ring chandelier: four chains to a hook, horned skull boss, hanging spikes, 9 flickering candles
    const at = (a) => [48 + Math.cos(a) * 40, 34 + Math.sin(a) * 6];
    const angs = Array.from({ length: 9 }, (_, i) => (i / 9) * Math.PI * 2 + 0.2);
    const back = angs.filter((a) => Math.sin(a) < 0), front = angs.filter((a) => Math.sin(a) >= 0);
    const cnd = (list, lit) => { // candles standing on the ring; flame heights and leans step with the frame
      S(OR(...list.map((a) => { const [x, y] = at(a); return R(Math.round(x) - 1, Math.round(y) - 7, 2, 6); })), 'c', BONE, lit ? 2 : 1);
      S(OR(...list.map((a, i) => { const [x, y] = at(a), k = (i + f) % 4; return tongue(Math.round(x), Math.round(y) - 7, [6, 7, 5, 7][k], 2, [0, 1, 0, -1][k]); })), 'f', EMBER, lit ? 3 : 2, glow(lit ? 120 : 100));
      if (lit) S(OR(...list.map((a) => { const [x, y] = at(a); return R(Math.round(x) - 0.5, Math.round(y) - 9, 1, 2); })), 'f', GOLD, 4, glow(140));
    };
    S(OR(Cv([[48, 3], [10, 32]], 1), Cv([[48, 3], [86, 32]], 1), Cv([[48, 3], [30, 29]], 1), Cv([[48, 3], [66, 29]], 1)), 'f', IRON, 3);
    S(RING(48, 2.5, 2, 1.5, 0.8), 'f', IRON, 3);
    cnd(back, false);
    S(RING(48, 34, 42, 6, 2), formRidged(cylX(RING(48, 34, 42, 6, 2)), { along: 'u', period: 4, profile: 'round' }), IRON, 3);
    S(SUB(E(48, 34, 42, 6), E(48, 33, 42, 6)), 'f', GOLD, 2);
    S(OR(...[12, 22, 32, 64, 74, 84].map((x) => Pg([[x - 1, 39], [x + 1, 39], [x, 44]]))), 'f', IRON, 3);
    S(R(46.5, 4, 3, 32), 'c', IRON, 3);
    for (const s of [-1, 1]) S(Cv([[48 + s * 4, 40], [48 + s * 9, 37], [48 + s * 10, 33]], (t) => 2.2 - 1.2 * t), 'r', CRIM, 2);
    S(E(48, 42, 5.5, 5), 's', BONE, 3);
    S(R(45.5, 45.5, 5, 3), 'f', BONE, 2);
    S(OR(R(45.5, 41, 2, 2), R(48.5, 41, 2, 2)), 'f', EMBER, 3, glow(120));
    S(R(47.5, 49, 1, [3, 4, 5, 4][f]), 'f', BLOOD, 3);
    cnd(front, true);
  },
};

// ---------------- pickups / ui ----------------
const soul = (part, lit) => {
  const s = OR(E(6, 7.5, 4, 3.5), Pg([[2, 7], [6, 1.5], [10, 7]]));
  const sh = part === 'half' ? AND(s, R(0, 0, 6, 12)) : s;
  if (part === 'half' && lit === 'ui') S(SUB(s, R(0, 0, 6, 12)), 's', WINE, 2);
  S(sh, 's', part === 'empty' ? WINE : BLUE, part === 'empty' ? 2 : 3, part === 'empty' ? {} : glow(50));
  if (part !== 'empty') { S(R(4, 7, 1, 2), 'f', WINE, 0); if (part === 'full') S(R(7, 7, 1, 2), 'f', WINE, 0); }
};
const drop = (cx, top, r) => OR(E(cx, top + r * 1.6, r, r), Pg([[cx - r, top + r * 1.5], [cx, top], [cx + r, top + r * 1.5]]));
const pickups = {
  pk_blood(f) { const y = [2, 1, 1, 2][f]; S(drop(4, y, 1.9), 's', BLOOD, 3, { light: { gloss: 0.6 } }); S(R(3, y + 3, 1, 1), 'f', BLOOD, 4, glow([0, 60, 120, 60][f])); },
  pk_soul(f) { soul(f ? 'half' : 'full', 'pk'); },
  pk_tarot(f) {
    const pack = shapeEdge(R(2, 1, 12, 18), { kind: 'scallop', amp: 1, cell: 2, sides: 'top' });
    S(shapeEdge(pack, { kind: 'scallop', amp: 1, cell: 2, sides: 'bottom' }), 'b', f ? PURP : CRIM, f ? 1 : 2);
    S(R(3, 4, 10, 1), 'f', GOLD, f ? 0 : 2); S(R(3, 15, 10, 1), 'f', GOLD, f ? 0 : 2);
    if (!f) S(Pg([[8, 6], [9.5, 9], [12.5, 10], [9.5, 11], [8, 14], [6.5, 11], [3.5, 10], [6.5, 9]]), 'f', GOLD, 3, glow(60));
    else { S(E(8, 10, 3.5, 2.5), 's', BONE, 2); S(R(7, 9, 2, 2), 'f', BLOOD, 4, glow(110)); }
  },
  pk_relic(f) {
    const r = [4.5, 5, 5.5, 5][f];
    S(E(8, 8, r, r), 's', HEAV, 3, glow(130));
    S(E(8, 8, 2, 2), 'f', CYAN, 3, glow(130));
    const a = (f * Math.PI) / 2 + Math.PI / 4;
    S(R(Math.round(7 + 5.5 * Math.cos(a)), Math.round(7 + 5.5 * Math.sin(a)), 2, 2), 'f', GOLD, 3, glow(120));
  },
  ui_soul(f) { soul(['full', 'half', 'empty'][f], 'ui'); },
  ui_blood() { S(drop(5, 1.5, 3), 's', BLOOD, 3, { light: { gloss: 0.6 } }); S(R(3, 5, 1, 2), 'f', BLOOD, 4); },
};

// ---------------- icons 16x16 ----------------
const horn = (ramp, body) => { const h = Cv([[3.5, 12.5], [4.5, 8.5], [8, 5], [13, 3]], (t) => 4 * (1 - t) + 1); S(h, 'r', ramp, body); return h; };
const wingShape = () => Pg([[2, 13], [3, 5], [8, 2], [14, 2], [12, 5], [14, 7], [11, 9], [12, 11], [8, 12]]);
const sack = (ramp, body) => { S(E(8, 10, 5, 4), 's', ramp, body); S(Pg([[6, 6.5], [10, 6.5], [11.5, 3], [4.5, 3]]), 'r', ramp, body); };
const RELIC = {
  light() { S(E(8, 8, 5, 5), 's', HEAV, 3, glow(110)); S(E(7, 7, 2, 2), 'f', CYAN, 3, glow(120)); S(OR(R(12, 1, 1, 4), R(10.5, 2.5, 4, 1)), 'f', GOLD, 3, glow(120)); },
  feather() { S(Cv([[3, 13], [6, 8], [10, 4], [13, 2]], (t) => 1 + 3.2 * Math.sin(Math.PI * t)), 'r', HEAV, 2, glow(40)); S(Cv([[2, 14], [12, 3]], 1), 'f', GOLD, 2); },
  halo() { S(RING(8, 9, 6.5, 3.5, 2), 'x', GOLD, 3, glow(60)); S(R(4, 7, 2, 1), 'f', HEAV, 3, glow(120)); },
  lance() { S(Cv([[2, 14], [10, 6]], 2), 'f', GOLD, 2); S(Pg([[8, 7], [10, 4], [14, 2], [12, 6], [9, 8]]), 'b', CYAN, 3, glow(80)); S(Cv([[7, 11], [5, 9]], 2), 'f', GOLD, 3); },
  censer() { S(R(7.5, 1, 1, 5), 'f', GOLD, 1); S(E(8, 11, 5, 3.5), 's', GOLD, 2); S(AND(E(8, 8, 4, 2.5), R(3, 5, 10, 3)), 'x', GOLD, 3); S(R(3, 10, 10, 1), 'f', GOLD, 1); S(E(12, 5, 1.5, 1.5), 's', HEAV, 2, glow(60)); },
  bell() { S(R(7, 1, 2, 2), 'f', GOLD, 1); S(OR(Pg([[5, 4], [11, 4], [12, 10], [14, 12], [2, 12], [4, 10]]), E(8, 4.5, 3, 2)), 'c', GOLD, 2); S(E(8, 13, 1.5, 1.5), 's', HEAV, 2); },
  sword() { S(Pg([[4, 10], [11, 3], [14, 1.5], [13, 5], [6, 12]]), 'b', HEAV, 2, glow(40)); S(Cv([[2.5, 8.5], [7.5, 13.5]], 2), 'f', GOLD, 2); S(Cv([[2, 14], [4, 12]], 2), 'f', WOOD, 2); },
  cherub() { for (const s of [-1, 1]) S(Pg([[8 + s * 3, 6], [8 + s * 7, 3], [8 + s * 6.5, 8], [8 + s * 7, 11], [8 + s * 3, 10]]), formRidged(flat(), { along: 'v', period: 3, profile: 'step' }), GOLD, 3); S(E(8, 8, 4, 3.5), 's', HEAV, 3); S(E(8, 8, 2.5, 2.5), 'f', CYAN, 1, glow(40)); S(R(7, 7, 2, 2), 'f', WINE, 0); S(R(6.5, 6.5, 1, 1), 'f', HEAV, 3, glow(120)); },
  water() { S(E(8, 10, 5, 4.5), 's', CYAN, 2, { light: { gloss: 0.6, transl: 0.4 } }); S(R(6, 3, 4, 4), 'c', CYAN, 2); S(R(6, 1, 4, 2), 'b', WOOD, 3); S(OR(R(7.5, 7.5, 1, 5), R(5.5, 9, 5, 1)), 'f', HEAV, 3, glow(80)); },
  shield() { S(Pg([[2, 2], [14, 2], [14, 8], [8, 14], [2, 8]]), 'B', GOLD, 2); S(Pg([[4, 4], [12, 4], [12, 8], [8, 12], [4, 8]]), 'f', HEAV, 2); S(OR(R(7, 4, 2, 7), R(4, 6, 8, 2)), 'f', CYAN, 2, glow(60)); },
  harp() { S(Cv([[3, 14], [3, 7], [5, 3], [9, 2], [12, 4]], 2), 'r', GOLD, 2); S(Cv([[3, 13.5], [12, 13.5], [13, 5]], 2), 'r', GOLD, 3); for (const x of [6, 8, 10]) S(R(x, 5 - (x === 8 ? 1 : 0), 1, 9 - (x === 10 ? 1 : 0)), 'f', HEAV, 3, glow(60)); },
  trumpet() { S(Cv([[2, 13], [9, 6]], 2), 'c', GOLD, 2); S(Pg([[8, 6], [12, 1.5], [14.5, 1.5], [14.5, 4], [10, 8]]), 'b', GOLD, 3); S(E(13.5, 3, 1, 1), 'f', GOLD, 0); S(R(1, 12, 2, 2), 'f', GOLD, 1); S(R(5, 10, 3, 3), 'f', HEAV, 2, glow(40)); },
};
const HELL = {
  horn() { const h = horn(CRIM, 2); S(AND(h, Cv([[3, 13], [6, 13]], 2)), 'f', CRIM, 1); },
  ember() { S(E(8, 12, 5.5, 2.5), 'r', WINE, 3); S(Pg([[4, 12], [6, 7], [8, 2], [10, 6], [12, 12]]), 'f', EMBER, 2, glow(110)); S(Pg([[6.5, 12], [8, 6], [9.5, 12]]), 'f', EMBER, 4, glow(130)); },
  hoof() { S(SUB(RING(8, 8, 6, 6, 2.5), R(5, 11, 6, 5)), 'b', EMBER, 1, glow(30)); for (const [x, y] of [[3, 7], [12, 7], [4, 11], [11, 11]]) S(R(x, y, 1, 1), 'f', WINE, 0); },
  eye() { S(Pg([[1, 3], [6, 6], [3, 9]]), 'f', PURP, 1); S(Pg([[15, 3], [10, 6], [13, 9]]), 'f', PURP, 1); S(E(8, 9, 5, 4), 's', BONE, 3); S(E(8, 9, 2.5, 2.5), 'f', PURP, 3, glow(60)); S(R(7.5, 7, 1, 4), 'f', WINE, 0); },
  wing() { const w = wingShape(); S(w, formRidged(rel(w), { along: 'u', period: 3, profile: 'round' }), IRON, 3); S(AND(w, R(9, 0, 7, 16)), 'f', EMBER, 3, glow(40)); },
  fang() { S(Pg([[4, 2], [12, 2], [11, 6], [8, 14], [6, 6]]), 'c', BONE, 3); S(E(10.5, 12, 1.5, 2), 's', GREEN, 3, glow(60)); },
  tail() { S(Cv([[2, 14], [4, 9], [8, 11], [10, 7], [11, 4]], 2), 'c', CRIM, 2); S(Pg([[8, 5], [12, 1], [15, 5], [11.5, 4]]), 'b', CRIM, 3); },
  pouch() { sack(BLOOD, 2); S(R(5, 6, 6, 1), 'f', BONE, 2); S(R(6, 9, 2, 2), 'f', BLOOD, 4); },
  lamp() { S(Pg([[2, 11], [14, 11], [12, 14], [4, 14]]), 'b', GOLD, 2); S(R(12, 10, 3, 1), 'f', GOLD, 2); S(OR(E(8, 8.5, 2.5, 2.5), Pg([[5.5, 8], [8, 1.5], [10.5, 8]])), 'f', BLUE, 3, glow(110)); S(E(8, 9, 1, 1.5), 'f', BLUE, 4, glow(130)); },
  leash() { S(RING(8, 8, 6, 4.5, 2), 'x', CRIM, 2); for (const x of [4, 8, 12]) S(Pg([[x - 1.5, 4.5], [x, 1], [x + 1.5, 4.5]]), 'f', IRON, 4); S(E(8, 13.5, 1.5, 1.5), 's', GOLD, 3); },
  chalice() { S(Pg([[3, 3], [13, 3], [11, 8], [5, 8]]), 'c', GOLD, 2); S(R(7, 8, 2, 4), 'c', GOLD, 2); S(E(8, 13, 4, 1.5), 's', GOLD, 2); S(E(8, 3.5, 4.5, 1), 'f', BLOOD, 4, glow(90)); },
  die13() { S(R(3, 5, 9, 9), 'b', BONE, 3); S(Pg([[3, 5], [6, 2], [14, 2], [12, 5]]), 'f', BONE, 2); S(Pg([[12, 5], [14, 2], [14, 11], [12, 14]]), 'f', BONE, 1); for (const [x, y] of [[4, 6], [6.5, 8.5], [9, 11]]) S(R(x, y, 2, 2), 'f', CRIM, 2); },
  twins() { S(OR(R(2, 7, 5, 7), E(4.5, 7, 2.5, 2.5)), 'b', PALE, 2); S(OR(R(8, 4, 6, 10), E(11, 4.5, 3, 3)), 'b', PALE, 3); S(OR(R(10.5, 5, 1, 5), R(9.5, 6, 3, 1)), 'f', PALE, 0); S(R(1, 14, 14, 1), 'f', STONE, 1); },
  thorns() { for (const [a, b, c] of [[[3, 5], [1, 3.5], [3, 7]], [[13, 5], [15, 3.5], [13, 7]], [[3, 10], [1, 10], [3.5, 12]], [[13, 10], [15, 10], [12.5, 12]], [[6, 3], [5, 1], [8, 3]], [[10, 3], [11, 1], [8, 3]]]) S(Pg([a, b, c]), 'f', IRON, 4); S(Pg([[3, 3], [13, 3], [12, 13], [8, 14], [4, 13]]), 'B', IRON, 3); S(R(7.5, 4, 1, 9), 'f', IRON, 1); },
  cloak() { S(Pg([[8, 1], [13, 6], [14, 14], [2, 14], [3, 6]]), formRidged(rel(Pg([[8, 1], [13, 6], [14, 14], [2, 14], [3, 6]])), { along: 'u', period: 3, profile: 'round' }), PURP, 2); S(E(8, 7.5, 2.5, 3), 'f', WINE, 0); S(R(6.5, 7, 1, 1), 'f', EMBER, 4, glow(130)); S(R(8.5, 7, 1, 1), 'f', EMBER, 4, glow(130)); },
  vamp() { S(R(2, 2, 12, 4), 'x', CRIM, 2); S(Pg([[3, 5], [7, 5], [5, 13]]), 'c', BONE, 3); S(Pg([[9, 5], [13, 5], [11, 13]]), 'c', BONE, 3); S(E(11, 13.5, 1, 1), 'f', BLOOD, 4); },
  hourglass() { S(Pg([[4, 3], [12, 3], [8.5, 8], [7.5, 8]]), 'f', CYAN, 1, { light: { transl: 0.5 } }); S(Pg([[7.5, 8], [8.5, 8], [12, 13], [4, 13]]), 'f', CYAN, 1, { light: { transl: 0.5 } }); S(AND(Pg([[7.5, 8], [8.5, 8], [12, 13], [4, 13]]), R(0, 10, 16, 6)), 'f', GOLD, 2); S(R(3, 1, 10, 2), 'x', GOLD, 2); S(R(3, 13, 10, 2), 'x', GOLD, 2); S(Cv([[5, 4], [7, 6], [6, 7]], 1), 'f', WINE, 0); },
  archhorn() { S(Cv([[3.5, 12.5], [4, 8], [7, 4.5], [11.5, 3.5], [13.5, 6]], (t) => 4 * (1 - t) + 1), 'r', CRIM, 3); S(Cv([[2.5, 10], [6, 12]], 2), 'c', GOLD, 3); },
  crown() { S(Pg([[2, 13], [2, 5], [5, 8], [8, 3], [11, 8], [14, 5], [14, 13]]), 'b', GOLD, 2); S(R(2, 11, 12, 2), 'x', GOLD, 1); S(E(8, 9.5, 1.5, 1.5), 's', PURP, 4, glow(80)); S(R(4, 10, 1, 1), 'f', PURP, 4); S(R(11, 10, 1, 1), 'f', PURP, 4); },
  maw() { S(E(8, 8, 6.5, 5.5), 's', CRIM, 2); S(E(8, 8, 4.5, 3.5), 'f', WINE, 0); for (const x of [4, 7, 10]) S(Pg([[x, 5], [x + 2, 5], [x + 1, 8]]), 'f', BONE, 3); for (const x of [5.5, 8.5]) S(Pg([[x, 11], [x + 2, 11], [x + 1, 8.5]]), 'f', BONE, 2); },
  fallen() { S(SUB(RING(8, 7.5, 6.5, 4, 1.5), Pg([[9, 2], [12, 2], [10.5, 6]])), 'x', GOLD, 1, glow(20)); S(R(4, 10, 1, 3), 'f', BLOOD, 3); S(R(4, 13, 1, 1), 'f', BLOOD, 2); S(R(12, 9, 1, 2), 'f', BLOOD, 3); },
  heart() { S(OR(E(5.5, 7, 3.5, 3.5), E(10.5, 7, 3.5, 3.5), Pg([[2.2, 8], [13.8, 8], [8, 14.5]])), 's', CRIM, 2); S(Pg([[6, 11], [8, 4], [10, 11]]), 'f', EMBER, 3, glow(120)); S(Pg([[7, 4], [9, 0.5], [10, 4.5]]), 'f', EMBER, 2, glow(110)); },
  receipt() { S(shapeEdge(R(4, 1, 8, 14), { kind: 'scallop', amp: 1, cell: 2, sides: 'bottom' }), 'b', BONE, 3); for (const y of [3, 5, 7]) S(R(5, y, 5, 1), 'f', BONE, 0); S(RING(9.5, 11, 2.5, 2.5, 1), 'f', GREEN, 2); },
};
const CURSE = {
  rust() { const h = horn(RUST, 2); S(AND(h, OR(E(5, 11, 1.5, 1.5), E(8, 7, 1, 1), E(11, 4, 1, 1))), 'f', RUST, 0); },
  shackle() { S(Cv([[7, 7], [10, 10]], 2), 'f', IRON, 3); S(RING(5.5, 5.5, 4, 4, 1.5), 'x', IRON, 3); S(E(11, 11, 3.5, 3.5), 's', IRON, 2); },
  hwing() { const w = Pg([[2, 10], [3, 4], [8, 2], [13, 3], [11, 6], [12, 8], [9, 10]]); S(w, formRidged(rel(w), { along: 'u', period: 3, profile: 'round' }), STONE, 3); S(Cv([[9, 9], [11, 10]], 1), 'f', IRON, 2); S(Pg([[8.5, 14.5], [14.5, 14.5], [13, 10], [10, 10]]), 'b', IRON, 2); },
  crack() { const bowl = OR(Pg([[2, 7], [14, 7], [12, 12], [4, 12]]), E(8, 7, 6, 1.5)); S(SUB(bowl, Pg([[7, 6], [9, 6], [8.5, 9], [10, 13], [8, 13], [7.5, 9]])), 'c', BONE, 2); S(E(8, 6.8, 5, 1), 'f', BONE, 0); S(R(5, 13, 6, 1), 'f', BONE, 1); },
  myopia() { for (const x of [4.5, 11.5]) { S(E(x, 8.5, 3.5, 3.5), 'x', IRON, 3); S(E(x, 8.5, 2.2, 2.2), 'f', PURP, 1); S(R(x - 1.5, 7, 1, 1), 'f', PALE, 4); } S(R(7, 7, 2, 1.5), 'f', IRON, 3); S(R(1, 6, 1, 2), 'f', IRON, 2); S(R(14, 6, 1, 2), 'f', IRON, 2); },
  leak() { sack(WOOD, 3); S(R(5, 6, 6, 1), 'f', WOOD, 1); S(R(10, 11, 2, 2), 'f', WINE, 0); S(E(12, 14, 1, 1.2), 'f', BLOOD, 4); S(R(4, 13, 1, 2), 'f', BLOOD, 3); },
  tax() { for (const y of [12, 10, 8]) S(E(7, y, 5, 2), 'x', GOLD, 2); S(Pg([[10, 1], [14, 1], [14, 6], [12, 7.5], [10, 6]]), 'b', CRIM, 2); S(R(11.5, 3, 1, 2), 'f', BONE, 3); },
  back() { S(Cv([[13, 13], [13, 7], [10, 4.5], [5, 4.5]], 2.5), 'c', PURP, 3); S(Pg([[6.5, 1.5], [1.5, 5], [6.5, 9]]), 'f', PURP, 3); },
  dizzy() { const pts = []; for (let i = 0; i <= 24; i++) { const a = i * 0.55, r = 6.2 - i * 0.22; pts.push([8 + r * Math.cos(a), 8 + r * Math.sin(a)]); } S(Cv(pts, 1.6), 'f', GREEN, 3); },
  shaky() { S(Cv([[3, 13], [10, 6]], 1.6), 'f', WOOD, 3); S(Pg([[9, 5], [14, 2], [11, 7]]), 'f', IRON, 4); S(Pg([[2, 10], [4, 12], [1, 14]]), 'f', CRIM, 3); S(Pg([[5, 13], [3, 15], [3, 12]]), 'f', CRIM, 3); for (const [x, y] of [[12, 9], [13, 11], [7, 2], [9, 1]]) S(R(x, y, 2, 1), 'f', PALE, 2); },
  dark() { S(E(8, 8, 6.5, 6.5), 's', PURP, 1); S(Cv([[3.5, 8], [8, 10], [12.5, 8]], 1.4), 'f', PURP, 4); for (const x of [5, 8, 11]) S(R(x, 10, 1, 2), 'f', PURP, 4); },
  thirteen() { S(R(1, 3, 14, 10), 'b', BONE, 3); S(OR(R(4, 5, 2, 6), R(3, 6, 1, 1)), 'f', CRIM, 1); S(OR(R(7, 5, 5, 1), R(10, 5, 2, 6), R(8, 7.5, 3, 1), R(7, 10, 5, 1)), 'f', CRIM, 1); },
  grudge() { const g = shapeEdge(OR(E(8, 7, 5.5, 5.5), R(2.5, 7, 11, 6.5)), { kind: 'scallop', amp: 1.5, cell: 3, sides: 'bottom' }); S(g, 's', PURP, 3, glow(30)); S(Pg([[4, 6], [7, 7.5], [7, 9], [4.5, 8.5]]), 'f', BLOOD, 4, glow(90)); S(Pg([[12, 6], [9, 7.5], [9, 9], [11.5, 8.5]]), 'f', BLOOD, 4, glow(90)); S(R(6, 11, 4, 1), 'f', WINE, 0); },
  prey() { S(E(8, 8, 6.5, 6.5), 's', CRIM, 2); S(E(8, 8, 4.5, 4.5), 'f', BONE, 3); S(E(8, 8, 2.5, 2.5), 'f', CRIM, 3); S(R(7.5, 7.5, 1, 1), 'f', BONE, 3); },
  fly() { S(E(4, 8, 3, 2), 'f', PALE, 3, { light: { transl: 0.5 } }); S(E(12, 8, 3, 2), 'f', PALE, 3, { light: { transl: 0.5 } }); S(E(8, 10, 2.5, 4), 's', IRON, 3); S(E(8, 5, 2.5, 2), 's', IRON, 2); S(R(6, 4, 1, 1), 'f', CRIM, 3); S(R(9, 4, 1, 1), 'f', CRIM, 3); for (const y of [9, 11]) S(R(6, y, 4, 1), 'f', GREEN, 1); },
};

// ---------------- shots and fx (facing right) ----------------
const shots = {
  shot_light(f) { if (f) { S(E(4, 4, 3, 3), 's', CYAN, 3, glow(110)); S(E(4, 4, 2, 2), 'f', HEAV, 3, glow(140)); } else S(E(4, 4, 2.5, 2.5), 's', HEAV, 3, glow(140)); },
  shot_feather() { S(Cv([[1, 3], [10, 3]], (t) => 0.8 + 2.4 * Math.sin(Math.PI * t)), 'r', HEAV, 3, glow(80)); S(R(1, 3, 9, 1), 'f', GOLD, 3); },
  shot_lance() { S(R(1, 2, 15, 2), 'c', GOLD, 2, glow(40)); S(Pg([[15, 1], [22.5, 2.5], [22.5, 3.5], [15, 5]]), 'b', HEAV, 3, glow(120)); S(R(1, 1, 3, 4), 'f', CYAN, 2, glow(60)); },
  shot_water(f) {
    if (!f) { S(E(5, 6, 3, 2.5), 's', CYAN, 2, glow(40)); S(R(4, 2, 2, 2), 'f', CYAN, 3); S(R(4, 1, 2, 1), 'f', WOOD, 3); }
    else { S(E(4, 5, 2.5, 3), 's', CYAN, 2, glow(40)); S(R(7, 4, 2, 2), 'f', CYAN, 3); S(R(7.5, 4, 1, 2), 'f', WOOD, 3); }
  },
  shot_ring(f) { if (f) S(RING(6, 6, 5, 5, 1), 'f', CYAN, 3, glow(120)); else { S(RING(6, 6, 4, 4, 1.6), 'f', HEAV, 3, glow(120)); S(RING(6, 6, 2.5, 2.5, 0.8), 'f', CYAN, 3, glow(100)); } },
  shot_shadow(f) { S(Pg([[0.5, f ? 3 : 4], [4, 2], [4, 6]]), 'f', PURP, 2, glow(30)); S(E(4.5, 4, 2.5, 2.5), 's', PURP, 2, glow(40)); S(R(5, 3, 1, 1), 'f', PURP, 4, glow(100)); },
  shot_card(f) {
    if (!f) { S(R(1, 1, 8, 6), 'b', CRIM, 2); S(R(2, 2, 6, 4), 'f', CRIM, 1); S(Pg([[5, 2.5], [6.5, 4], [5, 5.5], [3.5, 4]]), 'f', GOLD, 3); }
    else { S(R(3, 1, 4, 6), 'c', CRIM, 2); S(R(4.5, 3, 1, 2), 'f', GOLD, 3); }
  },
  shot_enemy(f) { const r = f ? 3 : 2.6; S(E(4, 4, r, r), 's', HOT, 3, glow(90)); S(E(4, 4, r - 1.2, r - 1.2), 'f', HOT, 4, glow(120)); },
  fx_slash(f) {
    const cres = SUB(E(20, 16, 24, 14), E(13, 16, 22, 12.5));
    if (f === 0) S(AND(cres, R(0, 0, 48, 18)), 'f', HEAV, 3, glow(130));
    if (f === 1) { S(cres, 'f', HEAV, 3, glow(130)); S(SUB(cres, E(18, 16, 24, 13.5)), 'f', CYAN, 3, glow(120)); }
    if (f === 2) S(shapeEdge(AND(SUB(E(20, 16, 24, 14), E(15, 16, 24, 13.5)), R(0, 6, 48, 26)), { kind: 'chip', amp: 2, cell: 3, share: 0.4, seed: 3 }), 'f', CYAN, 2, glow(90));
  },
  fx_hit(f) {
    const star = (r, t) => Pg([[8, 8 - r], [8 + t, 8 - t], [8 + r, 8], [8 + t, 8 + t], [8, 8 + r], [8 - t, 8 + t], [8 - r, 8], [8 - t, 8 - t]]);
    if (f === 0) S(E(8, 8, 2.5, 2.5), 'f', HEAV, 3, glow(140));
    if (f === 1) { S(star(6, 1.5), 'f', GOLD, 3, glow(120)); S(E(8, 8, 2, 2), 'f', HEAV, 3, glow(140)); }
    if (f === 2) { S(SUB(star(7.5, 1.2), E(8, 8, 2.5, 2.5)), 'f', GOLD, 2, glow(110)); for (const [x, y] of [[3, 3], [12, 3], [3, 12], [12, 12]]) S(R(x, y, 1, 1), 'f', HEAV, 3, glow(130)); }
    if (f === 3) for (const [x, y] of [[2, 2], [13, 2], [2, 13], [13, 13], [7.5, 1], [7.5, 14]]) S(R(x, y, 1, 1), 'f', GOLD, 2, glow(90));
  },
  fx_boom(f) {
    if (f === 0) S(E(16, 16, 4.5, 4.5), 'f', HEAV, 3, glow(140));
    if (f === 1) { S(E(16, 16, 9, 9), 's', EMBER, 3, glow(120)); S(E(15, 15, 5, 5), 'f', HEAV, 3, glow(140)); }
    if (f === 2) { S(shapeLobes(OX + 16, OY + 16, 12, 12, { n: 7, r: [0.3, 0.5], seed: 4 }), 's', EMBER, 2, glow(110)); S(E(15, 15, 6, 6), 'f', EMBER, 4, glow(130)); }
    if (f === 3) { S(SUB(shapeLobes(OX + 16, OY + 15, 13.5, 13, { n: 7, r: [0.3, 0.5], seed: 5 }), E(16, 16, 7, 7)), 's', STONE, 2); S(RING(16, 16, 8, 8, 2), 'f', EMBER, 2, glow(90)); }
    if (f === 4) S(shapeEdge(SUB(shapeLobes(OX + 16, OY + 13, 14.5, 13, { n: 8, r: [0.3, 0.5], seed: 6 }), E(16, 15, 10, 10)), { kind: 'chip', amp: 2, cell: 3, share: 0.5, seed: 7 }), 's', STONE, 1);
  },
};

const ICONS = { icon_relic: [RELIC_IDS, RELIC], icon_hell: [HELL_IDS, HELL], icon_curse: [CURSE_IDS, CURSE] };
const DRAW = /** @type {Record<string, (f: number) => void>} */ ({ ...props, ...props2, ...props3, ...pickups, ...shots });
for (const [name, [ids, tab]] of Object.entries(ICONS)) DRAW[name] = (f) => tab[ids[f]]();

function paintAll(layer) {
  P = layer;
  for (const s of L.sheets) for (let f = 0; f < s.n; f++) {
    OX = s.x + f * (s.cw + GAP); OY = s.y;
    const fn = DRAW[s.name]; if (!fn) throw new Error('no painter for ' + s.name);
    // count the parts first: each later part steps nearer by more than a form's relief (6 depth bytes) when it can
    COUNT = 1; fn(f); const n = COUNT - 1; COUNT = 0;
    // big cells (the grand props) use a deeper z range so every part still steps nearer by over a depth byte
    ZC = n > 50 ? 0.9 : 0.54; DZ = Math.min(0.026, (n > 50 ? 0.7 : 0.34) / Math.max(1, n));
    fn(f);
  }
}

/** @param {any} app */
const scene = (app) => ({
  camera: { x: 0, y: 0 },
  enter() {
    const baked = bakeScene({ seed: 1, view: [W, H], size: [W, H], layers: [{ name: 'surface', z: 0.42, parallax: 1 }],
      stages: [{ name: 'atlas', paint(ctx) { paintAll(ctx.layers.surface); } }] });
    app.renderer.setEnvironment(ENV);
    app.renderer.preloadPalette('items');
    app.setLayers(baked);
  },
  render() {},
  time() {},
  inspect: () => ({ warnings: [], sheets: L.sheets.length, size: [W, H] }),
  boxes: () => L.sheets.map((s) => ({ name: s.name, x: s.x, y: s.y, w: s.n * (s.cw + GAP) - GAP, h: s.ch })),
});

const app = await createApp({ canvas: /** @type {HTMLCanvasElement} */ (document.getElementById('view')), width: W, height: H, seed: 1,
  scenes: { main: scene }, initial: 'main' });
app.start();
