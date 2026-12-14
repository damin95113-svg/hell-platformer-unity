// working look: node zoom.mjs <scale> <sheet>[:from-to] ...  -> zoom.png on dark wine
import { Img } from './lib.mjs';
const [s, ...names] = process.argv.slice(2);
const rows = names.map((n) => { const [name, r] = n.split(':'), im = Img.load(`out/${name}.png`), w = name === 'npc_broker' ? 32 : 40;
  const [a, b] = r ? r.split('-').map(Number) : [0, im.w / w - 1]; const o = new Img((b - a + 1) * w, im.h);
  for (let y = 0; y < im.h; y++) for (let x = 0; x < o.w; x++) { const c = im.get(a * w + x, y); if (c != null) o.set(x, y, c); } return o; });
const W = Math.max(...rows.map((r) => r.w)) + 8, H = rows.reduce((t, r) => t + r.h + 4, 4), z = new Img(W, H);
z.rect(0, 0, W, H, 0x2a0f1c); let y = 4; for (const r of rows) { z.blit(r, 4, y); y += r.h + 4; }
z.scaled(+s).save('zoom.png');
