/** Serves the built site locally and starts Chrome. */
import { existsSync, readFileSync } from 'node:fs';
import { createServer } from 'node:http';
import { extname, join } from 'node:path';
import { chromium } from 'playwright-core';
import { config, posix, root, walk } from './lib.mjs';

const dist = join(root, 'dist');
const types = { '.html': 'text/html', '.js': 'text/javascript', '.css': 'text/css', '.json': 'application/json', '.svg': 'image/svg+xml', '.webp': 'image/webp', '.png': 'image/png', '.gif': 'image/gif', '.jpg': 'image/jpeg', '.mp4': 'video/mp4', '.wasm': 'application/wasm' };

export async function serve(files = new Set([...walk(dist)].map(f => posix(dist, f)))) {
  const server = createServer((request, response) => {
    let path = decodeURIComponent(new URL(request.url, 'http://x').pathname);
    path = path.startsWith(config.base + '/') ? path.slice(config.base.length + 1) : 'missing';
    if (path === '' || path.endsWith('/')) path += 'index.html';
    const found = files.has(path);
    response.writeHead(found ? 200 : 404, { 'content-type': types[extname(path)] ?? 'application/octet-stream' });
    response.end(found ? readFileSync(join(dist, path)) : 'Not found');
  });
  await new Promise(done => server.listen(0, '127.0.0.1', done));
  return { server, origin: `http://127.0.0.1:${server.address().port}${config.base}/` };
}

const executablePath = process.env.CHROME ?? ['/usr/bin/google-chrome', '/usr/bin/chromium'].find(existsSync);
export const software = ['--use-angle=swiftshader', '--enable-unsafe-swiftshader'];
export const launch = args => chromium.launch({ headless: true, ...(executablePath ? { executablePath } : { channel: 'chrome' }), args });
