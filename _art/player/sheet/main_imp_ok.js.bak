// @ts-check
// Hell Coup sprite sheet: every cell of the player strips and the two NPCs, side view facing right, on a backdrop
// that cut.mjs keys out by depth. Figures are built by hand on createFigure (characters.md §3.1), one figure per cell.
// Kit facts this file leans on: the 1 px outline is the silhouette's own outer ring of cells (a shape is drawn 1 px
// larger than what must show); a rect [u0,u1) covers whole cells; a flat part's pattern sets its tone cell by cell.
import { createApp, setFrame, withUrlEnv, bakeScene, Z, rampFrom, buildPalette, registerPalette, createFigure, makeStyle,
  sheetEnv, actorBoxFrom, actorBoxes } from './engine/pixelcore.js';
import { CELLS, FRAME } from './layout.js';

const W = FRAME.width, H = FRAME.height;
setFrame(W, H);
const KEY = /** @type {[number, number]} */ ([-0.6, -0.8]);   // top-left, the art bible's key
const INK = 0x14090e;
const ramp = (/** @type {number[]} */ a) => rampFrom(a, a.length);
// the player: brighter and more saturated than any enemy's red; the top step is the warm rim light
const RED = ramp([0x5a0c1c, 0x9c1428, 0xd81e30, 0xff3c3c, 0xff8a6a]);
const BLK = ramp([0x14090e, 0x221820, 0x3a2c38, 0x5c4c5c, 0x8c7c8c]);     // claws, hair, collar, the tail's end
const HORN = ramp([0x4a3c38, 0x7a6858, 0xa89880, 0xd0c4a8, 0xf0e8d0]);
const TAN = ramp([0xd81e30, 0xb07858, 0xe0b488, 0xf4d8b0]);              // ear insides, chest; step 0 = its red marks
const PURP = ramp([0x2a1040, 0x4a1c6c, 0x7030a0, 0x9c58c8, 0xc890e8]);
const GOLD = ramp([0x7a4a10, 0xc8861c, 0xf4c13a, 0xffdc6a, 0xfff0b0]);
const MAG = ramp([0x8a1060, 0xff2aa0, 0xff90d8]);
const FACE = ramp([0x14090e, 0x5a1040, 0xf4e6c8, 0xffffff]);              // ink, maw, fangs, eyes
const BROWN = ramp([0x3a2014, 0x6a3c20, 0x8a5430]);
const WING = ramp([0x1c1824, 0x30283c, 0x4a4058, 0x6a6080]);
const ROBE = ramp([0x1c1014, 0x3b2228, 0x5e3a3c, 0x86584e, 0xb08068]);   // the broker: plain ash brown
const PACK = ramp([0x2a0f1c, 0x5a2a24, 0x8a4a30, 0xb8703c]);
const COAT = ramp([0x2a0f1c, 0x4a1e22, 0x7a3a2c, 0xa85c3c, 0xd08a58]);   // Orobas: ember-brown horse
const VEST = ramp([0x3b1220, 0x7a1830, 0xc0303a, 0xe8643c]);
const LAMP = ramp([0x7a4a2a, 0xc08a40, 0xf4c15a, 0xffe9a8]);
const CREAM = ramp([0x6e4a48, 0xa88878, 0xd8c0a0, 0xf4e6c8]);
const DARK = ramp([0x14090e, 0x2a0f1c, 0x4a1c34, 0x6e2c4c, 0x94486a]);   // Orobas's trousers
const HAIR = ramp([0x14090e, 0x2a1420, 0x452236, 0x5e3048]);             // manes, hooves, the hood's void
registerPalette('sheet', buildPalette({ ramps: [RED, BLK, HORN, TAN, PURP, GOLD, MAG, FACE, BROWN, WING, ROBE, PACK, COAT, VEST, LAMP, CREAM, DARK, HAIR] }));
const ENV = withUrlEnv({ palette: 'sheet', ...sheetEnv({ key: KEY, ambient: 1.25, intensity: 0, warm: 0 }) });  // flat: the figure kit paints its form tones in albedo
const S_FIG = makeStyle({ z: Z.ACTOR, occ: 0, emis: 0, emisGI: null, outline: null, shade: 'flat' });

const US = new Float64Array(16), VS = new Float64Array(16);
/** @param {any} fig @param {number[][]} pts @param {number} id   a CONVEX polygon */
function poly(fig, pts, id) { for (let i = 0; i < pts.length; i++) { US[i] = pts[i][0]; VS[i] = pts[i][1]; } fig.poly(US, VS, pts.length, id); }
/** @param {any} fig @param {number} u0 @param {number} v0 @param {number} u1 @param {number} v1 @param {number} id */
const rect = (fig, u0, v0, u1, v1, id) => poly(fig, [[u0, v0], [u1, v0], [u1, v1], [u0, v1]], id);

// ---------------------------------------------------------------- the player: a lanky red imp, chibi, ~30 px with the horns
// Cell k of the rest space is u in [k, k+1); the root column is the cell's centre line.
/** @param {any} fig */
const ell = (fig, u, v, ru, rv, id) => fig.ellipse(u - 0.5, v, ru, rv, id);
/** @param {any} fig */
const cap = (fig, u0, v0, u1, v1, r0, r1, id) => fig.capsule(u0 - 0.5, v0, u1 - 0.5, v1, r0, r1, id);
function makePlayer() {
  const st = { h: 0, hx: 0, eye: 1, mouth: 1 };   // what the face marks follow
  // one flat part holds the eyes and the mouth: white, cream, maw, ink by place
  const faceMark = (/** @type {number} */ u, /** @type {number} */ v) => {
    const y = v - st.h;
    if (y >= 17) return st.eye === 1 ? 0 : st.eye === 2 ? (y >= 18 ? -3 : 0) : -3;   // 1 open, 2 wince (a brow over half an eye), 0 out: ink sockets                                             // blank white eyes; shut = an ink slit
    if (y >= 16) return -3;                                                           // the grin's corner, turned up
    if (st.mouth === 2) return y >= 15 ? -1 : -2;                                     // hurt: teeth over an open maw
    if (y >= 15) return -1;                                                           // the upper teeth: a cream row
    return Math.floor(u - st.hx) % 3 === 0 ? -1 : -2;                                 // lower fangs every third px, 2 px of maw between
  };
  const chestMark = (/** @type {number} */ u, /** @type {number} */ v) => ((Math.floor(v) & 1) === 0 && u < 2.5 ? -2 : 0);   // red swirl marks
  const fig = createFigure({ size: [72, 64], outline: INK, light: KEY, selout: false, parts: {
    wing: { ramp: WING, flat: true, base: 2, seam: false }, tailA: { ramp: RED, base: 3, seam: false }, tailB: { ramp: BLK, base: 3, seam: false },
    armFar: { ramp: BLK, flat: true, base: 2, seam: false }, legFar: { ramp: RED, flat: true, base: 1, seam: false }, footFar: { ramp: BLK, flat: true, base: 2, seam: false },
    legNear: { ramp: RED, base: 3, seam: false }, footNear: { ramp: BLK, base: 3, seam: false },
    torso: { ramp: PURP, base: 2 }, chest: { ramp: TAN, flat: true, base: 2, pattern: chestMark },
    cloth: { ramp: PURP, base: 2, seam: false }, trim: { ramp: GOLD, flat: true, base: 2 }, belt: { ramp: BROWN, flat: true, base: 1 }, buckle: { ramp: GOLD, flat: true, base: 3 },
    earFar: { ramp: TAN, flat: true, base: 1, seam: false }, hornFar: { ramp: HORN, flat: true, base: 1, seam: false }, hair: { ramp: BLK, flat: true, base: 2, seam: false },
    earNear: { ramp: RED, base: 2, seam: false }, earIn: { ramp: TAN, flat: true, base: 1 },
    head: { ramp: RED, base: 3, seam: false },
    face: { ramp: FACE, flat: true, base: 3, pattern: faceMark },
    crown: { ramp: HORN, flat: true, base: 3 }, gem: { ramp: MAG, flat: true, base: 1 }, hornNear: { ramp: HORN, base: 2, seam: false },
    armNear: { ramp: RED, base: 2, seam: false }, foreNear: { ramp: BLK, base: 3, seam: false },
    collar: { ramp: BLK, flat: true, base: 1 }, bell: { ramp: GOLD, flat: true, base: 2 },
    crescent: { ramp: GOLD, base: 2, seam: false }, cgem: { ramp: MAG, flat: true, base: 1 },
  } });
  return Object.assign(fig, { st });
}
/** The gold crescent: a fat arc of radius R round (cu, cv), its back toward `ang` (rad). @param {any} fig */
function crescent(fig, cu, cv, ang, R, r, id, gem) {
  const A = [-1.75, -0.9, 0, 0.9, 1.75], rr = [r * 0.55, r * 0.9, r, r * 0.9, r * 0.55];
  for (let i = 0; i < 4; i++) cap(fig, cu + Math.cos(ang + A[i]) * R, cv + Math.sin(ang + A[i]) * R, cu + Math.cos(ang + A[i + 1]) * R, cv + Math.sin(ang + A[i + 1]) * R, rr[i], rr[i + 1], id);
  const gu = Math.floor(cu + Math.cos(ang) * R), gv = Math.floor(cv + Math.sin(ang) * R);
  if (gem) rect(fig, gu, gv, gu + 1 + (Math.abs(Math.sin(ang)) > 0.7 ? 1 : 0), gv + 1 + (Math.abs(Math.sin(ang)) > 0.7 ? 0 : 1), gem);   // 2 px along the blade
}
const TAIL = { idle: [[-6, 3.5], [-10, 4.5], [-12, 9]], down: [[-4, 2.5], [-7, 0.5], [-10, -2]], up: [[-6, 6], [-9, 10], [-9, 15]], stream: [[-6, 6], [-10, 6.5], [-13, 6]] };
/** @param {any} fig @param {any} q the pose: see DEF */
function posePlayer(fig, q) {
  const DEF = { by: 0, hb: 0, hx: 0, sh: 0, sy: 1, nf: [3, 0], ff: [-3, 0], hand: [10, 11], sx: 1, fh: [-5, 8], wpn: 1, wa: 0, wo: [0.5, 4], ear: 0, earB: 0,
    tail: TAIL.idle, tt: [0, 0], eye: 1, mouth: 1, wing: 0, cl: 0 };
  const p = { ...DEF, ...q }, P = fig.part, b = p.by + 1, h = b + p.hb, x = p.hx;
  fig.st.h = h; fig.st.hx = x; fig.st.eye = p.eye; fig.st.mouth = p.mouth;
  fig.begin({ shear: p.sh, sy: p.sy });
  // behind: wing, tail, far arm
  poly(fig, [[-1, 12.5 + b], [-7.5, 15 + b + p.wing], [-6.5, 11 + b + p.wing * 0.5], [-4, 8.5 + b]], P.wing);
  const T = p.tail, t3 = [T[2][0] + p.tt[0], T[2][1] + p.tt[1] + b];
  cap(fig, -1.5, 6 + b, T[0][0], T[0][1] + b, 2.1, 2, P.tailA);
  cap(fig, T[0][0], T[0][1] + b, T[1][0], T[1][1] + b, 2, 1.9, P.tailA);
  cap(fig, T[1][0], T[1][1] + b, t3[0], t3[1], 1.9, 1.7, P.tailB);
  { const du = t3[0] - T[1][0], dv = t3[1] - T[1][1] - b, n = Math.hypot(du, dv) || 1, ux = du / n, uy = dv / n;   // the arrowhead
    poly(fig, [[t3[0] + ux * 4.5, t3[1] + uy * 4.5], [t3[0] - uy * 3.2 - ux * 0.5, t3[1] + ux * 3.2 - uy * 0.5], [t3[0] + uy * 3.2 - ux * 0.5, t3[1] - ux * 3.2 - uy * 0.5]], P.tailB); }
  cap(fig, -1.5, 10.5 + b, p.fh[0], p.fh[1] + b, 1.5, 1.5, P.armFar); ell(fig, p.fh[0], p.fh[1] + b, 1.9, 1.9, P.armFar);
  // legs: red thighs, black clawed feet
  const leg = (/** @type {number[]} */ t, /** @type {number} */ hu, /** @type {number} */ lp, /** @type {number} */ fp) => {
    fig.limb(hu - 0.5, 6.5 + b, t[0] - 0.5, t[1] + 2.6, 2.5, 2.5, 1, 1.8, 1.7, 1.6, lp);
    cap(fig, t[0], t[1] + 1.9, t[0] - 0.2, t[1] + 3.2, 1.9, 1.8, fp);
    cap(fig, t[0], t[1] + 1.8, t[0] + 3.4, t[1] + 1.4, 1.9, 1.5, fp);
  };
  leg(p.ff, -1, P.legFar, P.footFar);
  leg(p.nf, 1.5, P.legNear, P.footNear);
  // the body: vest open on a tan chest, belt, loincloth
  cap(fig, 0.5, 11 + b, 0.5, 7.5 + b, 3, 2.8, P.torso);
  rect(fig, 1, 7 + b, 4, 11 + b, P.chest);
  const cl = Math.round(p.cl);   // the loincloth hangs from the belt: its free end trails the motion
  poly(fig, [[0, 6.5 + b], [4, 6.5 + b], [4 - cl, 3 + b], [2 - cl, 1.6 + b], [0 - cl, 3 + b]], P.cloth);
  rect(fig, 1 - cl, 2 + b, 4 - cl, 3 + b, P.trim);
  rect(fig, -2, 6 + b, 4, 7 + b, P.belt); rect(fig, 1, 5 + b, 3, 7 + b, P.buckle);
  // the head: far ear and horn, hair, near ear, skull and jaw, face, crown plate and gem, near horn
  const e = p.ear, eb = p.earB;
  poly(fig, [[5 + x, 20 + h], [13 + x - eb * 2, 24 + h + e], [10.5 + x - eb, 17.5 + h + e], [5 + x, 15.5 + h]], P.earFar);
  cap(fig, 5 + x, 21 + h, 8 + x, 24 + h, 2.2, 2, P.hornFar); cap(fig, 8 + x, 24 + h, 8 + x, 27 + h, 2, 1.6, P.hornFar); cap(fig, 8 + x, 27 + h, 6 + x, 29.5 + h, 1.6, 1.2, P.hornFar);
  poly(fig, [[-3 + x, 21 + h], [-0.5 + x - eb, 26.5 + h], [2 + x, 21 + h]], P.hair);
  poly(fig, [[0.5 + x, 21 + h], [3.5 + x - eb, 27.5 + h], [5.5 + x, 21 + h]], P.hair);
  poly(fig, [[-2 + x, 20 + h], [-13.5 + x - eb, 24.5 + h + e - eb], [-10.5 + x - eb, 17.5 + h + e - eb], [-3 + x, 14.5 + h]], P.earNear);
  poly(fig, [[-3.5 + x, 18.4 + h], [-11.5 + x - eb, 21.6 + h + e - eb], [-10 + x - eb, 18.4 + h + e - eb], [-3.5 + x, 16 + h]], P.earIn);
  ell(fig, 1.5 + x, 17.4 + h, 6.6, 5, P.head);
  cap(fig, 0 + x, 15.2 + h, 5 + x, 15.2 + h, 3.2, 3.2, P.head);
  rect(fig, 1 + x, 17 + h, 3 + x, 19 + h, P.face); rect(fig, 5 + x, 17 + h, 7 + x, 19 + h, P.face);
  if (p.mouth === 2) rect(fig, 1 + x, 13 + h, 7 + x, 16 + h, P.face);   // a yell: teeth over a tall maw
  else { rect(fig, 0 + x, 14 + h, 7 + x, 16 + h, P.face); rect(fig, -1 + x, 16 + h, 0 + x, 17 + h, P.face); }
  rect(fig, -1 + x, 20 + h, 7 + x, 22 + h, P.crown); rect(fig, 3 + x, 19 + h, 5 + x, 20 + h, P.crown);
  rect(fig, 3 + x, 19 + h, 5 + x, 21 + h, P.gem);
  cap(fig, -1.5 + x, 21 + h, -4.5 + x, 24 + h, 2.2, 2, P.hornNear); cap(fig, -4.5 + x, 24 + h, -4.5 + x, 27 + h, 2, 1.6, P.hornNear); cap(fig, -4.5 + x, 27 + h, -2.5 + x, 29.5 + h, 1.6, 1.2, P.hornNear);
  // collar and bell
  // the near arm: red to the elbow, black from there; the crescent in its claw
  const au = p.hand[0], av = p.hand[1] + b, mu = p.sx + (au - p.sx) * 0.6, mv = Math.min(10.5 + b, av) - 1;
  cap(fig, p.sx, 11 + b, mu, mv + 0.6, 1.7, 1.9, P.armNear);
  cap(fig, mu, mv, au, av, 1.9, 1.9, P.foreNear);
  rect(fig, -2, 11 + b, 5, 13 + b, P.collar); rect(fig, 2, 10 + b, 4, 12 + b, P.bell);   // over the arm: a black band under the chin, the bell on it
  if (p.wpn) crescent(fig, au + p.wo[0], av + p.wo[1], p.wa, 3.4, 2.7, P.crescent, P.cgem);
  ell(fig, au, av, 2.4, 2.4, P.foreNear);
  fig.finish();
}
const RUN = [  // contact, down, flight; then the other leg
  { nf: [5, 0], ff: [-5, 1.5], sh: 0.1, by: -1, hand: [10, 11], fh: [-6, 9], ear: -1, earB: 0.5, tail: TAIL.stream, tt: [0, 1], cl: 1 },
  { nf: [1.5, 0], ff: [-4, 3.5], sh: 0.1, by: -2, hand: [9, 10], fh: [-4, 7], ear: -2, tail: TAIL.stream, tt: [0, 2] },
  { nf: [-4.5, 2], ff: [5, 3], sh: 0.14, by: 1, hand: [11, 12], fh: [-7, 10], ear: 1, earB: 1, tail: TAIL.stream, tt: [0, -1], wing: 1, cl: 2 },
  { ff: [5, 0], nf: [-5, 1.5], sh: 0.1, by: -1, hand: [10, 12], fh: [-3, 7], ear: -1, earB: 0.5, tail: TAIL.stream, tt: [0, 1], cl: 1 },
  { ff: [1.5, 0], nf: [-4, 3.5], sh: 0.1, by: -2, hand: [9, 11], fh: [-5, 7], ear: -2, tail: TAIL.stream, tt: [0, 2] },
  { ff: [-4.5, 2], nf: [5, 3], sh: 0.14, by: 1, hand: [11, 11], fh: [-6, 10], ear: 1, earB: 1, tail: TAIL.stream, tt: [0, -1], wing: 1, cl: 2 },
];
/** @type {Record<string, any[]>} */
const POSES = {
  player_idle: [{}, { by: -1, ear: -1, tt: [0, 1] }, { by: -1, ear: -1, tt: [1, 1], hand: [10, 10] }, { tt: [1, 0], hand: [10, 10] }],
  player_run: RUN,
  player_jump: [
    { nf: [1, 3], ff: [-3, 1.5], hand: [9, 13], fh: [-6, 13], tail: TAIL.down, ear: -2, wing: 2, oy: -2 },
    { nf: [4, 1.5], ff: [-4, 0.5], hand: [10, 10], fh: [-7, 11], tail: TAIL.up, ear: 2, wing: 2, oy: -1 }],
  player_dash: [
    { sh: 0.2, hx: 2, ox: -3, by: -3, nf: [-2, 0], ff: [-6, 2], hand: [11, 7], fh: [-6, 9], earB: 2, ear: -1, tail: TAIL.stream, wing: 1, cl: 2 },
    { sh: 0.2, hx: 2, ox: -3, by: -3, nf: [-3, 0], ff: [-6, 1], hand: [12, 8], fh: [-7, 10], earB: 2.5, ear: 0, tail: TAIL.stream, tt: [-1, 1], wing: 2, cl: 3 }],
  player_hurt: [{ sh: -0.12, ox: 1, hb: 1, eye: 2, mouth: 2, wpn: 0, hand: [8, 13], fh: [-6, 12], nf: [3, 0], ff: [-3, 1], ear: 1, tail: TAIL.up, tt: [1, 0] }],
  player_dead: [
    { sh: -0.3, ox: 3, eye: 0, mouth: 2, wpn: 0, hand: [8, 11], fh: [-6, 10], nf: [3, 0], ff: [-2, 0], ear: 1, tail: TAIL.up },
    { sh: -0.45, by: -3, ox: 5, eye: 0, mouth: 2, wpn: 0, hand: [9, 6], fh: [-5, 6], nf: [5, 0], ff: [2, 0], ear: -3, tail: TAIL.idle },
    { sy: 0.6, sh: -0.3, ox: 3, oy: -1, eye: 0, mouth: 2, wpn: 0, hand: [9, 4], fh: [-5, 4], nf: [5, 0], ff: [-1, 0], ear: -4, tail: TAIL.down, tt: [-2, 3] },
    { sy: 0.45, sh: -0.3, ox: 2, oy: -1, eye: 0, mouth: 2, wpn: 0, hand: [9, 3], fh: [-5, 3], nf: [5, 0], ff: [-1, 0], ear: -5, tail: TAIL.down, tt: [-3, 3] }],
  player_throw: [
    { sh: -0.08, sx: -1, hand: [-5, 19], wo: [-1.5, 3], wa: 2.4, nf: [3, 0], ff: [-3, 0], fh: [6, 9], tail: TAIL.idle, tt: [1, 1] },
    { sh: 0.14, hand: [11, 12], wpn: 0, nf: [4, 0], ff: [-3, 0], fh: [-6, 9], ear: 1, earB: 1, tail: TAIL.up, cl: 1 }],
};
/** The thrown crescent, 10 x 8: one figure, two turns. */
function makeShot() { return createFigure({ size: [24, 24], outline: INK, light: KEY, selout: false, parts: { crescent: { ramp: GOLD, base: 2, seam: false }, cgem: { ramp: MAG, flat: true, base: 1 } } }); }
/** @param {any} fig @param {number} f */
function poseShot(fig, f) { fig.begin({}); crescent(fig, f ? 0.5 : -1, f ? 2 : 4, f ? Math.PI / 2 : 0, 2.6, 2.1, fig.part.crescent, fig.part.cgem); fig.finish(); }


// ---------------------------------------------------------------- the broker: hood, pack, a blood vial; no face
function makeBroker() {
  return createFigure({ size: [56, 56], outline: INK, light: KEY, selout: false, parts: {
    pack: { ramp: PACK }, roll: { ramp: LAMP, dim: 1 },
    robe: { ramp: ROBE, pattern: (u, v) => (v < 2.5 ? -1 : 0) }, hood: { ramp: ROBE, base: 3 }, void: { ramp: HAIR, flat: true, base: 0 },
    vial: { ramp: VEST, flat: true, base: 2 }, cork: { ramp: LAMP, flat: true, base: 2 }, sleeve: { ramp: ROBE, base: 3 },
  } });
}
/** @param {any} fig @param {number} f */
function poseBroker(fig, f) {
  const P = fig.part, h = f ? -1 : 0, a = f ? 1 : 0;
  fig.begin({});
  fig.ellipse(-6.5, 15, 4, 6, P.pack); fig.capsule(-8, 22.5, -3, 22.5, 2, 2, P.roll);
  poly(fig, [[-4.5, 23], [4, 23], [7, 0], [-8, 0]], P.robe);
  fig.ellipse(0.5, 26 + h, 6.5, 7, P.hood); fig.capsule(-2, 31 + h, -6, 32.5 + h, 2.6, 1.2, P.hood);
  fig.ellipse(3.6, 25 + h, 3, 4.2, P.void);
  rect(fig, 8, 15 + a, 12, 20 + a, P.vial); rect(fig, 9, 20 + a, 11, 22 + a, P.cork);
  fig.limb(1.5, 20, 9, 14.5 + a, 5, 4.5, -1, 2.8, 2.6, 2.2, P.sleeve);
  fig.finish();
}

// ---------------------------------------------------------------- Orobas: a horse-headed dealer, upright and stiff
function makeOrobas() {
  return createFigure({ size: [64, 72], outline: INK, light: KEY, selout: false, parts: {
    tail: { ramp: HAIR, base: 3 }, armFar: { ramp: CREAM, dim: 2, base: 2 }, legFar: { ramp: DARK, dim: 1, base: 3 }, hoofFar: { ramp: HAIR, base: 1 },
    legNear: { ramp: DARK, base: 3 }, hoofNear: { ramp: HAIR, base: 2 },
    vest: { ramp: VEST }, shirt: { ramp: CREAM, base: 2 }, mane: { ramp: HAIR, base: 3 }, neck: { ramp: COAT }, head: { ramp: COAT, join: 'neck' },
    ear: { ramp: COAT, join: 'neck' }, eye: { ramp: LAMP, flat: true, base: 3 }, nose: { ramp: HAIR, flat: true, base: 0 }, bow: { ramp: HAIR, flat: true, base: 0 },
    armNear: { ramp: CREAM, base: 2 }, cup: { ramp: LAMP, base: 2 }, hand: { ramp: COAT, base: 2 },
  } });
}
/** @param {any} fig @param {number} f */
function poseOrobas(fig, f) {
  const P = fig.part, n = f ? -1 : 0, c = f ? 3 : 0;
  fig.begin({});
  fig.capsule(-5, 19, -9 + (f ? 2 : 0), 8, 2.4, 1.6, P.tail);
  fig.limb(-1.5, 30, -4, 21, 5, 5, -1, 2.2, 2, 1.8, P.armFar);
  const leg = (/** @type {number} */ hu, /** @type {number} */ fu, /** @type {number} */ lp, /** @type {number} */ hp) => {
    fig.limb(hu, 18, fu, 3, 8, 7.6, -1, 2.6, 2, 1.7, lp); fig.capsule(fu - 0.5, 1.8, fu + 1.6, 1.6, 1.9, 1.7, hp);
  };
  leg(-1.5, -3, P.legFar, P.hoofFar); leg(1.5, 2, P.legNear, P.hoofNear);
  fig.ellipse(0, 25, 6.4, 8.4, P.vest);
  poly(fig, [[2.6, 32], [6, 31], [6.8, 22], [4, 19]], P.shirt);
  fig.capsule(-1, 42 + n, -3, 31, 2.4, 1.6, P.mane);
  fig.capsule(1, 32, 3.5, 38 + n, 3.6, 3.2, P.neck);
  fig.capsule(4, 40 + n, 12, 35.5 + n, 4.2, 2.8, P.head);
  poly(fig, [[1, 42 + n], [2.4, 46.5 + n], [4.2, 42.5 + n]], P.ear);
  rect(fig, 5, 39 + n, 7, 41 + n, P.eye); rect(fig, 11, 35 + n, 13, 37 + n, P.nose);
  rect(fig, 3, 31, 6, 33, P.bow);
  const hu = 9, hv = 19 + c;
  fig.limb(-1, 30, hu, hv, 6.5, 6.5, -1, 2, 1.8, 1.7, P.armNear);
  rect(fig, hu - 2, hv + 0.5, hu + 4, hv + 8, P.cup);
  fig.ellipse(hu, hv, 1.9, 1.9, P.hand);
  fig.finish();
}

const RIGS = CELLS.map((c) => (c.sheet === 'npc_broker' ? makeBroker() : c.sheet === 'npc_orobas' ? makeOrobas() : c.sheet === 'shot_card' ? makeShot() : makePlayer()));
const NAMES = CELLS.map((c) => `${c.sheet.replace('player_', 'p-').replace('npc_', '')}:${c.i + 1}`);

/** @param {any} app */
const scene = (app) => ({
  camera: { x: 0, y: 0 },
  enter() {
    const baked = bakeScene({ seed: 1, view: [W, H], size: [W, H], layers: [{ name: 'surface', z: Z.SURFACE, parallax: 1 }],
      stages: [{ name: 'paper', paint(ctx) {
        const P = ctx.layers.surface; P.brush({ z: Z.WALL, occ: 0 });
        P.rect(0, 0, W, H, 0x7a1830);   // a crimson mid of the art bible: the checks read the ink outline against it; cut.mjs keys it out by depth
      } }] });
    app.renderer.setEnvironment(ENV);
    app.renderer.preloadPalette('sheet');
    app.setLayers(baked);
  },
  /** @param {any} r */
  render(r) {
    r.batch.style(S_FIG);
    for (let i = 0; i < CELLS.length; i++) {
      const c = CELLS[i], fig = RIGS[i];
      let ox = 0, oy = 0;
      if (c.sheet === 'npc_broker') poseBroker(fig, c.i);
      else if (c.sheet === 'npc_orobas') poseOrobas(fig, c.i);
      else if (c.sheet === 'shot_card') poseShot(fig, c.i);
      else { const q = POSES[c.sheet][c.i]; ox = q.ox ?? 0; oy = q.oy ?? 0; posePlayer(fig, q); }
      // -1 in x: the brim, not the root column, sits on the cell's centre line; -1 in y: the outline under the soles is the cell's bottom row
      const x = c.x + c.w / 2 - (c.sheet.startsWith('npc') ? 1 : 0) + ox, y = c.y + c.h - 1 + oy;
      fig.draw(r.batch, x, y);
      actorBoxFrom(NAMES[i], fig, x, y, r.time);
    }
  },
  time() {},
  inspect: () => ({ warnings: [], cells: CELLS.length, figure: 31 }),
  boxes: () => actorBoxes(),
});

const app = await createApp({ canvas: /** @type {HTMLCanvasElement} */ (document.getElementById('view')), ...FRAME, seed: 1,
  scenes: { main: scene }, initial: 'main' });
app.start();
