import { fmt, rect, dot, path, seq, svg, text } from './study.js';
import pictures from '../generated/study-images.json';
import floor from '../../../assets/artwork/decisions/transit-ground.png';
import drone from '../../../assets/artwork/decisions/transit-drone.png';
import station from '../../../assets/artwork/decisions/transit-station.png';
import wall from 'rfe-pack-studio/art/Scenery/Wall.svg';
import { beltPosition, paths, returnFlight, measurements } from './positions.mjs';
import '../styles/processors.css';

const chapter = (id, number, title, hint, content, detail) => {
  const panel = document.getElementById(id);
  const fallback = panel.parentElement.nextElementSibling;
  const table = fallback?.matches('.diagram-fallback') ? fallback.querySelector('table') : null;
  panel.innerHTML = `<span class="eyeline">${number} &nbsp; / &nbsp; ${id === 'timings' ? 'Measured in RimWorld' : 'Worked example'}</span>
    <h3 id="${id}-heading">${title}</h3>
    <p class="intro-lab">${hint}</p>${content}
    <p class="outcome"></p>
    <div class="lab-tools">
      <details><summary>How this works</summary><p>${detail}</p></details>
      <button class="reset" type="button">↻ Reset</button>
    </div>`;
  if (table) {
    const raw = document.createElement('details');
    raw.innerHTML = `<summary>${id === 'timings' ? 'All measurements' : 'Exact positions'}</summary>`;
    const scroll = document.createElement('div');
    scroll.className = 'raw-values';
    scroll.tabIndex = 0;
    scroll.append(table);
    raw.append(scroll);
    panel.append(raw);
    fallback.hidden = true;
  }
  panel.hidden = false;
  return panel;
};

const button = (key, label) => `<button type="button" data-value="${key}">${label}</button>`;
const buttons = (label, pairs) =>
  `<div class="switch-row" role="group" aria-label="${label}">${pairs.map((p) => button(...p)).join('')}</div>`;
const select = (root, value) =>
  root
    .querySelectorAll('[data-value]')
    .forEach((b) => b.setAttribute('aria-pressed', String(b.dataset.value === String(value))));
const onChoice = (root, fn) =>
  root.querySelectorAll('[data-value]').forEach((b) => (b.onclick = () => fn(b.dataset.value)));
const range = (label, step) => `<div class="lab-track">
  <button type="button" class="play primary">Play</button>
  <input type="range" min="0" step="${step}" aria-label="${label}">
  <output></output></div>`;

// The animation runs in slow motion. A manual step always stops playback.
// Keep controls mounted so keyboard focus and a pointer on the slider survive updates.
function player(root, start, end, unitsPerSecond, label, draw) {
  const slider = root.querySelector('input');
  const play = root.querySelector('.play');
  let frame = 0,
    position = start;
  function pause() {
    cancelAnimationFrame(frame);
    frame = 0;
    play.textContent = position === end() ? 'Replay' : 'Play';
  }
  function render(value) {
    slider.max = end();
    slider.value = value;
    position = +slider.value;
    const msg = label(position);
    root.querySelector('output').textContent = msg;
    slider.setAttribute('aria-valuetext', msg);
    draw(position);
    if (position === end()) pause();
  }
  function set(value) {
    render(value);
    pause();
  }
  slider.oninput = () => set(+slider.value);
  play.onclick = () => {
    if (frame) return pause();
    if (position === end()) render(0);
    const from = position,
      clock = performance.now();
    play.textContent = 'Pause';
    let last = 0;
    function step(now) {
      if (now - last >= 30) {
        last = now;
        render(from + ((now - clock) * unitsPerSecond) / 1000);
      }
      if (position < end()) frame = requestAnimationFrame(step);
    }
    frame = requestAnimationFrame(step);
  };
  new IntersectionObserver(([e]) => {
    if (!e.isIntersecting) pause();
  }).observe(root);
  document.addEventListener('visibilitychange', () => {
    if (document.hidden) pause();
  });
  set(start);
  return set;
}

const sectionName = (i) => 'ABC'[i];

// The Mk.III strip comes from the live conveyor scene. Its markings have a
// separate clock (BeltClock at normal speed). Only the load uses time / 13.
const track = (count) => `<div class="steel-track" style="--sections:${count}" aria-hidden="true">
  <div class="belt-surface"></div>${seq(count - 1, (i) => `<i style="left:${((i + 1) * 100) / count}%"></i>`)}
  <div class="load"><span></span></div></div>`;

function positionTrack(el, t, centre) {
  el.style.setProperty('--at', centre - 10);
  el.style.setProperty('--phase', ((t / 60) * 0.30 * 4) % 1);
}

function belt() {
  const board = (colour, label) => `<div class="flight-pane ${colour}">
    <small>${label}</small><strong></strong>
    <div class="section-labels" aria-hidden="true"><span>A</span><span>B</span><span>C</span></div>
    ${track(3)}
    <div class="belt-note"></div></div>`;
  const root = chapter(
    'belt',
    '01',
    'Which section has the steel?',
    'Press Play to watch in slow motion, or drag the slider. The white pointers mark the same stack in both views.',
    `<div class="scene"><div class="flights">${board('b', 'CPU · Game rules')}${board('g', 'GPU · On screen')}</div></div>` +
      range('Time of the picture in ticks', 0.1) +
      buttons('Jump to a picture', [
        [0, 'Start'],
        [6.5, 'Cross the line'],
        [10, 'Tick 10'],
        [12.5, 'Between ticks'],
        [13, 'Tick 13'],
        [26, 'Tick 26'],
      ]),
    'One tick is one step of game time. The CPU view uses the middle of a section to show who holds the steel. There’s no loose steel on the floor there. The GPU view follows the moving picture. In the table, A starts at 10 on the map and B starts at 11. Between ticks shows how the game can be half a step ahead of the picture.',
  );
  const [cpu, gpu] = root.querySelectorAll('.flight-pane');
  function show(pane, t, centre, status, caption) {
    positionTrack(pane.querySelector('.steel-track'), t, centre);
    pane.querySelector('strong').textContent = status;
    pane.querySelector('.belt-note').textContent = caption;
  }
  const seek = player(
    root,
    10,
    () => 26,
    3.5,
    (t) => 'Tick ' + fmt(t),
    (t) => {
      const s = beltPosition(t),
        id = sectionName(s.owner);
      const over = sectionName(Math.floor(s.x) - 10);
      const edge = Number.isInteger(s.x);
      show(cpu, t, s.centre, `Held by ${id}`, `Game tick ${s.tick}`);
      show(gpu, t, s.x, edge ? 'On the line' : `Over ${over}`, `Picture at tick ${fmt(t)}`);
      const next = sectionName(s.owner + 1);
      root.querySelector('.outcome').textContent =
        s.tick % 13 === 0 && t < s.tick
          ? `The game has finished tick ${s.tick}. ${id} already holds the stack. The picture is just catching up to the centre of ${id}.`
          : t === 0
            ? 'A holds the steel. The picture starts at its centre.'
            : t % 13 === 0
              ? `${id} has accepted the steel. Both views now put it in the same place.`
              : edge
                ? `The picture is halfway across. ${id} still holds the steel.`
                : over !== id
                  ? `You can see the steel over ${over}, but ${over} is still empty. ${id} will hand it over on tick ${(s.owner + 1) * 13}.`
                  : `${id} holds the steel. It will pass it to ${next} on tick ${(s.owner + 1) * 13}.`;
      select(root, t);
    },
  );
  onChoice(root, (v) => seek(+v));
  root.querySelector('.reset').onclick = () => seek(10);
}

const cell = (p) => '(' + p.join(', ') + ')';
// Astro supplies image metadata. A standalone Vite build supplies a URL.
const tile = (url, x, y, size) =>
  `<image x="${x - size / 2}" y="${y - size / 2}" width="${size}" height="${size}" href="${url.src ?? url}"/>`;

function flightMap(route, data, gpu) {
  const X = (x) => 53 + (x - 3) * 80,
    Y = (z) => 54 + (2 - z) * 80;
  const [x, z] = data.current;
  let a = '';
  for (let i = 3; i <= 5; i++) {
    a += text(X(i), 198, i, 'n', 15);
    for (let j = 1; j <= 2; j++) {
      a += tile(floor, X(i), Y(j), 80);
      a += rect(X(i) - 40, Y(j) - 40, 80, 80, 'none', 0, '#28333188', 1);
    }
  }
  if (route === 'wall') {
    a += tile(wall, X(4), Y(2), 80);
    a += rect(108, 41, 50, 25, '#f8f9f5', 4) + text(133, 59, 'Wall', 'd', 14);
  }
  const points = paths[route].map(([px, pz], i) => (i ? 'L' : 'M') + X(px) + ' ' + Y(pz)).join(' ');
  a += path(points, '#21333490', 5) + path(points, 'w', 2.5, true);
  a += tile(station, X(5), Y(2), 76);
  if (gpu) {
    const px = X(data.centre[0] - 0.5),
      py = Y(data.centre[1] - 0.5);
    a += dot(px, py + 5, 26, '#25343133') + tile(drone, px, py, 74);
  } else {
    if (!data.arrived) a += dot(X(data.next[0]), Y(data.next[1]), 10, 'w', 'b', 3);
    a += dot(X(x), Y(z), 16, 'b', 'w', 3) + dot(X(x), Y(z), 5, 'w');
  }
  a += text(268, 59, '2', 'n', 15) + text(268, 139, '1', 'n', 15);
  return svg(205, a, gpu ? 'Position of the returning drone' : 'Blue dot for the current square and a ring for the next one', 282);
}

function flight() {
  const root = chapter(
    'flight',
    '02',
    'A drone on its way home',
    'The blue dot marks the drone’s square. The ring marks the next one. The white hatch at the top right is home. Try both routes.',
    buttons('Route', [
      ['wall', 'Around a wall'],
      ['clear', 'Direct route'],
    ]) +
      '<div class="scene"></div>' +
      range('Distance along the route in steps', 0.01) +
      '<div class="switch-row"><button type="button" class="step-back">Previous square</button><button type="button" class="step-forward">Next square</button></div>',
    'On this map the first number counts squares to the right and the second counts up. A square with the address (3, 1) has its centre at (3.5, 1.5). Move three quarters of a square to the right and the picture reaches (4.25, 1.5). Each step here takes the same time. Switching routes keeps the same share of the trip complete.',
  );
  let key = 'wall',
    progress = 1.75;
  const end = () => paths[key].length - 1;
  const seek = player(
    root,
    progress,
    end,
    0.55,
    (v) => `${v.toFixed(2)} / ${end()}`,
    (value) => {
      progress = value;
      const data = returnFlight(paths[key], value);
      const pct = Math.round(data.fraction * 100);
      const left = data.arrived ? 'At the station' : `${cell(data.current)} → ${cell(data.next)}`;
      const right = cell(data.centre.map((n) => n.toFixed(2)));
      const title = (mode, name, colour) =>
        `<div class="flight-pane ${colour}"><small>${mode}</small><strong>${name}</strong>${flightMap(key, data, colour === 'g')}</div>`;
      root.querySelector('.scene').innerHTML =
        `<div class="flights">${title('CPU · Game rules', left, 'b')}${title('GPU · On screen', right, 'g')}</div>
      <div class="progress-line"><span>${data.arrived ? 'Route complete' : 'Current step'}</span><div><i style="width:${data.arrived ? 100 : pct}%"></i></div><b>${data.arrived ? 100 : pct}%</b></div>`;
      root.querySelector('.step-back').disabled = value === 0;
      root.querySelector('.step-forward').disabled = data.arrived;
      root.querySelector('.outcome').textContent = data.arrived
        ? 'The drone has reached the station. It can now land.'
        : `The game places the drone in square ${cell(data.current)}. On screen it’s ${pct}% of the way to ${cell(data.next)}. ${key === 'wall' ? 'This path takes four steps around the wall.' : 'The clear path takes two steps.'}`;
      select(root, key);
    },
  );
  onChoice(root, (v) => {
    const fraction = progress / end();
    key = v;
    seek(fraction * end());
  });
  root.querySelector('.step-back').onclick = () => seek(Math.ceil(progress) - 1);
  root.querySelector('.step-forward').onclick = () => seek(Math.floor(progress) + 1);
  root.querySelector('.reset').onclick = () => {
    key = 'wall';
    seek(1.75);
  };
}

function clocks(rows) {
  const root = chapter(
    'clocks',
    '03',
    'How far does the steel move in one picture?',
    'Pick a frame rate. Step through the pictures with the arrows. Each example lasts a tenth of a second at normal speed.',
    buttons('Frames per second', [
      [30, '30 FPS'],
      [60, '60 FPS'],
      [120, '120 FPS'],
      [240, '240 FPS'],
    ]) +
      `<div class="scene"><div class="time-grid">
        ${track(2)}
        <div class="frame-buttons">
          <button type="button" class="earlier" aria-label="Previous picture">←</button>
          <span aria-live="polite"></span>
          <button type="button" class="later" aria-label="Next picture">→</button>
        </div>
        <div class="clock-end"><span>0 ms</span><span>50 ms</span><span>100 ms</span></div>
        <div class="bands"></div></div>
        <div class="times-sum"></div></div>` +
      buttons('Number of loads', rows.map((row, i) => [i, fmt(row.loads) + ' loads'])),
    'One second is 1,000 milliseconds (ms). The blue row shows six steps of game time. Each green mark is a new picture. Here the game keeps up with all 60 ticks per second. The total below counts how often loads appear in one second. The CPU can send many loads to the graphics card together.',
  );
  const [rates, loads] = root.querySelectorAll('.switch-row');
  const earlier = root.querySelector('.earlier');
  const later = root.querySelector('.later');
  let fps = 120, row = 2, frame = 1;
  function render() {
    const count = rows[row].loads,
      frames = fps / 10;
    const time = (frame * 60) / fps;
    const position = beltPosition(time);
    positionTrack(root.querySelector('.steel-track'), time, position.x);
    earlier.disabled = frame === 1;
    later.disabled = frame === frames;
    root.querySelector('.frame-buttons span').textContent = `Picture ${frame} of ${frames}`;
    const band = (n, c, active) => `<div class="time-band ${c}">${seq(n, (i) => `<i class="${i + 1 === active ? 'current' : ''}"></i>`)}</div>`;
    root.querySelector('.bands').innerHTML =
      `<strong>CPU · 6 game ticks</strong>${band(6, 'b', position.tick)}
       <strong>Screen · ${frames} pictures</strong>${band(frames, 'g', frame)}`;
    root.querySelector('.times-sum').innerHTML =
      `<span>${fmt(count)} loads × ${fps} pictures</span><b>${fmt(count * fps)}</b><span>times a load appears in one second</span>`;
    root.querySelector('.outcome').textContent =
      (fps < 60
        ? 'The steel moves two ticks’ worth between pictures.'
        : fps === 60
          ? 'There is one picture per tick.'
          : `There are ${fps / 60} pictures per tick. Each shows a smaller movement.`) +
      ' A still hands the steel to B on tick 13.';
    select(rates, fps);
    select(loads, row);
  }
  earlier.onclick = () => { frame--; render(); };
  later.onclick = () => { frame++; render(); };
  onChoice(rates, (v) => {
    frame = 1;
    fps = +v;
    render();
  });
  onChoice(loads, (v) => {
    row = +v;
    render();
  });
  root.querySelector('.reset').onclick = () => {
    fps = 120;
    row = 2;
    frame = 1;
    render();
  };
  render();
}

function timings(rows) {
  const root = chapter(
    'timings',
    '04',
    'What changed on the test map?',
    'Choose a test map. The CPU and GPU bars use the same millisecond scale on every map.',
    `<div class="scene">
      <img class="map-shot" width="1600" height="1024" loading="lazy" alt="">
      <div class="map-controls">
        ${buttons('Visible sections', rows.map((r, i) => [i, fmt(r.belts) + ' belts']))}
        <div class="measure-cap" aria-live="polite"></div>
      </div>
      <div class="measure-plots"></div>
    </div>`,
    'A millisecond (ms) is a thousandth of a second. We timed the CPU work of drawing the map and its moving objects, and the GPU work of drawing the whole picture. We measured 300 pictures twice at each size. The two processors can work at the same time.',
  );
  // Keep both axes fixed across map changes. CPU and GPU share one millisecond axis.
  const timeMax = Math.ceil(Math.max(...rows.flatMap(({ cpu, gpu }) => [...cpu, ...gpu])));
  const fpsMax = Math.ceil(Math.max(...rows.flatMap(({ fps }) => fps)) / 50) * 50;
  function chart(title, caption, max, step, places, series) {
    const ticks = seq(max / step + 1, (i) => `<span style="left:${100 * i * step / max}%">${i * step}</span>`);
    const groups = series.map(([label, statistic, values]) => `
      <div class="measure-group">
        <div class="measure-label"><strong>${label}</strong><small>${statistic}</small></div>
        ${values.map((v, i) => `<div class="measure-row ${i ? 'g' : 'n'}">
          <span>${i ? 'Revised' : 'Earlier'}</span>
          <div><i style="width:${100 * v / max}%"></i></div>
          <b>${v.toFixed(places)}</b>
        </div>`).join('')}
      </div>`).join('');
    return `<div class="measure" style="--division:${100 * step / max}%">
      <div><strong>${title}</strong><span>${caption}</span></div>
      <div class="measure-axis" aria-hidden="true"><div>${ticks}</div></div>${groups}
    </div>`;
  }
  function render(i) {
    const { belts, loads, cpu, gpu, fps } = rows[i];
    const map = root.querySelector('.map-shot');
    map.alt = `RimWorld test map with ${fmt(belts)} conveyor sections in loops`;
    map.src = pictures['gpu14-' + belts];
    root.querySelector('.measure-cap').textContent = `${fmt(belts)} sections · ${fmt(loads)} loads in view`;
    root.querySelector('.measure-plots').innerHTML =
      chart('Drawing time per frame', 'Milliseconds (ms) · lower is better', timeMax, 1, 3, [
        ['CPU', 'Median', cpu],
        ['GPU', 'Average', gpu],
      ]) +
      chart('Frame rate', 'Frames per second · higher is better', fpsMax, 50, 1, [
        ['FPS', 'Average', fps],
      ]);
    const delta = fps[1] - fps[0];
    root.querySelector('.outcome').textContent =
      `The measured CPU work fell by ${(cpu[0] - cpu[1]).toFixed(3)} ms per frame. Average GPU time rose by ${(gpu[1] - gpu[0]).toFixed(3)} ms. ` +
      (i === 0
        ? 'Both versions were close to the 240 FPS limit.'
        : i === 1
          ? 'The change in frame rate was less than one frame per second.'
          : `The scene averaged ${delta.toFixed(1)} extra frames per second. The separate test of game ticks showed no clear gain.`);
    select(root, i);
  }
  onChoice(root, (v) => render(+v));
  root.querySelector('.reset').onclick = () => render(2);
  render(2);
}

// Reuse the Markdown measurements in both diagrams. Leave the source tables alone
// when JavaScript is off.
const source = document.getElementById('timings').parentElement.nextElementSibling;
const rows = measurements(
  [...source.querySelectorAll('tbody tr')].map((tr) => [...tr.cells].map((c) => c.textContent)),
);
belt();
flight();
clocks(rows);
timings(rows);
document.querySelector('.processor-demo:target')?.scrollIntoView({ behavior: 'instant' });
