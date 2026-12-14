// Shared by main.js (browser: where to paint each cell) and post.mjs (node: where to cut it).
// [name, cellW, cellH, frames, centrePivot, outline]
export const SHEETS = [
  // grand pass 2026-12-13: special-room monuments (chest = the vault reliquary; coffer = the old fight-reward chest)
  ['rift', 96, 144, 4, 0, 1], ['altar', 128, 112, 2, 0, 1], ['chest', 80, 72, 3, 0, 1], ['statue', 64, 112, 1, 0, 1],
  ['door', 56, 88, 3, 0, 1], ['stall', 144, 104, 1, 0, 1], ['chandelier', 96, 56, 4, 0, 1], ['circle', 144, 16, 4, 0, 1],
  ['dtable', 128, 28, 1, 0, 1], ['coffer', 32, 24, 3, 0, 1], ['brazier', 16, 32, 4, 0, 1], ['barrel', 16, 20, 1, 0, 1],
  ['sign', 16, 16, 8, 0, 1],
  ['pk_blood', 8, 8, 4, 1, 1], ['pk_soul', 12, 12, 2, 1, 1], ['pk_tarot', 16, 20, 2, 1, 1], ['pk_relic', 16, 16, 4, 1, 1],
  ['icon_relic', 16, 16, 12, 1, 1], ['icon_hell', 16, 16, 23, 1, 1], ['icon_curse', 16, 16, 15, 1, 1],
  ['ui_soul', 12, 12, 3, 1, 1], ['ui_blood', 10, 10, 1, 1, 1],
  ['shot_light', 8, 8, 2, 1, 1], ['shot_feather', 12, 6, 1, 1, 1], ['shot_lance', 24, 6, 1, 1, 1], ['shot_water', 10, 10, 2, 1, 1],
  ['shot_ring', 12, 12, 2, 1, 1], ['shot_shadow', 8, 8, 2, 1, 1], ['shot_card', 10, 8, 2, 1, 1], ['shot_enemy', 8, 8, 2, 1, 1],
  ['colossus', 160, 208, 5, 0, 1], // rift room: frames 0-3 crack shimmer loop, 4 sealed
  ['fx_slash', 48, 32, 3, 1, 0], ['fx_hit', 16, 16, 4, 1, 0], ['fx_boom', 32, 32, 5, 1, 0],
];
export const HELL_IDS = ['horn', 'ember', 'hoof', 'eye', 'wing', 'fang', 'tail', 'pouch', 'lamp', 'leash', 'chalice', 'die13',
  'twins', 'thorns', 'cloak', 'vamp', 'hourglass', 'archhorn', 'crown', 'maw', 'fallen', 'heart', 'receipt'];
export const CURSE_IDS = ['rust', 'shackle', 'hwing', 'crack', 'myopia', 'leak', 'tax', 'back', 'dizzy', 'shaky', 'dark',
  'thirteen', 'grudge', 'prey', 'fly'];
export const RELIC_IDS = ['light', 'feather', 'halo', 'lance', 'censer', 'bell', 'sword', 'cherub', 'water', 'shield', 'harp', 'trumpet'];
export const GAP = 3, AW = 820; // colossus strip is 5 x 160 + gaps

/** cells packed in shelves; frame f of sheet s sits at (s.x + f * (s.cw + GAP), s.y) */
export function layout() {
  let x = GAP, y = GAP, rowH = 0; const sheets = [];
  for (const [name, cw, ch, n, c, ol] of SHEETS) {
    const w = cw * n + GAP * (n - 1);
    if (x + w + GAP > AW) { x = GAP; y += rowH + GAP; rowH = 0; }
    sheets.push({ name, cw, ch, n, c, ol, x, y }); x += w + GAP; rowH = Math.max(rowH, ch);
  }
  return { w: AW, h: y + rowH + GAP, sheets };
}
