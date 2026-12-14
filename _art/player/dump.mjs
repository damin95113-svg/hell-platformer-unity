// text dump of one frame: node dump.mjs <sheet> <frame>; each colour a letter, legend below
import { Img } from './lib.mjs';
const [name, f = '0'] = process.argv.slice(2), im = Img.load(`out/${name}.png`), h = im.h, w = name.includes('broker') ? 32 : 40;
const L = new Map(), abc = 'ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz';
for (let y = 0; y < h; y++) { let s = ''; for (let x = 0; x < w; x++) { const c = im.get(+f * w + x, y); if (c == null) { s += '.'; continue; } if (!L.has(c)) L.set(c, abc[L.size]); s += L.get(c); } console.log(s); }
console.log([...L].map(([c, k]) => `${k}=${c.toString(16).padStart(6, '0')}`).join(' '));
