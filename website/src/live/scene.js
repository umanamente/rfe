// The page's side of a live scene: size, pointer and visibility of the canvas. The scene itself runs in a worker.

/** A worker that can draw, or null in a browser where only the page itself can. */
async function helper() {
  if (!HTMLCanvasElement.prototype.transferControlToOffscreen) return null;
  let worker;
  try {
    worker = new Worker(new URL('worker.js', import.meta.url), { type: 'module' });
    const works = await new Promise(done => {
      worker.onmessage = e => done(e.data.works);
      worker.onerror = () => done(false);
      setTimeout(done, 8000, false);
    });
    if (works) return worker;
  } catch {}
  worker?.terminate();
  return null;
}

async function connect(canvas, options) {
  const worker = await helper();
  if (!worker) {
    const { stage } = await import('./stage.js');
    return stage(canvas, options);
  }
  const waiting = new Map();
  let last = 0;
  worker.onmessage = ({ data: { id, error, state, scene } }) => {
    if (state) { options.onState(state, scene); return; }
    const call = waiting.get(id);
    waiting.delete(id);
    if (error) { if (call) call.reject(Error(error)); else console.error(error); } else call?.resolve();
  };
  const ask = (call, args, transfer) => new Promise((resolve, reject) => { waiting.set(++last, { resolve, reject }); worker.postMessage({ id: last, call, args }, transfer); });
  const surface = canvas.transferControlToOffscreen(), { onState, ...rest } = options;
  await ask('start', [surface, rest], [surface]);
  const tell = call => (...args) => worker.postMessage({ call, args });
  return { change: next => ask('change', [next]), ...Object.fromEntries(['run', 'set', 'speed', 'look', 'pan', 'resize', 'pointer'].map(name => [name, tell(name)])) };
}

export async function open(canvas, { base = new URL('./', document.baseURI), onState = () => {} }) {
  const measure = () => {
    const box = canvas.getBoundingClientRect(), ratio = Math.min(devicePixelRatio || 1, 2);
    return [Math.max(1, Math.round(box.width * ratio)), Math.max(1, Math.round(box.height * ratio))];
  };
  const [width, height] = measure();
  const scene = await connect(canvas, { base: base.href, width, height, onState });
  let shown = true, wanted = false;
  const run = () => scene.run(wanted && shown && !document.hidden);
  const point = (kind, e) => { const b = canvas.getBoundingClientRect(); scene.pointer(kind, (e.clientX - b.left) / b.width, (e.clientY - b.top) / b.height); };
  canvas.addEventListener('pointerdown', e => { try { canvas.setPointerCapture(e.pointerId); } catch {} point('down', e); });
  canvas.addEventListener('pointermove', e => { if (e.buttons) point('move', e); });
  canvas.addEventListener('pointerup', e => point('up', e));
  canvas.addEventListener('pointercancel', () => scene.pointer('cancel', 0, 0));
  new ResizeObserver(() => { if (canvas.offsetParent) scene.resize(...measure()); }).observe(canvas);
  new IntersectionObserver(([e]) => { shown = e.isIntersecting; run(); }).observe(canvas);
  document.addEventListener('visibilitychange', run);
  return {
    /** Opens a scene: its name, the visible part of the map, ticks to run ahead and the pictures to load first. */
    change: next => { wanted = false; run(); return scene.change(next); },
    set: scene.set, speed: scene.speed, look: scene.look, pan: scene.pan,
    play: () => { wanted = true; run(); },
    stop: () => { wanted = false; run(); },
  };
}
