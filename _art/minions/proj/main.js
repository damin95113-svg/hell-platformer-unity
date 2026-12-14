// @ts-check
// Eight hell minions for the platformer: each a row of 7 cells (move x4, atk x3: wind-up, strike, recover),
// one createFigure per creature, one palette, one key from the top-left, no backdrop (sky depth = transparent on export).
// Layout: slot SLOT x SLOT per cell; the creature's own cell (cw x ch) sits at the slot's top-left + 2, ground v = 0 on the cell's bottom row.
// Rest space per creature: u = screen x (forward = right), v = up, (0, 0) = cell bottom centre. Faces are drawn in a
// three-quarter view toward the right (two eyes, the near one larger) so they read as faces at 24 px.
import { createApp, setFrame, withUrlEnv, bakeScene, Z, buildPalette, registerPalette, sheetEnv, actorBoxFrom, actorBoxes,
  createFigure } from './engine/pixelcore.js';

const FRAME = { width: 308, height: 352 };                   // px:size  (7 slots x 8 rows of 44)
setFrame(FRAME.width, FRAME.height);
const W = FRAME.width, H = FRAME.height, SLOT = 44;
const KEY = /** @type {[number, number]} */ ([-0.55, -0.83]);
const GROUND = 2;                                            // root row above the cell bottom so v = 0 lands ON the bottom row (measured)

// ---- one palette (art bible), dark -> light ----
const OUT = 0x14090e;
const RED = [0x3b1220, 0x7a1830, 0xa82434, 0xc0303a, 0xe0503a, 0xe8643c];
const MAROON = [0x2a0f1c, 0x4a1426, 0x6a1c32, 0x8a2438, 0xa83040, 0xc8483e];
const CHAR = [0x14090e, 0x261c2a, 0x3a3040, 0x524658, 0x6e6074, 0x8c7c90];
const VIOLET = [0x2a1240, 0x48206a, 0x7040a0, 0x9a64cc, 0xb88ae8];
const ROBE = [0x1e0a16, 0x3b1228, 0x5a1a3a, 0x7a2850, 0x9a3a64];
const BONE = [0x4a3030, 0x8a6a5a, 0xc4a888, 0xe8d4b0, 0xffe9a8];
const HORN = [0x2a140c, 0x5a3424, 0x8a6048, 0xc4a888, 0xe8d4b0];
const GOLD = [0x7a4a18, 0xc0802a, 0xf4c15a, 0xffe9a8];
const LEATHER = [0x1e0c0c, 0x3a1a14, 0x5a2c1e, 0x7a4028, 0x94582e];
const IRON = [0x14090e, 0x1e1a22, 0x3a343e, 0x5e5662, 0x8a8290, 0xb8b0bc];
const BLOOD = [0x3b0a18, 0x6a1024, 0xa01830, 0xd02838, 0xf05a5a, 0xffb0a0];
const EYEW = [0x8a6a6a, 0xc8aaa0, 0xeedcd0, 0xfff6ee];
const EMBER = [0xa82434, 0xe8643c, 0xf4c15a, 0xffe9a8];
registerPalette('min', buildPalette({ ramps: [RED, MAROON, CHAR, VIOLET, ROBE, BONE, HORN, GOLD, LEATHER, IRON, BLOOD, EYEW, EMBER, [OUT, 0xffffff]] }));
// figure-kit form tones are painted in albedo: the light stays near white (ambient + a soft key, litClamp 1.05 so bone and eyes stay pale)
const ENV = withUrlEnv({ palette: 'min', ...sheetEnv({ key: KEY, ambient: 0.82, intensity: 0.3 }), litClamp: 1.05 });

const S_FIG = { z: Z.ACTOR, occ: 0, emis: 0, outline: null, shade: 'flat' };
const S_GLOW = { z: Z.ACTOR - 0.004, occ: 0, emis: 45, outline: null, shade: 'flat' };   // a small real glow: bloom stays inside the figure (hard alpha comes from depth)

const mk = (size, parts) => createFigure({ size, outline: OUT, light: KEY, parts, selout: false });   // the bible's #14090e outline all round (selout tried: it softened the lit edges)
const flat = (c) => ({ ramp: [c], flat: true });
const WALK = [[2, 0, -2, 0], [0, 1, 0, 0], [-2, 0, 2, 0], [0, 0, 0, 1]];   // per frame: near foot u, near lift, far foot u, far lift
const BOB = [0, 1, 0, 1];
/** points of an arc of a circle (centre cu, cv, radius r) from angle a0 to a1, n points, appended to us, vs */
const arc = (cu, cv, r, a0, a1, n, us, vs) => { for (let k = 0; k < n; k++) { const a = a0 + (a1 - a0) * k / (n - 1); us.push(cu + Math.cos(a) * r); vs.push(cv + Math.sin(a) * r); } };
/** a membrane wing from root (u, v), side s (+1 right, -1 left), angle th (rad, + = up), length len: leading edge, tip, scalloped trailing edge */
const WING = [[0, 1.4], [0.45, 1.6], [1, 0.4], [0.86, -0.9], [0.7, -0.4], [0.55, -1.3], [0.38, -0.7], [0.2, -1.2], [0, -1.2]];
function wing(F, part, u, v, s, th, len, w = 1) {
  const du = s * Math.cos(th), dv = Math.sin(th), nu = -s * Math.sin(th) * s * s, nv = Math.cos(th);
  const us = [], vs = [];
  for (const [a, p] of WING) { us.push(u + du * a * len + nu * p * w * (s < 0 ? -1 : 1) * s); vs.push(v + dv * a * len + nv * p * w); }
  F.poly(us, vs, us.length, part);
}
/** two cute eyes in three-quarter view: near eye at (u, v) 2x3, far eye 2 px behind it, pupils looking forward */
function eyes(F, P, u, v, o = {}) {
  const h = o.h ?? 1.4;
  F.ellipse(u - 3, v, 0.7, h * 0.95, P.white); F.ellipse(u, v, 0.95, h, P.white);
  if (!o.glow) { F.line(u - 2.6, v - 0.5, u - 2.6, v + 0.3, P.pupil); F.line(u + 0.5, v - 0.5, u + 0.5, v + 0.5, P.pupil); }
  return o.glow ? [[u - 3, v, GOLD[2]], [u, v, GOLD[2]], [u, v - 1, GOLD[2]], [u - 3, v - 1, GOLD[2]]] : [];
}

// ---------------------------------------------------------------- imp: pitchfork grunt (red hide, bone horns, leather belt, iron fork, bat wings)
const IMP = {
  name: 'imp', cell: [24, 24],
  fig: mk([40, 40], {
    wingB: { ramp: MAROON, dim: 1 }, tail: { ramp: RED, dim: 1 }, legB: { ramp: RED, dim: 1 }, armB: { ramp: RED, dim: 1 },
    body: { ramp: RED, base: 4 }, belly: { ramp: EMBER, join: 'body' }, belt: { ramp: LEATHER, base: 3 }, buckle: flat(GOLD[2]),
    legF: { ramp: RED, base: 4 }, ear: { ramp: RED, base: 4 }, head: { ramp: RED, base: 4 }, cheek: flat(RED[5]), face: flat(RED[4]), horn: { ramp: HORN, base: 3 },
    white: flat(EYEW[3]), pupil: flat(OUT), mouth: flat(OUT), fang: flat(0xffffff),
    shaft: { ramp: LEATHER, base: 3 }, tine: { ramp: IRON, finish: 'metal', base: 3 }, armF: { ramp: RED, base: 4 },
  }),
  paint(F, P, mode, i) {
    let b = 0, lean = 0, nu = 2, nl = 0, fu = -2, fl = 0, fork = 'up', glow = false, wa = 0.5;
    if (mode === 'move') { [nu, nl, fu, fl] = WALK[i]; b = BOB[i]; wa = [0.5, 0.8, 0.5, 0.2][i]; }
    else if (i === 0) { b = -1; lean = -1; fork = 'raise'; glow = true; wa = 1; nu = 3; fu = -2; }  // crouched, fork cocked high behind the head
    else if (i === 1) { lean = 1; fork = 'thrust'; nu = 3; fu = -3; wa = 0.1; }
    else { fork = 'low'; fu = -1; wa = 0.4; }
    const hu = 1 + lean, hv = 12.5 + b;
    wing(F, P.wingB, -2 + lean, 9 + b, -1, wa, 8, 1.3);
    wing(F, P.wingB, 1 + lean, 10 + b, 1, wa + 0.6, 4, 0.9);
    const tw = mode === 'move' ? [0, 1, 0, -1][i] : i === 0 ? 1 : 0;   // the tail tip lags the step
    F.capsule(-2 + lean, 4 + b, -6 + lean, 5 + b, 0.9, 0.7, P.tail); F.capsule(-6 + lean, 5 + b, -8 + lean + tw * 0.5, 8 + b + tw, 0.7, 0.6, P.tail);
    F.poly([-8 + lean + tw * 0.5, -10 + lean + tw * 0.5, -8.5 + lean + tw * 0.5, -6.5 + lean + tw * 0.5], [8 + b + tw, 9 + b + tw, 11 + b + tw, 9 + b + tw], 4, P.tail);
    F.limb(-1.2, 5 + b, fu, fl + 0.6, 2.8, 2.8, 1, 1.5, 1.3, 1.5, P.legB);
    F.capsule(-1 + lean, 8.5 + b, -3 + lean, 6 + b, 1.1, 1, P.armB);
    F.ellipse(lean, 7.5 + b, 3.4, 3, P.body);
    F.ellipse(lean + 1.6, 7.5 + b, 1.8, 2, P.belly);
    F.poly([-3.4 + lean, 3.4 + lean, 3 + lean, -3 + lean], [6 + b, 6 + b, 4.7 + b, 4.7 + b], 4, P.belt);
    F.line(1.5 + lean, 5.3 + b, 2.5 + lean, 5.3 + b, P.buckle);
    F.limb(1.2, 5 + b, nu, nl + 0.6, 2.8, 2.8, 1, 1.6, 1.4, 1.6, P.legF);
    F.poly([hu - 4, hu - 8.5, hu - 3.5], [hv + 2, hv + 1.5, hv - 1], 3, P.ear);
    F.ellipse(hu, hv, 5.6, 5, P.head);
    F.ellipse(hu + 1.8, hv - 0.6, 3.2, 2.9, P.face);
    F.line(hu + 3.5, hv - 2, hu + 4.5, hv - 2, P.cheek);
    F.capsule(hu - 2.5, hv + 3.6, hu - 4.6, hv + 6.5, 1.5, 0.9, P.horn); F.capsule(hu - 4.6, hv + 6.5, hu - 4, hv + 8.3, 0.9, 0.45, P.horn);
    F.capsule(hu + 2, hv + 4, hu + 3, hv + 6.5, 1.5, 0.9, P.horn); F.capsule(hu + 3, hv + 6.5, hu + 4.8, hv + 8, 0.9, 0.45, P.horn);
    const gl = eyes(F, P, hu + 2.5, hv + 0.5, { glow });
    F.line(hu, hv - 2.6, hu + 3, hv - 2.6, P.mouth); F.line(hu + 2, hv - 3.3, hu + 2, hv - 3.3, P.fang);
    // pitchfork: shaft a -> c, tines at c pointing along (c - a)
    const FORK = { up: [[7.5, 1 + b], [7.5, 16 + b]], raise: [[-7, 20.6], [3.5, 20.6]], thrust: [[-4 + lean, 8 + b], [7 + lean, 8 + b]], low: [[-2, 12], [6.5, 4]] };
    const [a, c] = FORK[fork];
    const dx = c[0] - a[0], dy = c[1] - a[1], n = Math.hypot(dx, dy), ux = dx / n, uy = dy / n, px = -uy, py = ux;
    F.capsule(a[0], a[1], c[0], c[1], 0.6, 0.6, P.shaft);
    F.capsule(c[0] + px * 2, c[1] + py * 2, c[0] - px * 2, c[1] - py * 2, 0.7, 0.7, P.tine);
    for (const s of [-2, 0, 2]) F.capsule(c[0] + px * s, c[1] + py * s, c[0] + px * s + ux * 3, c[1] + py * s + uy * 3, 0.6, 0.45, P.tine);
    const hand = fork === 'up' ? [7.5, 8 + b] : fork === 'raise' ? [-1.5, 20.4] : fork === 'thrust' ? [4 + lean, 8 + b] : [3, 7];
    F.capsule(2 + lean, 8.5 + b, hand[0], hand[1], 1.3, 1.2, P.armF);
    return gl;
  },
};

// ---------------------------------------------------------------- bat: the approved design (front-facing round charcoal head, tall violet ears, ringed violet eyes, violet wings, devil tail)
const BAT = {
  name: 'bat', cell: [24, 24],
  fig: mk([40, 40], {
    wingB: { ramp: VIOLET, dim: 1 }, tail: { ramp: CHAR },
    body: { ramp: CHAR, base: 3 }, ear: { ramp: VIOLET, base: 4 }, inner: flat(VIOLET[2]), head: { ramp: CHAR, base: 3 },
    wing: { ramp: VIOLET, base: 3 },
    ring: flat(VIOLET[4]), pupil: flat(VIOLET[0]), glint: flat(0xffffff), mouth: flat(OUT), fang: flat(0xffffff),
  }),
  paint(F, P, mode, i) {
    const th = mode === 'move' ? [0.62, 0.1, -0.55, 0.1][i] : [0.85, -0.3, 0.2][i];   // wing angle: up, mid, down, mid
    const b = mode === 'move' ? [1, 0, -1, 0][i] : [1, 0, 0][i];
    if (mode === 'atk' && i === 1) F.begin({ turn: 1, shear: 0.1 });          // strike: the dive leans forward
    const hv = 11 + b, bv = 5.5 + b;
    // back wing (left) then tail, body, ears, head, front wing (right): the body sits between the wings
    wing(F, P.wingB, -3, bv + 1.5, -1, th, 8.4 + 2 * Math.abs(Math.sin(th)), 1.6);
    F.capsule(1, bv - 2, 4, bv - 3.5, 0.7, 0.6, P.tail); F.poly([4, 6.2, 5.2, 3.6], [bv - 3.5, bv - 2.6, bv - 4.8, bv - 4.6], 4, P.tail);
    F.ellipse(0, bv, 3.3, 3.2, P.body);
    F.poly([-5.8, -1.2, -4.4], [hv + 1.5, hv + 3.4, hv + 10.4], 3, P.ear); F.poly([1.2, 5.8, 4.4], [hv + 3.4, hv + 1.5, hv + 10.4], 3, P.ear);
    F.poly([-4.8, -2.4, -4.2], [hv + 4, hv + 4.6, hv + 8.6], 3, P.inner); F.poly([2.4, 4.8, 4.2], [hv + 4.6, hv + 4, hv + 8.6], 3, P.inner);
    F.ellipse(0, hv, 5.3, 4.2, P.head);
    wing(F, P.wing, 3, bv + 1.5, 1, th, 8.4 + 2 * Math.abs(Math.sin(th)), 1.6);
    const glow = mode === 'atk' && i === 0, open = mode === 'atk' && i > 0;
    for (const s of [-2.5, 2.5]) { F.ellipse(s, hv, 1.5, 1.5, P.ring); F.ellipse(s + 0.4, hv, 0.6, 0.6, P.pupil); }
    if (open) { F.ellipse(0, hv - 3.2, 1.6, 0.8, P.mouth); F.line(-1, hv - 3, -1, hv - 3.6, P.fang); F.line(1, hv - 3, 1, hv - 3.6, P.fang); }
    else F.line(1, hv - 3, 1, hv - 3, P.fang);
    return glow ? [[-2.5, hv, VIOLET[4]], [2.5, hv, VIOLET[4]], [-2, hv, VIOLET[4]], [3, hv, VIOLET[4]], [-2.5, hv - 1, VIOLET[3]], [2.5, hv - 1, VIOLET[3]]] : [];
  },
};

// ---------------------------------------------------------------- archer: skeleton with a big bare skull, ragged wine cowl and cape, bone bow
const ARCHER = {
  name: 'archer', cell: [24, 24],
  fig: mk([40, 40], {
    cape: { ramp: ROBE, pattern: (u, v) => (v < 9 && ((Math.round(u) + 8) % 3 === 0) ? -1 : 0) }, quiver: { ramp: LEATHER }, fletch: flat(EMBER[1]),
    legB: { ramp: BONE, dim: 2 }, armB: { ramp: BONE, dim: 2 }, pelvis: { ramp: BONE }, spine: { ramp: BONE, dim: 1 },
    ribs: { ramp: BONE, base: 4 }, gap: flat(CHAR[1]), legF: { ramp: BONE, base: 4 }, cowl: { ramp: ROBE, dim: 1 },
    skull: { ramp: BONE, base: 4 }, jaw: { ramp: BONE, base: 4, join: 'skull' }, face: flat(BONE[3]), socket: flat(OUT), teeth: flat(BONE[1]), nose: flat(BONE[0]),
    bow: { ramp: BONE, base: 4 }, grip: { ramp: LEATHER }, string: flat(EMBER[1]),
    arrow: { ramp: LEATHER }, head: flat(IRON[5]), armF: { ramp: BONE, base: 3 },
  }),
  paint(F, P, mode, i) {
    let b = 0, nu = 2, nl = 0, fu = -2, fl = 0, bowU = 6, bowV = 9, pull = 0, arrow = false, kick = 0, glow = false, tilt = 0;
    if (mode === 'move') { [nu, nl, fu, fl] = WALK[i]; b = BOB[i]; tilt = 1; }
    else if (i === 0) { bowU = 5, bowV = 11; pull = 5; arrow = true; glow = true; nu = 3; fu = -3; }
    else if (i === 1) { bowU = 6; bowV = 11; kick = -1; nu = 3; fu = -3; }
    else { bowU = 5; bowV = 10; nu = 2; fu = -2; }
    const hu = 0.5, hv = 15 + b;
    const cw = mode === 'move' ? [0, -1, 0, 1][i] : i === 1 ? -1 : 0;   // the cape hem trails the stride
    F.poly([-2, -1, -3, -5 + cw, -7 + cw, -6, -4.5], [13 + b, 11 + b, 7 + b, 4 + b, 5 + b, 8 + b, 12 + b], 7, P.cape);
    F.capsule(-4, 7 + b, -2.5, 13 + b, 1.2, 1.2, P.quiver); F.capsule(-2.4, 13.5 + b, -2, 15.6 + b, 0.7, 0.7, P.fletch);
    F.limb(-0.8, 5 + b, fu, fl, 3, 3, 1, 1.1, 1, 1.3, P.legB);
    F.capsule(0, 10.5 + b, -2 - pull * 0.4, 9.5 + b, 0.9, 0.8, P.armB);
    F.ellipse(0, 5.2 + b, 2.2, 1.3, P.pelvis);
    F.capsule(-0.5, 5 + b, -0.5, 10 + b, 0.7, 0.7, P.spine);
    F.ellipse(0.5, 9 + b, 2.8, 2.3, P.ribs);
    F.line(-0.5, 9.8 + b, 2.5, 9.8 + b, P.gap); F.line(-0.5, 8 + b, 2.5, 8 + b, P.gap);
    F.limb(0.8, 5 + b, nu, nl, 3, 3, 1, 1.2, 1.1, 1.4, P.legF);
    F.poly([hu - 4.5, hu - 3, hu + 0.5, hu + 2, hu - 2, hu - 5.2, hu - 5.8], [hv + 1, hv + 4.6, hv + 5.4, hv + 4.6, hv + 3.6, hv - 0.5, hv - 4], 7, P.cowl);
    F.ellipse(hu + 0.5, hv + 0.5, 4.2, 3.8, P.skull);
    F.ellipse(hu + 1.5, hv - 3.4, 2.4, 1.2, P.jaw);
    F.ellipse(hu + 1.6, hv - 0.6, 2.8, 2.8, P.face);
    F.ellipse(hu + 2.8, hv + 0.5, 1.1, 1.2, P.socket); F.ellipse(hu - 0.2, hv + 0.5, 0.8, 1.1, P.socket);
    F.line(hu + 1.5, hv - 1.5, hu + 1.5, hv - 1.5, P.nose);
    F.line(hu + 0.5, hv - 3, hu + 3, hv - 3, P.teeth);
    // bone bow: an arc bulging forward from the grip; string pulled back by `pull`
    const g = [bowU + 2.5 + kick, bowV], top = [bowU - 0.5 + kick - tilt, bowV + 8], bot = [bowU - 0.5 + kick + tilt, bowV - 7.5];
    F.line(top[0], top[1], top[0] - pull, bowV, P.string); F.line(top[0] - pull, bowV, bot[0], bot[1], P.string);
    F.capsule(top[0], top[1], g[0], g[1] + 4, 1.1, 1.2, P.bow); F.capsule(g[0], g[1] + 4, g[0], g[1] - 4, 1.2, 1.2, P.bow); F.capsule(g[0], g[1] - 4, bot[0], bot[1], 1.2, 1.1, P.bow);
    F.capsule(g[0], g[1] + 1, g[0], g[1] - 1, 1, 1, P.grip);
    if (arrow) { F.line(top[0] - pull, bowV, g[0] + 1.5, bowV, P.arrow); F.line(g[0] + 2.5, bowV, g[0] + 2.5, bowV, P.head); }
    F.capsule(0, 10.5 + b, g[0], g[1], 0.9, 0.9, P.armF);
    const gl = [[hu + 2.8, hv + 0.5, EMBER[glow ? 3 : 1]]];
    if (glow) gl.push([hu - 0.2, hv + 0.5, EMBER[2]], [g[0] + 2.5, bowV, EMBER[2]]);
    return gl;
  },
};

// ---------------------------------------------------------------- hound: charger, charcoal hide, ember mane, horns, iron spiked collar, flame tail
const HOUND = {
  name: 'hound', cell: [32, 24],
  fig: mk([52, 40], {
    tail: { ramp: CHAR }, flame: { ramp: EMBER }, legB: { ramp: CHAR, dim: 1, base: 3 }, armB: { ramp: CHAR, dim: 1, base: 3 },
    body: { ramp: CHAR, base: 4 }, belly: { ramp: MAROON, join: 'body' },
    mane: { ramp: EMBER, base: 2 }, legF: { ramp: CHAR, base: 4 }, armF: { ramp: CHAR, base: 4 }, claw: flat(BONE[2]),
    jaw: { ramp: CHAR, dim: 1, base: 3 }, head: { ramp: CHAR, base: 4 }, collar: { ramp: IRON, finish: 'metal', base: 3 }, stud: flat(IRON[5]),
    horn: { ramp: HORN, base: 3 }, ear: { ramp: CHAR, base: 3 }, mouth: flat(RED[2]), tooth: flat(0xffffff), nose: flat(OUT), eye: flat(EMBER[3]),
  }),
  paint(F, P, mode, i) {
    let b = 0, bu = 0, sx = 1, low = 0, open = false, glow = false;
    let feet = [[-1, 0], [1, 0], [1, 0], [-1, 0]];             // hindNear, hindFar, foreNear, foreFar: [u offset, lift]
    if (mode === 'move') {
      feet = [[[-3, 0], [2, 1], [3, 0], [-2, 1]], [[0, 2], [-2, 0], [0, 2], [2, 0]], [[3, 0], [-3, 0], [-3, 0], [3, 0]], [[1, 1], [0, 0], [2, 2], [0, 1]]][i];
      b = [0, 1, 0, 1][i];
    } else if (i === 0) { low = -2; bu = -2; glow = true; open = true; feet = [[1, 0], [2, 0], [2, 0], [0, 0]]; }
    else if (i === 1) { bu = 0; sx = 1.12; open = true; b = 0; feet = [[-4, 0], [-5, 1], [5, 1], [4, 1]]; }
    else { bu = 0; feet = [[-2, 0], [-1, 0], [2, 0], [1, 0]]; }
    const by = 9 + b + low, hu = 8.5 + bu, hv = 11.5 + b + low * 0.5;
    F.capsule(-7 + bu, by + 1, -10 + bu, by + 4, 1.3, 1, P.tail);
    F.capsule(-10 + bu, by + 4, -12.5 + bu, by + 8.5, 1.6, 0.5, P.flame); F.capsule(-10 + bu, by + 4, -10 + bu, by + 9.5, 1.2, 0.4, P.flame);
    F.limb(-5 + bu, by, -5 + bu + feet[1][0], feet[1][1], 4.8, 4.8, -1, 1.8, 1.2, 1.3, P.legB);
    F.limb(5 + bu, by, 5 + bu + feet[3][0], feet[3][1], 4.8, 4.8, 1, 1.5, 1.2, 1.3, P.armB);
    F.ellipse(bu, by, 7.5 * sx, 4, P.body);
    F.ellipse(bu + 2, by - 2.6, 3.6 * sx, 1.3, P.belly);
    { const f = glow ? 1.5 : 0, w = mode === 'move' ? [0, 1, 0, -1][i] * 0.6 : 0;   // flame tongues over the shoulders, licking back
      for (const [u0, h] of [[-3, 3], [0, 4.5], [3, 5.5], [5.5, 4.5]]) F.capsule(bu + u0, by + 2.5, bu + u0 - 2.2 + w, by + 3 + h + f, 1.9, 0.5, P.mane); }
    F.limb(-4 + bu, by, -4 + bu + feet[0][0], feet[0][1] - (mode === "atk" && i === 1 ? 0.6 : 0), 4.8, 4.8, -1, 2, 1.3, 1.4, P.legF);
    F.limb(6 + bu, by, 6 + bu + feet[2][0], feet[2][1], 4.8, 4.8, 1, 1.6, 1.3, 1.4, P.armF);
    if (open) F.capsule(hu + 1, hv - 3, hu + 5.5, hv - 4, 1.3, 0.9, P.jaw);
    F.ellipse(hu, hv, 4.2, 3.9, P.head); F.capsule(hu + 2, hv - 1, hu + 5.5, hv - 1.5, 2.2, 1.7, P.head);
    F.capsule(hu - 2.5, hv - 3, hu - 2.5, hv + 2, 1, 1, P.collar); F.line(hu - 2.5, hv - 4, hu - 2.5, hv - 4, P.stud); F.line(hu - 3.5, hv, hu - 3.5, hv, P.stud);
    F.capsule(hu, hv + 3, hu - 1.5, hv + 6, 1.5, 1, P.horn); F.capsule(hu - 1.5, hv + 6, hu - 4, hv + 6.8, 1, 0.5, P.horn);
    F.poly([hu - 2.5, hu - 2, hu + 0.5], [hv + 2, hv + 6.5, hv + 3], 3, P.ear);
    F.line(hu + 6.5, hv - 1, hu + 6.5, hv - 1, P.nose);
    if (open) { F.line(hu + 2, hv - 2.5, hu + 5, hv - 2.5, P.mouth); F.line(hu + 5, hv - 2, hu + 5, hv - 2, P.tooth); F.line(hu + 3, hv - 3, hu + 3, hv - 3, P.tooth); }
    F.ellipse(hu + 1.5, hv + 1, 0.9, 0.9, P.eye);
    return glow ? [[hu + 1, hv + 1, EMBER[3]], [hu + 2, hv + 1, EMBER[3]], [hu + 1, hv + 2, EMBER[2]], [hu + 2, hv + 2, EMBER[2]]] : [[hu + 2, hv + 1, EMBER[2]]];
  },
};

// ---------------------------------------------------------------- mage: floating hooded caster, horns through the hood, gold trim, ember orb
const MAGE = {
  name: 'mage', cell: [24, 24],
  fig: mk([40, 40], {
    tatter: { ramp: ROBE, dim: 1 }, armB: { ramp: ROBE, dim: 1 }, robe: { ramp: ROBE, base: 4 },
    hem: { ramp: GOLD }, sash: { ramp: GOLD }, horn: { ramp: HORN, base: 3 }, hood: { ramp: ROBE, base: 4 }, trim: { ramp: GOLD },
    face: flat(OUT), eye: flat(GOLD[3]), orb: { ramp: EMBER }, core: flat(0xffe9a8), armF: { ramp: ROBE, base: 3 }, hand: { ramp: CHAR },
  }),
  paint(F, P, mode, i) {
    const b = mode === 'move' ? [0, 1, 0, -1][i] : [1, 0, 0][i];
    let orb = [7, 10, 1.7], hand = [6, 9.5], lean = 0, glow = false;
    if (mode === 'atk') {
      if (i === 0) { orb = [2.5, 19.5, 2.4]; hand = [2.5, 16.5]; lean = -1; glow = true; }
      else if (i === 1) { orb = [8.5, 11, 2.2]; hand = [6, 11]; lean = 1; }
      else { orb = [6, 8.5, 1.2]; hand = [5, 9]; }
    }
    const v0 = 3 + b, sway = mode === 'move' ? [0, 1, 0, -1][i] : 0;
    // wispy tail of the robe trailing back, the arm behind, the bell robe, its gold hem and sash
    F.poly([-2 + lean, -6 + sway, -9 + sway, -6.5 + sway, -3], [v0 + 5, v0 + 2, v0 - 1, v0 + 3.5, v0 + 2], 5, P.tatter);
    F.capsule(-1 + lean, 12 + b, -4 + lean, 9 + b, 1.2, 1, P.armB);
    F.poly([-3 + lean, 3 + lean, 5.5, 4, 1.5, -1, -3.5, -5.5], [13 + b, 13 + b, v0 + 1, v0, v0 + 0.8, v0 - 0.5, v0 + 0.6, v0 + 1], 8, P.robe);
    F.poly([-5.4, 5.4, 5.2, 2, -1, -3.5, -5.2], [v0 + 2.2, v0 + 2.2, v0 + 0.8, v0 + 0.6, v0 - 0.5, v0 + 0.6, v0 + 0.8], 7, P.hem);
    const hu = lean, hv = 15 + b;
    F.capsule(hu - 1, hv + 3, hu - 4, hv + 6.5, 1.2, 0.5, P.horn); F.capsule(hu + 2, hv + 3, hu + 3.5, hv + 6.5, 1.2, 0.5, P.horn);
    F.ellipse(hu, hv, 5, 4.7, P.hood); F.capsule(hu - 2, hv + 2, hu - 6, hv + 1.5, 1.6, 0.7, P.hood);
    { const us = [], vs = []; arc(hu + 2.4, hv - 1, 3, -1.7, 1.7, 7, us, vs); for (let k = 1; k < us.length; k++) F.capsule(us[k - 1], vs[k - 1], us[k], vs[k], 0.6, 0.6, P.trim); }
    F.ellipse(hu + 2.6, hv - 1, 2.3, 2.5, P.face);
    F.line(hu + 1.5, hv - 1, hu + 1.5, hv - 1, P.eye); F.line(hu + 3.5, hv - 1, hu + 3.5, hv - 1, P.eye);
    F.ellipse(orb[0], orb[1] + b, orb[2], orb[2], P.orb);
    F.line(orb[0] - 0.5, orb[1] + b + 0.5, orb[0] - 0.5, orb[1] + b + 0.5, P.core);
    F.capsule(0 + lean, 12 + b, hand[0], hand[1] + b, 1.3, 1.1, P.armF);
    F.ellipse(hand[0], hand[1] + b, 1, 1, P.hand);
    const gl = [[orb[0] - 0.5, orb[1] + b + 0.5, EMBER[3]], [hu + 1.5, hv - 1, GOLD[3]], [hu + 3.5, hv - 1, GOLD[3]]];
    if (glow) gl.push([hu + 1.5, hv, GOLD[2]], [hu + 3.5, hv, GOLD[2]], [orb[0] + 0.5, orb[1] + b - 0.5, EMBER[2]], [orb[0] - 0.5, orb[1] + b - 0.5, EMBER[3]]);
    return gl;
  },
};

// ---------------------------------------------------------------- eye: turret eyeball on a fleshy stalk with roots, lids, veins and horn spikes
const EYE = {
  name: 'eye', cell: [24, 24],
  fig: mk([40, 40], {
    root: { ramp: MAROON }, stalk: { ramp: MAROON, base: 3, pattern: (u, v) => ((Math.round(v) % 3) === 0 ? -1 : 0) }, spike: { ramp: HORN }, ball: { ramp: EYEW, base: 3 },
    vein: flat(RED[2]), iris: { ramp: [RED[2], RED[3], RED[5], EMBER[2]], base: 2 }, ring: flat(OUT), pupil: flat(OUT), glint: flat(0xffffff), lid: { ramp: MAROON, base: 3 },
  }),
  paint(F, P, mode, i) {
    let sway = 0, lid = 0.14, look = 1.2, glow = false, lean = 0, iris = 2.8;
    if (mode === 'move') { sway = [0, 1, 0, -1][i]; lid = i === 2 ? 0.95 : 0.14; }
    else if (i === 0) { lean = -2; lid = 0; glow = true; iris = 3.1; }
    else if (i === 1) { lean = 2; lid = 0; look = 2.2; }
    else { lid = 0.5; }
    const hu = sway + lean, hv = 14.5, R = 6.4;
    F.poly([-6.5, -4, -1, 1, 4, 6.5, 3, -3], [0.4, 2.6, 2, 2, 2.6, 0.4, 0, 0], 8, P.root);   // a fleshy mound the stalk grows from
    F.capsule(0, 1.5, 0, 3, 2.6, 2.1, P.stalk); F.capsule(0, 3, hu * 0.5, 7, 2.1, 1.8, P.stalk); F.capsule(hu * 0.5, 7, hu, hv - 4, 1.8, 2, P.stalk);
    F.capsule(hu - 4, hv + 3, hu - 7, hv + 6, 1, 0.4, P.spike); F.capsule(hu - 5, hv - 2, hu - 8.5, hv - 3, 1, 0.4, P.spike); F.capsule(hu - 1, hv + 5, hu - 2, hv + 8, 1, 0.4, P.spike);
    F.ellipse(hu, hv, R, R, P.ball);
    F.line(hu - 5, hv - 1, hu - 3, hv - 2, P.vein); F.line(hu - 4, hv + 2, hu - 2, hv + 3, P.vein); F.line(hu - 2, hv - 4, hu - 1, hv - 3, P.vein);
    F.ellipse(hu + look, hv, iris * 0.75 + 0.5, iris + 0.5, P.ring);
    F.ellipse(hu + look, hv, iris * 0.75, iris, P.iris);
    F.capsule(hu + look + 0.3, hv - (glow ? 0.6 : 1.8), hu + look + 0.3, hv + (glow ? 0.6 : 1.8), 0.5, 0.5, P.pupil);
    F.line(hu + look - 1, hv + 1.6, hu + look - 1, hv + 1.6, P.glint);
    if (lid > 0) {                                           // upper lid: the circle's cap above v = t
      const t = hv + R - lid * 2 * R, us = [], vs = [], a = Math.asin(Math.max(-1, Math.min(1, (t - hv) / (R + 0.6))));
      arc(hu, hv, R + 0.6, a, Math.PI - a, 12, us, vs); F.poly(us, vs, us.length, P.lid);
    }
    { const us = [], vs = []; arc(hu, hv, R + 0.6, -Math.PI + 0.85, -0.85, 8, us, vs); F.poly(us, vs, us.length, P.lid); }
    return glow ? [[hu + look, hv + 1, GOLD[3]], [hu + look, hv - 1, GOLD[3]], [hu + look + 1, hv, GOLD[3]], [hu + look - 1, hv, GOLD[2]], [hu + look, hv, 0xffffff]] : [];
  },
};

// ---------------------------------------------------------------- brute: big slow smasher, maroon hide, curled horns, tusks, iron bracer, spiked club
const BRUTE = {
  name: 'brute', cell: [40, 40], lift: 1,
  fig: mk([64, 60], {
    legB: { ramp: MAROON, dim: 1 }, armB: { ramp: MAROON, dim: 1 }, fistB: { ramp: MAROON, dim: 1 }, chain: { ramp: IRON, base: 3 },
    body: { ramp: MAROON, base: 3 }, belly: { ramp: RED, base: 3, join: 'body', pattern: (u, v) => ((Math.round(v) % 3) === 0 ? -1 : 0) },
    cloth: { ramp: LEATHER, base: 3, pattern: (u, v) => ((Math.round(u) + 30) % 4 === 0 ? -1 : 0) }, belt: { ramp: LEATHER, base: 3 }, buckle: { ramp: IRON, finish: 'metal', base: 3 }, pauldron: { ramp: IRON, finish: 'metal', base: 3 }, pspike: { ramp: IRON, finish: 'metal', base: 4 },
    legF: { ramp: MAROON, base: 3 }, horn: { ramp: HORN, base: 3 }, head: { ramp: RED, base: 4 },
    face: flat(RED[4]), eye: flat(GOLD[3]), brow: flat(MAROON[0]), mouth: flat(OUT), tusk: { ramp: BONE, base: 3 },
    club: { ramp: LEATHER, base: 3 }, spike: { ramp: IRON, finish: 'metal', base: 3 },
    armF: { ramp: MAROON, base: 3 }, bracer: { ramp: IRON, finish: 'metal', base: 3 }, fist: { ramp: MAROON, base: 3 },
  }),
  paint(F, P, mode, i) {
    let b = 0, nu = 3, nl = 0, fu = -3, fl = 0, lean = 0, glow = false, club;
    if (mode === 'move') { nu = [4, 0, -4, 0][i]; fu = -nu; nl = i === 1 ? 2 : 0; fl = i === 3 ? 2 : 0; b = [0, 1, 0, 1][i]; club = [[10, 13 + b], [16, 3]]; }
    else if (i === 0) { lean = -2; glow = true; club = [[1, 26], [-9, 33]]; nu = 4; fu = -4; }
    else if (i === 1) { lean = 3; b = -2; club = [[10.5, 13], [14.5, 2.5]]; nu = 5; fu = -4; }
    else { lean = 1; b = -1; club = [[10, 11], [15.5, 1.5]]; }
    const by = 16 + b;
    F.limb(-4, 9 + b, -3 + fu, fl, 4.6, 4.6, 1, 3.2, 2.8, 3, P.legB);
    F.capsule(-4 + lean, by + 7, -8 + lean, by - 1, 3, 2.6, P.armB); F.ellipse(-8.5 + lean, by - 3, 2.6, 2.6, P.fistB);
    F.capsule(-8 + lean, by - 5, -6 + lean, by - 8, 0.7, 0.7, P.chain); F.capsule(-6 + lean, by - 8, -3 + lean, by - 9, 0.7, 0.7, P.chain);
    F.ellipse(lean - 0.5, by + 1, 9.5, 8.6, P.body);
    F.ellipse(lean + 3, by - 2, 5, 5.5, P.belly);
    const fw = mode === 'move' ? [0, 1, 0, -1][i] : 0;   // the loincloth flaps with the stomp
    F.poly([-7 + lean, 7 + lean, 6 + lean, 3 + lean + fw, 1 + lean, -2 + lean + fw, -6 + lean], [by - 5, by - 5, by - 10.5, by - 12, by - 10, by - 12, by - 10], 7, P.cloth);
    F.poly([-8.5 + lean, 8.5 + lean, 8.5 + lean, -8.5 + lean], [by - 4, by - 4, by - 6.4, by - 6.4], 4, P.belt);
    F.ellipse(4 + lean, by - 5.2, 1.6, 1.5, P.buckle);
    F.ellipse(-3.5 + lean, by + 6.5, 3.6, 2.6, P.pauldron);
    F.capsule(-5 + lean, by + 8, -6.5 + lean, by + 10.5, 1, 0.4, P.pspike); F.capsule(-2.5 + lean, by + 8.5, -2.5 + lean, by + 11, 1, 0.4, P.pspike);
    F.limb(3, 9 + b, 3 + nu, nl, 4.6, 4.6, 1, 3.4, 3, 3.2, P.legF);
    // head set low between the shoulders, big curled horns, brow, two eyes, an underbite with tusks
    const hu = 5.5 + lean * 1.3, hv = by + 10;
    F.capsule(hu - 2.5, hv + 2.5, hu - 7, hv + 3.5, 2.4, 1.7, P.horn); F.capsule(hu - 7, hv + 3.5, hu - 8, hv + 7.5, 1.7, 0.8, P.horn);
    F.capsule(hu + 2.5, hv + 3, hu + 6, hv + 4.5, 2.3, 1.6, P.horn); F.capsule(hu + 6, hv + 4.5, hu + 6, hv + 8, 1.6, 0.8, P.horn);
    F.ellipse(hu, hv, 5.4, 4.8, P.head);
    F.ellipse(hu + 2, hv - 0.5, 3.4, 3, P.face);
    F.line(hu + 1.5, hv + 0.5, hu + 1.5, hv + 0.5, P.eye); F.line(hu + 4, hv + 0.5, hu + 4, hv + 0.5, P.eye);
    F.line(hu + 0.5, hv + 1.6, hu + 2.5, hv + 1.2, P.brow); F.line(hu + 3.5, hv + 1.2, hu + 5, hv + 1.6, P.brow);
    const gl = glow ? [[hu + 1.5, hv + 0.5, GOLD[3]], [hu + 4, hv + 0.5, GOLD[3]], [hu + 1.5, hv - 0.5, GOLD[2]], [hu + 4, hv - 0.5, GOLD[2]]] : [[hu + 1.5, hv + 0.5, GOLD[2]], [hu + 4, hv + 0.5, GOLD[2]]];
    F.line(hu, hv - 2.6, hu + 4, hv - 2.6, P.mouth);
    F.capsule(hu + 0.5, hv - 2.6, hu + 0.3, hv - 0.6, 0.9, 0.6, P.tusk); F.capsule(hu + 4, hv - 2.6, hu + 4.4, hv - 0.6, 0.9, 0.6, P.tusk);
    const [g, t] = club;                                     // grip and head of the club
    F.capsule(g[0], g[1], t[0], t[1], 1.2, 3.8, P.club);
    const dx = t[0] - g[0], dy = t[1] - g[1], n = Math.hypot(dx, dy), px = -dy / n, py = dx / n;
    for (const [s, k] of [[1, 0.78], [-1, 0.78], [1, 0.5], [-1, 0.5]]) {
      const cx = g[0] + dx * k, cy = g[1] + dy * k;
      F.capsule(cx + px * s * 2.6, cy + py * s * 2.6, cx + px * s * 5.2, cy + py * s * 5.2, 0.9, 0.4, P.spike);
    }
    F.capsule(2 + lean, by + 4, g[0], g[1], 3.1, 2.7, P.armF);
    const f = 0.62, bu = 2 + lean + (g[0] - 2 - lean) * f, bv = by + 4 + (g[1] - by - 4) * f, ex = (g[0] - 2 - lean) * 0.1, ey = (g[1] - by - 4) * 0.1;
    F.capsule(bu - ex, bv - ey, bu + ex, bv + ey, 3, 3, P.bracer);
    F.ellipse(g[0], g[1], 2.8, 2.8, P.fist);
    return gl;
  },
};

// ---------------------------------------------------------------- slime: glossy blood slime that hops, little horns, big eyes, a skull floating inside
const SLIME = {
  name: 'slime', cell: [24, 24],
  fig: mk([40, 40], {
    blob: { ramp: BLOOD, finish: 'gloss', base: 3 }, drip: { ramp: BLOOD, join: 'blob', base: 3 }, skull: flat(BLOOD[1]), sock: flat(BLOOD[0]), bubble: flat(BLOOD[4]),
    horn: { ramp: HORN }, white: flat(EYEW[3]), pupil: flat(OUT), mouth: flat(OUT), fang: flat(0xffffff), shine: flat(BLOOD[5]),
  }),
  paint(F, P, mode, i) {
    const S = mode === 'move' ? [[7, 5, 0], [8.5, 3.9, 0], [5.8, 6.6, 1], [6.6, 5.6, 0]][i] : [[9.5, 3.5, -1], [5.6, 7.6, 2], [8.5, 4.3, 1]][i];
    const [ru, rv, sh] = S, cv = rv;
    const glow = mode === 'atk' && i === 0, open = mode === 'atk' && i === 1;
    F.poly([-ru, -ru * 0.6 + sh, sh, ru * 0.6 + sh, ru, ru * 0.9, -ru * 0.9], [0.5, cv + rv * 0.75, cv + rv, cv + rv * 0.75, 0.5, -0.9, -0.9], 7, P.blob);
    F.ellipse(sh * 0.5, cv, ru * 0.95, rv * 0.95, P.blob);
    F.capsule(-ru * 0.55 + sh * 0.5, cv + rv * 0.8, -ru * 0.6 + sh * 0.6, cv + rv + 1.4, 1.1, 0.7, P.drip);
    F.capsule(ru * 0.85, cv * 0.6, ru * 0.95 + 0.6, 0.6, 0.9, 0.9, P.drip);
    const su = -ru * 0.5 + sh * 0.3, sv = Math.max(2.2, cv * 0.55);
    F.ellipse(su, sv, 1.7, 1.4, P.skull); F.line(su - 0.5, sv, su - 0.5, sv, P.sock); F.line(su + 0.8, sv, su + 0.8, sv, P.sock);
    F.capsule(-1.5 + sh, cv + rv - 0.6, -3.2 + sh, cv + rv + 2.2, 1, 0.5, P.horn); F.capsule(2 + sh, cv + rv - 0.6, 3.2 + sh, cv + rv + 2.2, 1, 0.5, P.horn);
    const ev = cv + rv * 0.2, eu = ru * 0.4 + sh;
    const gl = eyes(F, P, eu, ev, { h: glow ? 0.8 : 1.3, glow });
    if (open) { F.ellipse(eu - 1.5, ev - 2.6, 1.7, 1.1, P.mouth); F.line(eu - 0.5, ev - 1.9, eu - 0.5, ev - 2.3, P.fang); }
    F.capsule(-ru * 0.6 + sh * 0.5, cv + rv * 0.35, -ru * 0.45 + sh * 0.5, cv + rv * 0.7, 0.5, 0.5, P.shine);
    return gl;
  },
};

const KINDS = [IMP, BAT, ARCHER, HOUND, MAGE, EYE, BRUTE, SLIME];
const OUTP = new Float64Array(2);

/** @param {any} app */
const scene = (app) => ({
  camera: { x: 0, y: 0 },
  enter() {
    const baked = bakeScene({ seed: 1, view: [W, H], size: [W, H], layers: [{ name: 'surface', z: Z.SURFACE, parallax: 1 }],
      // the game's dark wine behind the figures, so the look rounds judge them on it; export keys this depth out
      stages: [{ name: 'wine', paint(ctx) { const P = ctx.layers.surface; P.brush({ z: Z.WALL, occ: 0 }); P.rect(0, 0, W, H, MAROON[0]); } }] });
    app.renderer.setEnvironment(ENV);
    app.renderer.preloadPalette('min');
    app.setLayers(baked);
  },
  /** @param {any} r */
  render(r) {
    const b = r.batch;
    KINDS.forEach((K, row) => {
      for (let j = 0; j < 7; j++) {
        const mode = j < 4 ? 'move' : 'atk', i = j < 4 ? j : j - 4;
        const x0 = j * SLOT + 2, y0 = row * SLOT + 2, [cw, ch] = K.cell;
        const rx = x0 + (cw >> 1), ry = y0 + ch - GROUND - (K.lift ?? 0);  // root: cell centre in x, ground on the bottom row
        const F = K.fig, P = F.part;
        F.begin({ turn: 1 });
        const glow = K.paint(F, P, mode, i);
        F.finish();
        b.style(S_FIG); F.draw(b, rx, ry);
        if (glow.length) { b.style(S_GLOW); for (const [u, v, c] of glow) { F.at(u, v, OUTP); b.rect(rx + Math.round(OUTP[0]), ry + Math.round(OUTP[1]), 1, 1, c); } }
        actorBoxFrom(`${K.name}:${mode}${i}`, F, rx, ry, r.time);
      }
    });
  },
  drawUi() {},
  time() {},
  inspect: () => ({ warnings: [], kinds: KINDS.length, cells: KINDS.length * 7 }),
  boxes: () => actorBoxes(),
});

const app = await createApp({ canvas: /** @type {HTMLCanvasElement} */ (document.getElementById('view')), ...FRAME, seed: 1,
  scenes: { main: scene }, initial: 'main' });
app.start();
