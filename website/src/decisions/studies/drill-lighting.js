import { study, fmt, C, seq, row, pick, facts, paper, svg, rect, text, dot } from '../study.js';

export default study(
  'Why sixteen reads became nine',
  'Each corner of the centre tile averages four cells. Build the four corner averages in order, then reuse the samples.',
  { mode: 0, n: 4 },
  (s) =>
    row(pick(s, 'mode', ['Read again', 'Reuse values']), pick(s, 'n', ['Clear', '1 corner', '2', '3', 'All 4'])),
  (s) => {
    const counts = Array(9).fill(0),
      v = [8, 24, 12, 24, 100, 48, 16, 44, 20],
      sets = [
        [0, 1, 3, 4],
        [1, 2, 4, 5],
        [3, 4, 6, 7],
        [4, 5, 7, 8],
      ];
    sets.slice(0, s.n).forEach((set) => set.forEach((i) => counts[i]++));
    const reads = counts.reduce((a, n) => a + (s.mode ? +!!n : n), 0),
      means = sets.map((set) => set.reduce((a, i) => a + v[i], 0) / 4);
    let a = seq(9, (i) => {
      const x = 18 + (i % 3) * 74,
        y = 10 + Math.floor(i / 3) * 74,
        n = counts[i],
        c = !n ? 'n' : s.mode ? 'g' : n > 1 ? 'a' : 'b';
      return (
        rect(x, y, 70, 70, c, 5, c) +
        text(x + 35, y + 30, v[i] + '%', 'd', 18) +
        text(x + 35, y + 54, n ? (s.mode ? 1 : n) + ' read' + (!s.mode && n > 1 ? 's' : '') : '—', c, 15)
      );
    });
    a += seq(
      4,
      (i) =>
        dot(90 + (i % 2) * 74, 82 + Math.floor(i / 2) * 74, 10, i < s.n ? 'b' : 'n', 'w', 2) +
        text(90 + (i % 2) * 74, 87 + Math.floor(i / 2) * 74, i + 1, 'w', 13),
    );
    a +=
      seq(
        4,
        (i) =>
          text(278, 34 + i * 42, 'Corner ' + (i + 1), 'n', 17, 'start') +
          rect(384, 18 + i * 42, 129, 18, '#d9e3df') +
          rect(384, 18 + i * 42, i >= s.n ? 0 : means[i] * 1.29, 18, C.b) +
          text(564, 34 + i * 42, i >= s.n ? '—' : means[i] + '%', 'd', 16, 'end'),
      ) +
      text(
        277,
        215,
        'Centre · ' + (s.n === 4 ? fmt(means.reduce((a, b) => a + b, 0) / 4) + '%' : 'pending'),
        'd',
        21,
        'start',
      );
    return [
      paper(svg(240, a, 'Sample reads across a three by three neighbourhood')) +
        facts(
          ['Cell reads', reads, s.mode ? 'g' : 'a'],
          ['Unique cells', counts.filter(Boolean).length, 'b'],
          ['Reads avoided', 4 * s.n - reads, 'g'],
        ),
      s.n === 4
        ? 'Both methods return the same brightness. The centre value is used four times and each side value twice.'
        : 'The small numbered circles mark the four corners of the central cell. Values in percent are example inputs.',
    ];
  },
  'The shader averages four corner means. Each contributes one quarter of four values, giving the centre 4/16 of the weight, side cells 2/16 each and diagonal cells 1/16 each. Seven fewer reads here do not imply a fixed increase in game frame rate.',
);
