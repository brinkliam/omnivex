// Every sound and icon the code asks for by name must exist: a wrong name is silent in the game.
//   node tools/quicktest/names.js      (from the project folder; about a second)
const fs = require('fs'), path = require('path');
const root = path.join(__dirname, '..', '..'), res = path.join(root, 'Assets/Omnivex/Resources');
const sounds = new Set(fs.readdirSync(path.join(res, 'Sfx')).filter(f => f.endsWith('.wav')).map(f => f.replace(/\.wav$/, '')));
for (const s of [...sounds]) sounds.add(s.replace(/_?\d+$/, ''));            // "leaf" plays leaf_1, leaf_2 or leaf_3
const icons = new Set(fs.readFileSync(path.join(res, 'UI/omx_icons.txt'), 'utf8').split('\n').map(l => l.split(' ')[0]).filter(Boolean));
const missing = {}; let asked = 0;
const miss = (what, name, file) => { (missing[what + ' ' + name] = missing[what + ' ' + name] || new Set()).add(file); };
(function walk(d) {
  for (const f of fs.readdirSync(d)) {
    const p = path.join(d, f);
    if (fs.statSync(p).isDirectory()) { walk(p); continue; }
    if (!f.endsWith('.cs')) continue;
    const s = fs.readFileSync(p, 'utf8'); let m;
    const snd = /(?:Audio\??\.(?:Play|At)\(|Sound = |sound: |Cry = |Voice = |Thud = )"([a-z_0-9]+)"(\s*\+)?/g;
    while (m = snd.exec(s)) { asked++; if (!m[2] && !sounds.has(m[1])) miss('sound', m[1], f); }
    const ico = /"((?:ui|k|w|b)_[a-z0-9_]+|(?:hero|boss)\d)"(\s*\+)?/g;
    while (m = ico.exec(s)) { if (/^b_(core)$|^b\d/.test(m[1])) continue; asked++; if (!m[2] && !icons.has(m[1])) miss('icon', m[1], f); }
  }
})(path.join(root, 'Assets/Omnivex/Game'));
const bad = Object.keys(missing);
for (const b of bad) console.log('MISSING ' + b + '  (' + [...missing[b]].join(', ') + ')');
console.log(asked + ' names checked, ' + bad.length + ' missing'); process.exit(bad.length ? 1 : 0);
