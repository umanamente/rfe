/** Site-only simulations accompany the same examples as the Markdown. Keep every original figure and table. */
import { execFileSync } from 'node:child_process';
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { basename, join } from 'node:path';

const figure = (name) => (block) => block.includes(`data-figure="${name}"`);
const table = (block) => block.startsWith('| ');
const end = (_, i, blocks) => i === blocks.length - 1;

// An anchor is one complete block after processing the pictures. Prefer a named figure or table.
// For a few examples the relevant paragraph precedes the first illustration.
export const placements = {
  'two-ticks-at-every-joint': figure('handoff-flow'),
  'the-pickup-hand': (block) => block.includes('leave the whole stack in place'),
  'when-the-store-flies-away': figure('far-port'),
  'the-ninth-upgrade': figure('wagon-upgrades'),
  'one-turntable': figure('rotor-setup'),
  'shared-repeat-counts': table,
  'the-meal-behind-the-wall': (block) => block.startsWith('The repair asks'),
  'merging-inside-storage': figure('inventory-stacks'),
  'two-way-smart-port': figure('duplex-both'),
  'ten-thousand-idle-stacks': figure('archive-tick'),
  'opening-the-drone-hatch': end,
  'between-two-batches': end,
  'armoured-slaughterhouse': figure('chamber-armoured'),
  'the-304-triangle-auger': figure('auger-meshes'),
  'drill-lighting': end,
  'filming-a-paused-game': (block) => block.includes('60 ticks per second at normal speed'),
  'why-the-film-stuttered-on-one-phone': table,
  'the-same-code-in-the-browser': figure('live-belts'),
  'two-factories-enabled': table,
  'add-ons-that-require-revived': (block) => block.startsWith('We limited the edit to conditions'),
  'thornsworth-prints': (block) => block.startsWith('That explained why'),
  'the-wagon-drone-bay': end,
};

export function insertStudy(article, body) {
  const anchor = placements[article];
  if (!anchor) return body;
  const blocks = body.trimEnd().split('\n\n');
  if (blocks.filter(anchor).length !== 1) throw Error(`${article}: expected exactly one diagram position`);
  const slot = `<div class="panel" id="interactive" data-study="${article}" data-pagefind-ignore hidden></div>`;
  blocks.splice(blocks.findIndex(anchor) + 1, 0, slot);
  return blocks.join('\n\n') + '\n';
}

// Use the exact illustrations already being published with the record. Only the wagon icons
// need an additional conversion from the mod. No generated URL is checked in.
export async function studyImages(root, mod, base, pictures, sharp) {
  const images = {};
  for (const entry of pictures.values()) {
    const name = basename(entry.file, '.png');
    if (['Printer', 'Pegasus', 'SlaughterIcon', 'SlaughterScorched', 'BoltIcon', 'gpu14-100', 'gpu14-1000', 'gpu14-5000'].includes(name))
      images[name] = entry.url;
  }
  for (const name of ['Platform', 'Courier', 'Caravan']) {
    const from = join(mod, 'Modules/Logistics/Wagons/Graphics/Textures', name + 'Icon.png');
    const to = `library/wagon-${name.toLowerCase()}.webp`;
    await sharp(from)
      .resize(220, 220, { fit: 'inside', withoutEnlargement: false })
      .webp({ lossless: true })
      .toFile(join(root, 'public', to));
    images[name] = base + '/' + to;
  }
  if (Object.keys(images).length !== 11)
    throw Error('Missing illustration for a decision diagram');
  return images;
}

// The middle-fidelity mesh comes from the pinned release. The other three are archived prototypes.
export function augerMeshes(root, mod) {
  const archive = join(root, '../assets/models/decisions');
  return [
    [join(archive, 'auger-original.mesh'), 2544],
    [join(mod, 'Modules/Mining/Drills/Graphics/Models/AugerMkI.mesh'), 304],
    [join(archive, 'auger-triangular.mesh'), 21],
    [join(archive, 'auger-flat.mesh'), 14],
  ].map(([file, triangles]) => {
    const mesh = readFileSync(file);
    if (mesh.readUInt32LE(4) !== 3 * triangles || mesh.length !== 8 + mesh.readUInt32LE(0) * 28 + 6 * triangles)
      throw Error('Unexpected drill geometry in ' + file);
    return mesh.toString('base64');
  });
}

// Use the game's prices and upgrade limits without starting the WebAssembly runtime in this article.
export function wagonPrices(root, mod) {
  const cache = join(root, '.cache');
  mkdirSync(cache, { recursive: true });
  const program = join(cache, 'WagonPrices.cs');
  const output = join(cache, 'wagon-prices.json');
  const economy = join(mod, 'Modules/Logistics/Wagons/Code/Supply/WagonEconomy.cs');
  writeFileSync(
    program,
    readFileSync(economy, 'utf8') + '\n' + readFileSync(join(root, 'tools/WagonPrices.cs'), 'utf8'),
  );
  execFileSync('dotnet', ['run', '--file', program, '--', output], { cwd: cache, stdio: 'inherit' });
  return JSON.parse(readFileSync(output, 'utf8'));
}
