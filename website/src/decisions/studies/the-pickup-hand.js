import {
  study,
  wash,
  row,
  group,
  pick,
  facts,
  paper,
  svg,
  rect,
  line,
  path,
  text,
  steel,
  person,
  dotline,
  grid,
} from '../study.js';

export default study(
  'Who owns the last 70 steel?',
  'A builder has a job for five steel. Try moving the other 70 while the builder is on the way.',
  { mode: 0, step: 1 },
  (s) =>
    group('Hopper', pick(s, 'mode', ['Wait', 'Split off 70', 'Move & merge'])) +
    row(pick(s, 'step', ['1. Claim', '2. Hopper acts', '3. Builder arrives'])),
  (s) => {
    const active = s.step > 0,
      gone = active && s.mode === 2,
      finish = s.step === 2,
      got = finish && !gone ? 5 : 0,
      taken = active && s.mode ? 70 : 0,
      remain = 75 - taken - got;
    let a =
      grid(2, 1, 576, 162) +
      text(80, 32, 'Builder', 'b') +
      text(287, 32, 'Floor stack', 'n') +
      text(504, 32, 'Hopper', 'a');
    a += dotline(92, 83, 245, 83, gone ? 'r' : 'b') + person(finish ? 224 : 80, 82, 'b');
    a +=
      rect(253, 54, 70, 58, gone ? 'r' : 'b', 7, gone ? 'r' : 'b') +
      (remain ? steel(287, 90, 1.25) : text(288, 89, 'Empty', 'n', 15));
    a += path('M464 54H544L519 96V112H489V96Z', 'a', 2, false, false, wash.a);
    if (taken) a += line(334, 84, 452, 84, 'a', 2, false, true) + text(393, 68, '70', 'a');
    else a += line(335, 84, 451, 84, 'n', 1.5, true) + text(393, 69, 'Hold', 'n');
    a +=
      text(80, 139, got ? 'Has 5' : 'Needs 5', 'b') +
      text(287, 139, remain ? (gone ? 'New B' : 'Stack A') + ' · ' + remain : 'Collected', gone ? 'r' : 'b') +
      text(504, 139, taken + ' steel', 'a');
    return [
      paper(svg(165, a, 'Reservation, stack identity and steel moved')) +
        facts(
          ['Job target', gone ? 'A is gone' : got ? 'Collected' : 'Stack A', gone ? 'r' : 'b'],
          [
            'Available to machines',
            finish && !gone
              ? remain + ' steel'
              : gone
                ? 'Recheck'
                : s.mode === 1 && active
                  ? 'Unsafe split'
                  : '0 steel',
            gone ? 'r' : 'g',
          ],
        ),
      !active
        ? 'The job asks for five units, but this test reserved all 75.'
        : gone
          ? 'Five units remain in the example, but in another stack. A job pointing at A cannot collect B.'
          : s.mode === 1
            ? 'Here A survives the split. The split still ignores the reservation and other moves can erase the target.'
            : finish
              ? 'The builder takes five. The hopper can now collect the remaining 70.'
              : 'The hopper leaves the entire stack alone. The builder can still find the same object.',
    ];
  },
  'Wait is the shipped rule. The other two actions are counterexamples. A merge can replace the object even when there is enough steel left. Evolved rechecks claims at pickup and checks both sides of a merge. In the repeated construction test Lina arrived on tick 454.',
);
