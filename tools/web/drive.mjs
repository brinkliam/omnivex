// Plays the web build in an invisible browser, one command after the other:
//   node tools/web/drive.mjs [--computer] [--size=915x412] [--dpr=1.5] [--site=https://...] [--root=Builds/Web]
// It then waits for lines in Logs/web/request.txt (write to request.tmp and rename it), runs them and answers in Logs/web/done.txt.
//   go [?query]   open the page and wait until the game is there (says how long that took)
//   tap x y       in parts of the picture (0..1)            hold x y s     a finger that stays
//   stick a s     push the stick towards a (0 up, 90 right) for s seconds; wander s   somewhere else every second, with a dash now and then
//   key F9        wait s        shot name        size w h [dpr]        fps s   how smooth the next s seconds are
//   listen s      what comes out of the loudspeaker while the finger wanders (listen s still: without it)
//   js text       log [n]  (with the seconds since the page was opened)       bad             quit
import fs from 'node:fs';
import path from 'node:path';
import { open, serve, sleep } from './phone.mjs';

const arg = (k, d) => (process.argv.find(a => a.startsWith('--' + k + '=')) || '').split('=').slice(1).join('=') || d, out = path.resolve('Logs/web'); fs.mkdirSync(out, { recursive: true });
const [w, h] = arg('size', '915x412').split('x').map(Number), mobile = !process.argv.includes('--computer'), own = arg('site', '') ? null : await serve(arg('root', 'Builds/Web')), site = arg('site', '') || own.site;
const p = await open({ width: w, height: h, dpr: +arg('dpr', mobile ? 1.5 : 1), mobile, shots: out }), ask = path.join(out, 'request.txt'), tell = path.join(out, 'done.txt');
fs.rmSync(ask, { force: true }); fs.writeFileSync(path.join(out, 'ready.txt'), new Date().toISOString()); console.log('ready', site);

async function stick(angle, s, dash = false) {
  const x = p.width * 0.30, y = p.height * 0.62, r = Math.min(p.width, p.height) * 0.17, a = angle * Math.PI / 180, tx = x + Math.sin(a) * r, ty = y - Math.cos(a) * r;
  if (!mobile) { const k = [['w', Math.cos(a) > 0.4], ['s', Math.cos(a) < -0.4], ['d', Math.sin(a) > 0.4], ['a', Math.sin(a) < -0.4]].filter(b => b[1]).map(b => b[0]);
    const put = type => Promise.all(k.map(c => p.send('Input.dispatchKeyEvent', { type, key: c, code: 'Key' + c.toUpperCase(), windowsVirtualKeyCode: c.toUpperCase().charCodeAt(0) }))); await put('keyDown'); await sleep(s * 1000); await put('keyUp'); if (dash) await p.key('Space'); return; }
  await p.touch('down', [[x, y]]); for (let i = 1; i <= 4; i++) { await sleep(16); await p.touch('move', [[x + (tx - x) * i / 4, y + (ty - y) * i / 4]]); }
  await sleep(s * 1000); if (dash) { const b = [p.width * 0.90, p.height * 0.82, 2]; await p.touch('down', [[tx, ty], b]); await sleep(80); await p.touch('up', [[tx, ty]]); }
  await p.touch('up', []);
}

async function run(line, say) {
  const [c, ...a] = line.trim().split(/\s+/), n = a.map(Number);
  switch (c) {
    case '': break;
    case 'go': { p.since = Date.now(); await p.go(site + (a[0] || '')); if (!await p.until('window.__T && __T.open', 120000)) say('the game never came'); else say('open after ' + (await p.js('__T.open')) + ' ms (code ready ' + (await p.js('__T.game')) + '), ' + (await p.js('__G.programs + " graphics programs, waited " + Math.round(__G.linkMs) + " ms for them"'))); break; }
    case 'tap': await p.tap(n[0] * p.width, n[1] * p.height); break;
    case 'hold': await p.tap(n[0] * p.width, n[1] * p.height, n[2] * 1000); break;
    case 'stick': await stick(n[0], n[1]); break;
    case 'wander': { const end = Date.now() + n[0] * 1000; let at = Math.random() * 360; while (Date.now() < end) { at += Math.random() * 160 - 80; await stick(at, 0.9, Math.random() < 0.25); } break; }
    case 'key': await p.key(a[0]); break;
    case 'wait': await sleep(n[0] * 1000); break;
    case 'shot': await p.shot(a[0]); break;
    case 'size': await p.size(n[0], n[1], n[2] || undefined); break;
    case 'fps': { const t = await p.now(); await sleep(n[0] * 1000); say(await p.pace(t, await p.now())); break; }
    case 'fpswander': { const t = await p.now(); await run('wander ' + n[0], say); say(await p.pace(t, await p.now())); break; }
    case 'listen': { const [heard] = await Promise.all([p.listen(n[0]), a[1] === 'still' ? 0 : run('wander ' + (n[0] - 1), say)]); say(heard); break; }
    case 'js': say(JSON.stringify(await p.js(line.trim().slice(3)))); break;
    case 'log': say(p.log.filter(l => l && !/sound which is not loaded/.test(l)).slice(-(n[0] || 20)).join('\n')); break;
    case 'bad': say(p.bad.length ? [...new Set(p.bad)].join('\n') : 'nothing bad'); break;
    default: say('unknown: ' + line);
  }
}

for (let over = false; !over;) {
  await sleep(150); if (!fs.existsSync(ask)) continue;
  let lines; try { lines = fs.readFileSync(ask, 'utf8').split('\n'); fs.rmSync(ask); } catch { continue; }
  const said = [], say = t => said.push(t);
  for (const l of lines) { if (l.trim() === 'quit') { over = true; break; } try { await run(l, say); } catch (e) { say('! ' + l.trim() + ': ' + e.message); if (/browser is gone/.test(e.message)) over = true; } }
  fs.writeFileSync(tell + '.tmp', (said.join('\n') || 'ok') + '\n'); fs.renameSync(tell + '.tmp', tell);
}
await p.close(); own?.close(); fs.rmSync(path.join(out, 'ready.txt'), { force: true }); console.log('closed'); process.exit(0);
