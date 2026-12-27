import {
  study,
  row,
  group,
  sw,
  pick,
  facts,
  paper,
  svg,
  rect,
  line,
  path,
  text,
  person,
  store,
  port,
  grid,
} from '../study.js';

export default study(
  'Which port can the colonist reach?',
  'A hungry colonist needs a meal from a sealed store. Change the nearer port or close the route to the far one.',
  { rule: 0, wall: 1, power: 1, match: 1, far: 1, access: 1 },
  (s) =>
    row(pick(s, 'rule', ['Earlier search', 'Revised search'])) +
    group('Near port', sw(s, 'wall', 'Wall'), sw(s, 'power', 'Powered'), sw(s, 'match', 'Right store')) +
    row(sw(s, 'far', 'Far port open'), sw(s, 'access', 'Allow sealed store')),
  (s) => {
    const near = s.match && s.power && !s.wall,
      chosen = !s.access ? 0 : !s.rule || near ? 1 : s.far ? 2 : 0,
      ok = chosen === 1 ? near : chosen === 2;
    const wall = (x, y, w, h) => rect(x, y, w, h, '#92a6a4', 2, '#698885');
    let a =
      grid(3, 2, 574, 223) +
      rect(404, 12, 157, 201, 'n', 4, 'n', 4) +
      store(481, 88) +
      text(481, 144, 'Sealed store') +
      text(481, 167, ok ? '4 meals left' : '5 meals at start', 'n', 16);
    a +=
      path('M369 186H422V88H447', 'g', 2, true) +
      path(s.match ? 'M227 65H443' : 'M227 65H305V22', s.match ? 'b' : 'r', 2, true);
    if (!s.match) a += text(303, 17, 'Other store', 'r', 14);
    if (s.wall) a += rect(157, 24, 92, 88, 'none', 5, '#718989', 8);
    if (!s.far) a += wall(288, 148, 9, 77) + wall(288, 145, 110, 9);
    if (chosen === 1) a += line(86, 65, 178, 65, ok ? 'g' : 'r', 3, !ok, true);
    if (chosen === 2) a += path('M67 91V186H315', 'g', 3, false, true);
    a +=
      person(66, 65) +
      text(66, 34, 'Colonist') +
      port(204, 65, near ? 'g' : 'r') +
      text(204, 137, 'Near port') +
      port(346, 186, s.far ? 'g' : 'r') +
      text(346, 131, 'Far port');
    return [
      paper(svg(231, a, 'A near port behind a wall and a longer walk to a usable port')) +
        facts(
          ['Search result', ['No port', 'Near port', 'Far port'][chosen], ok ? 'g' : 'a'],
          ['Colonist', ok ? 'Eats one meal' : 'Still hungry', ok ? 'g' : 'r'],
        ),
      !s.access
        ? 'With this setting off, the colonist must be able to reach the store itself. The store here is sealed.'
        : !s.rule
          ? 'The earlier search favours the shortest straight line. ' +
            (ok ? 'Here the nearest port also works.' : 'The selected port cannot complete this trip.')
          : near
            ? 'The nearer port meets all the conditions and wins.'
            : s.far
              ? 'The nearest candidate fails a check. The far port reaches the right store and has a clear route.'
              : 'Neither port works. The revised search leaves the meal in storage.',
    ];
  },
  'The original failure sent a meal to the port behind the wall. The revised search also rejects occupied, unpowered, forbidden and unrelated ports. Reachability belongs to the person fetching the meal. These paths illustrate the checks on a simplified map.',
);
