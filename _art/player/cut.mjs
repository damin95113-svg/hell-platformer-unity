// Cuts the engine capture (sheet/shots/cap_albedo.png + cap_depth.png, 1x; albedo = the figure kit's own tones, exact palette colours) into transparent strips, keyed by depth:
// a px whose depth equals the backdrop's (the capture's corner) is background. Writes out/<sheet>.png, contact.png (4x
// on wine) and prints each frame's box. `--deliver` also copies the strips and the manifest into Assets/Resources/Art.
import fs from 'node:fs';
import { Img } from './lib.mjs';
import { CELLS } from './sheet/layout.js';

const fin = Img.load('sheet/shots/cap_albedo.png'), dep = Img.load('sheet/shots/cap_depth.png');
const bgKey = dep.d.slice(0, 3).join();
const sheets = new Map();
for (const c of CELLS) {
  if (!sheets.has(c.sheet)) sheets.set(c.sheet, { ...c, img: new Img(c.w * c.n, c.h), boxes: [] });
  const s = sheets.get(c.sheet); let x0 = 999, x1 = -1, y0 = 999, y1 = -1, edge = 0;
  for (let y = 0; y < c.h; y++) for (let x = 0; x < c.w; x++) {
    const i = ((c.y + y) * fin.w + c.x + x) * 4;
    if (dep.d.slice(i, i + 3).join() === bgKey) continue;
    const j = (y * s.img.w + c.i * c.w + x) * 4;
    s.img.d.set(fin.d.subarray(i, i + 3), j); s.img.d[j + 3] = 255;
    x0 = Math.min(x0, x); x1 = Math.max(x1, x); y0 = Math.min(y0, y); y1 = Math.max(y1, y);
    if (x === 0 || x === c.w - 1 || y === 0) edge++;
  }
  // spill check: figure px just outside the cell mean the pose was clipped
  let spill = 0;
  for (let y = -2; y < c.h + 2; y++) for (let x = -2; x < c.w + 2; x++) {
    if (x >= 0 && x < c.w && y >= 0 && y < c.h) continue;
    const i = ((c.y + y) * fin.w + c.x + x) * 4; if (dep.d.slice(i, i + 3).join() !== bgKey) spill++;
  }
  s.boxes.push(`${c.i}: x ${x0}-${x1} (mid ${(x0 + x1) / 2}) y ${y0}-${y1} h ${y1 - y0 + 1}${spill ? ` SPILL ${spill}` : ''}${y1 !== c.h - 1 ? ' (off floor)' : ''}`);
}
const NOTE = { player_idle: '4 frames, loop at ~4 fps (breath: body 1 px, ears and tail tip lag)', player_run: '6 frames, loop at ~12 fps: contact, down, flight, then the other leg', player_jump: '0 rise (tail down, arms up), 1 fall (tail up)', player_dash: '2 frames, alternate at ~12 fps while dashing', player_hurt: '1 frame, hold for the knockback (crescent not drawn)', player_dead: '4 frames at ~8 fps, hold the last (a heap)', player_throw: '0 wind-up (crescent behind the head), 1 flick (arm out, hand empty); whole-body frames, not an arm overlay', npc_broker: '2 frames at ~2 fps (breath; hood, vial)', npc_orobas: '2 frames at ~2 fps (shakes the dice cup)' };
const deliver = process.argv.includes('--deliver'), ART = '../../Assets/Resources/Art/';
let ch = 4, cw = 0; for (const s of sheets.values()) { ch += s.h + 4; cw = Math.max(cw, s.img.w + 8); }
const contact = new Img(cw, ch); contact.rect(0, 0, cw, ch, 0x2a0f1c);
let y = 4; const manifest = ['# name cellW cellH   (pivot bottom-centre; one horizontal strip each; made with pixelcore, _art/player/sheet)'];
for (const [name, s] of sheets) {
  s.img.save(`out/${name}.png`); if (deliver && !name.startsWith('npc_')) s.img.save(`${ART}${name}.png`);   // NPC strips stay as delivered in pass 1 (npcfix.mjs restores them)
  contact.blit(s.img, 4, y); y += s.h + 4;
  if (name !== 'shot_card') manifest.push(`${name} ${s.w} ${s.h}`); if (NOTE[name]) manifest.push('#   ' + NOTE[name]);
  console.log(`${name} ${s.img.w}x${s.img.h}\n  ${s.boxes.join('\n  ')}`);
}
contact.scaled(4).save('contact.png');
if (deliver) fs.writeFileSync(`${ART}sheets_player.txt`, manifest.join('\n') + '\n');
// working look: the player strips at 8x
{ const z = new Img(260, 92); z.rect(0, 0, 260, 92, 0x2a0f1c); let yy = 4; for (const n of (process.env.ZOOM || 'player_idle,player_run').split(',')) { z.blit(sheets.get(n).img, 4, yy); yy += sheets.get(n).h + 4; } z.scaled(8).save('zoom.png'); }
