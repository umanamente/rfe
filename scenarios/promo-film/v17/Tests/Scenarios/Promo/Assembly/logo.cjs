// node logo.cjs <folder with fNNNNNN.png> <first second> <count> <fps> <out folder> [browser]
// Draws the logo over the last pictures of the film. Several windows of an installed Chromium browser share the work.
const { spawn } = require('child_process'), fs = require('fs'), http = require('http'), os = require('os'), path = require('path');
const [dir, first, count, fps, out, chosen] = process.argv.slice(2);
const windows = Math.max(1, Math.min(6, Math.floor(os.cpus().length / 3)));
const browser = [chosen, process.env.ProgramFiles + '/Google/Chrome/Application/chrome.exe',
  process.env['ProgramFiles(x86)'] + '/Microsoft/Edge/Application/msedge.exe',
  process.env.ProgramFiles + '/Microsoft/Edge/Application/msedge.exe'].find(p => p && fs.existsSync(p));
if (!browser) throw new Error('Chrome or Edge is required');
fs.mkdirSync(out, { recursive: true });

const name = i => String(i).padStart(6, '0') + '.png';
const work = `<script>(async () => {
  const [w, n, t0, fps, all] = new URLSearchParams(location.search).get('part').split(',').map(Number);
  try {
    await load();
    for (let i = w; i < all; i += n) {
      const picture = new Image(); picture.src = '/f/' + i; await picture.decode();
      draw(t0 + i / fps, picture);
      await fetch('/g/' + i, { method: 'POST', body: await new Promise(done => c.toBlob(done, 'image/png')) });
    }
    await fetch('/done', { method: 'POST' });
  } catch (e) { await fetch('/failed', { method: 'POST', body: String(e && e.stack || e) }); }
})()</script>`;
const own = fs.mkdtempSync(path.join(os.tmpdir(), 'rfe-logo-'));
const running = [];
let finished = 0;

function stop(code) {
  for (const p of running) p.kill();
  server.close();
  setTimeout(() => {
    try { fs.rmSync(own, { recursive: true, force: true, maxRetries: 5 }); } catch { /* The browser may still close its profile. */ }
    process.exit(code);
  }, 1500);
}

const server = http.createServer((q, r) => {
  const url = q.url.split('?')[0], id = +url.slice(3);
  const send = (type, body) => { r.writeHead(200, { 'content-type': type }); r.end(body); };
  if (q.method === 'POST') {
    const parts = [];
    q.on('data', d => parts.push(d)).on('end', () => {
      const body = Buffer.concat(parts);
      if (url.startsWith('/g/')) fs.writeFileSync(path.join(out, 'g' + name(id)), body);
      send('text/plain', '');
      if (url === '/failed') { console.error(body.toString()); stop(1); }
      if (url === '/done' && ++finished === windows) stop(0);
    });
  } else if (url === '/') send('text/html', fs.readFileSync(path.join(__dirname, 'logo.html'), 'utf8') + work);
  else if (url === '/logo.svg') send('image/svg+xml', fs.readFileSync(path.join(__dirname, 'logo.svg')));
  else if (url.startsWith('/f/')) send('image/png', fs.readFileSync(path.join(dir, 'f' + name(id))));
  else { r.writeHead(404); r.end(); }
}).listen(0, '127.0.0.1', () => {
  for (let w = 0; w < windows; w++)
    running.push(spawn(browser, ['--headless=new', '--no-first-run', '--no-default-browser-check', '--disable-extensions', '--disable-sync',
      '--force-color-profile=srgb', '--user-data-dir=' + path.join(own, String(w)),
      `http://127.0.0.1:${server.address().port}/?part=${[w, windows, first, fps, count]}`], { stdio: 'ignore' }));
});
setTimeout(() => { console.error('The browser did not finish in ten minutes'); stop(1); }, 600000).unref();
