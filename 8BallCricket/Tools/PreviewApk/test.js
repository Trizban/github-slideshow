// Plays the assets inside a built APK in Chromium with touch input, answering requests the way MainActivity does.
// Usage: node test.js <apk> <screenshot dir>     (needs Playwright with Chromium, and unzip)
const { execFileSync } = require('child_process'), fs = require('fs'), os = require('os'), path = require('path');
const { chromium } = require('playwright');
const [apk, shots] = process.argv.slice(2);
const dir = fs.mkdtempSync(path.join(os.tmpdir(), 'apk-'));
execFileSync('unzip', ['-q', apk, 'assets/*', '-d', dir]);
fs.mkdirSync(shots, { recursive: true });
const types = { '.html': 'text/html', '.js': 'text/javascript', '.json': 'application/json', '.wasm': 'application/wasm' };

(async () => {
  const browser = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader'] });
  const context = await browser.newContext({ viewport: { width: 360, height: 780 }, deviceScaleFactor: 1, hasTouch: true, isMobile: true });
  const page = await context.newPage();
  const errors = [];
  page.on('pageerror', e => errors.push(String(e)));
  page.on('console', m => m.type() === 'error' && errors.push(m.text()));
  await page.route('**/*', route => {
    const url = new URL(route.request().url());
    const file = path.join(dir, 'assets/www', url.pathname);
    if (url.origin !== 'https://game.invalid') { errors.push('network request: ' + url); return route.abort(); }
    if (!fs.existsSync(file)) return route.fulfill({ status: 404, body: '' });
    route.fulfill({ body: fs.readFileSync(file), contentType: types[path.extname(file)] || 'application/octet-stream' });
  });
  const started = Date.now();
  await page.goto('https://game.invalid/index.html');
  await page.waitForFunction('window.lastFrame || document.getElementById("load").textContent.includes("wrong")', null, { timeout: 30000 });
  if (!await page.evaluate('!!window.lastFrame')) { console.log(await page.textContent('#load'), errors); process.exit(1); }
  console.log('loaded in', Date.now() - started, 'ms');
  await page.waitForTimeout(300);
  await page.screenshot({ path: shots + '/1-intro.png' });

  const cdp = await context.newCDPSession(page);
  const touch = (type, x, y) => cdp.send('Input.dispatchTouchEvent', { type, touchPoints: type === 'touchEnd' ? [] : [{ x, y }] });
  await touch('touchStart', 180, 600); await touch('touchEnd');

  // The release itself is timed inside the page, because a slow software renderer makes outside timing unreliable.
  await page.evaluate(() => {
    const parts = 9, stride = 11;
    window.log = [];
    let swing = 0, down = false, seen = '';
    const fire = (type, x, y) => dispatchEvent(new PointerEvent(type, { pointerId: 7, clientX: x, clientY: y }));
    const hud = () => [...document.querySelectorAll('#ui div')].filter(d => d.style.display !== 'none' && d.textContent).map(d => d.textContent);
    const ballIndex = (window.lastFrame.length - parts) / stride - 1;
    let old = null;
    (function loop() {
      requestAnimationFrame(loop);
      const f = window.lastFrame, i = parts + ballIndex * stride, live = f[8] === 1, z = f[i + 3];
      const speed = old !== null && old > z ? 26 : 0; old = z;
      if (live && !down && speed && z > 10) { down = true; fire('pointerdown', 180, 560); const a = [0, 0.9, -0.8, 0.4][swing++ % 4]; window.aim = [180 + Math.sin(a) * 140, 560 - Math.cos(a) * 140]; fire('pointermove', ...window.aim); }
      if (down && z < 1.6 + 26 * 0.12) { down = false; fire('pointerup', ...window.aim); }
      const t = hud().join(' | ').replace(/\n/g, ' ');
      if (t !== seen) { seen = t; window.log.push(t); }
    })();
  });
  const until = async (re, name) => {
    await page.waitForFunction(r => window.log.some(t => new RegExp(r).test(t)), re, { timeout: 60000 });
    await page.screenshot({ path: `${shots}/${name}.png` });
  };
  await until('km/h', '2-delivery');
  await until('PERFECT|GOOD|EARLY|LATE', '3-shot');
  await until('RUN|FOUR|SIX|BOWLED|WIDE|NO BALL', '4-outcome');
  await until('TAP TO PLAY AGAIN', '5-result').catch(() => errors.push('match did not finish'));
  const log = await page.evaluate(() => window.log);
  console.log(log.filter(t => /RUN|FOUR|SIX|BOWLED|WIDE|NO BALL|AGAIN/.test(t)).join('\n'));
  console.log(errors.length ? 'ERRORS\n' + errors.join('\n') : 'no errors, no network requests');
  await browser.close();
  fs.rmSync(dir, { recursive: true });
  process.exit(errors.length ? 1 : 0);
})();
