// tiny exact-replace helper for main.js: node ed.mjs <<< JSON [[old,new],...]
import fs from 'node:fs';
const f = 'sheet/main.js'; let s = fs.readFileSync(f, 'utf8');
for (const [a, b] of JSON.parse(fs.readFileSync(0, 'utf8'))) { if (s.split(a).length !== 2) { console.error('NOT UNIQUE/FOUND: ' + a.slice(0, 60)); process.exit(1); } s = s.replace(a, () => b); }
fs.writeFileSync(f, s);
