import { study, seq, row, slide, play, facts, paper, svg, rect, line, path, text, dot, crate } from '../study.js';

export default study(
  'When does the next belt take the load?',
  'Follow one load on a Mk.III conveyor. Stop just before tick 13 and compare the two positions.',
  { t: 12 },
  (s) => row(play(s, 't', 39, 23), slide(s, 't', 'Game tick', 0, 39, '', 0.1)),
  (s) => {
    const pos = (v, old) => Math.floor(v / 13) + Math.min(1, (v % 13) * (old ? 0.09 : 1 / 13));
    let art = '';
    const L = 120,
      W = 140,
      X = (t) => L + (t * W) / 13;
    for (let i = 0; i < 2; i++) {
      const c = i ? 'g' : 'a',
        y = 34 + i * 57,
        x = L + pos(s.t, !i) * W;
      art +=
        text(5, y + 6, i ? 'Revised' : 'Earlier', c, 18, 'start', 620) +
        rect(L - 19, y - 20, 458, 40, 'n', 6, 'l');
      art += seq(3, (j) => seq(4, (k) => path(`M${L + 35 * k + j * W + 10} ${y - 7}l7 7 -7 7`, '#acbfbb', 3)));
      art += seq(4, (j) => line(L + j * W, y - 21, L + j * W, y + 21, 'n', 1.3)) + crate(x, y, c, 0.94);
    }
    art += text(5, 159, 'Distance', 'n', 16, 'start') + text(5, 181, 'in cells', 'n', 16, 'start');
    art += seq(
      4,
      (i) => line(L, 264 - i * 42, 540, 264 - i * 42, 'l', 1) + text(L - 19, 270 - i * 42, i, 'n', 15),
    );
    art += seq(3, (i) => rect(X(i * 13 + 11.11), 136, 20, 128, '#f8e6ca', 0));
    art += seq(
      4,
      (j) => line(L + j * W, 125, L + j * W, 265, 'n', 1, true) + text(L + j * W, 286, j * 13, 'n', 16),
    );
    for (const old of [true, false])
      art += path(
        seq(391, (i) => (i ? 'L' : 'M') + X(i / 10) + ' ' + (264 - 42 * pos(i / 10, old))),
        old ? 'a' : 'g',
        2.8,
      );
    art +=
      line(X(s.t), 126, X(s.t), 265, 'd', 1.5, true) +
      seq(2, (i) => dot(X(s.t), 264 - 42 * pos(s.t, !i), 5, i ? 'g' : 'a', 'w', 1.5));
    return [
      paper(svg(293, art, 'Earlier and revised movement across three belt sections')) +
        facts(
          ['Earlier position', pos(s.t, true).toFixed(3) + (pos(s.t, true) === 1 ? ' cell' : ' cells'), 'a'],
          ['Revised position', pos(s.t, false).toFixed(3) + (pos(s.t, false) === 1 ? ' cell' : ' cells'), 'g'],
          ['Handoffs', Math.floor(s.t / 13) + ' of 3', 'b'],
        ),
      s.t % 13 >= 11.12
        ? 'The earlier picture has reached the joint. The belt still owns the load until the next handoff.'
        : s.t % 13 === 0
          ? 'Both drawings agree at the handoff. The delivery rate stays the same.'
          : 'The shaded intervals mark the old pauses. The revised drawing spreads the journey over all 13 ticks.',
    ];
  },
  'For an unobstructed Mk.III line, the earlier drawing advanced 0.09 cells per tick and reached the joint after 11.11 ticks. The slider interpolates between game ticks. The revised drawing aims for the handoff at tick 13, averaging 1/13 cell per tick. This plot models regular transfers. A late handoff has a separate slowdown rule.',
);
