/** Pictures of the scenes for the catalog, and of working devices that have no such icon in the mod. Each one is drawn by its own code in its scene. */
import { existsSync, readFileSync } from 'node:fs';
import { createServer } from 'node:http';
import { extname, join } from 'node:path';
import sharp from 'sharp';
import { launch, software } from './browser.mjs';

const types = { '.js': 'text/javascript', '.json': 'application/json', '.wasm': 'application/wasm', '.webp': 'image/webp' };

/** Serves the folder of the scenes to a browser without a window. `work` gets a function that opens an empty page there. */
async function visit(folder, work) {
  const server = createServer((request, response) => {
    const path = new URL(request.url, 'http://x').pathname, file = join(folder, path);
    if (path === '/') return response.writeHead(200, { 'content-type': 'text/html' }).end('<!doctype html><canvas>');
    if (!existsSync(file)) return response.writeHead(404).end();
    response.writeHead(200, { 'content-type': types[extname(path)] ?? 'application/octet-stream' }).end(readFileSync(file));
  });
  await new Promise(done => server.listen(0, '127.0.0.1', done));
  const browser = await launch(software);
  try {
    return await work(async () => {
      const page = await browser.newPage();
      await page.goto(`http://127.0.0.1:${server.address().port}/`);
      return page;
    });
  } finally {
    await browser.close();
    server.close();
  }
}

/** What the mod says about packs that lie ready for the scenes, by their names. */
export const messages = (folder, packs) => visit(folder, async open => (await open()).evaluate(async packs => {
  const { stage } = await import('/stage.js'), live = await stage(document.querySelector('canvas'), { base: new URL('/', location), width: 64, height: 64 }), said = {};
  for (const id of packs) said[id] = await live.pack(`packs/${id}.pack`);
  return said;
}, packs));

/** `covers` names the scenes that get a picture. Returns the machines of every scene that a pack can change. */
export async function portraits(folder, scenes, pages, covers) {
  return visit(folder, async open => {
    const page = await open();
    const found = await page.evaluate(async scenes => {
      const { stage } = await import('/stage.js'), all = {};
      const live = await stage(document.querySelector('canvas'), { base: new URL('/', location), width: 640, height: 640, transparent: true });
      for (const [scene, names] of Object.entries(scenes)) {
        await live.change({ scene, view: { x: 13, z: 7, width: 13, height: 13 }, warm: 900 });
        for (const name of names) all[name] = live.portrait(name);
      }
      return all;
    }, scenes);
    // The C# runtime of a page draws on one canvas, so the opaque pictures take a page of their own.
    const other = await open();
    const views = await other.evaluate(async pages => {
      const { stage } = await import('/stage.js'), all = {};
      const live = await stage(document.querySelector('canvas'), { base: new URL('/', location), width: 960, height: 540 });
      for (const [id, { scene, view, warm, defaults, cover = {} }] of Object.entries(pages)) {
        await live.change({ scene, view, warm: 0 });
        for (const [name, value] of Object.entries(defaults)) live.set(name, value);
        live.skip(cover.warm ?? Math.max(warm, 600));
        all[id] = { machines: live.machines(), url: await live.picture({ x: view.focus ?? view.x, z: view.z, width: 15, ...cover }) };
      }
      return all;
    }, pages);
    for (const id of covers) {
      const { url } = views[id];
      const view = Buffer.from(url.split(',')[1], 'base64');
      await sharp(view).resize(640, 360).webp({ quality: 82 }).toFile(join(folder, 'scenes', id + '.webp'));
      await sharp(view).flatten().jpeg({ quality: 84 }).toFile(join(folder, 'scenes', id + '.jpg')); // for link previews, which do not all read WebP
    }
    for (const [name, url] of Object.entries(found)) await sharp(Buffer.from(url.split(',')[1], 'base64')).resize(320, 320).webp({ quality: 90, alphaQuality: 95 }).toFile(join(folder, 'devices', name + '.webp'));
    return Object.fromEntries(Object.entries(views).map(([id, { machines }]) => [id, machines]));
  });
}
