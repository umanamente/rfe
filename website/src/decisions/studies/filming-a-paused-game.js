import { study, C, seq, row, pick, slide, facts, paper, svg, rect, line, text, crate } from '../study.js';

export default study(
  'How can a paused game make a smooth film?',
  'Slow down the capture of one frame. Compare six live capture attempts with six frames recorded one tick at a time.',
  { slow: 100, mode: 1, n: 3 },
  (s) =>
    row(
      pick(s, 'mode', ['Clock keeps running', 'Pause for capture']),
      pick(s, 'n', ['Frame 1', '2', '3', '4', '5', '6']),
    ) + row(slide(s, 'slow', 'Cost of frame 3', 20, 300, ' ms', 10)),
  (s) => {
    const times = [16.667, 16.667, s.slow, 16.667, 16.667, 16.667],
      total = times.reduce((a, b) => a + b),
      beg = times.map((_, i) => times.slice(0, i).reduce((a, b) => a + b, 0)),
      ticks = beg.map((t, i) => (s.mode ? i : Math.round(t * 0.06)));
    let a =
      text(9, 23, 'Elapsed while capturing', 'n', 17, 'start') +
      text(568, 23, Math.round(total) + ' ms', 'd', 18, 'end') +
      seq(6, (i) =>
        rect(
          10 + (beg[i] * 560) / total,
          37,
          (times[i] * 560) / total - 2,
          30,
          i === s.n ? C.a : i === 2 ? '#e6bd86' : '#96b8c8',
          4,
        ),
      );
    a +=
      text(9, 103, 'Game tick in each frame', 'n', 17, 'start') +
      seq(6, (i) => {
        const x = 10 + 94 * i,
          c = s.n === i ? 'a' : 'b';
        return (
          rect(x, 117, 88, 89, c, 6, c) +
          text(x + 44, 148, ticks[i], c, 20) +
          line(x + 7, 181, x + 80, 181, 'l') +
          crate(x + 10 + (ticks[i] * 67) / Math.max(6, ticks.at(-1)), 177, c, 0.54) +
          text(x + 44, 230, (((i + 1) / 60) * 1000).toFixed(1) + ' ms', 'n', 14)
        );
      });
    return [
      paper(svg(243, a, 'Capture duration, game ticks, and playback time')) +
        facts(
          ['Playback length', '100 ms', 'b'],
          ['Skipped ticks', ticks[5] - 5, ticks[5] > 5 ? 'a' : 'g'],
          ['Selected frame', s.n + 1, 'n'],
        ),
      s.mode
        ? 'The recorder advances the colony by one tick, pauses and saves the image. Every frame still lasts 1/60 second in the film.'
        : 'The game keeps advancing during capture. After a slow frame, the next image can land several ticks ahead.',
    ];
  },
  'This six-frame timing example assumes 60 game ticks per second and fixed 60 fps playback. The real film had 6,697 frames made from 9,562 pictures. During fast flights, extra exposures were averaged to soften motion. Machines that used real time needed the film clock.',
);
