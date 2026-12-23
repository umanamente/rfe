// Runs one scene on a canvas: clock, camera and the game code. Works in a worker and on the page alike.
import { Renderer } from './engine.js';

let runtime;
/** Loads the machine code once. */
function game(base, renderer) {
  return runtime ??= (async () => {
    const { dotnet } = await import(new URL('_framework/dotnet.js', base).href);
    const { setModuleImports, getAssemblyExports, getConfig, runMain } = await dotnet.create();
    setModuleImports('player', {
      submit: view => renderer.submit(view.slice()),
      mesh: (...a) => renderer.mesh(...a), material: (...a) => renderer.material(...a), property: (...a) => renderer.property(...a),
    });
    await runMain();
    return (await getAssemblyExports(getConfig().mainAssemblyName)).Web.Player;
  })();
}

/** Width and height are in canvas pixels. Pointer places are parts of the canvas from 0 to 1. */
export async function stage(canvas, { base, width, height, onState = () => {}, transparent = false }) {
  const shaders = await (await fetch(new URL('shaders.json', base))).json();
  const file = async path => (await fetch(new URL(`textures/${path}`, base))).blob(), packs = new Map();
  // Pictures of the mod come in one file per folder.
  const picture = async path => {
    const cut = path.lastIndexOf('/'), folder = path.slice(0, cut), part = shaders.packs[folder]?.[path.slice(cut + 1)];
    if (!part) return file(path + '.webp');
    if (!packs.has(folder)) packs.set(folder, file(folder + '.pack.webp'));
    return (await packs.get(folder)).slice(part[0], part[0] + part[1], 'image/webp');
  };
  const renderer = new Renderer(canvas, shaders, picture, transparent);
  const player = await game(base, renderer);
  let name, view, size, center, playing = false, open = false, last = 0, next = 0, speed = 1;
  const read = () => Object.fromEntries(player.State().split('\n').map(l => l.split('=')).map(([k, v]) => [k, +v]));
  const fit = () => {
    if (!view) return;
    if (canvas.width !== width || canvas.height !== height) { canvas.width = width; canvas.height = height; }
    // Covers the panel: the scene never shows an edge of the map.
    const aspect = width / height;
    size = aspect > view.width / view.height ? { width: view.width, height: view.width / aspect } : { width: view.height * aspect, height: view.height };
    const spare = (view.width - size.width) / 2;
    center.x = Math.min(view.x + spare, Math.max(view.x - spare, center.x));
    renderer.camera(center.x, center.z, size.width, size.height);
    if (open && !playing) player.Frame(0);
  };
  // Moves the camera to another part of the scene. A paused scene shows it at once.
  let trip = null;
  const travel = seconds => {
    if (!trip) return;
    const { from } = trip;
    let { to, focus } = trip;
    // A camera that follows a machine asks where it is in every frame.
    if (to.follow) { const [x, z] = player.Focus().split(' ').map(Number); to = { ...to, x, z }; focus = x; }
    const t = trip.part = playing ? Math.min(1, trip.part + seconds / .6) : 1, k = t * t * (3 - 2 * t), mix = key => from[key] + (to[key] - from[key]) * k;
    view = { x: mix('x'), z: mix('z'), width: mix('width'), height: mix('height') };
    center = { x: from.at + (focus - from.at) * k, z: view.z };
    if (t === 1 && !to.follow) trip = null;
    fit();
  };
  const frame = time => {
    if (!playing) return;
    const seconds = Math.min(.1, (time - last) / 1000 || 0);
    last = time;
    travel(seconds);
    player.Frame(seconds);
    if (time > next) { next = time + 250; onState(read(), name); }
    requestAnimationFrame(frame);
  };
  const run = on => { on &&= open; if (on === playing) return; playing = on; if (on) { last = performance.now(); requestAnimationFrame(frame); } };
  return {
    async change({ scene, view: place, warm = 0, preload = /./ }) {
      run(open = false);
      shaders.textures.filter(t => preload.test(t)).forEach(t => renderer.texture(t));
      view = place;
      trip = null;
      center = { x: view.focus ?? view.x, z: view.z };
      renderer.reset();
      player.Start(name = scene);
      player.Skip(warm);
      player.Speed(speed);
      fit();
      player.Frame(0);
      await renderer.settled();
      player.Frame(0);
      open = true;
      onState(read(), name);
    },
    run,
    set: (name, value) => player.Set(name, +value),
    speed: value => player.Speed(speed = value),
    look(place) { trip = { from: { ...view, at: center.x }, to: place, focus: place.focus ?? place.x, part: 0 }; if (!playing) travel(0); },
    /** Moves a cropped view sideways, in cells. */
    pan: cells => { center.x += cells; fit(); },
    resize: (w, h) => { width = w; height = h; fit(); },
    pointer: (kind, x, y) => player.Pointer(kind, center.x + (x - .5) * size.width, center.z - (y - .5) * size.height),
    /** Draws one device of the open scene alone on a clear ground. */
    portrait(name) {
      const [x, z, side] = player.Place(name).split(' ').map(Number);
      renderer.camera(x, z, side, side);
      player.Portrait(name);
      return canvas.toDataURL();
    },
    skip: ticks => player.Skip(ticks),
    /** Draws a part of the open scene at once. */
    async picture(place) {
      player.Frame(0);
      await renderer.settled();
      renderer.camera(place.x, place.z, place.width, place.width * height / width);
      player.Frame(0);
      return canvas.toDataURL();
    },
    step: seconds => { run(false); player.Frame(seconds); return read(); },
  };
}
