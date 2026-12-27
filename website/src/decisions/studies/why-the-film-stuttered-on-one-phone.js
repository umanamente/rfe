import {
  study,
  fmt,
  seq,
  row,
  pick,
  slide,
  play,
  cap,
  paper,
  bar,
  svg,
  rect,
  path,
  text,
  dot,
  grid,
} from '../study.js';

export default study(
  'Why did one phone drop frames?',
  'Move the camera along the same horizontal route with and without a vertical drift. Compare the two still-map tests.',
  { wave: 1, t: 26 },
  (s) =>
    row(
      pick(s, 'wave', ['Straight', 'Vertical drift']),
      play(s, 't', 100, 65, 'Pan'),
      slide(s, 't', 'Progress', 0, 100, '%'),
    ),
  (s) => {
    const y = (t) => 97 + (s.wave ? Math.sin(4 * Math.PI * t) * 25 : 0),
      t = s.t / 100;
    let a =
      grid(2, 3, 576, 184) +
      seq(
        7,
        (i) =>
          rect(22 + i * 81, 18 + (i % 2) * 107, 55, 40, 'n', 4, 'l') +
          seq(3, (k) => rect(29 + i * 81 + k * 15, 25 + (i % 2) * 107, 10, 25, '#cadad4', 2)),
      );
    a += path(
      seq(121, (i) => (i ? 'L' : 'M') + (65 + i * 3.75) + ' ' + y(i / 120)),
      s.wave ? 'a' : 'b',
      3,
      true,
    );
    a += rect(65 + 450 * t - 52, y(t) - 37, 104, 74, 'none', 4, 'd', 2) + dot(65 + 450 * t, y(t), 6, 'd', 'w', 2);
    a +=
      text(9, 216, 'Horizontal · ' + fmt(55 * t) + ' cells', 'b', 17, 'start') +
      text(571, 216, 'Vertical · ' + fmt((y(t) - 97) * 0.06) + ' cells', 'a', 17, 'end');
    return [
      paper(
        svg(229, a, 'Camera footprint over a schematic map') +
          bar('Straight', 4.2 / 16.67, '4.2 ms', 'b') +
          bar('Drifting', 10 / 16.67, '≈10 ms', 'a') +
          cap('Measured decode time per frame', '60 fps budget · 16.7 ms'),
      ),
      s.wave
        ? 'The same still picture was more expensive to decode when it moved along two axes. The vertical movement is exaggerated here.'
        : 'With a horizontal pan the decoder finished each frame much sooner. The final edit separated panning from zooming.',
    ];
  },
  'The original shot crossed 55 cells in 20 seconds and drifted up to 1.5 cells either side. The wave is a schematic path. The bars are test results on one Pixel 8 Pro, not live timings or predicted frame drops on your device. The finished film also had to pay for work outside the decoder.',
);
