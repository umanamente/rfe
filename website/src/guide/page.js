import { pages } from './scenes.js';

const base = document.documentElement.dataset.base;
// The front page has a scene too, but its links lead to other pages.
const inGuide = document.querySelector('.shelf') !== null;

const $ = (s, root = document) => root.querySelector(s), all = (s, root = document) => [...root.querySelectorAll(s)];

let live, state = {}, time = 1;
const body = document.body, still = matchMedia('(prefers-reduced-motion: reduce)').matches;

const times = v => v.toLocaleString('en') + '×';
const words = { slaughter: { keep: v => v, speed: v => times(1 + +v) }, pullers: { speed: v => times(1 + 9 * v) }, drills: { speed: v => times(1 + 2 * v) }, harvest: { range: v => 1 + +v },
  workbenches: { range: v => 1 + +v }, assemblers: { speed: v => times(1 + +v) }, kitchen: { speed: v => times(1 + 2 * v) }, batteries: { flow: v => Math.abs(v) + ' kW' }, sprinklers: { amount: v => v, pace: v => v + ' h' }, cultivators: { hour: v => `${String(v).padStart(2, '0')}:00` }, drones: { range: v => `${1 + 2 * v} × ${1 + 2 * v}` }, hopper: { range: v => `${v} cells`, most: v => +v === 75 ? 'full stack' : v }, fuel: { level: v => `${v} units` }, lighting: { hour: v => `${String(Math.floor(v)).padStart(2, '0')}:${v % 1 ? '30' : '00'}` }, signs: { hour: v => `${String(Math.floor(v)).padStart(2, '0')}:${v % 1 ? '30' : '00'}` }, steles: { hour: v => `${String(Math.floor(v)).padStart(2, '0')}:${v % 1 ? '30' : '00'}` }, breakers: { level: v => v + '%' }, wagons: { engine: v => +v ? `Level ${v}` : 'Standard' }, refinery: { speed: v => times(1 + 2.5 * v) }, parts: { speed: v => times(1 + 3 * v) } };
const own = name => document.getElementById(body.dataset.page + '-' + name);
function set(name, value) {
  if (['upper', 'lower', 'add'].includes(name)) { live?.set(name, value); return; }
  state[name] = value;
  const input = own(name);
  if (input?.type === 'checkbox') input.checked = !!+value;
  else if (input) { input.value = value; $('output', input.parentElement).textContent = words[body.dataset.page][name](value); input.style.setProperty('--at', (value - input.min) / (input.max - input.min) * 100 + '%'); }
  all(`.desk .seg[data-name="${name}"] button`).forEach(b => b.setAttribute('aria-pressed', b.dataset.v === String(value)));
  if (!live) return;
  if (name === 'tool') {
    all('[data-item]').forEach(b => b.setAttribute('aria-pressed', value === 'item' + b.dataset.item));
    if (value.startsWith('belt')) { live.set('tier', value[4]); live.set('tool', 0); }
    else if (value.startsWith('item')) { live.set('good', value[4]); live.set('tool', 2); }
    else live.set('tool', value === 'erase' ? 1 : 3);
  } else if (name === 'look') live.look(pages[body.dataset.page].looks[value] ?? pages[body.dataset.page].view);
  else live.set(name, value / (input?.dataset.parts ?? 1));
}
const setTime = v => { time = v; live?.speed(v); all('[data-speed]').forEach(b => b.setAttribute('aria-pressed', +b.dataset.speed === v)); };

const number = v => Math.round(v).toLocaleString('en');
const power = v => v < 1e4 ? number(v) + ' W' : (v / 1000).toLocaleString('en', { maximumFractionDigits: 1 }) + ' kW';
const days = v => v.toFixed(1) + ' days';
const percent = v => number(v * 100) + '%';
const meters = {
  factory: s => [['Steel melted', number(s.steel)], ['Stacks in storage', s.stacks], ['Goods made', number(s.made)], ['Stored by drones', number(s.carried)], ['Power use', power(s.watts)]],
  slaughter: s => [['Upper pen', s.upper], ['Lower pen', s.lower], ['Processed', s.processed], ['Power use', power(s.watts)]],
  belts: s => [['On the belts', s.cargo], ['Delivered', number(s.delivered)], ['Waiting', s.jam], ['Power use', power(s.watts)]],
  harvest: s => [['Wool', number(s.wool)], ['Milk', number(s.milk)], ['Chemfuel', number(s.fuel)], ['Power use', power(s.watts)]],
  pullers: s => [['Moved', number(s.moved)], ['Carrying', s.busy], ['Turned off', s.off], ['Power use', power(s.watts)]],
  ports: s => [['Stacks stored', s.stacks], ['Taken in', number(s.received)], ['Handed out', number(s.given)], ['Power use', power(s.watts)]],
  drills: s => [['Stone', number(s.stone)], ['Ore', number(s.metal)], ['Slag', number(s.scrap)], ['Power use', power(s.watts)]],
  furnaces: s => [['Furnaces working', s.busy + ' of 3'], ['Batches done', s.batches], ['Steel', number(s.steel)], ['Power use', power(s.watts)]],
  workbenches: s => [['Machines working', s.busy + ' of 5'], ['Bills done', number(s.made)], ['Mk.I input cells', s.cells], ['Power use', power(s.watts)]],
  assemblers: s => [['Made', number(s.made)], ['Adaptive speed', percent(s.adaptive)], ['Overclocked speed', percent(s.overclocked)], ['Power use', power(s.watts)]],
  kitchen: s => [['Cookers working', s.busy + ' of 3'], ['Meals', number(s.meals)], ['Meals waiting', s.queue], ['Power use', power(s.watts)]],
  brewery: s => [['Meat', number(s.meat)], ['Leather', number(s.leather)], ['Beer', number(s.beer)], ['Power use', power(s.watts)]],
  batteries: s => [['Stored', number(s.stored) + ' kW·d'], [s.flow < 0 ? 'Consumption' : 'Generation', power(Math.abs(s.flow))], [s.flow < 0 ? 'Empty in' : 'Full in', s.flow ? days((s.flow < 0 ? s.stored : s.room) / Math.abs(s.flow) * 1000) : 'never'], ['Workshop', s.running ? 'working' : 'no power']],
  sprinklers: s => [['Time', `day ${1 + Math.floor(s.age)}, ${String(s.hour).padStart(2, '0')}:00`], ['Watered field', s.nearReady ? 'ripe in ' + days(s.nearReady) : percent(s.near)], ['Dry field', s.farReady ? 'ripe in ' + days(s.farReady) : percent(s.far)], ['Power use', power(s.watts)]],
  cultivators: s => [['Drones', s.sleep && !s.out ? 'asleep' : `${s.out} in the field, ${s.home} docked`], ['Cut by drones', number(s.byDrones)], ['Sent by the nano cultivator', number(s.byNano)], ['Power use', power(s.watts)]],
  drones: s => [['Drones', `${s.out} out, ${s.home} docked`], ['Goods hauled', number(s.hauled)], ['Spots cleaned', number(s.cleaned)], [s.rest ? 'Fishing drone rests' : 'Fish caught', s.rest ? `until ${String((Math.floor(s.hour) + 1) % 24).padStart(2, '0')}:00` : number(s.caught)], ['Power use', power(s.watts)]],
  fish: s => [['Freshwater farm', s.freshWorks ? 'growing fish' : 'waiting'], ['Saltwater farm', s.saltWorks ? 'growing fish' : 'waiting'], ['Fish', number(s.fresh + s.salt)], ['Power use', power(s.watts)]],
  hopper: s => [['On the hopper', number(s.held)], ['Collected', number(s.collected)], ['Chips made', number(s.made)], ['Hopper power', power(s.watts)]],
  crates: s => [['In wooden crates', `${s.wood} of 24 stacks`], ['In steel crates', `${s.steel} of 96 stacks`], ['In the chutes', number(s.chutes)], ['Taken out', number(s.taken)]],
  art: s => [['Sculptures', number(s.finished)], ['Stone blocks', number(s.blocks)], ['Current print', `${Math.round(100 * s.progress)}%`], ['Power', power(s.watts)]],
  fuel: s => [['Generators running', `${s.running} of 5`], ['Fuel burnt', number(Math.round(s.used))], ['Shots fired', number(s.shots)], ['Dispenser power', power(s.watts)]],
  research: s => [['Project', ['Improved wireless storage', 'Sealed battery banks', 'Intelligent assemblers', 'Networked construction wagons', 'Metal refining', 'Quantum intelligent assemblers', 'Advanced drone AI'][s.project]], ['Done', `${Math.round(100 * s.done)}%`], ['Terminal bonus', `+${s.bonus}%`], ['Research speed', `${Math.round(100 * s.speed)}%`], ['Power', power(s.watts)]],
  lighting: s => [['Lamps on', s.lamps], ['Power', power(s.watts)], ['Bright enough to work', `${Math.round(100 * s.bright)}% of the house`], ['Crops', s.rest ? 'Resting for the night' : `${s.grow} plants growing`]],
  floors: s => [['Concrete', number(s.concrete) + ' cells'], ['Striped tiles', number(s.striped) + ' cells'], ['Steel used', number(s.steel)]],
  signs: s => [['Signs', s.signs], ['Steel', s.steel], ['Silver', s.silver]],
  steles: s => [['Artist', s.at ? `Looks at ${['a covered work', 'a covered work', 'Pegasus', 'a covered work', 'a covered work', 'Ancient conveyor', 'Pegasus’s wing', 'Splitter'][s.at - 1]}` : 'On the way'], ['Meditation focus', s.focus ? `${Math.round(100 * s.focus)}%` : 'None'], ['Length of shadows', `${s.shadow.toFixed(1)} cells`]],
  breakers: s => [0, 1].flatMap(i => [[i ? 'Large grid' : 'Small grid', number(s['charge' + i]) + ' kW·d'], [i ? 'Breaker 300k' : 'Breaker 30k', ['', 'took the surge', 'was off', 'surge too large'][s['result' + i]] || (s['on' + i] ? 'ready' : 'tripped')]]),
  wagons: s => [['Wagon', ['Parked', 'Driving', 'Cutting a tree', 'Drones at work', 'No way there'][s.state]], ['Speed', `${s.speed.toFixed(1)} cells/s`], ['Cargo', `${s.cargo} of ${s.room}`], ['Chemfuel', `${s.fuel.toFixed(1)} of 20`], ['Walls built', number(s.built)]],
  recycler: s => [['Recyclers working', `${s.busy} of 3`], ['Steel', s.steel], ['Cloth', s.cloth], ['Power use', power(s.watts)]],
  refinery: s => [['Batch', s.works ? percent(s.left) : 'waiting'], ['Plasteel made', s.made], ['Speed', times(s.speed)], ['Power use', power(s.watts)]],
  parts: s => [['Components', s.components], ['Robotic arms', s.arms], ['Orders done', s.orders], ['Power use', power(s.watts)]],
};
function show(s) {
  $('#meters').innerHTML = meters[body.dataset.page](s).map(([k, v]) => `<div><span>${k}</span><b>${v}</b></div>`).join('');
  if ($('#repair')) $('#repair').hidden = !s.broken;
}

// The look of the machines stays when the reader opens another demo. This tab remembers it.
const PACK = 'rfe-pack', offered = b => !b.dataset.pack || b.dataset.demos.split(' ').includes(body.dataset.page);
let look = '', worn = '';
try { look = sessionStorage.getItem(PACK) ?? ''; } catch {}
const packs = () => all('[data-pack]');
/** Marks the chosen pack and hides those that change nothing in this demo. */
function choices(problem = '') {
  const here = packs().filter(offered);
  if (!packs().some(b => b.dataset.pack === look)) look = '';
  packs().forEach(b => { b.hidden = !here.includes(b); b.setAttribute('aria-pressed', b.dataset.pack === look); });
  $('.packs').hidden = here.length < 2;
  const chosen = here.find(b => b.dataset.pack && b.dataset.pack === look), credit = $('#credit');
  credit.textContent = problem || (chosen ? `By ${chosen.dataset.author}. ` : 'Changes only the look');
  if (chosen && !problem) credit.append(Object.assign(document.createElement('a'), { href: chosen.dataset.pageOf, textContent: 'See the pack' }));
}
/** Puts the chosen pack on the machines. A pack is loaded only when somebody chooses it. */
async function dress() {
  if (!live || worn === look) return;
  const wanted = look;
  $('.packs').setAttribute('aria-busy', 'true');
  try { await live.pack(wanted && `packs/${wanted}.pack`); worn = wanted; } catch (error) {
    console.warn(error);
    if (look === wanted) { look = worn; choices('The pack did not load. Try again.'); }
  }
  $('.packs').removeAttribute('aria-busy');
}

async function start() {
  const page = body.dataset.page, p = pages[page];
  if (!p || start.page === page && !start.again) return;
  start.again = false;
  start.page = page;
  const wait = $('#wait');
  wait.hidden = false;
  try {
    live ??= await (await import(/* @vite-ignore */ `${base}/live/scene.js`)).open($('#scene'), { base: new URL(`${base}/live/`, location), onState: (s, scene) => { if (scene === pages[body.dataset.page].scene) show(s); } /* the scene before can still report */ });
    await dress();
    await live.change(p);
    if (page !== body.dataset.page) return; // already on the way to another article
    Object.entries(p.defaults).forEach(([k, v]) => set(k, v));
    setTime(still ? 0 : time);
    live.play();
    wait.hidden = true;
  } catch (error) {
    console.error(error);
    wait.textContent = 'The scene did not start. It needs a browser with WebGL 2 and WebAssembly.';
  }
}
/** Shows the shelf entry of the open article. */
function mark() {
  all('[data-open]').forEach(a => a.classList.toggle('here', a.dataset.open === body.dataset.page));
  const row = $('.shelf'), here = $('.shelf .here');
  if (here) row.scrollLeft = here.offsetLeft - row.offsetLeft - 60;
  choices();
}
let busy = Promise.resolve();
// Every article is a page of its own. Moving between them swaps the text and keeps the running scene engine.
const texts = new Map();
async function text(page) {
  if (!texts.has(page)) {
    const response = await fetch(`${base}/guide/${page}/`);
    if (!response.ok) throw Error(`No article ${page}`);
    texts.set(page, new DOMParser().parseFromString(await response.text(), 'text/html'));
  }
  return texts.get(page);
}
let wanted = body.dataset.page;
async function go(page, push = true) {
  wanted = page;
  const url = `${base}/guide/${page}/`;
  let next;
  try { next = await text(page); } catch { location.href = url; return; }
  if (wanted !== page) return; // another article was chosen meanwhile
  if (push) history.pushState(null, '', url);
  body.dataset.page = page;
  document.title = next.title;
  for (const part of all('[data-part]')) part.replaceChildren(...[...$(`[data-part="${part.dataset.part}"]`, next).childNodes].map(n => document.importNode(n, true)));
  state = {};
  $('#wait').hidden = false;
  $('#meters').innerHTML = '';
  mark();
  if (push) scrollTo(0, 0);
  busy = busy.then(start);
}
const opened = () => /\/guide\/(\w+)\/$/.exec(location.pathname)?.[1];
addEventListener('popstate', () => { const page = opened(); if (page && page !== body.dataset.page) go(page, false); });

body.addEventListener('click', e => {
  const b = e.target.closest('button, a[data-open]');
  if (!b) return;
  if (b.dataset.open && inGuide) { if (e.ctrlKey || e.metaKey || e.shiftKey || e.button) return; e.preventDefault(); go(b.dataset.open); }
  else if (b.dataset.pack !== undefined) {
    look = b.dataset.pack;
    try { sessionStorage.setItem(PACK, look); } catch {}
    choices();
    busy = busy.then(dress);
  }
  else if (b.dataset.speed) setTime(+b.dataset.speed);
  else if (b.dataset.v) set(b.parentElement.dataset.name, b.dataset.v);
  else if (b.dataset.pen) set(b.dataset.pen, b.dataset.kind);
  else if (b.dataset.item) set('tool', 'item' + b.dataset.item);
  else if (b.dataset.do) {
    b.dataset.do.split(';').forEach(x => set(...x.split('=')));
    if (!time) setTime(1);
    const box = $('.screen').getBoundingClientRect();
    if (box.top < 0 || box.top > innerHeight * .6) $('.live').scrollIntoView({ behavior: still ? 'auto' : 'smooth', block: 'start' });
  }
  else if (b.id === 'repair') live?.set('repair', 1);
  else if (b.classList.contains('reset')) { start.again = true; busy = busy.then(start); }
  else if (b.id === 'left') live?.pan(-4);
  else if (b.id === 'right') live?.pan(4);
});
body.addEventListener('input', e => { const t = e.target, name = t.id.split('-')[1]; if (name in state) set(name, t.type === 'checkbox' ? +t.checked : t.value); });
mark();
busy = busy.then(start);
