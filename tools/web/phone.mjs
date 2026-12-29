// A phone that nobody has to look at: an invisible Edge with an empty profile of its own, driven through its debugging port.
// It runs at full speed whether or not a window shows it (a hidden browser pane draws about two pictures a second, so its numbers mean nothing),
// and it is a first visit every time. The idea and most of the code come from God of Accidents (tools/web/phone.mjs there). OMX_BROWSER names another browser.
import { spawn } from 'node:child_process';
import fs from 'node:fs';
import http from 'node:http';
import os from 'node:os';
import path from 'node:path';

const EDGE = process.env.OMX_BROWSER || 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe';
const PHONE = 'Mozilla/5.0 (Linux; Android 14; moto g) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/130.0.0.0 Mobile Safari/537.36';
export const sleep = ms => new Promise(r => setTimeout(r, ms));

/** The finished build with the same headers as web/vercel.json, so that the browser unpacks the files as it does on the real site. */
export async function serve(root) {
  root = path.resolve(root); const TYPES = { '.html': 'text/html; charset=utf-8', '.js': 'application/javascript', '.json': 'application/json', '.jpg': 'image/jpeg', '.png': 'image/png', '.ttf': 'font/ttf', '.ico': 'image/x-icon' };
  const server = http.createServer((q, a) => {
    const name = decodeURIComponent(q.url.split('?')[0]), file = path.join(root, name.endsWith('/') ? name + 'index.html' : name);
    if (!file.startsWith(root) || !fs.existsSync(file) || fs.statSync(file).isDirectory()) { a.writeHead(404); a.end(); return; }
    const packed = file.endsWith('.unityweb'), type = file.includes('.wasm') ? 'application/wasm' : file.includes('.framework.js') ? TYPES['.js'] : TYPES[path.extname(file)] || 'application/octet-stream';
    a.writeHead(200, { 'Content-Type': type, 'Content-Length': fs.statSync(file).size, 'Cache-Control': 'no-store', ...(packed ? { 'Content-Encoding': 'br' } : {}) });
    fs.createReadStream(file).pipe(a);
  }).listen(0, '127.0.0.1');
  await new Promise(r => server.once('listening', r));
  return { site: `http://127.0.0.1:${server.address().port}/`, close: () => { server.closeAllConnections?.(); server.close(); } };
}

// runs in the page before anything else: which callbacks drew a picture, when, and how long they took
const SPY = `(() => {
  const F = window.__F = []; let draws = 0, tris = 0; window.__G = { programs: 0, linkMs: 0 };
  const G = WebGL2RenderingContext.prototype, count = (k, at, many) => { const o = G[k]; G[k] = function (...a) { draws++; if (a[0] === 4) tris += a[at] * (many ? a[many] : 1) / 3; return o.apply(this, a); }; };
  count('drawElements', 1); count('drawElementsInstanced', 1, 4); count('drawArrays', 2); count('drawArraysInstanced', 2, 3);
  const link = G.linkProgram; G.linkProgram = function (p) { __G.programs++; return link.call(this, p); };
  const ask = G.getProgramParameter; G.getProgramParameter = function (p, k) { const t = performance.now(), r = ask.call(this, p, k); __G.linkMs += performance.now() - t; return r; };
  const watch = f => function (...a) { const d = draws, n = tris, t = performance.now(); try { return f.apply(this, a); } finally { if (draws > d) F.push([t, performance.now() - t, draws - d, tris - n]); if (F.length > 40000) F.splice(0, 20000); } };
  const raf = window.requestAnimationFrame.bind(window), later = window.setTimeout.bind(window);
  window.requestAnimationFrame = f => raf(watch(f));
  window.setTimeout = (f, ms, ...a) => later(typeof f === 'function' ? watch(f) : f, ms, ...a);
  // an ear: everything that goes to the loudspeaker also goes past a meter
  const join = AudioNode.prototype.connect; AudioNode.prototype.connect = function (to, ...a) {
    if (to instanceof AudioDestinationNode) { const c = this.context; if (!c.__ear) { c.__ear = c.createAnalyser(); c.__ear.fftSize = 2048; window.__EAR = c.__ear; } join.call(this, c.__ear); }
    return join.call(this, to, ...a); };
  window.__T = {}; const mark = k => { if (!__T[k]) __T[k] = Math.round(performance.now()); };
  const iv = setInterval(() => { if (window.unityInstance) mark('game'); if (window.__T.game && !document.getElementById('loading')) { mark('open'); clearInterval(iv); } }, 20);
})()`;

// Windows sometimes holds on to a profile for a while after its browser is gone: what is still there a day later goes now
function sweep() {
  for (const name of fs.readdirSync(os.tmpdir())) {
    const dir = path.join(os.tmpdir(), name);
    try { if (name.startsWith('omx-phone-') && Date.now() - fs.statSync(dir).mtimeMs > 864e5) fs.rmSync(dir, { recursive: true, force: true }); } catch { }
  }
}

export async function open({ width = 915, height = 412, dpr = 2.625, mobile = true, shots = '.' } = {}) {
  sweep(); fs.mkdirSync(shots, { recursive: true });
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), 'omx-phone-')), portFile = path.join(dir, 'DevToolsActivePort');
  const child = spawn(EDGE, ['--headless=new', '--remote-debugging-port=0', `--user-data-dir=${dir}`, '--no-first-run', '--no-default-browser-check', '--disable-sync',
    '--disable-extensions', '--disable-component-update', '--disable-background-networking', '--mute-audio', '--autoplay-policy=no-user-gesture-required', '--hide-scrollbars', `--window-size=${width},${height}`, 'about:blank'], { stdio: 'ignore' });
  for (let i = 0; i < 150 && !(fs.existsSync(portFile) && fs.readFileSync(portFile, 'utf8').includes('\n')); i++) await sleep(100);
  const port = fs.readFileSync(portFile, 'utf8').split('\n')[0].trim();
  const page = (await (await fetch(`http://127.0.0.1:${port}/json/list`)).json()).find(t => t.type === 'page');
  const ws = new WebSocket(page.webSocketDebuggerUrl);
  await new Promise((ok, no) => { ws.onopen = ok; ws.onerror = no; });
  let id = 0, p = null; const waiting = new Map(), log = [], bad = [];
  ws.onmessage = m => {
    const d = JSON.parse(m.data);
    if (d.id) { const w = waiting.get(d.id); waiting.delete(d.id); d.error ? w.no(new Error(d.error.message)) : w.ok(d.result); return; }
    if (d.method === 'Runtime.consoleAPICalled') {
      const text = d.params.args.map(a => a.value ?? a.description ?? '').join(' ').trim(); log.push(((d.params.timestamp - (p?.since || d.params.timestamp)) / 1000).toFixed(1) + ' s  ' + text);
      if (d.params.type === 'error' || d.params.type === 'warning') bad.push(d.params.type + ': ' + text.slice(0, 300));
    }
    if (d.method === 'Runtime.exceptionThrown') bad.push('exception: ' + (d.params.exceptionDetails.exception?.description || d.params.exceptionDetails.text).slice(0, 400));
  };
  ws.onclose = () => { for (const w of waiting.values()) w.no(new Error('the browser is gone')); waiting.clear(); };
  const gone = new Promise(r => child.once('exit', r));
  const send = (method, params = {}) => new Promise((ok, no) => { waiting.set(++id, { ok, no }); ws.send(JSON.stringify({ id, method, params })); });
  await send('Page.enable'); await send('Runtime.enable');
  p = {
    log, bad, send, dir, width, height,
    async size(w, h, scale = dpr) { p.width = w; p.height = h; await send('Emulation.setDeviceMetricsOverride', { width: w, height: h, deviceScaleFactor: scale, mobile }); },
    async go(url) { await send('Page.navigate', { url }); await sleep(300); },
    async js(text) { const r = await send('Runtime.evaluate', { expression: text, awaitPromise: true, returnByValue: true }); if (r.exceptionDetails) throw new Error(r.exceptionDetails.exception?.description || r.exceptionDetails.text); return r.result.value; },
    /** Puts fingers down, moves or lifts them: a list of [x, y, id]. */
    async touch(type, points) { await send('Input.dispatchTouchEvent', { type: { down: 'touchStart', move: 'touchMove', up: 'touchEnd' }[type], touchPoints: points.map(([x, y, n = 1]) => ({ x, y, id: n })) }); },
    async tap(x, y, hold = 70) {
      if (mobile) { await p.touch('down', [[x, y]]); await sleep(hold); await p.touch('up', []); }
      else { await send('Input.dispatchMouseEvent', { type: 'mouseMoved', x, y }); await sleep(30); await send('Input.dispatchMouseEvent', { type: 'mousePressed', x, y, button: 'left', clickCount: 1 }); await sleep(hold); await send('Input.dispatchMouseEvent', { type: 'mouseReleased', x, y, button: 'left', clickCount: 1 }); }
    },
    async key(name) {
      const code = { F6: 117, F7: 118, F8: 119, F9: 120, F10: 121, Escape: 27, Space: 32 }[name] || name.toUpperCase().charCodeAt(0);
      for (const type of ['keyDown', 'keyUp']) { await send('Input.dispatchKeyEvent', { type, key: name === 'Space' ? ' ' : name, code: name.length === 1 ? 'Key' + name.toUpperCase() : name, windowsVirtualKeyCode: code, nativeVirtualKeyCode: code }); await sleep(60); }
    },
    async shot(name) { const r = await send('Page.captureScreenshot', { format: 'jpeg', quality: 84 }); fs.writeFileSync(path.join(shots, name + '.jpg'), Buffer.from(r.data, 'base64')); return name; },
    async until(text, max = 60000) { const end = Date.now() + max; while (Date.now() < end) { if (await p.js(text)) return true; await sleep(100); } return false; },
    now: () => p.js('performance.now()'),
    /** How evenly the pictures came between two moments (ms since the page began), and what was in them. */
    async pace(from, to) {
      return p.js(`(() => { const f = __F.filter(x => x[0] >= ${from} && x[0] < ${to}); if (f.length < 3) return 'only ' + f.length + ' pictures';
        const q = (a, k) => a.slice().sort((x, y) => x - y)[Math.min(a.length - 1, Math.floor(a.length * k))], gap = f.slice(1).map((x, i) => x[0] - f[i][0]), work = f.map(x => x[1]);
        return (f.length / ((${to} - ${from}) / 1000)).toFixed(1) + ' a second; between two: median ' + q(gap, .5).toFixed(1) + ', one in 20 ' + q(gap, .95).toFixed(1) + ', worst ' + q(gap, 1).toFixed(0) + ' ms; work: median ' + q(work, .5).toFixed(1) + ', worst ' + q(work, 1).toFixed(0)
          + ' ms; draws ' + q(f.map(x => x[2]), .5) + ', triangles ' + Math.round(q(f.map(x => x[3]), .5) / 1000) + 'k'; })()`);
    },
    /** What the loudspeaker got in the next seconds: loudness now and then, and the loudest moment. */
    async listen(s) {
      return p.js(`(async () => { if (!window.__EAR) return 'no sound at all'; const b = new Float32Array(2048), v = []; let top = 0; const end = performance.now() + ${s * 1000};
        while (performance.now() < end) { __EAR.getFloatTimeDomainData(b); let q = 0; for (const x of b) { q += x * x; top = Math.max(top, Math.abs(x)); } v.push(Math.sqrt(q / b.length)); await new Promise(r => setTimeout(r, 40)); }
        const db = x => x > 0 ? (20 * Math.log10(x)).toFixed(0) : '-inf', q = k => v.slice().sort((x, y) => x - y)[Math.floor((v.length - 1) * k)];
        return 'sound ' + __EAR.context.state + ': usual ' + db(q(.5)) + ' dB, quiet ' + db(q(.1)) + ', loud ' + db(q(.95)) + ', peak ' + db(top) + (top >= 1 ? ' (CLIPS)' : ''); })()`);
    },
    // closed the proper way, then its profile goes too
    async close() { try { await send('Browser.close'); } catch { } await Promise.race([gone, sleep(6000)]); child.kill(); await sleep(300); try { fs.rmSync(dir, { recursive: true, force: true, maxRetries: 5, retryDelay: 300 }); } catch { } },
  };
  await p.size(width, height);
  if (mobile) { await send('Emulation.setUserAgentOverride', { userAgent: PHONE, platform: 'Linux armv8l' }); await send('Emulation.setTouchEmulationEnabled', { enabled: true, maxTouchPoints: 5 }); }
  await send('Page.addScriptToEvaluateOnNewDocument', { source: SPY });
  return p;
}
