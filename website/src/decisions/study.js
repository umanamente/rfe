import '../styles/studies.css';
import assets from '../generated/study-images.json';

export const fmt = (n) => n.toLocaleString('en-US', { maximumFractionDigits: 2 });
export const C = {
  b: '#167da5',
  g: '#208361',
  a: '#b76b15',
  n: '#587571',
  r: '#be5436',
  d: '#153536',
  w: '#fffefa',
  l: '#c6d8cf',
};
export const wash = { b: '#e3f2fb', g: '#e4f5e9', a: '#ffefdb', n: '#eef3f0', r: '#feeae1', w: C.w };
const hue = (c) => C[c] || c;
export const clamp = (v, a, b) => Math.max(a, Math.min(b, v));
export const seq = (n, f) => Array.from({ length: n }, (_, i) => f(i)).join('');
export const row = (...items) => '<div class="row">' + items.join('') + '</div>';
export const group = (label, items) => row('<span class="label">' + label + '</span>', items);
export const btn = (k, msg, primary = false, disabled = false) =>
  `<button class="${primary ? 'primary' : ''}" type="button" data-do="${k}" ${disabled ? 'disabled' : ''}>${msg}</button>`;
export const sw = (s, k, msg) =>
  `<button type="button" data-key="${k}" data-val="${+!s[k]}" aria-pressed="${!!s[k]}">${msg}</button>`;
export const pick = (s, k, opts) =>
  `<div class="buttons">${opts.map((o, i) => `<button type="button" data-key="${k}" data-val="${i}" aria-pressed="${s[k] === i}">${o}</button>`).join('')}</div>`;
export const select = (s, k, label, opts) =>
  `<label class="inline">${label}<select data-key="${k}">${opts.map((o, i) => `<option value="${i}" ${s[k] === i ? 'selected' : ''}>${o}</option>`).join('')}</select></label>`;
export const slide = (s, k, label, min, max, unit = '', step = 1) =>
  `<label class="meter">${label}<input type="range" min="${min}" max="${max}" step="${step}" value="${s[k]}" data-key="${k}" aria-label="${label}" data-unit="${unit}"><output>${fmt(s[k]) + unit}</output></label>`;
export const play = (s, key, end, ms, label = 'Play') =>
  `<button type="button" class="primary" data-play="${key}" data-end="${end}" data-label="${label}" data-ms="${ms}">${s.play ? 'Pause' : s[key] >= end ? 'Replay' : label}</button>`;
export const facts = (...items) =>
  '<div class="facts">' +
  items
    .map(
      ([label, value, t = 'n']) => `<div class="fact ${t}"><small>${label}</small><strong>${value}</strong></div>`,
    )
    .join('') +
  '</div>';
export const flow = (...items) =>
  '<div class="flow">' +
  items
    .map(
      ([tag, title, txt, t = 'n']) =>
        `<div class="box ${t}"><span class="tag">${tag}</span><strong>${title}</strong><small>${txt}</small></div>`,
    )
    .join('') +
  '</div>';
export const cap = (l, r = '') => `<div class="cap"><span>${l}</span><span>${r}</span></div>`;
export const paper = (s) => '<div class="paper">' + s + '</div>';
export const bar = (name, fraction, msg, t) =>
  `<div class="linebar ${t}"><span>${name}</span><div class="track"><i style="width:${100 * clamp(fraction, 0, 1)}%"></i></div><b>${msg}</b></div>`;
export const table = (head, rows) =>
  '<table><thead><tr>' +
  head.map((k) => '<th>' + k + '</th>').join('') +
  '</tr></thead><tbody>' +
  rows.map((r) => '<tr>' + r.map((c) => '<td>' + c + '</td>').join('') + '</tr>').join('') +
  '</tbody></table>';
export const svg = (h, s, label = 'Illustration', w = 580) =>
  `<svg class="study-plot" viewBox="0 0 ${w} ${h}" role="img" aria-label="${label}">${s}</svg>`;
export const rect = (x, y, w, h, c = 'n', r = 6, stroke = 'none', width = 1) =>
  `<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="${r}" fill="${wash[c] || c}" stroke="${hue(stroke)}" stroke-width="${width}"/>`;
export const line = (x, y, X, Y, c = 'n', w = 2, dash = false, arrow = false) =>
  path(`M${x} ${y} L${X} ${Y}`, c, w, dash, arrow);
export const path = (d, c = 'n', w = 2, dash = false, arrow = false, fill = 'none') =>
  `<path d="${d}" stroke="${hue(c)}" stroke-width="${w}" fill="${fill}" stroke-linecap="round" stroke-linejoin="round" ${dash ? 'stroke-dasharray="6 6"' : ''} ${arrow ? 'marker-end="url(#study-arrow)"' : ''}/>`;
export const text = (x, y, msg, c = 'd', size = 17, anchor = 'middle', bold = 500) =>
  `<text x="${x}" y="${y}" font-size="${size}" fill="${hue(c)}" text-anchor="${anchor}" font-weight="${bold}">${msg}</text>`;
export const dot = (x, y, r, c = 'b', stroke = 'none', w = 1) =>
  `<circle cx="${x}" cy="${y}" r="${r}" fill="${hue(c)}" stroke="${hue(stroke)}" stroke-width="${w}"/>`;
const at = (x, y, s, k = 1, angle = 0) =>
  `<g transform="translate(${x} ${y}) scale(${k}) rotate(${angle})">${s}</g>`;
export const icon = (name, x, y, size) =>
  `<image x="${x - size / 2}" y="${y - size / 2}" width="${size}" height="${size}" href="${assets[name]}"/>`;
export const crate = (x, y, c = 'a', k = 1) =>
  at(
    x,
    y,
    rect(-16, -15, 32, 30, c, 4, c, 2) +
      path('M-11 -10L11 10M11 -10L-11 10', c, 2) +
      rect(-4, -14, 8, 8, hue(c), 1),
    k,
  );
export const steel = (x, y, k = 1) =>
  at(
    x,
    y,
    seq(3, (i) => rect(-17 + i * 2, -7 - i * 6, 34, 10, ['#839aa5', '#9eb8c4', '#c4d8dc'][i], 2, '#476774', 1.6)) +
      line(-9, -17, -9, -10, 'w', 2),
    k,
  );
export const person = (x, y, c = 'b') =>
  at(
    x,
    y,
    dot(0, 0, 18, 'w', c, 1.8) + dot(0, -5, 6, c) + path('M-10 9Q-9 1 0 1T10 9Z', c, 1, false, false, hue(c)),
  );
export const store = (x, y, c = 'b') =>
  at(
    x,
    y,
    rect(-29, -25, 58, 50, c, 6, c, 2) +
      seq(3, (i) => rect(-21, -18 + i * 13, 42, 9, 'w', 2, c) + dot(14, -13.5 + i * 13, 2, c)),
  );
export const port = (x, y, c = 'g') =>
  at(x, y, rect(-20, -20, 40, 40, c, 6, c, 2) + rect(-13, -13, 26, 26, 'w', 4, c) + path('M-7 -3L0 4L7 -3', c, 3));
export const drone = (x, y, c = 'b', k = 1) =>
  at(
    x,
    y,
    path('M-14 -11L14 11M14 -11L-14 11', c, 3) +
      seq(4, (i) => dot(i % 2 ? 15 : -15, i < 2 ? -12 : 12, 6, 'w', c, 2)) +
      rect(-9, -10, 18, 20, c, 5, c, 2) +
      dot(0, 0, 3, c),
    k,
  );
export const flag = (x, y, t, c = 'b', w = 102) =>
  rect(x - w / 2, y - 17, w, 34, c, 6, c) + text(x, y + 6, t, c, 17, 'middle', 610);
export const dotline = (x, y, X, Y, c) => line(x, y, X, Y, c, 2, true, true);
const between = (x, y, t) => x + (y - x) * clamp(t, 0, 1);
export const grid = (x, y, w, h) => rect(x, y, w, h, 'url(#study-grid)', 7, 'l');
export const trail = (points, t) => {
  const p = clamp(t, 0, 1) * (points.length - 1),
    i = Math.min(points.length - 2, Math.floor(p));
  return [0, 1].map((j) => between(points[i][j], points[i + 1][j], p - i));
};

// Only the current article loads its simulation. A draw returns the scene, the explanation
// and, for the drill, a paint callback. Range inputs keep their focus and pointer capture.
export function study(title, prompt, init, controls, draw, tech, event) {
  return function mount(root) {
    const state = () => structuredClone(init);
    let s = state(),
      timer = 0;
    const node = document.createElement('section');
    node.className = 'study';
    node.setAttribute('aria-labelledby', 'study-title');
    node.innerHTML = `<svg width="0" height="0" aria-hidden="true" style="position:absolute"><defs>
<pattern id="study-grid" width="28" height="28" patternUnits="userSpaceOnUse"><path d="M28 0H0V28" stroke="#dce6e2" stroke-width="1.2" fill="none"/></pattern>
<marker id="study-arrow" markerWidth="7" markerHeight="7" refX="5.6" refY="3.5" orient="auto"><path d="M0 0 6 3.5 0 7" stroke="context-stroke" fill="none" stroke-width="1.15"/></marker>
</defs></svg><h3 id="study-title">${title}</h3><p class="prompt">${prompt}</p><div class="controls"></div><div class="stage"></div><p class="note"></p><div class="tools"><details><summary>Technical detail</summary><p>${tech}</p></details><button type="button" class="reset">↻ Reset</button></div>`;
    const q = (k) => node.querySelector(k),
      panel = q('.controls'),
      stage = q('.stage');
    function stop() {
      clearInterval(timer);
      s.play = false;
    }
    function render(update = true) {
      if (update) {
        const i = [...panel.querySelectorAll('button,select,input')].indexOf(document.activeElement);
        panel.innerHTML = controls(s);
        if (i >= 0) panel.querySelectorAll('button,select,input')[i]?.focus({ preventScroll: true });
      } else {
        for (const e of panel.querySelectorAll('.buttons button[data-key]'))
          e.setAttribute('aria-pressed', String(s[e.dataset.key] === +e.dataset.val));
        for (const e of panel.querySelectorAll('input')) {
          e.value = s[e.dataset.key];
          e.nextElementSibling.textContent = fmt(s[e.dataset.key]) + e.dataset.unit;
        }
        const b = panel.querySelector('[data-play]');
        if (b && !s.play) b.textContent = s[b.dataset.play] >= +b.dataset.end ? 'Replay' : b.dataset.label;
      }
      const [img, note, after] = draw(s);
      stage.innerHTML = img;
      q('.note').textContent = note;
      after?.(stage);
    }
    function update(k, v, full = true) {
      if (s.play) stop();
      const old = s[k];
      if (v !== undefined) s[k] = v;
      event?.(s, k, v, old);
      render(full);
    }
    panel.oninput = (e) => {
      if (e.target.matches('input')) update(e.target.dataset.key, +e.target.value, false);
    };
    panel.onchange = (e) => {
      if (e.target.matches('select')) update(e.target.dataset.key, +e.target.value);
    };
    panel.onclick = (e) => {
      const b = e.target.closest('button');
      if (!b) return;
      const { key, val, play: prop, end, ms, do: action } = b.dataset;
      if (prop) {
        if (s.play) {
          stop();
          render();
          return;
        }
        if (s[prop] >= +end) s[prop] = 0;
        s.play = true;
        render();
        const delta = +(panel.querySelector('input[data-key="' + prop + '"]')?.step || 1);
        timer = setInterval(() => {
          s[prop] = Math.min(+end, Math.round((s[prop] + delta) * 1000) / 1000);
          if (s[prop] >= +end) {
            stop();
            render();
          } else render(false);
        }, +ms);
      } else if (action) update(action);
      else if (key) update(key, +val);
    };
    q('.reset').onclick = () => {
      stop();
      s = state();
      render();
    };

    render();
    root.replaceChildren(node);
    root.hidden = false;
    if (location.hash === '#' + root.id) root.scrollIntoView({ behavior: 'instant' });
    if (panel.querySelector('[data-play]')) {
      const pause = () => {
        if (s.play) {
          stop();
          render();
        }
      };
      new IntersectionObserver(([entry]) => {
        if (!entry.isIntersecting) pause();
      }).observe(root);
      document.addEventListener('visibilitychange', () => {
        if (document.hidden) pause();
      });
    }
  };
}
