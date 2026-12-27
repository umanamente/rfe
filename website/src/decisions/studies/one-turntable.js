import {
  study,
  seq,
  row,
  btn,
  sw,
  pick,
  select,
  cap,
  paper,
  svg,
  line,
  text,
  dot,
  crate,
  steel,
  flag,
} from '../study.js';

const directions = ['East', 'North', 'South'];
function exitFor(s) {
  for (let p = 3; p >= 0; p--)
    for (let d = 1; d <= 3; d++) {
      const i = (s.last + d) % 3;
      if (s['p' + i] === p && !s['x' + i] && (s['f' + i] === 0 || s['f' + i] === s.item + 1)) return i;
    }
  return -1;
}
export default study(
  'Which exit takes the next load?',
  'Set each output’s priority and filter. Send a few loads, then block the preferred belt.',
  { item: 0, last: 2, p0: 2, p1: 2, p2: 1, f0: 0, f1: 0, f2: 0, x0: 0, x1: 0, x2: 0, counts: [0, 0, 0], log: [] },
  (s) =>
    row(pick(s, 'item', ['Steel', 'Wood']), btn('send', 'Send one', true), btn('ten', 'Send 10')) +
    seq(3, (i) =>
      row(
        '<b style="width:56px">' + directions[i] + '</b>',
        select(s, 'p' + i, 'Priority', ['Low', 'Normal', 'High', 'Very high']),
        select(s, 'f' + i, 'Filter', ['Any', 'Steel', 'Wood']),
        sw(s, 'x' + i, 'Blocked'),
      ),
    ),
  (s) => {
    const i = exitFor(s);
    let a =
      line(36, 124, 243, 124, 'b', 5, false, true) +
      text(69, 99, 'Input', 'b') +
      (s.item ? crate(140, 124) : steel(140, 131)) +
      dot(288, 124, 34, 'w', 'n', 2);
    const points = [
      [501, 124],
      [288, 26],
      [288, 222],
    ];
    points.forEach(([x, y], j) => {
      const c = s['x' + j] ? 'r' : i === j ? 'g' : 'n',
        X = x - (j === 0 ? 72 : 0),
        Y = y + (j === 1 ? 23 : j === 2 ? -23 : 0);
      a +=
        line(288, 124, X, Y, c, i === j ? 4 : 2, j !== i, true) +
        flag(x, y, directions[j] + '  ' + s.counts[j], c, 126);
      if (s['x' + j]) a += text(j === 0 ? 410 : 375, y + (j === 0 ? -12 : 5), '×', 'r', 26);
    });
    a +=
      dot(288, 124, 9, i < 0 ? 'a' : 'g') +
      text(10, 224, 'Next · ' + (directions[i] || 'Held'), i < 0 ? 'a' : 'g', 18, 'start');
    return [
      paper(
        svg(246, a, 'One input and three configurable outputs') +
          cap('Last six transfers', s.log.join(' → ') || 'No transfers yet'),
      ),
      i < 0
        ? 'Every output is blocked or filters out this item. The load waits.'
        : 'The next load goes ' +
          directions[i].toLowerCase() +
          '. An eligible belt at a higher priority always wins. Equal priorities share successive loads.',
    ];
  },
  'The west side is the input. Building_BeltSplitter checks exits counterclockwise, beginning one side after the previous destination. It repeats that search for each lower priority. This example starts after South and treats each open belt as ready again after a transfer.',
  (s, k) => {
    if (k === 'send' || k === 'ten')
      for (let j = 0; j < (k === 'send' ? 1 : 10); j++) {
        const i = exitFor(s);
        if (i < 0) break;
        s.counts[i]++;
        s.last = i;
        s.log = [...s.log, directions[i]].slice(-6);
      }
  },
);
