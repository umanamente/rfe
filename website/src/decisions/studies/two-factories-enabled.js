import { study, seq, row, sw, flow, paper, svg, rect, line, text, flag } from '../study.js';

export default study(
  'Which factory does RimWorld load?',
  'Toggle the three packages. Watch what Evolved is allowed to load before the warning dialog exists.',
  { e: 1, r: 1, l: 0 },
  (s) => row(sw(s, 'e', 'Evolved'), sw(s, 'r', 'Revived'), sw(s, 'l', 'Lite')),
  (s) => {
    const n = s.r + s.l,
      conflict = s.e && n,
      origin = [s.e ? 'Evolved' : '', s.r ? 'Revived' : '', s.l ? 'Lite' : ''].filter(Boolean);
    let a = seq(3, (i) => {
      const yes = i === 0 ? s.e : i === 1 ? s.r : s.l,
        c = yes ? (i ? 'a' : 'b') : 'n';
      return (
        flag(88, 41 + i * 66, ['Evolved', 'Revived', 'Lite'][i], c, 142) +
        line(161, 41 + i * 66, 238, 107, yes ? c : 'l', yes ? 2.2 : 1, !yes, !!yes)
      );
    });
    a +=
      rect(240, 69, 124, 76, 'w', 8, 'n') +
      text(302, 101, 'Load rules', 'd', 17) +
      text(302, 124, 'Evolved', 'n', 15);
    a += seq(2, (i) => {
      const active = s.e && (i ? conflict : !conflict),
        c = active ? (i ? 'a' : 'g') : 'n',
        y = 55 + 104 * i;
      return (
        line(365, 107, 413, y, c, 2, !active, !!active) +
        rect(417, y - 34, 156, 68, active ? c : 'w', 8, c) +
        text(495, y - 4, i ? 'Warning' : 'Full factory', c) +
        text(495, y + 18, active ? 'Load' : 'Skip', c, 15)
      );
    });
    return [
      paper(svg(213, a, 'Package selection and the two possible Evolved assemblies')) +
        flow(
          ['Enabled', origin.join(' + ') || 'None', 'Current profile', 'b'],
          [
            'Before UI',
            !s.e ? 'Evolved off' : conflict ? 'Conflict folder' : 'Normal folders',
            !s.e ? 'No Evolved files' : conflict ? 'Warning library only' : 'Factory and definitions',
            conflict ? 'a' : 'n',
          ],
          [
            'After UI',
            conflict ? 'Show warning' : 'No Evolved warning',
            conflict ? 'Review the active packages' : 'No profile edit',
            'g',
          ],
        ),
      !s.e
        ? 'Only Evolved’s load rules are modelled here. With Evolved disabled, it cannot resolve conflicts between other packages.'
        : !n
          ? 'No older factory is active. The full Evolved library can load.'
          : n === 2
            ? 'Both older packages are present. Evolved stays out of the way. Review the list manually.'
            : s.l
              ? 'Lite triggers the warning path. The automatic Revived switch is a separate operation.'
              : 'Revived already provides the factory. Evolved loads only the warning code and checks the profile before it can offer a switch.',
    ];
  },
  'The regular library is ProjectRimFactory.dll. The alternative is RimFactoryEvolved.Conflict.dll. The load decision happens before language and UI initialisation. A subsequent profile edit needs its own safety checks and backup. These controls never change a game profile.',
);
