import { study, seq, row, sw, pick, slide, play, facts } from '../study.js';
import meshData from '../../generated/auger-meshes.json';

const meshes = meshData.map((data) => {
  const buf = Uint8Array.from(atob(data), (c) => c.charCodeAt(0)).buffer,
    head = new Uint32Array(buf, 0, 2);
  return { verts: new Float32Array(buf, 8, head[0] * 7), ids: new Uint16Array(buf, 8 + head[0] * 28, head[1]) };
});
const meshNames = ['2,544', '304', '21', '14'];
function auger(canvas, index, angle, wire, scale) {
  const { verts: v, ids } = meshes[index],
    t = (angle * Math.PI) / 180,
    cs = Math.cos(t),
    sn = Math.sin(t);
  const height = scale ? 64 : 424,
    width = scale ? 48 : 256;
  canvas.width = width;
  canvas.height = height;
  const ctx = canvas.getContext('2d'),
    im = ctx.createImageData(width, height),
    z = new Float32Array(width * height).fill(-99);
  const vs = [],
    zoom = height * 1.25;
  for (let k = 0; k < v.length; k += 7) {
    const x = cs * v[k] - sn * v[k + 1],
      y = sn * v[k] + cs * v[k + 1],
      h = v[k + 2] + 0.077,
      nx = cs * v[k + 3] - sn * v[k + 4],
      ny = sn * v[k + 3] + cs * v[k + 4],
      nz = v[k + 5];
    const mat = v[k + 6],
      bright = [0.58, 0.92, 1, 0.63, 0.52, 0.48, 0.7, 0.68, 0.49][mat] ?? 0.7;
    vs.push([
      width / 2 + zoom * x,
      height / 2 - zoom * (h * 0.969 + y * 0.247),
      h * 0.247 - y * 0.969,
      bright * (0.46 + 0.54 * Math.max(-nx * 0.48 - ny * 0.65 + nz * 0.58, 0)),
      mat,
    ]);
  }
  for (let i = 0; i < ids.length; i += 3) {
    const a = vs[ids[i]],
      b = vs[ids[i + 1]],
      c = vs[ids[i + 2]],
      u = b[0] - a[0],
      v0 = b[1] - a[1],
      w = c[0] - a[0],
      l = c[1] - a[1],
      D = u * l - v0 * w;
    if (Math.abs(D) < 0.0001) continue;
    const x1 = Math.max(0, Math.floor(Math.min(a[0], b[0], c[0]))),
      x2 = Math.min(width - 1, Math.ceil(Math.max(a[0], b[0], c[0]))),
      y1 = Math.max(0, Math.floor(Math.min(a[1], b[1], c[1]))),
      y2 = Math.min(height - 1, Math.ceil(Math.max(a[1], b[1], c[1])));
    const ab = Math.hypot(u, v0),
      ac = Math.hypot(w, l),
      bc = Math.hypot(w - u, l - v0);
    for (let y = y1; y <= y2; y++)
      for (let x = x1; x <= x2; x++) {
        const m = x + 0.5 - a[0],
          n = y + 0.5 - a[1],
          B = (m * l - n * w) / D,
          F = (u * n - v0 * m) / D,
          A = 1 - B - F;
        if (Math.min(A, B, F) < -1e-6) continue;
        const d = A * a[2] + B * b[2] + F * c[2],
          p = y * width + x;
        if (z[p] > d) continue;
        z[p] = d;
        const edge = wire && Math.min(A / bc, B / ac, F / ab) * Math.abs(D) < (scale ? 0.43 : 0.92);
        const lit = A * a[3] + B * b[3] + F * c[3];
        const rgb = edge ? [109, 228, 207] : wire ? [40, 80, 84] : [229 * lit, 238 * lit, 247 * lit];
        for (let j = 0; j < 3; j++) im.data[4 * p + j] = rgb[j];
        im.data[4 * p + 3] = 255;
      }
  }
  ctx.putImageData(im, 0, 0);
}

export default study(
  'How much geometry does the drill need?',
  'Rotate all four original meshes together. Compare the edge of the blade at map scale and in the close view.',
  { angle: 33, wire: 1, scale: 0 },
  (s) =>
    row(
      pick(s, 'scale', ['Close view', 'Map scale']),
      sw(s, 'wire', 'Wireframe'),
      play(s, 'angle', 360, 27, 'Rotate'),
    ) + row(slide(s, 'angle', 'Rotation', 0, 360, '°')),
  (s) => {
    const cells = seq(
      4,
      (i) =>
        `<figure class="mesh ${i === 1 ? 'chosen' : ''}"><div><canvas role="img" aria-label="${meshNames[i]} triangles" style="width:${s.scale ? '36px' : '100%'};max-height:225px;object-fit:contain"></canvas></div><figcaption><strong>${meshNames[i]}</strong> triangles<br>${['Original', 'Selected', 'Triangular shaft', 'Flat shaft'][i]}</figcaption></figure>`,
    );
    return [
      '<div class="meshes">' +
        cells +
        '</div>' +
        facts(
          ['Triangle reduction', '88%', 'g'],
          ['Selected mesh', '304 triangles', 'b'],
          ['Blade sections', '26', 'n'],
        ),
      s.scale
        ? 'At this illustrative map scale the first two silhouettes are close. The two simplest blades can disappear edge-on.'
        : 'The 304-triangle version keeps both faces and the outside edge. The last two use twelve triangles for the entire spiral and give it no thickness.',
      (stage) => stage.querySelectorAll('canvas').forEach((c, i) => auger(c, i, s.angle, s.wire, s.scale)),
    ];
  },
  'These are the four archived prototype meshes. The 304-triangle mesh matches the shipped model byte for byte. This viewer uses a simplified light and an orthographic projection. The original 100-drill measurements were 14.81% GPU use for separate 2,544-triangle meshes, 14.48% for the shared 304 and 14.06% for the shared 14. Both sharing and geometry changed. There was no reported 21-triangle measurement.',
);
