// @ts-check
// Hell Coup bosses (bossa): bael, paimon, asmodeus, astaroth, amon. 4 cols (idle0, idle1, wind-up, strike) x 5 rows,
// 64x64 cells, facing right, feet on the cell's bottom row. Each figure is hand-built with createFigure; relic trinkets
// (white-gold-cyan) dangle on top in the same root. Sky behind = transparent after the depth key (export.mjs).
import { createApp, setFrame, withUrlEnv, Z, rampFrom, buildPalette, registerPalette, createFigure, makeStyle,
  sheetEnv, actorBoxFrom, actorBoxes } from './engine/pixelcore.js';

const CELL = 64, COLS = 4, ROWS = 5;
const PX = 96, PY = 88;   // capture pitch: 64x64 cells sit bottom-centred in a larger slot so nothing bleeds; export crops and checks the margin
const FRAME = { width: PX * COLS, height: PY * ROWS };
setFrame(FRAME.width, FRAME.height);
const KEY = /** @type {[number, number]} */ ([-0.6, -0.8]);
const INK = 0x14090e;

// ---- ramps, dark -> light (bible colours + derived materials) ----
const WINE = rampFrom([0x14090e, 0x2a0f1c, 0x3b1220, 0x5a1a2c, 0x7a1830], 5);
const CRIM = rampFrom([0x2a0f1c, 0x5a1424, 0x7a1830, 0xc0303a, 0xe8643c], 5);
const EMBER = rampFrom([0x5a1424, 0xa8382c, 0xe8643c, 0xf4a050, 0xf4c15a], 5);
const GOLD = rampFrom([0x7a4a18, 0xc0882a, 0xf4c15a, 0xffe9a8, 0xffffff], 5);
const PLUM = rampFrom([0x14090e, 0x2a0f1c, 0x4a1a3a, 0x6e2a50, 0x9a4a6a], 5);
const ASH = rampFrom([0x14090e, 0x2a2028, 0x4a3a44, 0x6e5a62, 0x9a8488], 5);
const SKIN = rampFrom([0x5a2a24, 0x9a5040, 0xd08a64, 0xf0b890, 0xffe0c0], 5);
const SAND = rampFrom([0x3b1220, 0x7a3a24, 0xb8683a, 0xe09a50, 0xf4c15a], 5);
const BONE = rampFrom([0x5a4a40, 0x9a8a74, 0xd8c8a8, 0xffe9a8], 4);
const CYAN = rampFrom([0x2a5a78, 0x9be7ff, 0xffffff], 3);
registerPalette('p', buildPalette({ ramps: [WINE, CRIM, EMBER, GOLD, PLUM, ASH, SKIN, SAND, BONE, CYAN] }));
const ENV = withUrlEnv({ palette: 'p', ...sheetEnv({ key: KEY, ambient: 0.5, intensity: 1.15 }), litClamp: 1.1,
  bloom: { threshold: 0.95, intensity: 0, radius: 1 } });   // no bloom: hard alpha, no halo

const S_FIG = makeStyle({ z: Z.ACTOR, occ: 0, emis: 0, emisGI: null, outline: null, shade: 'flat' });
const S_TOP = makeStyle({ z: Z.ACTOR - 0.004, occ: 0, emis: 0, emisGI: null, outline: null, shade: 'flat' });
const S_RELIC = makeStyle({ z: Z.ACTOR - 0.006, occ: 0, emis: 40, emisGI: null, outline: null, shade: 'flat' });

// frame index f: 0 idle, 1 idle breath, 2 wind-up, 3 strike
const BR = (f) => (f === 1 ? 1 : 0);               // breath lift, whole px
const SW = [0, 1, -1, 2];                           // trinket swing per frame (px, + = forward)

/** a boss = parts + build(fig, f) + extras(b, fig, x, y, f) */
/** @typedef {{ name: string, shift?: number[], sy?: number, parts: any, build: (fig: any, f: number) => void, marks?: (m: any, f: number) => void, relics: Array<[number, number, number, string]> }} Boss */

/** small rest-space helpers bound to a figure */
const kit = (fig) => ({
  E: (u, v, ru, rv, p, t) => fig.ellipse(u, v, ru, rv, p, t),
  C: (u0, v0, u1, v1, r0, r1, p) => fig.capsule(u0, v0, u1, v1, r0, r1, p),
  P: (us, vs, p) => fig.poly(us, vs, us.length, p),
});

// ---- material patterns in rest space (steps added to the form tone) ----
const hsh = (a, b) => { let h = (a * 374761393 + b * 668265263) | 0; h = Math.imul(h ^ (h >>> 13), 1274126177); return (h ^ (h >>> 16)) >>> 0; };
const scales = (u, v) => { const su = Math.floor(u / 4), sv = (v + (su & 1) * 2 + Math.abs((u % 4 + 4) % 4 - 1.5) * 0.6) / 4; return sv - Math.floor(sv) < 0.25 ? -1 : 0; };
const fur = (u, v) => { const c = Math.floor(u / 3), r = hsh(c, Math.floor((v + (hsh(c, 7) % 6)) / 6)) % 6; return r === 0 ? -1 : r === 1 ? 1 : 0; };
const warts = (u, v) => (hsh(Math.floor(u / 3), Math.floor(v / 3)) % 9 === 0 ? 1 : 0);
const bands = (step) => (u, v) => (Math.floor(v / step) & 1 ? -1 : 0);
const diamonds = (u, v) => ((Math.floor((u + v) / 3) + Math.floor((u - v) / 3)) & 1 ? 0 : 1);
/** a curved horn: root, sideways sweep dir (+ forward), length, from 2 tapering capsules */
const horn = (C, u, v, dir, len, p, r = 2.8) => {
  C(u, v, u + dir * len * 0.35, v + len * 0.55, r, r * 0.75, p);
  C(u + dir * len * 0.35, v + len * 0.55, u + dir * len * 0.55, v + len, r * 0.75, 0.6, p);
};

// ---------------------------------------------------------------- BAEL: warty toad king with a cat head and a crowned demon head
/** @type {Boss} */
const BAEL = {
  name: 'bael', shift: [0, 0, 0, -1],
  parts: {
    legFar: { ramp: PLUM, dim: 1, pattern: warts }, mantle: { ramp: CRIM }, mantleTrim: { ramp: GOLD, finish: 'metal' },
    catEar: { ramp: ASH }, cat: { ramp: ASH, pattern: fur }, catHorn: { ramp: BONE, base: 2 },
    manHorn: { ramp: BONE, base: 2 }, man: { ramp: SKIN }, crown: { ramp: GOLD, finish: 'metal' }, gem: { ramp: CRIM, flat: true, base: 3 },
    body: { ramp: PLUM, pattern: warts }, belly: { ramp: EMBER, join: 'body' }, collar: { ramp: GOLD, base: 1 },
    toad: { ramp: PLUM, base: 3, pattern: warts }, jaw: { ramp: EMBER, base: 3, join: 'toad' }, eyeBall: { ramp: PLUM, base: 3 }, mouth: { ramp: WINE, flat: true, base: 1 },
    tongue: { ramp: CRIM }, legNear: { ramp: PLUM, pattern: warts }, claw: { ramp: BONE }, arm: { ramp: PLUM }, armClaw: { ramp: BONE },
  },
  build(fig, f) {
    const { E, C, P } = kit(fig), p = fig.part, b = BR(f);
    const lean = f === 2 ? -3 : f === 3 ? 3 : 0, sq = f === 2 ? -2 : 0, hv = b + sq;
    C(-14, 8, -20, 3, 6, 4, p.legFar); E(-18 + lean * 0.3, 2, 6, 2.5, p.legFar);
    // royal mantle down the back, gold hem
    P([-26, -8, 2, -10, -27], [30 + hv, 38 + hv, 26, 9, 12], p.mantle);
    C(-27, 12, -10, 9, 1.4, 1.4, p.mantleTrim);
    // cat head, back left: ears, two little horns
    horn(C, -19 + lean, 41 + hv, -1, 7, p.catHorn, 1.4);
    P([-24 + lean, -21 + lean, -17 + lean], [37 + hv, 46 + hv, 39 + hv], p.catEar);
    P([-14 + lean, -10 + lean, -9 + lean], [39 + hv, 46 + hv, 37 + hv], p.catEar);
    E(-17 + lean, 34 + hv, 9, 7.5, p.cat);
    // crowned demon head, top middle
    horn(C, -7 + lean, 48 + hv, -1, 10, p.manHorn); horn(C, 5 + lean, 48 + hv, 1, 10, p.manHorn);
    E(-1 + lean, 44 + hv, 9, 8.5, p.man);
    P([-8 + lean, -8 + lean, -5 + lean, -2 + lean, 1 + lean, 4 + lean, 6 + lean, 6 + lean],
      [50 + hv, 57 + hv, 54 + hv, 60 + hv, 54 + hv, 57 + hv, 54 + hv, 50 + hv], p.crown);
    E(-1 + lean, 52 + hv, 1.5, 1.5, p.gem);
    E(0, 17 + sq * 0.5, 22, 15 + sq * 0.5, p.body);
    E(9, 8 + sq * 0.5, 10, 5, p.belly);
    E(-1 + lean * 0.7, 35 + hv, 8, 2, p.collar);
    // toad head, front right, wide jaw
    const tu = 13 + lean * 1.3, tv = 27 + hv;
    E(tu, tv, 13 + (f === 2 ? 2 : 0), 9.5, p.toad);
    E(tu + 2, tv - 5, 11, 4, p.jaw);
    E(tu - 5, tv + 8, 4.2, 4.2, p.eyeBall); E(tu + 4, tv + 8, 4.2, 4.2, p.eyeBall);
    if (f === 3) {
      P([tu - 2, tu + 13, tu + 12], [tv - 1, tv + 1, tv - 7], p.mouth);
      C(tu + 6, tv - 3, 24, tv - 2, 2.5, 2, p.tongue);
      E(24, tv - 2, 3.2, 3.2, p.tongue);
    }
    C(14, 14, 20, 4, 6, 4, p.legNear); E(21 + lean * 0.3, 2, 7, 2.5, p.legNear);
    for (const k of [0, 3, 6]) C(23 + k * 0.6 + lean * 0.3, 2, 26 + k * 0.6 + lean * 0.3, 1, 1.1, 0.6, p.claw);
    C(8, 18, 16 + lean, 10, 3, 3, p.arm);
    C(17 + lean, 10, 20 + lean, 9, 1, 0.5, p.armClaw);
  },
  marks(m, f) {
    const b = BR(f), sq = f === 2 ? -2 : 0, hv = b + sq, lean = f === 2 ? -3 : f === 3 ? 3 : 0, tu = 13 + lean * 1.3, tv = 27 + hv;
    m.eye(tu - 5, tv + 9, f === 2 ? 'glow' : 'beast'); m.eye(tu + 4, tv + 9, f === 2 ? 'glow' : 'beast');
    m.eye(-14 + lean, 35 + hv, 'slit'); m.eye(-19 + lean, 35 + hv, 'slit');
    m.eye(2 + lean, 45 + hv, f === 2 ? 'squint' : 'big'); m.eye(-3 + lean, 45 + hv, f === 2 ? 'squint' : 'big');
    m.cheek(3 + lean, 42 + hv); m.mouth(0 + lean, 41 + hv, f >= 2);
    if (f !== 3) m.line(tu - 4, tv - 2, tu + 11, tv - 1);
  },
  relics: [[6, 55, 3, 'halo'], [-24, 28, 3, 'bell'], [-6, 36, 4, 'feather'], [-10, 9, 3, 'star'], [20, 21, 3, 'drop']],
};

// ---------------------------------------------------------------- PAIMON: little horned king on a camel, relic trumpet
/** @type {Boss} */
const PAIMON = {
  name: 'paimon', sy: 0.93, shift: [0, 0, 0, -4],
  parts: {
    legFarB: { ramp: SAND, dim: 1 }, legFarF: { ramp: SAND, dim: 1 }, hoofFar: { ramp: WINE, base: 3 }, cape: { ramp: CRIM, pattern: bands(5) }, tail: { ramp: SAND },
    camel: { ramp: SAND, pattern: fur }, hump: { ramp: SAND, join: 'camel', pattern: fur }, neck: { ramp: SAND, join: 'camel', pattern: fur }, chead: { ramp: SAND },
    blanket: { ramp: CRIM, pattern: diamonds }, fringe: { ramp: GOLD, finish: 'metal' },
    robe: { ramp: WINE, base: 3, pattern: bands(3) }, ermine: { ramp: BONE, pattern: (u, v) => (hsh(Math.floor(u / 2), Math.floor(v / 2)) % 5 === 0 ? -2 : 0) },
    horn: { ramp: BONE, base: 2 }, head: { ramp: SKIN }, crown: { ramp: GOLD, finish: 'metal' }, gem: { ramp: CRIM, flat: true, base: 3 },
    legNearB: { ramp: SAND }, legNearF: { ramp: SAND }, hoof: { ramp: WINE, base: 3 }, arm: { ramp: WINE, base: 3 }, trumpet: { ramp: GOLD, finish: 'metal' },
  },
  build(fig, f) {
    const { E, C, P } = kit(fig), p = fig.part, b = BR(f);
    const rear = f === 2 ? 5 : 0, push = f === 3 ? 2 : 0;
    // legs: far pair first, knobby knees, dark hooves
    C(-14, 22, -15 + push, 11, 2.6, 2.4, p.legFarB); C(-15 + push, 11, -16 + push, 2, 2.4, 2, p.legFarB); E(-16 + push, 1, 3, 1.5, p.hoofFar);
    C(10, 22 + rear, 13 + push + rear * 0.6, 11 + rear * 1.4, 2.6, 2.4, p.legFarF); C(13 + push + rear * 0.6, 11 + rear * 1.4, 14 + push + rear, 2 + rear * 1.4, 2.4, 2, p.legFarF);
    E(14 + push + rear, 1 + rear * 1.4, 3, 1.5, p.hoofFar);
    C(-19, 26, -25, 17, 1.6, 1, p.tail);
    E(-2 + push, 25 + b + rear * 0.4, 17, 8, p.camel, rear * 0.02);
    E(-6 + push, 31 + b + rear * 0.3, 9, 6, p.hump);
    C(12 + push, 27 + b + rear, 19 + push, 38 + b + rear, 4.5, 3.5, p.neck);
    E(22 + push, 40 + b + rear, 6, 4, p.chead); E(26 + push, 38 + b + rear, 3.5, 2.5, p.chead);
    P([-15 + push, 7 + push, 6 + push, -14 + push], [32 + b, 32 + b + rear * 0.6, 22 + b, 22 + b], p.blanket);
    C(-14 + push, 21.5 + b, 6 + push, 21.5 + b, 1.2, 1.2, p.fringe);
    // king: cape, dark robe, ermine collar, horns, big crown
    const ku = -5 + push - (f === 2 ? 2 : 0) + (f === 3 ? 2 : 0), kv = 34 + b + rear * 0.5;
    P([ku - 9, ku + 1, ku, ku - 13], [kv + 13, kv + 13, kv - 1, kv - 3], p.cape);
    E(ku, kv + 7, 6, 7, p.robe);
    E(ku + 0.5, kv + 13, 6.5, 2.5, p.ermine);
    horn(C, ku - 5, kv + 22, -1, 9, p.horn); horn(C, ku + 6, kv + 22, 1, 8, p.horn);
    E(ku + 1, kv + 19, 7.5, 7, p.head);
    P([ku - 5, ku - 5, ku - 2, ku + 1, ku + 4, ku + 7, ku + 7], [kv + 24, kv + 29, kv + 26, kv + 29.5, kv + 26, kv + 29, kv + 24], p.crown);
    E(ku + 1, kv + 25.5, 1.3, 1.3, p.gem);
    C(-12 + push, 22, -11 + push, 11, 2.9, 2.6, p.legNearB); C(-11 + push, 11, -11 + push, 2, 2.6, 2.2, p.legNearB); E(-10.5 + push, 1, 3.2, 1.5, p.hoof);
    C(13 + push, 22 + rear, 16 + push + rear * 0.6, 12 + rear * 1.6, 2.9, 2.6, p.legNearF); C(16 + push + rear * 0.6, 12 + rear * 1.6, 18 + push + rear, 2 + rear * 1.6, 2.6, 2.2, p.legNearF);
    E(18.5 + push + rear, 1 + rear * 1.6, 3.2, 1.5, p.hoof);
    // trumpet: idle at the lips slanted up, wind-up raised high, strike level and forward
    const hu = ku + 6, hv = kv + 15;
    const [tu, tv] = f === 2 ? [hu + 4, hv + 13] : f === 3 ? [hu + 13, hv + 1] : [hu + 12, hv + 6];
    C(ku + 1, kv + 8, hu, hv - 2, 1.8, 1.5, p.arm);
    C(hu - 1, hv, tu, tv, 1, 1.4, p.trumpet);
    const dx = tu - hu, dv = tv - hv, l = Math.hypot(dx, dv), nx = dx / l, nv = dv / l;
    P([tu - nv * 1.5, tu + nx * 3 - nv * 4, tu + nx * 3 + nv * 4, tu + nv * 1.5], [tv + nx * 1.5, tv + nv * 3 + nx * 4, tv + nv * 3 - nx * 4, tv - nx * 1.5], p.trumpet);
  },
  marks(m, f) {
    const b = BR(f), rear = f === 2 ? 5 : 0, push = f === 3 ? 2 : 0;
    const ku = -5 + push - (f === 2 ? 2 : 0) + (f === 3 ? 2 : 0), kv = 34 + b + rear * 0.5;
    m.eye(ku + 4, kv + 20, f === 3 ? 'squint' : 'big'); m.eye(ku - 1, kv + 20, f === 3 ? 'squint' : 'big');
    m.cheek(ku + 5, kv + 17); if (f !== 3) m.mouth(ku + 3, kv + 16, f === 2);
    m.eye(23 + push, 41 + b + rear, f === 2 ? 'glow' : 'dot');
    m.gold(20 + push, 37 + b + rear, 7 + push, 30 + b);   // bridle
    if (f === 3) m.blast(27, kv + 16);
  },
  relics: [[-12, 21, 3, 'bell'], [0, 21, 4, 'star'], [20, 35, 3, 'drop'], [-14, 31, 3, 'feather'], [-6, 43, 3, 'halo']],
};

// ---------------------------------------------------------------- ASMODEUS: three-headed lancer on a small spiked drake
/** @type {Boss} */
const ASMO = {
  name: 'asmodeus', shift: [0, 0, 0, -1],
  parts: {
    legFar: { ramp: CRIM, dim: 1, pattern: scales }, wing: { ramp: WINE, base: 3, pattern: (u, v) => (Math.floor((u * 0.6 - v) / 3) & 1 ? -1 : 0) },
    tail: { ramp: CRIM, pattern: scales }, spike: { ramp: BONE }, drake: { ramp: CRIM, pattern: scales }, dbelly: { ramp: EMBER, join: 'drake', pattern: bands(2) },
    dhead: { ramp: CRIM, pattern: scales }, dhorn: { ramp: BONE, base: 2 }, lanceB: { ramp: ASH, finish: 'metal' },
    torso: { ramp: PLUM, finish: 'metal' }, pauldron: { ramp: GOLD, finish: 'metal' },
    bullHorn: { ramp: BONE, base: 2 }, bull: { ramp: SAND, pattern: fur }, ram: { ramp: BONE, pattern: fur }, ramHorn: { ramp: ASH, base: 3, pattern: bands(1.5) },
    manHorn: { ramp: BONE, base: 2 }, man: { ramp: SKIN }, crown: { ramp: GOLD, finish: 'metal' },
    legNear: { ramp: CRIM, pattern: scales }, claw: { ramp: BONE }, arm: { ramp: PLUM, finish: 'metal' }, flag: { ramp: CRIM }, lance: { ramp: GOLD, finish: 'metal' },
  },
  build(fig, f) {
    const { E, C, P } = kit(fig), p = fig.part, b = BR(f);
    const crouch = f === 2 ? -2 : 0, lunge = f === 3 ? 3 : f === 2 ? -2 : 0;
    C(-9, 12, -10, 2, 3.2, 2.6, p.legFar); C(8, 12, 12, 2, 3.2, 2.6, p.legFar);
    P([-6, -14, -27, -22, -18, -10], [18 + b, 35 + b, 31 + b, 26 + b, 22 + b, 15], p.wing);
    C(-12, 12, -29, 5, 4, 1.4, p.tail);
    for (const [u, v] of [[-10, 21], [-4, 22], [3, 22]]) P([u - 2, u + 0.5, u + 2], [v + crouch - 1, v + crouch + 3.5, v + crouch - 1], p.spike);
    E(lunge * 0.5, 14 + crouch, 15, 8, p.drake);
    E(4 + lunge * 0.5, 10 + crouch, 10, 4, p.dbelly);
    C(10 + lunge, 16 + crouch, 18 + lunge, 20 + crouch, 4, 3.5, p.dhead);
    E(21 + lunge, 18 + crouch, 7, 4.5, p.dhead);
    horn(C, 17 + lunge, 22 + crouch, -1, 7, p.dhorn, 1.3);
    // rider
    const ru = -3 + lunge, rv = 22 + crouch + b;
    const L = f === 2 ? [ru - 24, rv + 10, ru + 18, rv + 12] : f === 3 ? [ru - 8, rv + 9, 26, rv + 10] : [ru - 2, rv + 2, ru + 14, rv + 37];
    C(L[0], L[1], L[2], L[3], 1.6, 1.6, p.lanceB);
    const dx = L[2] - L[0], dv = L[3] - L[1], l = Math.hypot(dx, dv), nx = dx / l, nv = dv / l;
    const fu = L[2] - nx * 9, fv = L[3] - nv * 9;   // a crimson pennant below the tip
    P([fu, fu - nx * 5, fu - nx * 6 - nv * 5 - 2 * nx], [fv, fv - nv * 5, fv - nv * 6 + nx * 5 - 2], p.flag);
    E(ru, rv + 8, 7, 8, p.torso);
    E(ru - 5, rv + 13, 3.5, 2.5, p.pauldron); E(ru + 5, rv + 13, 3.5, 2.5, p.pauldron);
    horn(C, ru - 15, rv + 19, -1, 9, p.bullHorn);
    E(ru - 13, rv + 15, 6, 5.5, p.bull); E(ru - 18, rv + 13, 3, 2.5, p.bull);
    E(ru + 13, rv + 15, 6, 5.5, p.ram); E(ru + 18, rv + 13, 3, 2.5, p.ram);
    E(ru + 12, rv + 19, 4, 3.8, p.ramHorn);
    horn(C, ru - 5, rv + 29, -1, 7, p.manHorn); horn(C, ru + 5, rv + 29, 1, 7, p.manHorn);
    E(ru, rv + 24, 8, 7.5, p.man);
    P([ru - 6, ru - 6, ru - 3, ru, ru + 3, ru + 6, ru + 6], [rv + 30, rv + 34, rv + 32, rv + 35, rv + 32, rv + 34, rv + 30], p.crown);
    C(-6, 12, -5, 2, 3.4, 2.8, p.legNear); C(10 + lunge * 0.5, 12, 14 + lunge, 2, 3.4, 2.8, p.legNear);
    for (const u of [-3, 16 + lunge]) C(u, 1.5, u + 2, 1, 1, 0.5, p.claw);
    const hu = L[0] + dx * 0.35, hv = L[1] + dv * 0.35;
    C(ru + 2, rv + 10, hu, hv, 2, 1.8, p.arm);
    C(L[2] - nx * 8, L[3] - nv * 8, L[2], L[3], 2.6, 0.7, p.lance);
  },
  marks(m, f) {
    const b = BR(f), crouch = f === 2 ? -2 : 0, lunge = f === 3 ? 3 : f === 2 ? -2 : 0, ru = -3 + lunge, rv = 22 + crouch + b;
    m.eye(ru + 3, rv + 25, f === 2 ? 'squint' : 'big'); m.eye(ru - 2, rv + 25, f === 2 ? 'squint' : 'big');
    m.mouth(ru + 1, rv + 21, f >= 2);
    m.eye(ru - 13, rv + 17, f === 2 ? 'glow' : 'beast'); m.eye(ru + 15, rv + 17, f === 2 ? 'glow' : 'beast');
    m.gold(ru - 20, rv + 12, ru - 20, rv + 11);   // bull's nose ring
    m.eye(22 + lunge, 20 + crouch, 'slit');
  },
  relics: [[-3, 36, 3, 'halo'], [-14, 22, 3, 'bell'], [6, 11, 3, 'star'], [22, 14, 3, 'drop'], [-8, 13, 3, 'feather']],
};

// ---------------------------------------------------------------- ASTAROTH: horned duke on a winged dragon, holding a viper
/** @type {Boss} */
const ASTA = {
  name: 'astaroth', shift: [0, 0, 2, -1],
  parts: {
    wingFar: { ramp: PLUM, dim: 1 }, legFar: { ramp: PLUM, dim: 1, pattern: scales },
    wing: { ramp: PLUM, base: 3, pattern: (u, v) => (Math.floor((Math.atan2(v - 30, u + 4) * 9)) & 1 ? -1 : 0) },
    tail: { ramp: PLUM, pattern: scales }, spike: { ramp: BONE }, drag: { ramp: PLUM, pattern: scales }, belly: { ramp: EMBER, join: 'drag', pattern: bands(2) },
    neck: { ramp: PLUM, join: 'drag', pattern: scales }, dhead: { ramp: PLUM, pattern: scales }, dhorn: { ramp: BONE, base: 2 },
    coat: { ramp: WINE, base: 3 }, coatTrim: { ramp: GOLD, finish: 'metal' }, horn: { ramp: BONE, base: 2 }, head: { ramp: SKIN }, circlet: { ramp: GOLD, finish: 'metal' }, gem: { ramp: CRIM, flat: true, base: 3 },
    legNear: { ramp: PLUM, pattern: scales }, claw: { ramp: BONE }, arm: { ramp: WINE, base: 3 }, viper: { ramp: EMBER, pattern: (u, v) => ((Math.floor((u + v) / 3) & 1) ? -1 : 0) },
  },
  build(fig, f) {
    const { E, C, P } = kit(fig), p = fig.part, b = BR(f);
    const wUp = f === 2 ? 1 : f === 3 ? -6 : b, lunge = f === 3 ? 1 : f === 2 ? -1 : 0;
    P([-6, -12, -22, -30, -26, -20, -14], [30, 52 + wUp, 61 + wUp, 50 + wUp, 42 + wUp, 36 + wUp, 26], p.wingFar);
    C(-8, 14, -12, 2, 4, 3, p.legFar);
    C(-14, 10, -30, 3, 5, 1.6, p.tail);
    P([-4, -10, -18, -28, -24, -18, -12, -2], [32, 50 + wUp, 62 + wUp, 56 + wUp, 46 + wUp, 40 + wUp, 32 + wUp, 26], p.wing);
    for (const [u, v] of [[-18, 13], [-12, 27], [-6, 31]]) P([u - 2, u, u + 2], [v + b - 1, v + b + 4, v + b - 1], p.spike);
    E(-2 + lunge, 18 + b, 14, 13, p.drag);
    E(5 + lunge, 13 + b, 8, 9, p.belly);
    C(6 + lunge, 24 + b, 14 + lunge * 2, 33 + b, 6, 4.5, p.neck);
    E(18 + lunge * 2, 35 + b, 8, 5.5, p.dhead); E(24 + lunge * 2, 33 + b, 4, 3.5, p.dhead);
    horn(C, 13 + lunge * 2, 39 + b, -1, 9, p.dhorn, 1.6);
    // duke on the back: dark coat with gold trim, swept horns, circlet
    const du = -7 + lunge, dv = 30 + b;
    E(du, dv + 5, 5.5, 6, p.coat);
    C(du - 4, dv + 9, du + 4, dv + 9, 1.1, 1.1, p.coatTrim);
    horn(C, du - 4, dv + 20, -1, 11, p.horn); horn(C, du + 3, dv + 21, -1, 9, p.horn, 1.5);
    E(du, dv + 16, 7, 6.5, p.head);
    C(du - 6, dv + 19.5, du + 6, dv + 19.5, 0.8, 0.8, p.circlet); E(du + 4, dv + 20, 1.3, 1.3, p.gem);
    C(4, 12, 6 + lunge, 2, 4.5, 3.5, p.legNear); E(9 + lunge, 2, 5, 2.5, p.legNear);
    for (const k of [0, 2.5]) C(11 + lunge + k, 1.5, 13 + lunge + k, 1, 1, 0.5, p.claw);
    const hand = f === 2 ? [du - 8, dv + 19] : f === 3 ? [du + 12, dv + 8] : [du + 7, dv + 8];
    C(du + 2, dv + 7, hand[0], hand[1], 1.8, 1.6, p.arm);
    const pts = f === 2 ? [[0, 0], [-4, 3], [-2, 7], [3, 9]] : f === 3 ? [[0, 0], [4, -1], [8, 1], [12, 0]] : [[0, 0], [3, 4], [1, 8], [5, 11]];
    for (let i = 0; i < pts.length - 1; i++)
      C(hand[0] + pts[i][0], hand[1] + pts[i][1], hand[0] + pts[i + 1][0], hand[1] + pts[i + 1][1], 1.6, 1.6, p.viper);
    const [vu, vv] = pts[pts.length - 1];
    E(hand[0] + vu + 1, hand[1] + vv, 3, 2.2, p.viper);
  },
  marks(m, f) {
    const b = BR(f), lunge = f === 3 ? 1 : f === 2 ? -1 : 0, du = -7 + lunge, dv = 30 + b;
    m.eye(du + 3, dv + 17, f === 2 ? 'squint' : 'big'); m.eye(du - 2, dv + 17, f === 2 ? 'squint' : 'big');
    m.cheek(du + 4, dv + 14); m.mouth(du + 1, dv + 13, f >= 2);
    m.eye(20 + lunge * 2, 37 + b, f === 2 ? 'glow' : 'slit');
    const hand = f === 2 ? [du - 8, dv + 19] : f === 3 ? [du + 12, dv + 8] : [du + 7, dv + 8];
    const tip = f === 2 ? [3, 9] : f === 3 ? [12, 0] : [5, 11];
    m.eye(hand[0] + tip[0] + 2, hand[1] + tip[1] + 1, 'dot');
    if (f === 3) m.fang(hand[0] + tip[0] + 4, hand[1] + tip[1]);
  },
  relics: [[-12, 38, 3, 'halo'], [-10, 20, 3, 'bell'], [6, 14, 4, 'feather'], [13, 30, 3, 'drop'], [-24, 50, 3, 'star']],
};

// ---------------------------------------------------------------- AMON: horned wolf in a gold collar, snake tail, fire breath
/** @type {Boss} */
const AMON = {
  name: 'amon', shift: [0, 0, 1, -3],
  parts: {
    legFar: { ramp: ASH, dim: 1, pattern: fur }, snake: { ramp: CRIM, pattern: scales }, shead: { ramp: CRIM },
    wolf: { ramp: ASH, pattern: fur }, ruff: { ramp: WINE, base: 3, pattern: fur }, collar: { ramp: GOLD, finish: 'metal' }, ear: { ramp: ASH },
    head: { ramp: ASH, pattern: fur }, horn: { ramp: BONE, base: 2 }, snout: { ramp: ASH, base: 3 },
    maw: { ramp: WINE, flat: true, base: 1 }, legNear: { ramp: ASH, pattern: fur }, claw: { ramp: BONE },
    fire: { ramp: CRIM, base: 3 }, fireMid: { ramp: EMBER, base: 2 }, fireCore: { ramp: GOLD, base: 2, flat: true },
  },
  build(fig, f) {
    const { E, C, P } = kit(fig), p = fig.part, b = BR(f);
    const hu = f === 2 ? 2 : f === 3 ? 4 : 7, hv = (f === 2 ? 40 : f === 3 ? 27 : 34) + b;
    C(-15, 14, -17, 3, 4.5, 4, p.legFar); C(4, 14, 7, 3, 4.5, 4, p.legFar);
    const tail = [[-20, 18], [-26, 24], [-28, 33], [-23, 40], [-26, 47]];
    for (let i = 0; i < tail.length - 1; i++) C(tail[i][0], tail[i][1] + b, tail[i + 1][0], tail[i + 1][1] + b, 3.4 - i * 0.4, 3 - i * 0.4, p.snake);
    E(-23, 50 + b + (f === 2 ? 2 : 0), 4.5, 3.2, p.shead);
    E(-6, 19 + b * 0.5, 17, 10, p.wolf);
    E(4 + (f === 3 ? 2 : 0), 23 + b, 9, 11, p.ruff);
    E(hu - 8, hv - 9, 2.2, 6.5, p.collar, -0.5);
    P([hu - 11, hu - 8, hu - 2], [hv + 5, hv + 19, hv + 7], p.ear); P([hu - 3, hu + 3, hu + 6], [hv + 7, hv + 19, hv + 4], p.ear);
    E(hu - 2, hv, 10.5, 9.5, p.head);
    horn(C, hu - 5, hv + 6, -1, 10, p.horn, 2.6);
    C(hu + 4, hv - 2, hu + 13, hv - 4, 5, 3.6, p.snout);
    if (f >= 2) P([hu + 4, hu + 16, hu + 15], [hv - 5, hv - 3, hv - 10], p.maw);
    // spiked gold collar round the neck
    C(-12, 14, -11, 3, 5, 4.4, p.legNear); E(-10, 2, 5.5, 2.5, p.legNear);
    C(7 + (f === 3 ? 2 : 0), 14, 10 + (f === 3 ? 3 : 0), 3, 5, 4.4, p.legNear); E(12 + (f === 3 ? 3 : 0), 2, 5.5, 2.5, p.legNear);
    for (const u of [-6, 16 + (f === 3 ? 3 : 0)]) for (const k of [0, 2]) C(u + k, 1.5, u + k + 1.5, 1, 0.9, 0.4, p.claw);
    if (f === 3) {   // fire breath: crimson rim, ember body, gold core, widening forward
      P([hu + 13, 23, 31, 31, 26, hu + 13], [hv - 3, hv + 4, hv + 9, hv - 22, hv - 16, hv - 9], p.fire);
      P([hu + 14, 25, 30, 30, hu + 14], [hv - 4, hv + 2, hv + 4, hv - 17, hv - 8], p.fireMid);
      P([hu + 15, 29, 29, hu + 15], [hv - 5, hv - 2, hv - 11, hv - 7], p.fireCore);
    }
  },
  marks(m, f) {
    const b = BR(f), hu = f === 2 ? 2 : f === 3 ? 4 : 7, hv = (f === 2 ? 40 : f === 3 ? 27 : 34) + b;
    m.eye(hu + 2, hv + 3, f === 2 ? 'glow' : 'beast'); m.eye(hu - 3, hv + 3, f === 2 ? 'glow' : 'beast');
    m.nose(hu + 15, hv - 2);
    if (f < 2) m.line(hu + 6, hv - 6, hu + 13);
    if (f >= 2) m.fang(hu + 12, hv - 5);
    if (f === 2) { m.ember(hu + 9, hv - 8); m.ember(hu + 14, hv - 6); }
    m.eye(-20, 52 + b + (f === 2 ? 2 : 0), f === 2 ? 'glow' : 'dot');
  },
  relics: [[1, 26, 4, 'bell'], [-8, 30, 3, 'halo'], [-17, 16, 3, 'feather'], [-27, 36, 3, 'star'], [6, 20, 3, 'drop']],
};

const BOSSES = [BAEL, PAIMON, ASMO, ASTA, AMON];
const FIGS = BOSSES.map((B) => Array.from({ length: COLS }, () => createFigure({ size: [84, 80], root: [42, 74], outline: INK, light: KEY, parts: B.parts })));

// ---- marks drawn over the figure in rest space: eyes, mouths, sound rings, fire sparks ----
const A = new Float64Array(2);
/** @param {any} b batch @param {any} fig @param {number} x @param {number} y */
function marksKit(b, fig, x, y) {
  const at = (u, v) => { fig.at(u, v, A); return [x + Math.floor(A[0]), y + Math.floor(A[1])]; };
  const R = (u, v, w, h, c) => { const [px, py] = at(u, v); b.rect(px, py, w, h, c); };
  return {
    eye(u, v, kind) {
      if (kind === 'big') { R(u, v, 2, 2, INK); R(u, v, 1, 1, 0xffffff); }
      else if (kind === 'dot') R(u, v, 1, 2, INK);
      else if (kind === 'slit') { R(u, v, 2, 1, EMBER[4]); R(u + 1, v, 1, 1, INK); }
      else if (kind === 'squint') R(u, v + 1, 2, 1, INK);
      else if (kind === 'glow') { R(u, v, 2, 2, GOLD[3]); R(u + 1, v + 1, 1, 1, EMBER[2]); }
      else if (kind === 'beast') { R(u, v, 2, 2, EMBER[4]); R(u + 1, v, 1, 2, INK); }
    },
    line(u0, v, u1) { const [a, py] = at(u0, v), [c] = at(u1, v); b.rect(Math.min(a, c), py, Math.abs(c - a) + 1, 1, INK); },
    cheek(u, v) { R(u, v, 2, 1, CRIM[3]); },
    mouth(u, v, open) { if (open) { R(u, v, 2, 2, WINE[1]); R(u, v + 1, 2, 1, INK); } else { R(u, v, 1, 1, INK); R(u + 1, v - 1, 2, 1, INK); } },
    nose(u, v) { R(u, v, 2, 2, INK); },
    fang(u, v) { R(u, v, 1, 1, 0xffffff); },
    ember(u, v) { R(u, v, 2, 2, GOLD[3]); R(u - 1, v + 1, 1, 1, EMBER[3]); },
    blast(u, v) {   // trumpet sound rings: white-gold arcs ahead of the bell (relic light)
      for (const [du, h] of [[-5, 6], [-1, 10]]) {
        R(u + du, v + h / 2 - 1, 1, h - 2, GOLD[3]); R(u + du - 1, v + h / 2, 1, 1, 0xffffff); R(u + du - 1, v - h / 2 + 1, 1, 1, 0xffffff);
      }
    },
    gold(u0, v0, u1, v1) {   // a 1 px gold strap between two rest points (bridle, nose ring)
      const [ax, ay] = at(u0, v0), [bx, by] = at(u1, v1), n = Math.max(Math.abs(bx - ax), Math.abs(by - ay), 1);
      for (let k = 0; k <= n; k++) b.rect(Math.round(ax + (bx - ax) * k / n), Math.round(ay + (by - ay) * k / n), 1, 1, GOLD[2]);
    },
  };
}

// ---- relic trinkets: a 1 px gold chain from an anchor, a white-gold-cyan charm at its end ----
const CHARMS = {
  halo: [' xxx ', 'x   x', ' xxx '], bell: [' x ', 'xxx', 'xxx', 'xcx'], feather: [' x', 'xx', 'xc', 'xx', 'x '],
  star: [' x ', 'xcx', ' x '], drop: [' x ', 'xcx', 'xcx', ' x '],
};
/** @param {any} b @param {any} fig @param {number} x @param {number} y @param {Array<[number, number, number, string]>} list @param {number} f */
function drawRelics(b, fig, x, y, list, f) {
  list.forEach(([u, v, len, kind], i) => {
    fig.at(u, v, A);
    const ax = x + Math.floor(A[0]), ay = y + Math.floor(A[1]);
    const sw = SW[f];   // every chain swings with the body
    const ex = ax + sw, ey = ay + len;
    // chain: straight drop, bent once toward the swing
    for (let k = 0; k < len; k++) b.rect(ax + Math.round(sw * k / len), ay + k, 1, 1, GOLD[2]);
    const rows = CHARMS[kind], w = rows[0].length, h = rows.length, cx = ex - (w >> 1);
    for (let j = 0; j < h; j++) for (let k = 0; k < w; k++) if (rows[j][k] !== ' ') {   // outline ring first
      b.rect(cx + k - 1, ey + j, 1, 1, INK); b.rect(cx + k + 1, ey + j, 1, 1, INK); b.rect(cx + k, ey + j - 1, 1, 1, INK); b.rect(cx + k, ey + j + 1, 1, 1, INK);
    }
    for (let j = 0; j < h; j++) for (let k = 0; k < w; k++) {
      const c = rows[j][k]; if (c === ' ') continue;
      b.rect(cx + k, ey + j, 1, 1, c === 'c' ? CYAN[1] : j === 0 ? 0xffffff : GOLD[3]);
    }
    b.rect(ax, ay, 1, 1, GOLD[3]);   // the clasp
  });
}

/** @param {any} app */
const scene = (app) => ({
  camera: { x: 0, y: 0 },
  enter() { app.renderer.setEnvironment(ENV); app.renderer.preloadPalette('p'); },
  /** @param {any} r */
  render(r) {
    const b = r.batch;
    BOSSES.forEach((B, row) => {
      for (let f = 0; f < COLS; f++) {
        const fig = FIGS[row][f], x = f * PX + PX / 2 + (B.shift?.[f] ?? 0), y = row * PY + PY - 2;   // the feet's outline lands on the cell's bottom row
        const lean = f === 2 ? -0.08 : f === 3 ? 0.08 : 0, sy = f === 2 ? 0.96 : f === 3 ? 1.02 : 1;
        fig.begin({ turn: 1, shear: lean, sy: sy * (B.sy ?? 1) });
        B.build(fig, f);
        fig.finish();
        b.style(S_FIG); fig.draw(b, x, y);
        b.style(S_TOP); B.marks?.(marksKit(b, fig, x, y), f);
        b.style(S_RELIC); drawRelics(b, fig, x, y, B.relics, f);
        actorBoxFrom(`figure:${B.name}${f}`, fig, x, y, r.time);
      }
    });
  },
  time() {},
  inspect: () => ({ warnings: [], cells: ROWS * COLS }),
  boxes: () => actorBoxes(),
});

const app = await createApp({ canvas: /** @type {HTMLCanvasElement} */ (document.getElementById('view')), ...FRAME, seed: 1,
  scenes: { main: scene }, initial: 'main' });
app.start();
