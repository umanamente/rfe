import { study, seq, row, pick, facts, paper, svg, rect, line, text, dot } from '../study.js';

export default study(
  'Which code runs in both places?',
  'Trace a machine from its map to a frame on the screen. Select a stage to see what the website reuses.',
  { part: 1, kind: 0 },
  (s) =>
    row(pick(s, 'kind', ['Slaughterhouse', 'Conveyor'])) +
    row(pick(s, 'part', ['1. World', '2. Machine', '3. Draw calls', '4. GPU'])),
  (s) => {
    const machine = s.kind ? 'Belt handoff' : 'Claw and hatch';
    const rows = [
      ['RimWorld map', 'Small test map'],
      [machine, machine],
      ['Mesh + material', 'Draw command list'],
      ['Game renderer', 'WebGL 2'],
    ];
    let a =
      text(140, 26, 'In the game', 'b', 20, 'middle', 650) +
      text(442, 26, 'On the website', 'g', 20, 'middle', 650);
    rows.forEach(([left, right], i) => {
      const y = 65 + i * 81,
        active = i === s.part;
      if (i)
        a += seq(2, (j) =>
          line(140 + 302 * j, y - 52, 140 + 302 * j, y - 32, i <= s.part ? 'b' : 'l', 2, false, true),
        );
      a += seq(2, (j) => {
        let c = i === 1 ? 'a' : j ? 'g' : 'b',
          x = 15 + j * 302;
        return (
          rect(x, y - 25, 250, 52, active ? c : 'w', 7, active ? c : 'l', active ? 2 : 1) +
          text(x + 125, y + 6, j ? right : left, active ? c : 'd', 18, 'middle', active ? 650 : 490)
        );
      });
      if (i === 1)
        a += line(266, y, 316, y, 'a', 2, true) + dot(291, y, 16, 'w', 'a') + text(291, y + 6, '=', 'a', 19);
    });
    const info = s.kind
      ? 'Both versions use the same source for the handoff. A timing fix in the mod therefore reaches the next browser build.'
      : 'The code that moves the claw and closes the hatch comes from the mod. It runs against a substitute map in the browser.';
    return [
      paper(svg(348, a, 'Parallel rendering paths for the game and the website')) +
        facts(['Shared source', 'C# machine code', 'a'], ['Web runtime', '.NET on WebAssembly', 'g']),
      [
        'The game supplies a colony. The page supplies a deliberately small map, a clock and only the objects used in the scene.',
        info,
        'The game receives meshes, materials and values. The browser adapter records a list of drawing commands for the page.',
        'The browser renderer knows how to draw geometry. It does not decide how a factory works. The site adapts shaders for WebGL 2.',
      ][s.part],
    ];
  },
  'The site compiles selected C# files with a stand-in for the game APIs. WebAssembly runs the machine logic, and WebGL 2 draws the scene using GLSL ES 3.00. This diagram traces responsibilities. It does not load a colony or execute the mod.',
);
