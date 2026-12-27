import {
  study,
  clamp,
  seq,
  row,
  sw,
  pick,
  slide,
  play,
  paper,
  svg,
  rect,
  path,
  text,
  drone,
  flag,
  grid,
  trail,
} from '../study.js';

export default study(
  'When should the hatch open?',
  'The drone is close to the bay, but a wall can still put the entrance several steps away. Follow two returning drones.',
  { t: 47, wall: 1, two: 1, rule: 1 },
  (s) =>
    row(
      pick(s, 'rule', ['Short signal', 'Route trigger']),
      sw(s, 'wall', 'Side wall'),
      sw(s, 'two', 'Second drone'),
    ) + row(play(s, 't', 100, 73), slide(s, 't', 'Arrival', 0, 100, '%')),
  (s) => {
    const route = s.wall
      ? [
          [207, 79],
          [207, 137],
          [207, 195],
          [290, 195],
          [290, 137],
          [290, 79],
        ]
      : [
          [207, 79],
          [290, 79],
        ];
    const length = route.length - 1,
      lag = s.two ? 52 : 0,
      arrival = length * 80,
      last = arrival + lag + 15,
      t = Math.round((s.t * last) / 100);
    const active = (x) =>
      x >= 0 && (s.rule ? x >= arrival - 160 && x < arrival + 15 : x >= arrival - 80 && x < arrival - 44);
    const open = active(t) || (s.two && active(t - lag)),
      firstIn = t >= arrival + 15,
      secondIn = s.two && t >= last;
    let a =
      grid(2, 2, 575, 226) + path(route.map((p, i) => (i ? 'L' : 'M') + p.join(' ')).join(''), 'b', 3, true, true);
    if (s.wall) a += rect(242, 40, 13, 123, '#95a6a3', 3) + text(224, 26, 'Wall', 'n');
    a +=
      rect(258, 47, 64, 64, 'n', 9, 'n') +
      rect(266, 55, 48, 48, '#344d52') +
      seq(2, (i) => rect(266 + i * 24 + (open ? (i ? 20 : -20) : 0), 55, 24, 48, 'a', 3, 'a'));
    function flight(x, c) {
      const p = trail(route, x / arrival);
      return x >= arrival + 15
        ? ''
        : drone(p[0] + Math.min(0, x), p[1], c, clamp((arrival + 15 - x) / 15, 0.15, 1));
    }
    if (s.two) a += flight(t - lag, 'g');
    a +=
      flight(t, 'b') +
      text(452, 42, 'Route left', 'n') +
      text(452, 75, (Math.max(0, arrival - t + (firstIn ? lag : 0)) / 80).toFixed(2) + ' steps', 'b', 23) +
      flag(453, 119, open ? 'Open' : 'Closed', open ? 'g' : 'a', 130);
    a +=
      text(453, 169, +firstIn + +secondIn + ' of ' + (s.two ? 2 : 1) + ' landed', 'd') +
      text(453, 198, 'Tick ' + t + ' / ' + last, 'n', 15);
    return [
      paper(svg(231, a, 'Side approach around the wall, with a shared hatch')),
      s.rule
        ? t === last
          ? 'The hatch closes after the final landing.'
          : s.two && firstIn
            ? 'The second drone extends the same opening until it has landed.'
            : s.wall
              ? 'The hatch opens with two route steps left, even though the drone was close to the bay at the start.'
              : 'The whole route fits inside the two-step trigger. The hatch opens immediately.'
        : 'The short signal expires after 36 ticks. The last step takes 80, so the drone reaches a closed hatch.',
    ];
  },
  'This example moves the short signal to the start of the last step. The route trigger counts a diagonal as one step. The hatch stays open during the approach and for 15 ticks of landing. Here every step takes the observed 80 ticks of the last step. The second drone follows 52 ticks later. The counter tracks the leading drone still outside.',
);
