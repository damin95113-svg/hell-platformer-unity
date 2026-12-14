// @ts-check
// bossb: five boss sheets (stolas, barbatos, gremory, belial, angel), 4 frames each: idle0, idle1, wind-up, strike.
// One figure kit per boss (createFigure), one even sheet light from the top-left, one palette from the CONTRACT bible.
// Rows = bosses, cols = frames, 100x100 work cells; ../pack.mjs keys by depth and crops each to its game cell.
// Height budget in rest space: v 1 … 60 for the 64 px bosses, v 1 … 77 for the 80 px angel (the outline adds 1 px).
import { createApp, setFrame, withUrlEnv, Z, buildPalette, registerPalette, sheetEnv, actorBoxFrom, actorBoxes,
  createFigure } from './engine/pixelcore.js';

const FRAME = { width: 400, height: 500 };                   // px:size
setFrame(FRAME.width, FRAME.height);
const CELL = 100, FOOT = 90;                                 // work cell, ground row inside it
const KEY = /** @type {[number, number]} */ ([-0.55, -0.83]);
const OUT = 0x14090e;

// ---- ramps, dark → light (bible anchors) ----
const WINE = [0x14090e, 0x2a0f1c, 0x3b1220, 0x5a1828, 0x7a1830];
const CRIM = [0x2a0f1c, 0x7a1830, 0xa02434, 0xc0303a, 0xe8643c];
const EMBER = [0xa02434, 0xc0303a, 0xe8643c, 0xf4c15a, 0xffe9a8];
const GOLD = [0x5a2a18, 0x8a4a22, 0xc07a30, 0xf4c15a, 0xffe9a8];  // hell's own gilt (regalia): warmer, darker than heaven
const NIGHT = [0x0e0710, 0x1e1028, 0x34203e, 0x4e3058, 0x6a4878];
const HEAVEN = [0x8a6a3a, 0xc89a48, 0xf4c15a, 0xffe9a8, 0xffffff];
const CYAN = [0x2a5a7a, 0x5aa8cc, 0x9be7ff, 0xffffff];
const TAN = [0x4a2418, 0x7a3e24, 0xb06838, 0xd89a58, 0xf4c88a];
const SKIN = [0x5a2a30, 0xa0606a, 0xd8a0a0, 0xf4d8c8];
const PALE = [0x3a3a58, 0x7a80a4, 0xc8d0e4, 0xf4f6ff];
const WOOD = [0x2a1410, 0x4a2418, 0x6e3a22, 0x945430];
const BONE = [0x5a3a30, 0x9a7a62, 0xd8c0a0, 0xfff0d8];
registerPalette('boss', buildPalette({ ramps: [WINE, CRIM, EMBER, GOLD, NIGHT, HEAVEN, CYAN, TAN, SKIN, PALE, WOOD, BONE] }));
const ENV = withUrlEnv({ palette: 'boss', ...sheetEnv({ key: KEY, ambient: 0.5, intensity: 0.6, warm: 0 }), bloom: { threshold: 2, intensity: 0, radius: 1 }, litClamp: 1.1 });

const fl = (c) => ({ ramp: [c], flat: true, seam: false });
const mk = (parts) => createFigure({ size: [CELL, CELL], outline: OUT, light: KEY, root: [CELL / 2, CELL - (CELL - FOOT) - 1], parts });
const lerp = (a, b, t) => a + (b - a) * t;
const hash = (u, v) => { const x = Math.sin(Math.round(u) * 12.9898 + Math.round(v) * 78.233) * 43758.5453; return x - Math.floor(x); };

/** a relic trinket hanging from (u, v): 1 px chain of `len`, then a charm of kind k (0 bell, 1 star, 2 ring, 3 drop) */
function trinket(F, u, v, len, sway, k, chain, relic) {
  const eu = u + sway, ev = v - len;
  if (len > 0) F.line(u, v, eu, ev, chain);
  if (k === 0) { F.ellipse(eu, ev - 1.8, 1.7, 1.9, relic); F.line(eu - 2, ev - 3, eu + 2, ev - 3, relic); }
  else if (k === 1) { F.line(eu - 2, ev - 1, eu + 2, ev - 1, relic); F.line(eu, ev + 1, eu, ev - 3, relic); F.ellipse(eu, ev - 1, 1, 1, relic); }
  else if (k === 2) { F.line(eu - 1, ev, eu + 1, ev, relic); F.line(eu - 2, ev - 1, eu - 2, ev - 2, relic); F.line(eu + 2, ev - 1, eu + 2, ev - 2, relic); F.line(eu - 1, ev - 3, eu + 1, ev - 3, relic); }
  else { F.ellipse(eu, ev - 1.5, 1.3, 2, relic); }
}
/** a curve of capsules through points [u, v, ...] */
function curve(F, pts, r, id) { for (let i = 0; i + 3 < pts.length; i += 2) F.capsule(pts[i], pts[i + 1], pts[i + 2], pts[i + 3], r, r, id); }
/** a feathered wing: an arm from shoulder to wrist, then n feathers fanning from angle a0 (inner) to a1 (outer tip),
 *  alternating two parts so each feather gets a seam against its neighbour */
function wing(F, su, sv, wu, wv, n, len, a0, a1, r, idA, idB) {
  F.capsule(su, sv, wu, wv, r + 1.5, r + 0.5, idA);
  for (let i = 0; i < n; i++) {
    const t = n === 1 ? 1 : i / (n - 1), bu = lerp(su, wu, 0.25 + 0.75 * t), bv = lerp(sv, wv, 0.25 + 0.75 * t);
    const L = len * (0.55 + 0.45 * t), a = lerp(a0, a1, t);
    F.capsule(bu, bv, bu + Math.cos(a) * L, bv + Math.sin(a) * L, r, Math.max(0.8, r * 0.45), i % 2 ? idB : idA);
  }
}
/** a heart of size s at (u, v) */
function heart(F, u, v, s, id) {
  F.ellipse(u - 1.5 * s, v + 1.5 * s, 1.8 * s, 1.8 * s, id); F.ellipse(u + 1.5 * s, v + 1.5 * s, 1.8 * s, 1.8 * s, id);
  F.poly([u - 3.3 * s, u + 3.3 * s, u], [v + 1.2 * s, v + 1.2 * s, v - 3 * s], 3, id);
}
const RELIC = { chain: fl(0xc89a48), relic: { ramp: HEAVEN, base: 3 } };

// =========================================================== STOLAS: crowned owl prince of the stars
function stolas() {
  const scallop = (u, v) => { const a = (((u % 6) + 6) % 6) - 3, m = (((v % 5) + 5) % 5); return Math.abs(m - a * a * 0.35) < 0.5 && v > 8 ? -1 : 0; };
  const stars = (u, v) => (hash(Math.floor(u / 2), Math.floor(v / 2)) > 0.95 ? 2 : scallop(u, v));  // 2x2 star flecks, not lone px
  const F = mk({
    cape: { ramp: CRIM, base: 2, pattern: (u, v) => (v < 9 ? 2 : v < 11 ? -1 : 0) }, wingFar: { ramp: NIGHT, dim: 1, pattern: stars },
    feet: { ramp: GOLD, base: 2 }, body: { ramp: NIGHT, base: 2, pattern: scallop },
    belly: { ramp: CRIM, base: 2, pattern: (u, v) => { const m = (((v + Math.abs(u - 4) * 0.5) % 5) + 5) % 5; return m < 1 ? -1 : 0; } },
    tufts: { ramp: NIGHT, join: 'body' }, horn: { ramp: BONE, base: 2 },
    disc: { ramp: BONE, base: 3 }, iris: fl(0xf4c15a), iris2: fl(0xe8643c), pupil: fl(0x14090e), glint: fl(0xffffff), brow: fl(0x14090e), beak: { ramp: GOLD, base: 3 },
    crown: { ramp: GOLD, finish: 'metal', base: 3 }, gem: fl(0xc0303a), pearl: fl(0xffffff),
    wingNear: { ramp: NIGHT, base: 2, pattern: stars }, wingNear2: { ramp: NIGHT, base: 2, pattern: stars },
    ...RELIC, spark: fl(0xffe9a8), sparkC: fl(0x9be7ff),
  });
  const P = F.part;
  return { F, pose(f) {
    const b = f === 1 ? -1 : 0, wind = f === 2, hit = f === 3;
    F.begin({ turn: 0.9, sy: wind ? 0.96 : 1, shear: hit ? 0.12 : wind ? -0.06 : 0 });
    // the royal cape, behind everything
    F.poly([-12, 6, 10, -22, -24], [40 + b, 40 + b, 4, 3, 10], 5, P.cape);
    // far wing
    if (wind) wing(F, -6, 38 + b, -14, 52, 5, 12, 1.2, 2.2, 3, P.wingFar, P.wingFar);
    else if (hit) wing(F, -4, 34, 6, 42, 5, 12, -0.4, 0.6, 3, P.wingFar, P.wingFar);
    else F.ellipse(-14, 24 + b, 7, 13, P.wingFar, 0.25);
    F.capsule(-5, 5, -6, 2, 2.2, 2, P.feet); F.capsule(6, 5, 8, 2, 2.2, 2, P.feet);
    F.line(-8, 1, -3, 1, P.feet); F.line(5, 1, 11, 1, P.feet);
    F.ellipse(0, 22 + b, 18, 18, P.body);
    F.ellipse(4, 18 + b, 10.5, 12.5, P.belly);
    if (wind) wing(F, -3, 36 + b, -8, 54, 6, 13, 1.4, 2.4, 3.2, P.wingNear, P.wingNear2);
    F.ellipse(1, 42 + b, 17, 13, P.body);
    F.poly([-15, -8, -17], [46 + b, 50 + b, 58 + b], 3, P.tufts); F.poly([12, 18, 21], [50 + b, 46 + b, 57 + b], 3, P.tufts);
    F.capsule(-11, 50 + b, -15, 56 + b, 1.6, 0.8, P.horn); F.capsule(14, 51 + b, 18, 55 + b, 1.6, 0.8, P.horn);
    F.ellipse(-3, 42 + b, 7, 7.5, P.disc); F.ellipse(10, 42 + b, 7, 7.5, P.disc);
    const er = wind ? 4.5 : 4;
    F.ellipse(-3, 42 + b, er, er, P.iris2); F.ellipse(10, 42 + b, er, er, P.iris2);
    F.ellipse(-3, 42.5 + b, er - 1, er - 1, P.iris); F.ellipse(10, 42.5 + b, er - 1, er - 1, P.iris);
    if (f === 1) { F.line(-6, 42 + b, 0, 42 + b, P.pupil); F.line(7, 42 + b, 13, 42 + b, P.pupil); }   // a slow, smug blink
    else {
      F.line(-2, 40 + b, -2, 44 + b, P.pupil); F.line(11, 40 + b, 11, 44 + b, P.pupil);                  // slit pupils
      F.line(-4, 44 + b, -4, 44 + b, P.glint); F.line(9, 44 + b, 9, 44 + b, P.glint);
    }
    F.line(-7, 49 + b, -1, 47 + b, P.brow); F.line(6, 47 + b, 13, 49 + b, P.brow);
    if (hit) F.poly([2, 9, 3], [38, 34, 30], 3, P.beak); else F.poly([2, 8, 4], [38 + b, 36 + b, 32 + b], 3, P.beak);
    // crown with five points, a ruby and two pearls
    const cv = 52 + b;
    F.poly([-7, 10, 10, 8, 6, 4, 1, -1, -3, -5, -7], [cv, cv, cv + 6, cv + 3, cv + 7, cv + 3, cv + 8, cv + 3, cv + 7, cv + 3, cv + 6], 11, P.crown);
    F.ellipse(1.5, cv + 2, 1.2, 1.2, P.gem); F.line(-3, cv + 7, -3, cv + 7, P.pearl); F.line(6, cv + 7, 6, cv + 7, P.pearl);
    // near wing (rest, forward on the strike)
    if (hit) wing(F, -2, 32, 14, 36, 6, 13, -0.6, 0.25, 3.2, P.wingNear, P.wingNear2);
    else if (!wind) { F.ellipse(-8, 22 + b, 8, 13, P.wingNear, 0.2); F.ellipse(-9, 14 + b, 5, 6, P.wingNear2, 0.4); }
    // relic trinkets: from the crown, the wing and the belly
    trinket(F, -6, cv, 5, wind ? -1 : 0, 1, P.chain, P.relic); trinket(F, 9, cv, 4, wind ? -1 : 0, 0, P.chain, P.relic);
    trinket(F, 6, 11 + b, 3, 0, 2, P.chain, P.relic);
    if (wind) { // a star gathers above the crown
      F.line(1, 61, 1, 54, P.sparkC); F.line(-2, 58, 4, 58, P.sparkC); F.ellipse(1, 58, 1.4, 1.4, P.spark);
      F.line(-15, 56, -13, 56, P.spark); F.line(14, 59, 16, 59, P.spark);
    }
    if (hit) { trinket(F, 26, 30, 0, 0, 1, P.chain, P.spark); trinket(F, 24, 42, 0, 0, 1, P.chain, P.sparkC); trinket(F, 27, 18, 0, 0, 1, P.chain, P.spark); }
    else trinket(F, -15, 16 + b, 4, 1, 3, P.chain, P.relic);
    F.finish();
  } };
}

// =========================================================== BARBATOS: big-hood hunter with an antler hat and a bow
function barbatos() {
  const F = mk({
    quiver: { ramp: WOOD, base: 2, pattern: (u, v) => (Math.round(v) % 5 === 0 ? 1 : 0) }, fletch: { ramp: CRIM, base: 3 }, antler: { ramp: BONE, base: 2 },
    legs: { ramp: WOOD, base: 2 }, cuff: { ramp: TAN, base: 3 },
    cloak: { ramp: WINE, base: 3, pattern: (u, v) => (v < 8 + 2 * Math.abs(Math.sin(u * 0.9)) ? -1 : 0) },
    vest: { ramp: TAN, base: 2, pattern: (u, v) => (Math.round(v) === 19 ? -2 : (Math.round(u) + Math.round(v)) % 4 === 0 ? -1 : 0) }, buckle: { ramp: GOLD, finish: 'metal', base: 3 },
    hood: { ramp: WINE, base: 3 }, ear: { ramp: WINE, base: 3, join: 'hood' }, fur: { ramp: BONE, base: 2, pattern: (u, v) => (Math.round(u) % 3 === 0 ? -1 : 0) },
    face: { ramp: SKIN, base: 2 }, eye: fl(0x14090e), glint: fl(0xffffff), cheek: fl(0xc0303a), fang: fl(0xffffff), nose: fl(0xa0606a),
    arm: { ramp: WINE, base: 3 }, glove: { ramp: TAN, base: 2 }, bow: { ramp: GOLD, finish: 'gloss', base: 2 }, string: fl(0xffe9a8),
    arrow: fl(0x945430), tip: fl(0xffffff), tipC: fl(0x9be7ff), ...RELIC,
  });
  const P = F.part;
  return { F, pose(f) {
    const b = f === 1 ? -1 : 0, wind = f === 2, hit = f === 3;
    F.begin({ turn: 0.85, shear: wind ? -0.08 : hit ? 0.1 : 0 });
    F.capsule(-12, 22 + b, -7, 40 + b, 3, 3, P.quiver); F.capsule(-7, 40 + b, -5, 45 + b, 2, 2, P.fletch); F.capsule(-9, 40 + b, -10, 45 + b, 1.5, 1.5, P.fletch);
    // antlers: two branching racks above the hood
    for (const [s, du] of [[-1, -4], [1, 7]]) {
      const ru = du + s * 2;
      curve(F, [du, 49 + b, ru, 53 + b, ru + s * 5, 57 + b, ru + s * 8, 59 + b], 1.5, P.antler);
      F.capsule(ru + s * 1, 54 + b, ru - s * 1, 59 + b, 1.1, 0.8, P.antler);
      F.capsule(ru + s * 5, 57 + b, ru + s * 7, 54 + b, 1, 0.8, P.antler);
    }
    F.capsule(-5, 11, -6, 4, 3, 3, P.legs); F.capsule(5, 11, 6, 4, 3, 3, P.legs);
    F.capsule(-7, 3, -2, 3, 2.5, 2.5, P.legs); F.capsule(5, 3, 10, 3, 2.5, 2.5, P.legs);
    F.line(-9, 7, -3, 7, P.cuff); F.line(3, 7, 9, 7, P.cuff);
    F.poly([-16, 14, 8, -9], [7 + b, 7 + b, 30 + b, 30 + b], 4, P.cloak);
    F.poly([-4, 9, 7, -3], [10 + b, 10 + b, 28 + b, 28 + b], 4, P.vest);
    F.ellipse(3, 18 + b, 2, 1.8, P.buckle);
    F.ellipse(-1, 30 + b, 13, 4, P.fur);
    F.ellipse(1, 40 + b, 15, 12.5, P.hood);
    F.poly([-12, -17, -8], [46 + b, 52 + b, 49 + b], 3, P.ear); F.poly([12, 18, 9], [46 + b, 51 + b, 49 + b], 3, P.ear);
    F.ellipse(5, 38 + b, 10, 8.5, P.face);
    F.poly([-12, 15, 8, -6], [44 + b, 44 + b, 51 + b, 51 + b], 4, P.hood);   // the hood's brim over the brow
    if (f === 1) { F.line(3, 40 + b, 5, 40 + b, P.eye); F.line(10, 40 + b, 12, 40 + b, P.eye); }
    else {
      F.ellipse(4, 40 + b, 1.2, 1.8, P.eye); F.ellipse(11, 40 + b, 1.2, 1.8, P.eye);
      F.line(4, 41 + b, 4, 41 + b, P.glint); F.line(11, 41 + b, 11, 41 + b, P.glint);
    }
    F.line(13, 37 + b, 14, 37 + b, P.cheek); F.line(1, 37 + b, 2, 37 + b, P.cheek);
    F.line(7, 34 + b, 11, 34 + b, P.nose); F.line(10, 33 + b, 10, 33 + b, P.fang);
    trinket(F, -11, 57 + b, 5, 0, 0, P.chain, P.relic); trinket(F, 15, 56 + b, 6, 0, 3, P.chain, P.relic);
    // the bow: a tall arc in front; held low (idle), drawn (wind-up), loosed (strike)
    const bu = wind ? 18 : hit ? 22 : 17, bv = wind ? 30 : hit ? 30 : 21, tilt = wind || hit ? 0 : 1.1, R = 18, pts = [];
    for (let i = 0; i <= 8; i++) { const a = -1.15 + (2.3 * i) / 8, du = Math.cos(a) * 7 - 7, dv = Math.sin(a) * R;
      pts.push(bu + du * Math.cos(tilt) - dv * Math.sin(tilt) * 0.6, bv + dv * Math.cos(tilt) + du * Math.sin(tilt)); }
    const sx0 = pts[0], sy0 = pts[1], sx1 = pts[16], sy1 = pts[17];
    const pull = wind ? -14 : 0, mu = (sx0 + sx1) / 2 + pull, mv = (sy0 + sy1) / 2;
    F.line(sx0, sy0, mu, mv, P.string); F.line(mu, mv, sx1, sy1, P.string);
    curve(F, pts, 1.4, P.bow);
    if (wind) { F.line(mu, mv, bu + 8, mv, P.arrow); F.line(bu + 8, mv, bu + 10, mv, P.tip); F.line(bu + 9, mv + 1, bu + 9, mv - 1, P.tip); F.line(bu + 11, mv, bu + 11, mv, P.tipC); }
    if (hit) { F.line(bu + 4, mv, bu + 15, mv, P.tip); F.line(bu + 2, mv + 3, bu + 9, mv + 3, P.tipC); F.line(bu + 2, mv - 3, bu + 9, mv - 3, P.tipC); }
    // near arm to the bow grip, far hand on the string
    const gu = bu - 1, gv = bv;
    F.capsule(2, 27 + b, gu, gv, 2.6, 2.2, P.arm); F.ellipse(gu, gv, 2.4, 2.4, P.glove);
    if (wind) { F.capsule(-2, 26, mu, mv, 2.4, 2.2, P.arm); F.ellipse(mu, mv, 2.2, 2.2, P.glove); }
    trinket(F, sx0, sy0 - 1, 4, 0, 1, P.chain, P.relic);
    F.finish();
  } };
}

// =========================================================== GREMORY: duchess riding a camel, hearts
function gremory() {
  const F = mk({
    legFar: { ramp: TAN, dim: 1 }, tail: { ramp: TAN }, camel: { ramp: TAN, base: 2 }, hump: { ramp: TAN, join: 'camel' },
    blanket: { ramp: WINE, base: 3, pattern: (u, v) => (Math.round(v) % 4 === 0 ? 1 : 0) }, trim: { ramp: GOLD, base: 3 }, tassel: fl(0xf4c15a), emblem: { ramp: CRIM, base: 3 },
    neck: { ramp: TAN, join: 'camel' }, chead: { ramp: TAN, join: 'camel' }, ceye: fl(0x14090e), bridle: { ramp: GOLD, base: 3 }, hoof: { ramp: WOOD }, legNear: { ramp: TAN },
    hairBack: { ramp: NIGHT, base: 3 }, gown: { ramp: CRIM, base: 3, pattern: (u, v) => ((Math.round(u) + Math.round(v)) % 6 === 0 ? 1 : 0) },
    ruff: { ramp: BONE, base: 3, pattern: (u, v) => (Math.round(u) % 2 ? -1 : 0) }, horn: { ramp: BONE, base: 2 },
    face: { ramp: SKIN, base: 3 }, eye: fl(0x14090e), lip: fl(0xc0303a), blush: fl(0xd8a0a0), hair: { ramp: NIGHT, base: 3, pattern: (u, v) => (Math.round(u - v) % 4 === 0 ? 1 : 0) },
    tiara: { ramp: HEAVEN, base: 3 }, arm: { ramp: CRIM, base: 3 }, hand: { ramp: SKIN, base: 2 }, fan: { ramp: CRIM, base: 3 }, fanRib: fl(0xf4c15a), heart: { ramp: CRIM, base: 3 }, ...RELIC,
  });
  const P = F.part;
  return { F, pose(f) {
    const b = f === 1 ? -1 : 0, wind = f === 2, hit = f === 3;
    F.begin({ turn: 0.9, shear: wind ? -0.07 : hit ? 0.08 : 0 });
    const kn = hit ? 2 : 0;
    // camel: far legs, tail, body + hump, neck and head, near legs
    F.limb(-11, 14, -12 - kn, 2, 7, 7, 1, 2.5, 2.1, 1.9, P.legFar); F.limb(11, 14, 13 + kn, 2, 7, 7, 1, 2.5, 2.1, 1.9, P.legFar);
    curve(F, [-19, 19 + b, -22, 14 + b, -21, 9 + b], 1.3, P.tail);
    F.ellipse(-1, 19 + b, 19, 7.5, P.camel);
    F.ellipse(-3, 25 + b, 9, 6, P.hump);
    F.poly([-12, 8, 10, -14], [21 + b, 21 + b, 30 + b, 30 + b], 4, P.blanket);
    F.line(-14, 21 + b, 10, 21 + b, P.trim);
    heart(F, -2, 25 + b, 0.8, P.emblem);
    F.line(-13, 20 + b, -13, 18 + b, P.tassel); F.line(-6, 20 + b, -6, 18 + b, P.tassel); F.line(1, 20 + b, 1, 18 + b, P.tassel); F.line(8, 20 + b, 8, 18 + b, P.tassel);
    const hu = wind ? 19 : hit ? 25 : 21, hv = wind ? 36 : hit ? 29 : 33;
    F.capsule(14, 21 + b, hu, hv + b, 4, 3.2, P.neck);
    F.capsule(hu - 1, hv + 1 + b, hu + 6, hv - 1 + b, 3.6, 2.8, P.chead);
    F.capsule(hu - 2, hv + 4 + b, hu - 1, hv + 3 + b, 1.3, 1.1, P.chead);
    F.line(hu + 1, hv + 2 + b, hu + 1, hv + 1 + b, P.ceye); F.line(hu, hv + 3 + b, hu + 2, hv + 3 + b, P.ceye);
    F.line(hu - 1, hv - 2 + b, hu + 6, hv + b, P.bridle); F.line(hu - 1, hv - 2 + b, 9, 27 + b, P.bridle);
    F.limb(-7, 14, -5 + kn, 2, 7, 7, 1, 2.7, 2.3, 2.1, P.legNear); F.limb(15, 14, 18 + kn, 2, 7, 7, 1, 2.7, 2.3, 2.1, P.legNear);
    for (const u of [-12 - kn, 13 + kn, -5 + kn, 18 + kn]) F.capsule(u - 1, 2, u + 1, 2, 1.6, 1.6, P.hoof);
    // the duchess on the hump
    const dv = 29 + b;
    F.ellipse(-8, dv + 15, 6.5, 8, P.hairBack);
    F.poly([-11, 7, 2, -5], [dv, dv, dv + 11, dv + 11], 4, P.gown);
    F.ellipse(-1, dv + 11, 5, 1.8, P.ruff);
    F.ellipse(-1, dv + 16, 6.5, 6, P.face);
    F.capsule(-5, dv + 21, -8, dv + 25, 1.3, 0.7, P.horn); F.capsule(3, dv + 21, 5, dv + 25, 1.3, 0.7, P.horn);
    F.capsule(-7, dv + 19, -9, dv + 9, 2, 1.5, P.hair); F.ellipse(-5, dv + 21, 6, 3.5, P.hair); F.ellipse(-7, dv + 25, 3.5, 3.2, P.hair); F.ellipse(-2, dv + 25, 3.5, 3.2, P.hair); F.ellipse(-4.5, dv + 28.5, 3, 2.6, P.hair);
    F.line(-2, dv + 16, -2, dv + 18, P.eye); F.line(2, dv + 16, 2, dv + 18, P.eye); F.line(-3, dv + 18, -3, dv + 18, P.eye); F.line(3, dv + 18, 3, dv + 18, P.eye); F.line(0, dv + 13, 1, dv + 13, P.lip); F.line(3, dv + 15, 3, dv + 15, P.blush); F.line(-3, dv + 15, -3, dv + 15, P.blush);
    F.poly([-6, 3, 2, 0, -2, -4], [dv + 21, dv + 21, dv + 23, dv + 22, dv + 25, dv + 22], 6, P.tiara);
    // the heart fan: rests (idle), raised high (wind-up), swung forward (strike)
    const fu = wind ? 0 : hit ? 14 : 9, fv = wind ? dv + 26 : hit ? dv + 11 : dv + 7;
    F.capsule(1, dv + 8, fu, fv - 1, 1.8, 1.5, P.arm); F.ellipse(fu, fv - 1, 1.5, 1.5, P.hand);
    const hs = wind ? 1.3 : 1.05;
    heart(F, fu, fv + 1, hs, P.fan); F.line(fu, fv - 2, fu, fv + 3, P.fanRib);
    if (hit) { heart(F, 25, 46, 1.3, P.heart); heart(F, 29, 39, 0.9, P.heart); heart(F, 22, 53, 0.8, P.heart); }
    if (wind) { heart(F, fu - 6, fv + 5, 0.6, P.heart); heart(F, fu + 6, fv + 3, 0.6, P.heart); }
    trinket(F, -13, 30 + b, 5, 0, 0, P.chain, P.relic); trinket(F, 8, 30 + b, 4, 0, 2, P.chain, P.relic);
    trinket(F, hu + 2, hv - 2 + b, 4, 0, 3, P.chain, P.relic); trinket(F, -2, dv + 25, 0, 0, 1, P.chain, P.relic);
    F.finish();
  } };
}

// =========================================================== BELIAL: the showy fake king on a fire chariot
function belial() {
  const F = mk({
    flame: { ramp: EMBER, base: 2, pattern: (u, v) => (u < -27 ? -1 : u > -20 ? 1 : 0) }, flameCore: fl(0xffe9a8),
    wingDark: { ramp: NIGHT, base: 3 }, wingDark2: { ramp: NIGHT, base: 3 }, wingWhite: { ramp: PALE, base: 2 }, wingWhite2: { ramp: PALE, base: 2 },
    cape: { ramp: CRIM, base: 3 }, body: { ramp: WINE, base: 3 }, fur: { ramp: BONE, base: 3, pattern: (u, v) => (Math.round(u) % 3 === 0 ? -1 : 0) },
    hairBack: { ramp: NIGHT, base: 3 }, face: { ramp: SKIN, base: 3 }, eye: fl(0x14090e), lash: fl(0x14090e), grin: fl(0x7a1830), tooth: fl(0xffffff),
    hair: { ramp: NIGHT, base: 3, pattern: (u, v) => (Math.round(u + v) % 3 === 0 ? 1 : 0) }, horn: { ramp: BONE, base: 2 },
    crown: { ramp: GOLD, finish: 'metal', base: 3 }, gem: fl(0xc0303a), gemG: fl(0xffe9a8),
    car: { ramp: CRIM, finish: 'gloss', base: 3, pattern: (u, v) => ((Math.round(u * 0.7) + Math.round(v)) % 5 === 0 && v > 9 && v < 21 ? -1 : 0) },
    trim: { ramp: GOLD, finish: 'metal', base: 3 }, wheel: { ramp: WOOD, base: 2, pattern: (u, v) => (Math.abs(u + 2) < 0.7 || Math.abs(v - 9) < 0.7 || Math.abs((u + 2) - (v - 9)) < 0.7 ? 1 : 0) },
    rim: { ramp: GOLD, base: 2 }, hub: { ramp: GOLD, finish: 'metal', base: 3 }, arm: { ramp: WINE, base: 3 }, hand: { ramp: SKIN, base: 2 },
    sceptre: { ramp: GOLD, finish: 'metal', base: 3 }, ...RELIC,
  });
  const P = F.part;
  return { F, pose(f) {
    const b = f === 1 ? -1 : 0, wind = f === 2, hit = f === 3;
    F.begin({ turn: 0.9, shear: wind ? -0.06 : hit ? 0.1 : 0 });
    // flames trailing back and under the car: tongues, longer when he lunges
    const L = hit ? 6 : wind ? 5 : 2;
    for (const [v, r, k] of [[6, 3.5, 1], [13, 5, 1.25], [20, 4, 0.9]]) {
      const tl = -21 - L * k - (f === 1 ? (v === 13 ? 2 : -1) : 0);
      F.poly([-15, -15, tl - 3, tl + 2], [v - r, v + r, v + r * 0.6 + 2, v - r * 0.5], 4, P.flame);
      F.poly([-15, -15, tl + 6], [v - r * 0.4, v + r * 0.4, v + 1], 3, P.flameCore);
    }
    // wings: one dark bat wing, one white feathered, behind the king
    const wv = wind ? 3 : 0;
    { const t = 24 + 2 * (wv > 0 ? 1 : 0); // a bat wing: a scalloped membrane on three bone fingers
      F.poly([-5, -t + 2, -t, -t + 3, -19, -16, -13, -10, -6], [42 + b, 54 + wv + b, 50 + wv + b, 44 + wv + b, 46 + b, 40 + b, 42 + b, 36 + b, 36 + b], 9, P.wingDark);
      F.line(-5, 42 + b, -t + 2, 54 + wv + b, P.wingDark2); F.line(-6, 41 + b, -19, 46 + b, P.wingDark2); F.line(-6, 40 + b, -13, 42 + b, P.wingDark2); }
    wing(F, -2, 43 + b, -12, 54 + wv + b, 6, 12, 1.5, 2.7, 2, P.wingWhite, P.wingWhite2);
    // cape, flowing hair and body in the car
    F.poly([-11, 6, 4, -13], [20 + b, 20 + b, 38 + b, 38 + b], 4, P.cape);
    F.capsule(-4, 44 + b, -11, 28 + b, 4.5, 2.6, P.hairBack);
    F.poly([-4, 8, 6, -4], [22 + b, 22 + b, 36 + b, 36 + b], 4, P.body);
    F.ellipse(0, 36 + b, 9, 3.2, P.fur);
    F.ellipse(-2, 43 + b, 7.5, 8, P.hair);
    F.ellipse(3, 42 + b, 6.5, 6.5, P.face);
    F.poly([-4, 6, 7, 1, -4], [48 + b, 48 + b, 45 + b, 46 + b, 43 + b], 5, P.hair);  // swept bangs
    F.capsule(-4, 48 + b, -8, 53 + b, 1.4, 0.8, P.horn); F.capsule(5, 48 + b, 8, 53 + b, 1.4, 0.8, P.horn);
    if (f === 1) { F.line(1, 43 + b, 2, 43 + b, P.eye); F.line(5, 43 + b, 6, 43 + b, P.eye); }
    else { F.line(2, 42 + b, 2, 44 + b, P.eye); F.line(6, 42 + b, 6, 44 + b, P.eye); F.line(1, 44 + b, 1, 44 + b, P.lash); F.line(7, 44 + b, 7, 44 + b, P.lash); }
    if (wind) { F.ellipse(4, 39, 1.6, 1.2, P.grin); F.line(4, 40, 5, 40, P.tooth); } else { F.line(3, 39 + b, 6, 40 + b, P.grin); F.line(5, 40 + b, 5, 40 + b, P.tooth); }
    // the oversized crown, tipped back
    const cv = 49 + b;
    F.poly([-7, 10, 11, 8, 6, 3, 1, -2, -4, -7], [cv, cv, cv + 8, cv + 4, cv + 9, cv + 4, cv + 10, cv + 4, cv + 9, cv + 6], 10, P.crown);
    F.ellipse(1.5, cv + 2, 1.3, 1.3, P.gem); F.line(-4, cv + 2, -4, cv + 2, P.gemG); F.line(7, cv + 2, 7, cv + 2, P.gemG);
    // the car: a gaudy tub, gold trim, big wheel
    F.poly([-15, 14, 18, 17, -15], [5, 5, 14, 22, 22], 5, P.car);
    F.line(-15, 22, 17, 22, P.trim); F.line(-15, 21, 17, 21, P.trim); F.line(18, 14, 14, 5, P.trim); F.line(-15, 5, 14, 5, P.trim);
    F.capsule(15, 22, 19, 25, 1.4, 1, P.trim);
    F.ellipse(-2, 9, 8.5, 8.5, P.wheel); F.ellipse(-2, 9, 2.4, 2.4, P.hub);
    // sceptre arm: resting on the rim (idle), raised high (wind-up), pointed (strike)
    const su = wind ? 5 : hit ? 16 : 11, sv = wind ? 56 : hit ? 34 : 26;
    F.capsule(2, 32 + b, su, sv, 2.2, 1.8, P.arm); F.ellipse(su, sv, 2, 2, P.hand);
    const tu = wind ? su - 2 : hit ? su + 8 : su + 2, tv = wind ? sv + 3 : hit ? sv + 3 : sv + 12, bu2 = wind ? su + 2 : hit ? su - 4 : su - 1, bv2 = wind ? sv - 13 : hit ? sv - 1 : sv - 6;
    F.capsule(bu2, bv2, tu, tv, 1, 1, P.sceptre); F.ellipse(tu, tv, 2.6, 2.6, P.sceptre); F.ellipse(tu, tv, 1.1, 1.1, P.gem);
    trinket(F, -14, 21, 5, 0, 0, P.chain, P.relic); trinket(F, 8, 21, 4, 0, 1, P.chain, P.relic);
    trinket(F, -6, cv + 1, 5, 0, 3, P.chain, P.relic); trinket(F, 10, cv + 2, 4, 0, 2, P.chain, P.relic);
    F.finish();
  } };
}

// =========================================================== ANGEL: the broker, hood down, fallen
function angel() {
  const F = mk({
    wingFarA: { ramp: NIGHT, dim: 1 }, wingFarB: { ramp: NIGHT, dim: 1 }, hairBack: { ramp: PALE, base: 2, pattern: (u, v) => (Math.round(u * 2) % 3 === 0 ? -1 : 0) },
    robe: { ramp: NIGHT, base: 2, pattern: (u, v) => ((Math.abs(u + 9 + v * 0.12) < 0.7 || Math.abs(u + 2 - v * 0.05) < 0.6 || Math.abs(u - 11 + v * 0.1) < 0.6) && v < 42 ? -1 : 0) }, hem: { ramp: HEAVEN, base: 2 },
    stole: { ramp: WINE, base: 4, pattern: (u, v) => (Math.round(v) % 7 === 0 ? -2 : 0) }, stoleTrim: fl(0xc89a48), cross: fl(0xffe9a8),
    mantle: { ramp: WINE, base: 3 }, hood: { ramp: WINE, base: 3 }, sash: { ramp: CYAN, base: 1 }, rift: fl(0x9be7ff),
    face: { ramp: BONE, base: 2 }, eye: fl(0x9be7ff), eyeHot: fl(0xffffff), brow: fl(0x14090e), mouth: fl(0x3a3a58), horn: { ramp: NIGHT, base: 3 },
    hair: { ramp: PALE, base: 2, pattern: (u, v) => (Math.round(u - v * 0.5) % 3 === 0 ? -1 : 0) },
    wingA: { ramp: NIGHT, base: 2 }, wingB: { ramp: NIGHT, base: 2 }, arm: { ramp: NIGHT, base: 3 }, cuff: { ramp: HEAVEN, base: 2 }, hand: { ramp: PALE, base: 2 },
    orbRim: fl(0x9be7ff), orb: fl(0xffffff), halo: { ramp: HEAVEN, base: 3 }, haloHot: fl(0xffffff), ...RELIC,
  });
  const P = F.part;
  return { F, pose(f) {
    const b = f === 1 ? -1 : 0, wind = f === 2, hit = f === 3;
    F.begin({ turn: 0.85, shear: wind ? -0.04 : hit ? 0.07 : 0 });
    // far wing: spread up and back to the right, behind everything
    if (wind) wing(F, 3, 56 + b, 16, 69, 7, 15, -0.6, 0.8, 2.8, P.wingFarA, P.wingFarB);
    else if (hit) wing(F, 3, 54, 22, 64, 7, 16, -1.2, 0.1, 2.8, P.wingFarA, P.wingFarB);
    else wing(F, 3, 54 + b, 18, 66 + b, 7, 16, -1.1, 0.3, 2.8, P.wingFarA, P.wingFarB);
    F.capsule(-4, 63 + b, -10, 32 + b, 6, 3, P.hairBack);
    // robe: long and plain (the broker's), a gold hem, a cathedral stole with gold crosses, cyan light in the cracks
    F.poly([-18, -14, -11, -7, -3, 1, 5, 9, 13, 17, 9, -9], [1, 5, 1, 4, 1, 5, 1, 4, 1, 1, 50 + b, 50 + b], 12, P.robe);
    F.line(-16, 6, 15, 6, P.hem); F.line(-16, 7, 15, 7, P.hem);
    F.poly([3, 8, 7, 3], [2, 2, 48 + b, 48 + b], 4, P.stole); F.line(3, 2, 3, 47 + b, P.stoleTrim); F.line(8, 2, 7, 47 + b, P.stoleTrim);
    for (const v of [12, 26]) { F.line(5, v + 2, 5, v - 2, P.cross); F.line(4, v + 1, 6, v + 1, P.cross); }
    F.line(-6, 3, -4, 14, P.rift); F.line(-4, 14, -5, 20, P.rift);                // a crack of heaven light in the robe
    F.poly([-7, 8, 8, -7], [31 + b, 31 + b, 33 + b, 33 + b], 4, P.sash);
    // near wing: spread up and back to the left, raised for the wind-up, swept forward on the strike
    if (wind) wing(F, -3, 54 + b, -16, 70, 8, 18, 2.1, 3.3, 3, P.wingA, P.wingB);
    else if (hit) wing(F, -3, 50, 10, 60, 8, 19, -2.0, -0.4, 3, P.wingA, P.wingB);
    else wing(F, -3, 52 + b, -20, 64 + b, 8, 19, -1.7, -3.1, 3, P.wingA, P.wingB);
    F.ellipse(0, 50 + b, 14, 5.5, P.mantle); F.line(-12, 47 + b, 13, 47 + b, P.stoleTrim);
    F.poly([-10, 3, 1, -9], [49 + b, 49 + b, 56 + b, 56 + b], 4, P.hood);       // the hood, down, bunched at the neck
    F.ellipse(3, 62 + b, 7.5, 8, P.face);
    F.capsule(-3, 69 + b, -7, 74 + b, 1.5, 0.8, P.horn); F.capsule(5, 69 + b, 8, 73 + b, 1.4, 0.8, P.horn);
    F.ellipse(0, 67 + b, 8, 4.5, P.hair); F.poly([-9, 4, -1, -4, -10], [68 + b, 69 + b, 66 + b, 58 + b, 52 + b], 5, P.hair);
    F.line(1, 64 + b, 3, 64 + b, P.brow); F.line(6, 64 + b, 8, 64 + b, P.brow);
    { const e = wind ? P.eyeHot : P.eye; F.line(1, 62 + b, 3, 62 + b, e); F.line(6, 62 + b, 8, 62 + b, e); F.line(2, 61 + b, 2, 61 + b, P.eye); F.line(7, 61 + b, 7, 61 + b, P.eye); }
    F.line(5, 57 + b, 6, 57 + b, P.mouth);

    // arm: low with the broker's small light (idle), raised gathering light (wind-up), thrust forward (strike)
    const hu = wind ? 15 : hit ? 20 : 11, hv = wind ? 68 : hit ? 50 : 34 + b;
    F.capsule(3, 47 + b, hu, hv, 2.8, 2.2, P.arm); F.capsule(lerp(3, hu, 0.8), lerp(47 + b, hv, 0.8), lerp(3, hu, 0.9), lerp(47 + b, hv, 0.9), 2.6, 2.6, P.cuff);
    F.ellipse(hu, hv, 2.2, 2.2, P.hand);
    const ou = hu + (hit ? 5 : 1), ov = hv + (wind ? 3 : hit ? 0 : -2), orr = wind ? 3.5 : hit ? 3 : 1.8;
    F.ellipse(ou, ov, orr + 1, orr + 1, P.orbRim); F.ellipse(ou, ov, orr, orr, P.orb);
    if (hit) { F.line(ou + 3, ov, ou + 11, ov, P.orb); F.line(ou + 3, ov + 1, ou + 9, ov + 1, P.orbRim); F.line(ou + 3, ov - 1, ou + 9, ov - 1, P.orbRim); }
    if (wind) for (const [du, dv] of [[-6, 4], [6, 2], [-3, -5], [5, -4]]) F.line(ou + du, ov + dv, ou + du * 0.6, ov + dv * 0.6, P.orbRim);
    // the cracked halo: a tilted ring, 2 px thick, with a gap and a shard knocked out of line
    const hcx = 1, hcy = 75 + b + (wind ? 1 : 0), K = 20;
    for (let i = 0; i < K; i++) {
      if (i === 3 || i === 14) continue;                                       // the cracks
      const a0 = (i / K) * 6.283, a1 = ((i + 1) / K) * 6.283, off = i > 3 && i < 7 ? 1.4 : 0;
      F.capsule(hcx + Math.cos(a0) * 9, hcy + Math.sin(a0) * 2.6 + off, hcx + Math.cos(a1) * 9, hcy + Math.sin(a1) * 2.6 + off, 0.75, 0.75, wind ? P.haloHot : P.halo);
    }
    trinket(F, -10, 31 + b, 5, 0, 1, P.chain, P.relic); trinket(F, 10, 31 + b, 7, 0, 0, P.chain, P.relic); trinket(F, -2, 31 + b, 3, 0, 2, P.chain, P.relic);
    F.finish();
  } };
}

const BOSSES = [['stolas', stolas()], ['barbatos', barbatos()], ['gremory', gremory()], ['belial', belial()], ['angel', angel()]];
const FRAMES = ['idle0', 'idle1', 'atk0', 'atk1'];

const scene = () => ({
  camera: { x: 0, y: 0 },
  /** @param {any} r */
  render(r) {
    r.batch.style({ z: Z.ACTOR, occ: 0, emis: 0, outline: null, shade: 'flat' });
    for (let row = 0; row < BOSSES.length; row++) for (let col = 0; col < 4; col++) {
      const [name, B] = /** @type {[string, any]} */ (BOSSES[row]);
      B.pose(col);
      const x = col * CELL + CELL / 2, y = row * CELL + FOOT;
      B.F.draw(r.batch, x, y);
      actorBoxFrom(`${name}:${FRAMES[col]}`, B.F, x, y, r.time);
    }
  },
  time() {},
  inspect: () => ({ warnings: [], cells: 20 }),
  boxes: () => actorBoxes(),
});

const app = await createApp({ canvas: /** @type {HTMLCanvasElement} */ (document.getElementById('view')), ...FRAME, seed: 1,
  scenes: { main: (a) => { const s = scene(); return { ...s, enter() { a.renderer.setEnvironment(ENV); a.renderer.preloadPalette('boss'); } }; } }, initial: 'main' });
app.start();
