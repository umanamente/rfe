import { study, row, group, sw, pick, flow, paper, svg, line, path, text, flag } from '../study.js';

export default study(
  'Why can an enabled add-on still lose a building?',
  'An older add-on expects Revived. Follow its requirement through the package list, load order and XML definitions.',
  { provider: 0, cycle: 0, xml: 0 },
  (s) =>
    group('Provider', pick(s, 'provider', ['Evolved', 'Revived', 'Alternate', 'Missing'])) +
    row(
      s.provider === 0 ? sw(s, 'cycle', 'Opposing load order') : '',
      pick(s, 'xml', ['Legacy XML', 'Both versions', 'No XML gate']),
    ),
  (s) => {
    const e = s.provider === 0,
      has = s.provider !== 3,
      blocked = !has || (e && s.cycle),
      old = s.provider === 1,
      alt = s.provider === 2;
    const packageState = !has ? 'No provider' : e ? 'Offer Evolved' : 'Already satisfied';
    const result = blocked
      ? 'Check manually'
      : s.xml === 2
        ? 'Included'
        : old
          ? 'Revived definition'
          : alt
            ? 'Legacy gate fails'
            : s.xml === 1
              ? 'Evolved definition'
              : 'Adapt in memory';
    const note = blocked
      ? !has
        ? 'No active package meets the requirement.'
        : 'An automatic ordering rule would close a dependency loop. Evolved leaves this requirement alone.'
      : s.xml === 2
        ? 'The building has no extra XML condition. Package order alone clears this example.'
        : old
          ? 'The original requirement is satisfied and the original definition is available.'
          : alt
            ? 'An accepted alternative can satisfy a package requirement while a separate XML condition still asks specifically for Revived.'
            : s.xml === 1
              ? 'A second file already supplies an Evolved definition. Adapting the earlier one could enable two copies.'
              : 'The add-on has only the legacy condition. This eligible definition can be adapted in memory without changing the Workshop files.';
    return [
      flow(
        [
          '01 · Packages',
          packageState,
          ['Revived requested', 'Original enabled', 'Alternative enabled', 'No match'][s.provider],
          has ? 'b' : 'r',
        ],
        [
          '02 · Load order',
          !has ? 'Not reached' : e && s.cycle ? 'Cycle detected' : e ? 'Factory first' : 'Keep order',
          e && s.cycle ? 'Add-on leads back to factory' : 'Check before editing',
          blocked ? 'a' : 'g',
        ],
        [
          '03 · Definition',
          result,
          ['MayRequire', 'Two XML files', 'No condition'][s.xml],
          blocked ? 'n' : alt && s.xml !== 2 ? 'r' : 'g',
        ],
      ) +
        paper(
          svg(
            96,
            flag(94, 47, 'Factory', 'b', 150) +
              flag(486, 47, 'Add-on', 'g', 150) +
              line(177, 44, 400, 44, has ? 'b' : 'n', 2, !has, true) +
              text(290, 28, 'Required order', 'n', 15) +
              (e && s.cycle
                ? path('M410 64 Q290 114 172 64', 'r', 2, true, true) + text(291, 78, 'Opposing rule', 'r', 15)
                : ''),
            'Dependency direction and an optional reverse edge',
          ),
        ),
      note,
    ];
  },
  'A simplified eligible add-on with Revived as its primary requirement. MayRequire and MayRequireAnyOf on complete definitions are evaluated after scanning the package. An explicit Evolved condition elsewhere cancels the proposed rewrite. Passing these checks does not certify every add-on as compatible.',
);
