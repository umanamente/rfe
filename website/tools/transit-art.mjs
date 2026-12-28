// Run "node tools/transit-art.mjs" after building the site with the desired mod revision.
// These are stills from the live scenes. The article only needs the pictures, not WebAssembly.
import { writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { launch, software, serve } from './browser.mjs';
import { root } from './lib.mjs';

const { server, origin } = await serve();
let browser;
try {
  browser = await launch(software);
  const page = await browser.newPage();
  await page.goto(origin + 'decisions/');
  const images = await page.evaluate(async (base) => {
    const { Renderer } = await import(base + 'engine.js');
    const { stage } = await import(base + 'stage.js');
    // Isolate the layers on this offscreen canvas. Keep the mod's meshes and shaders intact.
    const draw = Renderer.prototype.draw;
    let include = () => true;
    Renderer.prototype.draw = function (objects) {
      draw.call(this, objects.filter(include), []);
    };
    const canvas = document.createElement('canvas');
    const game = await stage(canvas, { base, width: 256, height: 256, transparent: true });
    const capture = async (x, z, layer) => {
      include = layer;
      const image = await game.picture({ x, z, width: 1 });
      const gl = canvas.getContext('webgl2');
      const pixel = new Uint8Array(4);
      gl.readPixels(canvas.width / 2, canvas.height / 2, 1, 1, gl.RGBA, gl.UNSIGNED_BYTE, pixel);
      if (!pixel[3]) throw Error(`Missing subject at (${x}, ${z}). Check the live scene layout.`);
      return image;
    };
    // Straight eastbound Mk.III strip in BeltScene, before the first delivery.
    const view = { x: 1.5, z: 2.5, width: 1, height: 1 };
    await game.change({ scene: 'conveyors', view, preload: /Belts|Steel/ });
    const mk3 = await capture(1.5, 2.5, (d) => d.count > 1);
    // At tick 125 the shop hatch is closed and an empty drone is over the workshop floor.
    include = () => true;
    await game.change({ scene: 'drones', view, warm: 125, preload: /Drones/ });
    const station = await capture(5.5, 6.5, () => true);
    const drone = await capture(3.5, 4.5, (d) => d.m.textures._MainTex === 'Common/DroneModule' && !d.values._Load);
    game.resize(164, 164);
    const ground = await capture(5.5, 5.5, (d) => !d.m.textures._MainTex);
    return { mk3, station, drone, ground };
  }, origin + 'live/');
  for (const [name, image] of Object.entries(images)) {
    const file = join(root, '../assets/artwork/decisions', `transit-${name}.png`);
    writeFileSync(file, Buffer.from(image.split(',')[1], 'base64'));
  }
} finally {
  await browser?.close();
  server.close();
}
