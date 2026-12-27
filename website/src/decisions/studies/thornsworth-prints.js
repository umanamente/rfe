import { study, row, btn, pick, facts, paper, svg, rect, line, text, icon } from '../study.js';

export default study(
  'Why did the printer miss the Pegasus?',
  'Follow one eligible sculpture through the old production path. Change which object the memorial check receives.',
  { fixed: 0, t: 3 },
  (s) =>
    row(pick(s, 'fixed', ['Check the crate', 'Check its contents']), btn('step', 'Next step', true)) +
    row(pick(s, 't', ['1. Print', '2. Pack', '3. Inspect', '4. Result'])),
  (s) => {
    const pack = s.t >= 1,
      check = s.t >= 2,
      ok = check && s.fixed,
      end = s.t === 3;
    let a =
      rect(5, 8, 148, 138, 'b', 9, 'l') +
      icon('Printer', 79, 73, 104) +
      text(79, 172, 'Print', 'n') +
      line(160, 77, 205, 77, pack ? 'b' : 'l', 2, false, true);
    a += rect(213, 8, 150, 138, pack ? 'a' : 'n', 9, 'l');
    if (pack) {
      a +=
        rect(228, 25, 120, 103, '#f4d8aa', 4, 'a', 2) +
        rect(236, 33, 104, 87, 'w', 3, 'a') +
        icon('Pegasus', 288, 76, 85);
      if (!ok) a += rect(227, 24, 122, 105, 'none', 5, 'a', 4);
      if (ok) a += rect(248, 36, 80, 81, 'none', 6, 'g', 3);
    }
    a +=
      text(289, 172, ok ? 'Inside the crate' : 'Crate', 'n') +
      line(373, 77, 419, 77, check ? (ok ? 'g' : 'r') : 'l', 2, false, true);
    a += rect(428, 8, 146, 138, check ? (ok ? 'g' : 'r') : 'n', 9, 'l');
    if (end && ok) a += icon('Pegasus', 501, 78, 110);
    else
      a += text(
        501,
        86,
        !check ? '…' : ok ? 'Sculpture' : end ? 'No match' : 'Crate',
        check ? (ok ? 'g' : 'r') : 'n',
        20,
      );
    a += text(501, 172, end ? 'Result' : 'Type check', 'n');
    return [
      paper(svg(189, a, 'A printer, a shipping crate and a sculpture type test')) +
        facts(
          ['Expected type', 'Large sculpture', 'b'],
          ['Received', check ? (ok ? 'Sculpture' : 'Crate') : 'Pending', check ? (ok ? 'g' : 'a') : 'n'],
          ['Type check', check ? (ok ? 'Pass' : 'Fail') : 'Pending', check ? (ok ? 'g' : 'r') : 'n'],
        ),
      [
        'The machine finishes a large sculpture. Its quality qualifies for this example.',
        'The game wraps the sculpture for hauling. The outer object now has a different type.',
        ok
          ? 'The check sees the sculpture inside the package.'
          : 'The check is looking for a sculpture and receives a shipping crate.',
        ok
          ? 'Passing the contents to the inherited code let the title and Thornsworth’s credit appear.'
          : 'In 2,500 orders, 50 Masterworks were produced and none showed the Pegasus. The check never saw a sculpture.',
      ][s.t],
    ];
  },
  'The Pegasus image marks the object being traced. This is a reconstruction of the inherited type check, not the modern drop rate. Evolved later introduced five memorial sculptures and a separate collection rule. The displayed artwork is from the collection.',
  (s, k) => {
    if (k === 'step') s.t = (s.t + 1) % 4;
  },
);
