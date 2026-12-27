import {
  study,
  fmt,
  clamp,
  seq,
  row,
  sw,
  slide,
  play,
  facts,
  paper,
  svg,
  rect,
  line,
  path,
  text,
  dot,
} from '../study.js';

export default study(
  'Keep the furnace hot between batches',
  'A second order can start while the machine is still looking for work. Vary that search interval or leave the queue empty.',
  { gap: 40, jobs: 1, t: 225 },
  (s) =>
    row(sw(s, 'jobs', 'Second order'), slide(s, 'gap', 'Search', 0, 120, ' ticks', 5)) +
    row(play(s, 't', 800, 12), slide(s, 't', 'Elapsed', 0, 800, ' ticks')),
  (s) => {
    const t = s.t,
      b = 200 + s.gap,
      end = s.jobs ? b + 200 : 200,
      stop = end + s.gap,
      X = (t) => 122 + t * 0.55;
    function heat(t, split) {
      const start = split && s.jobs && t >= b ? b : 0,
        off = split ? start + 200 : stop;
      const carry = start ? Math.max(0, 1 - s.gap / 240) : 0;
      return clamp(Math.min(carry + (t - start) / 55, 1) - Math.max(0, t - off) / 240, 0, 1);
    }
    let a =
      rect(122, 12, 440, 30, 'n') +
      rect(122, 12, 110, 30, 'b', 5, 'b') +
      text(177, 33, 'Order 1', 'b', 16) +
      text(8, 33, 'Queue', 'n', 17, 'start');
    if (s.jobs) a += rect(X(b), 12, 110, 30, 'b', 5, 'b') + text(X(b + 100), 33, 'Order 2', 'b', 16);
    for (let i = 0; i < 2; i++) {
      const y = 135 + i * 99,
        c = i ? 'g' : 'a';
      a +=
        text(8, y - 30, i ? 'Shared heat' : 'Per order', c, 17, 'start') +
        line(122, y, 562, y, 'l') +
        path(
          seq(401, (j) => (j ? 'L' : 'M') + X(j * 2) + ' ' + (y - 65 * heat(j * 2, !i))),
          c,
          3,
        ) +
        dot(X(t), y - 65 * heat(t, !i), 6, c, 'w', 2);
    }
    a += line(X(t), 4, X(t), 244, 'd', 1.5, true) + seq(5, (i) => text(X(i * 200), 259, i * 200, 'n', 15));
    const status =
      t < 200
        ? 'Order 1'
        : t < b
          ? 'Searching'
          : s.jobs && t < end
            ? 'Order 2'
            : t < stop
              ? 'Searching'
              : t < stop + 240
                ? 'Cooling'
                : 'Idle';
    return [
      paper(svg(268, a, 'Order timing and two illustrative heat envelopes')) +
        facts(
          ['Game tick', fmt(15028 + t), 'b'],
          ['Revised state', status, 'g'],
          ['Drive', t < stop ? 'Running' : 'Stopped', t < stop ? 'g' : 'n'],
        ),
      'The drive stays on through the search. ' +
        (s.jobs
          ? 'With a ' +
            s.gap +
            '-tick gap, the next order starts at tick ' +
            fmt(15028 + b) +
            ' without restarting the heat animation.'
          : 'Without another order the drive stops when the search ends. The glow then fades.'),
    ];
  },
  'The recorded induction furnace ran from tick 15,028 to 15,228. The next order started at 15,268. Only the start and the first interval are from the recording. These are illustrative animation curves, with a 200-tick second job and the maximum 240-tick cooling interval, not physical temperatures.',
);
