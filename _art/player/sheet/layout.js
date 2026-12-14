// The sheet's cells, shared by the page (main.js) and the cutter (cut.mjs): one row per strip frame, exact px.
export const FRAME = { width: 540, height: 148 };
const row = (y, x0, list) => { let x = x0; const out = []; for (const [sheet, n, w, h] of list) for (let i = 0; i < n; i++) { out.push({ sheet, i, n, x, y, w, h }); x += w + 4; } return out; };
export const CELLS = [
  ...row(4, 4, [['player_idle', 4, 40, 40], ['player_run', 6, 40, 40], ['player_jump', 2, 40, 40]]),
  ...row(48, 4, [['player_dash', 2, 40, 40], ['player_hurt', 1, 40, 40], ['player_dead', 4, 40, 40], ['player_throw', 2, 40, 40]]),
  ...row(104, 4, [['npc_broker', 2, 32, 40]]),
  ...row(96, 84, [['npc_orobas', 2, 40, 48]]),
  ...row(100, 180, [['shot_card', 2, 10, 8]]),
];
