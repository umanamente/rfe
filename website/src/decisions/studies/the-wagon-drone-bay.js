import {
  study,
  seq,
  row,
  sw,
  pick,
  play,
  facts,
  paper,
  svg,
  rect,
  path,
  text,
  dot,
  icon,
  steel,
  drone,
  grid,
} from '../study.js';

export default study(
  'Can the wagon leave yet?',
  'Issue a move order while three drones are away. Remove the last frame and block the return path, then clear the wall.',
  { order: 1, missing: 1, blocked: 1, t: 4 },
  (s) =>
    row(sw(s, 'order', 'Move order'), sw(s, 'missing', 'Remove last frame'), sw(s, 'blocked', 'Block return')) +
    row(play(s, 't', 4, 1150, 'Run'), pick(s, 't', ['Launch', 'Load', 'Deliver', 'Return', 'Depart'])),
  (s) => {
    const late = s.t >= 3,
      hold = late && s.blocked,
      back = late ? (hold ? 2 : 3) : 0,
      move = s.order && s.t === 4 && back === 3,
      stock = s.t < 1 ? 15 : back === 3 && s.missing ? 5 : 0,
      delivered = s.t < 2 ? 0 : s.missing ? 10 : 15;
    const x = move ? 294 : 94;
    let a =
      grid(2, 3, 576, 242) +
      icon('Platform', x, 121, 103) +
      text(x, 199, 'Wagon', 'n') +
      text(x, 222, stock + ' steel', 'g', 16);
    for (let i = 0; i < 3; i++) {
      const y = 43 + i * 79,
        removed = i === 2 && s.missing && s.t >= 2,
        done = s.t >= 2 && !removed,
        waiting = i === 2 && hold,
        dx = [157, 294, 419, waiting ? 304 : x, x][s.t];
      const landed = late && !waiting;
      a +=
        rect(467, y - 27, 93, 55, removed ? 'r' : done ? 'g' : 'n', 6, removed ? 'r' : done ? 'g' : 'n') +
        text(513, y + 6, removed ? 'Gone' : done ? '+5 steel' : 'Frame', removed ? 'r' : done ? 'g' : 'n', 16);
      if (!landed) {
        const fx = waiting ? 304 : dx;
        a += path(`M145 121 Q265 ${y} 459 ${y}`, waiting ? 'r' : 'n', 1.5, true);
        const dy = y + (s.t === 0 ? (1 - i) * 39 : 0);
        a += drone(fx, dy, waiting ? 'a' : 'b', 0.91);
        if (s.t === 1 || removed) a += steel(fx, dy + 21, 0.6);
      }
      if (landed) a += dot(x - 18 + i * 18, 118, 7, 'g', 'w', 2);
    }
    if (hold)
      a += seq(4, (i) => rect(238, 152 + i * 20, 22, 18, '#a5b7b0', 2, 'n')) + text(204, 222, 'Wall', 'r', 16);
    if (s.order && !move) a += path('M91 63V23H258', 'g', 2, true, true) + text(183, 49, 'Move order', 'g', 15);
    const transit = 15 - delivered - stock;
    return [
      paper(svg(250, a, 'Three drones and a departure order')) +
        facts(
          ['Drones aboard', back + ' / 3', hold ? 'a' : 'g'],
          ['Steel delivered', delivered, 'b'],
          ['Steel in flight', transit, transit ? 'a' : 'n'],
          [
            'Wagon',
            !s.order ? 'Parked' : move ? 'Moving' : hold ? 'Waiting' : 'Recalling',
            move ? 'g' : hold ? 'a' : 'n',
          ],
        ),
      !s.order
        ? hold
          ? 'The wagon stays parked. The last drone still needs a clear route to land.'
          : 'Without a destination the wagon stays parked. This example follows its current deliveries.'
        : hold
          ? 'The last drone cannot return. ' +
            (s.missing ? 'It still carries the five steel for the cancelled frame. ' : '') +
            'Clear the wall to let it land.'
          : move
            ? 'All three drones are back. ' +
              (s.missing ? 'Five undelivered steel came back with the last drone. ' : '') +
              'The wagon can leave.'
            : late
              ? 'All drones are aboard. Advance to Depart to move.'
              : 'New deliveries stop when the move order arrives. Drones that already have a job can finish it.',
    ];
  },
  'This combines two recorded tests into one schematic. The level III bay has three drones and a 24-cell radius. The platform test used three deliveries of five steel. In separate Courier and Caravan tests a blocked drone waited another 300 ticks, returned the steel from a cancelled job and released the wagon. The wall here isolates the last flight only.',
);
