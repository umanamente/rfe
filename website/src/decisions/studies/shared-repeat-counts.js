import { study, seq, row, btn, pick, slide, facts, paper, svg, rect, line, text, flag } from '../study.js';

export default study(
  'Ten components or forty?',
  'Four assemblers share a recipe. Advance one production round at a time, or jump to the last repeat.',
  { mode: 0, n: 10, step: 1 },
  (s) =>
    row(pick(s, 'mode', ['Shared repeats', 'Separate counters']), slide(s, 'n', 'Repeats', 1, 15)) +
    row(
      btn(
        'go',
        s.step >= 2 * Math.ceil((s.n * (s.mode ? 4 : 1)) / 4)
          ? 'New order'
          : s.step % 2
            ? 'Finish cycles'
            : 'Start cycles',
        true,
      ),
      btn('last', 'Last round'),
      btn('end', 'Finish order'),
    ),
  (s) => {
    const goal = s.n * (s.mode ? 4 : 1),
      done = Math.min(goal, Math.floor(s.step / 2) * 4),
      busy = s.step % 2 ? Math.min(4, goal - done) : 0;
    let a = seq(4, (i) => {
      let x = 78 + i * 141,
        active = i < busy,
        c = active ? 'b' : done >= goal ? 'g' : 'n';
      return (
        rect(x - 60, 17, 120, 89, c, 9, c) +
        text(x, 44, 'Unit ' + (i + 1), c, 17) +
        text(x, 77, active ? 'Running' : done >= goal ? 'Done' : 'Idle', 'd', 18, 'middle', 630) +
        line(x, 107, s.mode ? x : 290, 151, c, 2, !active) +
        (s.mode ? flag(x, 170, s.n - done / 4 + ' left', c) : '')
      );
    });
    if (!s.mode) a += flag(290, 170, goal - done + ' repeats left', 'g', 205);
    return [
      paper(svg(196, a, 'Four assembly jobs and their counters')) +
        facts(
          ['Finished', done + ' / ' + goal, 'g'],
          ['In progress', busy, 'b'],
          ['Unclaimed', goal - done - busy, 'a'],
        ),
      done === goal
        ? 'All orders are complete. Switching modes starts a fresh example.'
        : s.mode
          ? 'Each assembler has its own counter. Every completed round takes one repeat from each.'
          : 'Running cycles reserve their repeats. A finished cycle reduces the count. Only unclaimed work can start elsewhere.',
    ];
  },
  'The displayed counter still includes work in progress. When only two repeats remain, two of the four machines must stay idle. A stable job ID follows each order even when the list changes. This example gives each cycle the same duration.',
  (s, k) => {
    const g = s.n * (s.mode ? 4 : 1),
      end = 2 * Math.ceil(g / 4);
    if (k === 'go') s.step = s.step >= end ? 1 : s.step + 1;
    else if (k === 'last') s.step = end - 1;
    else if (k === 'end') s.step = end;
    else s.step = 1;
  },
);
