// node zoom.mjs <sheet,...> <out>: the named strips at 8x on dark wine, stacked (for close inspection)
import path from 'node:path'; import { fileURLToPath } from 'node:url'; import { Img } from './lib.mjs';
const HERE = path.dirname(fileURLToPath(import.meta.url)), ART = path.resolve(HERE, '../../Assets/Resources/Art');
const names = process.argv[2].split(','), SC = +(process.argv[4] || 8);
const im = names.map((n) => Img.load(path.join(ART, n + '.png')));
const o = new Img(Math.max(...im.map((i) => i.w)) * SC, im.reduce((a, i) => a + i.h * SC + 4, 0));
o.rect(0, 0, o.w, o.h, 0x2a0f1c); let y = 0;
for (const i of im) { for (let f = 0; f * i.h < i.w; f++) o.rect(f * i.h * SC, y, 1, i.h * SC, 0x4a2030); o.blit(i.scaled(SC), 0, y); y += i.h * SC + 4; }
o.save(process.argv[3]);
