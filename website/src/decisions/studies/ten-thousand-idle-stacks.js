import { study, fmt, C, seq, row, pick, slide, facts, paper, bar, svg, rect, text } from '../study.js';

export default study(
  'Which of 10,000 stacks need a tick?',
  'Change the contents of an archive. The chart counts stack visits over 2,000 ticks. Each square represents 100 stacks.',
  { mix: 0, eggs: 0 },
  (s) =>
    row(
      pick(s, 'mix', ['Steel', 'Steel + eggs', 'Four schedules']),
      s.mix === 2 ? '' : slide(s, 'eggs', 'Egg share', 0, 100, '%'),
    ),
  (s) => {
    const e = s.eggs * 100,
      nums = s.mix === 0 ? [10000, 0, 0, 0] : s.mix === 1 ? [10000 - e, e, 0, 0] : [5000, 2000, 2000, 1000],
      colors = ['n', 'b', 'a', 'g'];
    const visits = nums[1] * 2000 + nums[2] * 8 + nums[3],
      old = 20000000;
    const art =
      seq(100, (i) => {
        let j = 0,
          at = i * 100;
        while (at >= nums[j] && j < 3) at -= nums[j++];
        return rect(4 + (i % 10) * 22, 5 + Math.floor(i / 10) * 18, 18, 14, j ? C[colors[j]] : '#d6e1db', 3);
      }) +
      seq(
        4,
        (i) =>
          rect(245, 14 + i * 45, 16, 16, i ? C[colors[i]] : '#d6e1db', 3) +
          text(272, 28 + i * 45, ['Never', 'Every tick', 'Every 250', 'Every 2,000'][i], 'd', 17, 'start') +
          text(567, 28 + i * 45, fmt(nums[i]), colors[i], 18, 'end', 650),
      );
    return [
      paper(
        svg(189, art, 'Stack groups by tick schedule') +
          bar('Earlier', 1, '20,000,000', 'n') +
          bar('Revised', visits / old, fmt(visits), 'g'),
      ) +
        facts(['Visits avoided', fmt(old - visits), 'g'], ['Reduction', fmt(100 * (1 - visits / old)) + '%', 'b']),
      s.mix === 0
        ? 'Steel never needs a tick. Removing the scan does not remove the steel from the save.'
        : s.mix === 1
          ? 'Fertilised eggs still receive every tick, even in an archive. More eggs mean less work can be skipped.'
          : 'In 2,000 ticks, a rare item needs eight visits and a long-period item needs one. The game spreads them across different ticks.',
    ];
  },
  'These are calculated visits, not milliseconds or a measured speedup. For an unchanged inventory, visits equal 2,000 × regular + 8 × rare + long. The four-schedule mix is illustrative. The actual archive keeps each item’s original timing offset and visits nested containers every tick.',
  (s, k) => {
    if (k === 'eggs') s.mix = s.eggs ? 1 : 0;
    if (k === 'mix') s.eggs = s.mix === 0 ? 0 : s.eggs || 10;
  },
);
