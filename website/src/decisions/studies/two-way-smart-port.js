import {
  study,
  row,
  sw,
  pick,
  facts,
  paper,
  svg,
  line,
  path,
  text,
  steel,
  person,
  store,
  port,
  flag,
  grid,
} from '../study.js';

export default study(
  'One port, two directions',
  'Follow a delivery and two machine requests. Cut power while the colonist is walking or give the original stack a reservation.',
  { accept: 1, supply: 1, power: 1, claim: 0, t: 1 },
  (s) =>
    row(
      sw(s, 'accept', 'Accept deliveries'),
      sw(s, 'supply', 'Supply machines'),
      sw(s, 'power', 'Power on'),
      sw(s, 'claim', 'Reserve the 16'),
    ) + row(pick(s, 't', ['1. Walk', '2. Request', '3. Deliver'])),
  (s) => {
    const incoming = s.accept && s.power,
      out = s.supply && s.power && !s.claim,
      give = s.t >= 1 && out,
      received = s.t === 2;
    let a =
      grid(3, 3, 574, 244) +
      store(292, 47) +
      text(349, 54, (give ? 0 : 16) + (received ? 4 : 0) + ' in store', 'd', 18, 'start');
    a +=
      line(291, 79, 291, 133, incoming ? 'b' : 'n', 2, !incoming) +
      port(291, 159, s.power ? 'g' : 'n') +
      text(291, 207, s.power ? 'Smart port' : 'Offline', 'n');
    a += person(48, 158) + text(48, 200, 'Hauler') + text(48, 222, '+4 steel', 'b');
    a += incoming
      ? path('M76 150H264M281 128V82', 'b', 3, false, true)
      : path('M48 132V46H252', 'b', 3, false, true);
    if (incoming && received) a += steel(163, 156, 0.85);
    for (let j = 0; j < 2; j++) {
      const y = 117 + 85 * j;
      a +=
        path(`M318 158H386V${y}H459`, give ? 'g' : 'n', 2.5, !give, true) +
        flag(514, y, (j ? 'B' : 'A') + ' · ' + (give ? (j ? 15 : 1) : 0), give ? 'g' : 'n', 94);
    }
    return [
      paper(svg(251, a, 'Blue shows the incoming delivery. Green shows two withdrawals.')) +
        facts(
          ['Hauler destination', incoming ? 'Port' : 'Store', 'b'],
          ['Machines receive', give ? '1 + 15' : '0', give ? 'g' : 'n'],
        ),
      (s.claim
        ? 'A claimed stack is skipped in full. '
        : give
          ? 'The two machines share one stock of 16. '
          : 'The original 16 stay in storage. ') +
        (incoming
          ? 'The port shortens this delivery.'
          : 'The hauler can still walk directly to the original store.'),
    ];
  },
  'The 1 + 15 split comes from the two-machine test. Four incoming units are an example, delivered after the requests. Each machine counts a source only once, even if two ports point at it. A port can shorten an existing delivery without changing the destination store.',
);
