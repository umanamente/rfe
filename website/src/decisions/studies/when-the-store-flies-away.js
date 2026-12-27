import {
  study,
  row,
  group,
  btn,
  pick,
  facts,
  paper,
  svg,
  rect,
  line,
  text,
  crate,
  store,
  port,
} from '../study.js';

export default study(
  'What happens when a store flies away?',
  'Send the store to another map. Try to withdraw cargo at the port left behind, then bring the ship home.',
  { where: 0, policy: 2, request: 0 },
  (s) =>
    row(pick(s, 'where', ['On the ground', 'Lift off', 'Return']), btn('request', 'Request cargo', true)) +
    group('Link rule', pick(s, 'policy', ['Always transfer', 'Unlink on takeoff', 'Sleep and resume'])),
  (s) => {
    const away = s.where === 1,
      lost = s.where > 0 && s.policy === 1,
      ok = !lost && (!away || s.policy === 0),
      x = away ? 455 : 197,
      shade = ok ? (away ? 'r' : 'g') : lost ? 'n' : 'a';
    let a =
      rect(3, 3, 288, 179, 'g', 10, 'l') +
      rect(302, 3, 275, 179, 'b', 10, 'l') +
      text(147, 32, 'Colony map', 'g') +
      text(440, 32, 'Second map', 'b');
    if (!lost) a += line(73, 103, x - 38, 103, shade, 3, !ok);
    a +=
      port(52, 103, shade) +
      text(53, 154, 'Port') +
      rect(x - 50, 60, 100, 82, 'w', 12, 'n', 1.5) +
      store(x, 101, 'b') +
      text(x, 166, 'Store');
    if (!lost && s.request && ok)
      a += crate((x + 53) / 2, 102, shade, 0.76) + line((x + 53) / 2 - 17, 103, 78, 103, shade, 2, false, true);
    if (away && !lost) a += text(265, 83, ok ? 'Free transfer' : 'Link retained', shade, 16);
    return [
      paper(svg(187, a, 'A port and a store on different maps')) +
        facts(
          ['Link', lost ? 'Broken' : ok ? 'Active' : 'Sleeping', shade],
          ['Request', s.request ? (ok ? 'Transferred' : 'No delivery') : 'Waiting', shade],
        ),
      lost
        ? 'The original link is gone. Returning the store would now require manual relinking.'
        : away
          ? ok
            ? 'This option gives the colony free transport between maps.'
            : 'Evolved keeps the reference but stops transfers and hauling jobs.'
          : s.where === 2
            ? 'The store and port share a map again. A sleeping link wakes automatically.'
            : 'The store is on the same map as the port. All three policies allow delivery here.',
    ];
  },
  'The first two policies illustrate alternatives. Evolved checks map identity for every access path. Destruction of the store or removal of its map ends the link. A temporary move alone does not.',
  (s, k) => {
    s.request = +(k === 'request');
  },
);
