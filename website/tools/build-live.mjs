/** Builds the live scenes: the machines of the mod from the library of the Pack Studio, with the scenes and the artwork of the site. */
import { execFileSync } from 'node:child_process';
import { mkdirSync, readFileSync } from 'node:fs';
import { basename, join } from 'node:path';
import { build } from 'rfe-pack-studio/live';
import { catalog, gameTextures } from 'rfe-pack-studio/game-code';
import sharp from 'sharp';
import { checkout, posix, root, save, walk } from './lib.mjs';
import { packs } from './packs.mjs';
import { messages, portraits } from './portraits.mjs';
import { pages as scenes } from '../src/guide/scenes.js';

const { path: mod } = checkout(), output = join(root, 'public/live'), art = join(root, 'scenes/art');
const settings = JSON.parse(readFileSync(join(root, 'scenes/pictures.json'), 'utf8'));
// Pictures that the articles show directly stay single files.
const pages = [...walk(join(root, '../content/guide')), ...walk(join(root, 'src/guide')), ...walk(join(root, 'src/components')), ...walk(join(root, 'src/pages'))].filter(f => /\.(html|js|astro)$/.test(f)).map(f => readFileSync(f, 'utf8')).join('\n');
const pictures = gameTextures(mod);

// The site keeps the prizes of the game secret: it gets only the shape of the sheet that covers a picture.
async function secret(file) {
  const { width, height } = await sharp(file).metadata(), sheet = join(art, 'Scenery', `Sheet${basename(file).replace(/_m?\.png$|\.png$/, '')}.png`);
  // The sheet hangs a little outside the work, so its middle part has the size of the picture.
  const { width: full } = await sharp(sheet).metadata(), edge = Math.round(full * .1);
  const shape = await sharp(await sharp(sheet).extract({ left: edge, top: edge, width: full - 2 * edge, height: full - 2 * edge }).toBuffer()).resize(Math.round(width * .94), Math.round(height * .94), { fit: 'fill' })
    .extend({ left: Math.round(width * .03), right: width - Math.round(width * .94) - Math.round(width * .03), top: Math.round(height * .03), bottom: height - Math.round(height * .94) - Math.round(height * .03), background: '#0000' }).ensureAlpha().extractChannel('alpha').raw().toBuffer();
  return sharp({ create: { width, height, channels: 3, background: '#000' } }).joinChannel(shape, { raw: { width, height, channels: 1 } }).png().toBuffer();
}

async function change(textures) {
  for (const path of Object.keys(settings.surprises)) for (const name of [path, path + '_m'])
    if (pictures.has(name)) await sharp(await secret(join(mod, pictures.get(name)))).webp({ quality: 92, alphaQuality: 95, smartSubsample: true }).toFile(join(textures, name + '.webp'));
  // The drills have close views, so their vector artwork is rendered again in a larger size.
  const large = join(root, '.cache/drills');
  execFileSync('python3', [join(root, 'tools/drills.py'), mod, large], { stdio: 'inherit' });
  for (const file of walk(large)) await sharp(file).webp({ quality: 88, alphaQuality: 92, smartSubsample: true }).toFile(join(textures, posix(large, file).replace(/png$/, 'webp')));
}

const made = await build({ mod, scenes: join(root, 'scenes/code'), art, work: join(root, '.cache/scenes'), output, change, single: path => pages.includes(`textures/${path}.webp`) });

// Articles show a device as the build menu of the game does: at work, with its lights on. A device without such an icon is
// photographed in its scene.
const find = catalog(mod), value = (def, ...path) => path.reduce((n, name) => n?.children.find(c => c.name === name), def)?.value.trim();
const shown = new Set([...pages.matchAll(/live\/devices\/(\w+)\.webp/g)].map(m => m[1]));
mkdirSync(join(output, 'devices'), { recursive: true });
const posed = Object.values(settings.portraits).flat();
for (const name of shown) {
  if (posed.includes(name)) continue;
  const def = find(name), plain = value(def, 'graphicData', 'texPath');
  const file = [value(def, 'uiIconPath'), value(def, 'texturePath'), plain, plain + '_south'].map(p => pictures.get(p)).find(Boolean);
  if (!file) throw Error(`No picture of ${name} in the mod.`);
  let picture = sharp(join(mod, file)).resize(320, 320, { fit: 'inside', withoutEnlargement: true });
  // Floors have one picture for all colors.
  const paint = def.name === 'TerrainDef' && value(def, 'color')?.match(/\d+/g).map(Number);
  if (paint) picture = sharp(await picture.png().toBuffer()).composite([{ input: { create: { width: 1, height: 1, channels: 4, background: { r: paint[0], g: paint[1], b: paint[2], alpha: 1 } } }, tile: true, blend: 'multiply' }]);
  await picture.webp({ quality: 90, alphaQuality: 95 }).toFile(join(output, 'devices', name + '.webp'));
}
mkdirSync(join(output, 'scenes'), { recursive: true });
const looks = await packs(mod), { factory, ...articles } = scenes;
const [machines, said] = await Promise.all([portraits(output, settings.portraits, scenes, Object.keys(articles)), messages(output, looks.map(p => p.id))]);
// A demo offers only the packs that change something in it.
for (const [id, { machines: more = [] }] of Object.entries(scenes)) machines[id].push(...more);
save(join(output, 'packs/demos.json'), JSON.stringify(machines, null, 1) + '\n');
for (const [id, text] of Object.entries(said)) if (text) console.warn(`The mod says about the pack ${id}:\n${text}`);
console.log(`Built the live scenes: ${made.shaders} shaders, ${made.textures} textures, ${shown.size} pictures of devices, ${looks.length} packs.`);
