import { study, C, row, btn, pick, facts, paper, svg, rect, line, path, text, drone } from '../study.js';

export default study(
  'Can a full store free a slot?',
  'The store has 768 slots and every one is occupied. Compare an external hauling job with a transfer inside the store.',
  { mode: 0, pair: 0, t: 2 },
  (s) =>
    row(pick(s, 'mode', ['Hauling drone', 'Internal merge']), pick(s, 'pair', ['47 + 47', '44 + 6'])) +
    row(btn('next', 'Next step', true), pick(s, 't', ['Start', 'Move', 'Result'])),
  (s) => {
    const [a, b] = s.pair ? [44, 6] : [47, 47],
      m = Math.min(50 - a, b),
      touch = s.t > 0,
      hauling = !s.mode && touch,
      done = s.mode && s.t === 2;
    const left = done ? a + m : a,
      right = done ? b - m : hauling ? b - 2 : b;
    const bin = (x, label, n) =>
      rect(x, 60, 170, 99, n ? 'b' : 'g', 9, n ? 'b' : 'g') +
      text(x + 85, 86, label) +
      text(x + 85, 121, n + ' / 50', n ? 'b' : 'g', 24) +
      rect(x + 15, 134, 140, 11, '#cfddd9') +
      rect(x + 15, 134, (140 * n) / 50, 11, C.b);
    let art =
      rect(5, 9, 570, 171, 'w', 10, 'l') +
      text(27, 38, 'Storage unit', 'd', 17, 'start') +
      text(553, 38, (right ? 768 : 767) + ' of 768 slots', 'n', 16, 'end') +
      bin(28, 'Target stack', left) +
      bin(382, 'Source stack', right);
    if (hauling) art += droneIcon() + path('M463 165V210H331', 'b', 2, false, true);
    if (hauling && s.t === 2) art += path('M257 210H112V168', 'r', 2, true, true) + text(208, 198, 'No slot', 'r');
    if (s.mode && touch) art += line(365, 114, 215, 114, 'g', 3, false, true) + text(290, 96, m + ' parts', 'g');
    function droneIcon() {
      return drone(290, 211, 'b') + text(290, 249, 'Carrying 2', 'b');
    }
    return [
      paper(svg(hauling ? 255 : 189, art, 'Two component stacks in a store with no empty slots')) +
        facts(
          ['Free slots', right ? 0 : 1, right ? 'n' : 'g'],
          ['Components in these stacks', left + right, 'b'],
          ['In transit', hauling ? 2 : 0, 'a'],
        ),
      !touch
        ? 'Other slots stay occupied. Each of these stacks can hold 50 components.'
        : hauling
          ? s.t === 1
            ? 'A drone takes two components. The source stack still occupies its slot.'
            : 'The delivery check finds no free slot. The job fails. In the recorded 47 + 47 case, twelve splits happened in one tick.'
          : done
            ? right
              ? 'Three move internally. The target is full and the other stack still uses a slot.'
              : 'All six fit. The empty stack disappears and a fresh delivery can now enter.'
            : 'The store finds two compatible partial stacks. No item has to leave the building.',
    ];
  },
  'The powered store reuses a check every 60 ticks and lets the game decide compatibility. The two internal transfers reproduce the tested totals. The drone view illustrates one two-component pickup. Only the 47 + 47 source trace was recorded.',
  (s, k) => {
    if (k === 'next') s.t = (s.t + 1) % 3;
    else if (k !== 't') s.t = 2;
  },
);
