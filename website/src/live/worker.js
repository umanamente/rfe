// Keeps the whole scene off the page's thread, so that loading, simulation and drawing never hold up scrolling and clicks.
import { stage } from './stage.js';

let scene;
addEventListener('message', async ({ data: { id, call, args } }) => {
  try {
    if (call === 'start') scene = await stage(args[0], { ...args[1], onState: (state, scene) => postMessage({ state, scene }) });
    else await scene[call](...args);
    if (id) postMessage({ id });
  } catch (error) { postMessage({ id, error: String(error?.stack ?? error) }); }
});
let works = false;
try { works = !!new OffscreenCanvas(1, 1).getContext('webgl2'); } catch {}
postMessage({ works });
