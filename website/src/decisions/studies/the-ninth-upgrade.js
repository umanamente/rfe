import {
  study,
  fmt,
  C,
  seq,
  row,
  pick,
  slide,
  facts,
  paper,
  table,
  svg,
  rect,
  line,
  text,
  icon,
} from '../study.js';

import economy from '../../generated/wagon-prices.json';

const money = ['Steel', 'Silver', 'Components', 'Plasteel', 'Advanced parts', 'Gold'];
const fleet = (model) => (model ? economy.network : economy.platform);
const price = (number, model) => fleet(model).prices[number - 1];
const mods = economy.upgrades;
export default study(
  'Another wagon or a larger cargo bed?',
  'Build a fleet of one model. Compare the next chassis with an upgrade package for one of the wagons you already own.',
  { model: 0, n: 2, hold: 1, drive: 0, bay: 0 },
  (s) =>
    row(pick(s, 'model', ['Platform', 'Courier', 'Caravan']), slide(s, 'n', 'Fleet size', 1, 12)) +
    row(
      slide(s, 'hold', 'Cargo bed', 0, fleet(s.model).limits[0]),
      slide(s, 'drive', 'Engine', 0, fleet(s.model).limits[1]),
      slide(s, 'bay', 'Drone bay', 0, fleet(s.model).limits[2]),
    ),
  (s) => {
    const base = !!s.model,
      owned = money.map((_, i) =>
        Array.from({ length: s.n }, (_, j) => price(j + 1, base)[i]).reduce((a, b) => a + b, 0),
      ),
      next = price(s.n + 1, base);
    const pack = money.map((_, i) => mods[0][i] * s.hold + mods[1][i] * s.drive + mods[2][i] * s.bay);
    const slots = base ? 2 : 4,
      up = base ? 2 + s.hold : [4, 6, 7, 8][s.hold],
      max = price(10, base)[0];
    let art =
      icon(['Platform', 'Courier', 'Caravan'][s.model], 64, 69, 108) +
      text(137, 23, 'Steel per chassis', 'n', 16, 'start') +
      line(138, 117, 574, 117, 'n', 1);
    art += seq(13, (i) => {
      const h = 4 + (price(i + 1, base)[0] / max) * 84;
      return (
        rect(141 + 33 * i, 116 - h, 25, h, i < s.n ? C.b : i === s.n ? C.a : '#d8e3e1', 3) +
        text(154 + i * 33, 137, i + 1, i === s.n ? 'a' : 'n', 14)
      );
    });
    return [
      paper(
        svg(148, art, 'Steel cost by wagon number') +
          table(
            ['Resource', 'Fleet so far', 'Next wagon', 'Upgrades'],
            money.map((name, i) => [name, fmt(owned[i]), fmt(next[i]), fmt(pack[i])]),
          ),
      ) +
        facts(
          ['Current fleet', slots * s.n + ' slots', 'b'],
          ['One more wagon', slots * (s.n + 1) + ' slots', 'a'],
          ['Upgrade one wagon', slots * (s.n - 1) + up + ' slots', 'g'],
        ),
      'Blue bars show purchases so far. The next wagon is orange. ' +
        (s.n === 2 && !base && s.hold === 1 && !s.drive && !s.bay && next[0] === pack[0]
          ? 'The first bed upgrade costs as much steel as the third wagon, but it adds two slots to one vehicle.'
          : 'Another vehicle can serve a second site. The upgrades keep the same fleet size and improve one wagon.'),
    ];
  },
  'The model uses the purchase and upgrade prices in WagonEconomy.cs. Every chassis, frame and blueprint on the map counts towards the same price step, capped at ten. The table assumes a new fleet on an empty map. The engine and drone bay add no cargo slots. Levels start at zero.',
  (s, k) => {
    if (k === 'model') {
      const limits = fleet(s.model).limits;
      for (const [i, key] of ['hold', 'drive', 'bay'].entries()) s[key] = Math.min(limits[i], s[key]);
    }
  },
);
