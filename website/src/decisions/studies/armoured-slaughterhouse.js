import { study, seq, row, pick, facts, paper, svg, rect, line, text, icon } from '../study.js';

export default study(
  'Which effects reach the workshop?',
  'Select a machine and an animal. Trace the difference between the flash inside the chamber and an effect on the map.',
  { armor: 1, animal: 0 },
  (s) =>
    row(
      pick(s, 'armor', ['Standard', 'Armoured T2']),
      pick(s, 'animal', ['Boomalope', 'Boomrat', 'Sheep', 'Unknown effect']),
    ),
  (s) => {
    const blast = s.animal < 2,
      unknown = s.animal === 3,
      inside = s.armor && blast,
      map = blast && !inside,
      c = unknown ? 'a' : map ? 'r' : 'g',
      known = s.armor ? !unknown : s.animal === 0;
    let art =
      rect(2, 6, 576, 147, 'n', 8, 'l') +
      rect(190, 15, 197, 130, 'w', 8, 'l') +
      text(93, 45, 'Effect', 'n') +
      text(93, 92, unknown ? 'Unknown' : blast ? 'Explosion' : 'None', unknown ? 'a' : blast ? 'r' : 'n', 18) +
      icon(s.armor ? 'BoltIcon' : map ? 'SlaughterScorched' : 'SlaughterIcon', 289, 80, 115);
    art +=
      line(148, 80, 212, 80, blast ? 'a' : 'n', 2, true, true) +
      text(486, 45, 'On the map', 'n') +
      text(486, 92, unknown ? 'Uncertain' : map ? 'Blast' : 'No blast', c, 20);
    if (map || unknown) art += line(355, 80, 416, 80, c, 3, true, true);
    if (blast)
      art += seq(10, (i) => {
        let a = (i * Math.PI) / 5,
          r = inside ? 23 : 64;
        return line(
          289 + r * Math.cos(a),
          80 + r * 0.73 * Math.sin(a),
          289 + (r + 13) * Math.cos(a),
          80 + (r + 13) * 0.73 * Math.sin(a),
          inside ? '#ffbe41' : 'r',
          3,
        );
      });
    return [
      paper(svg(160, art, 'Effect routing from animal to machine and map')) +
        facts(
          ['Chamber', unknown ? 'Warning' : inside ? 'Internal flash' : map ? 'Uncontained' : 'Normal cycle', c],
          ['Recorded hit points', known ? (s.armor ? '450 → 450' : '200 → 137') : 'No reading', c],
          ['Recorded fires', known ? (s.armor ? '0' : '4') : 'No reading', c],
        ),
      unknown
        ? 'A mod can add an effect the machine does not recognise. The settings panel warns before the player enables the animal.'
        : inside
          ? 'The armoured machine shows the flash through the windows and contains this explosion.'
          : map
            ? 'The blast is centred on the machine. A fire or damage can reach the surrounding cells.'
            : 'An ordinary sheep has no explosion to contain.',
    ];
  },
  'These are individual recorded cases. The standard boomalope test produced four fires. Fire counts vary between runs. No hit point or fire readings are inferred for untested combinations. The filter reads the definitions without triggering the effect.',
);
