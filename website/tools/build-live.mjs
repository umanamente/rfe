/** Builds the live scenes from the mod: machine code to WebAssembly, shaders and textures. */
import { execFileSync } from 'node:child_process';
import { appendFileSync, cpSync, mkdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { basename, dirname, join } from 'node:path';
import sharp from 'sharp';
import { checkout, posix, root, save, walk } from './lib.mjs';
import { catalog, gameTextures, prepare } from './game-code.mjs';
import { portraits } from './portraits.mjs';
import { pages as scenes } from '../src/guide/scenes.js';
import { convert, convertKernel, programs } from './shaders.mjs';

const { path: mod } = checkout(), output = join(root, 'public/live');
await prepare(mod);
const settings = JSON.parse(readFileSync(join(root, 'game/sources.json'), 'utf8'));
rmSync(join(root, '.cache/live'), { recursive: true, force: true }); // file names carry hashes, old ones would pile up
execFileSync('dotnet', ['publish', '-c', 'Release', '-o', join(root, '.cache/live')], { cwd: join(root, 'game'), stdio: ['ignore', 'pipe', 'inherit'] });
rmSync(output, { recursive: true, force: true });
mkdirSync(output, { recursive: true });
cpSync(join(root, '.cache/live/wwwroot/_framework'), join(output, '_framework'), { recursive: true });

const files = [...walk(mod)].map(f => posix(mod, f)).filter(f => !f.startsWith('.git/') && !f.startsWith('.local/'));
const code = readFileSync(join(root, 'game/Shim/ModStubs.cs'), 'utf8') + files.filter(f => f.endsWith('.cs') && listed(f)).map(f => readFileSync(join(mod, f), 'utf8')).join('\n')
  + [...walk(join(root, 'game/Scenes')), ...walk(join(root, 'game/Generated')), ...walk(join(root, 'game/Shim'))].filter(f => f.endsWith('.cs')).map(f => readFileSync(f, 'utf8')).join('\n')
  + [...settings.pictures, ...settings.shaders].map(p => JSON.stringify(p)).join('\n'); // names that the code puts together from parts, and pictures of the articles
function listed(file) { return settings.files.some(e => file === e || file.startsWith(e + '/')); }

// Only shaders that the compiled code names are sent to the browser.
const stages = new Map(files.filter(f => f.endsWith('.glsl')).map(f => [f.split('/').at(-1), readFileSync(join(mod, f), 'utf8')]));
const used = files.filter(f => /\/Shaders\/Defs\/.*\.xml$/.test(f)).flatMap(f => programs(readFileSync(join(mod, f), 'utf8'), f)).filter(p => code.includes(`"${p.defName}"`));
const shaders = { programs: [], stages: {}, code: {}, kernels: {} };
// Animation kernels. A kernel that reads a picture builds the frost of a cold port, which no scene has.
for (const [name, text] of stages) if (name.endsWith('.comp.glsl') && code.includes(`"${name}"`) && !text.includes('sampler2D')) shaders.kernels[name] = convertKernel(name, n => stages.get(n));
for (const p of used) {
  shaders.programs.push({ defName: p.defName, vertex: p.vertex, fragment: p.fragment, state: p.state, engineVertex: stages.has(p.vertex) ? null : p.vertex });
  for (const name of [p.vertex, p.fragment]) if (stages.has(name) && !shaders.code[name]) {
    const { code: text, interfaces } = convert(name, n => stages.get(n));
    shaders.code[name] = text;
    shaders.stages[name] = { interfaces };
  }
}

// A picture with _m is the color mask of the picture without it.
// Textures: a module maps its folder or single files to game paths. Take a file if the code names it or its folder prefix plus name.
// The site keeps the prizes of the game secret: it gets only the shape of the sheet that covers a picture.
let count = 0;
async function secret(file) {
  const { width, height } = await sharp(file).metadata(), sheet = join(root, 'game/Art/Scenery', `Sheet${basename(file).replace(/_m?\.png$|\.png$/, '')}.png`);
  // The sheet hangs a little outside the work, so its middle part has the size of the picture.
  const { width: full } = await sharp(sheet).metadata(), edge = Math.round(full * .1);
  const shape = await sharp(await sharp(sheet).extract({ left: edge, top: edge, width: full - 2 * edge, height: full - 2 * edge }).toBuffer()).resize(Math.round(width * .94), Math.round(height * .94), { fit: 'fill' })
    .extend({ left: Math.round(width * .03), right: width - Math.round(width * .94) - Math.round(width * .03), top: Math.round(height * .03), bottom: height - Math.round(height * .94) - Math.round(height * .03), background: '#0000' }).ensureAlpha().extractChannel('alpha').raw().toBuffer();
  return sharp({ create: { width, height, channels: 3, background: '#000' } }).joinChannel(shape, { raw: { width, height, channels: 1 } }).png().toBuffer();
}
for (const module of files.filter(f => /\/Module\.xml$/.test(f))) {
  for (const [, from, to] of readFileSync(join(mod, module), 'utf8').matchAll(/<Map\s+From="([^"]*)"\s+To="(?:[^"]*\/)?Textures\/([^"]*)"/g)) {
    const folder = posix('/', join('/', dirname(module), from));
    for (const file of files.filter(f => (f === folder || f.startsWith(folder + '/')) && f.endsWith('.png'))) {
      const path = file === folder ? to.slice(0, -4) : to + file.slice(folder.length + 1, -4), name = path.split('/').at(-1);
      if (!new RegExp(`"(?:${path.split('/').slice(0, -1).join('/')}/)?${name.replace(/_(?:m|(?:north|east|south|west)m?)$/, '').replace(/\d$/, '\\d?')}"`).test(code)) continue;
      const target = join(output, 'textures', path + '.webp');
      mkdirSync(dirname(target), { recursive: true });
      const surprise = settings.surprises[path.replace(/_m$/, '')];
      await sharp(surprise ? await secret(join(mod, file)) : join(mod, file)).webp({ quality: 92, alphaQuality: 95, smartSubsample: true }).toFile(target);
      count++;
    }
  }
}
// The drills have close views, so their vector artwork is rendered again in a larger size.
const large = join(root, '.cache/drills');
execFileSync('python3', [join(root, 'tools/drills.py'), mod, large], { stdio: 'inherit' });
for (const file of walk(large)) await sharp(file).webp({ quality: 88, alphaQuality: 92, smartSubsample: true }).toFile(join(output, 'textures', posix(large, file).replace(/png$/, 'webp')));
// Animals, goods and scenery are drawn for the site.
for (const file of walk(join(root, 'game/Art'))) if (/\.(svg|png)$/.test(file)) {
  const target = join(output, 'textures/Site', posix(join(root, 'game/Art'), file).replace(/\.\w+$/, '.webp'));
  mkdirSync(dirname(target), { recursive: true });
  await sharp(file, { density: 144 }).webp({ quality: 90 }).toFile(target);
  count++;
}
// The spray shader of the mod asks for a picture of the base game. The site has its own drops.
mkdirSync(join(output, 'textures/Things/Mote'), { recursive: true });
cpSync(join(output, 'textures/Site/Effects/Splash.webp'), join(output, 'textures/Things/Mote/BloodSplash.webp'));
shaders.textures = [...walk(join(output, 'textures'))].map(f => posix(join(output, 'textures'), f).slice(0, -5));
// One file for each folder. Pictures that the articles show directly stay single files.
const pages = [...walk(join(root, '../content/guide')), ...walk(join(root, 'src/guide')), ...walk(join(root, 'src/components')), ...walk(join(root, 'src/pages'))].filter(f => /\.(html|js|astro)$/.test(f)).map(f => readFileSync(f, 'utf8')).join('\n');
shaders.packs = {};
for (const path of shaders.textures) {
  if (/^Site\/(Items|Animals)\//.test(path) || pages.includes(`textures/${path}.webp`)) continue;
  const folder = dirname(path), pack = shaders.packs[folder] ??= {}, file = join(output, 'textures', path + '.webp'), data = readFileSync(file);
  pack[path.slice(folder.length + 1)] = [Object.values(pack).reduce((sum, [, size]) => sum + size, 0), data.length];
  appendFileSync(join(output, 'textures', folder + '.pack.webp'), data);
  rmSync(file);
}
save(join(output, 'shaders.json'), JSON.stringify(shaders));
cpSync(join(root, 'src/live'), output, { recursive: true });

// Articles show a device as the build menu of the game does: at work, with its lights on. A device without such an icon is
// photographed in its scene.
const find = catalog(mod), value = (def, ...path) => path.reduce((n, name) => n?.children.find(c => c.name === name), def)?.value.trim();
const pictures = gameTextures(mod);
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
const { factory, ...articles } = scenes;
await portraits(output, settings.portraits, articles);
console.log(`Built the live scenes: ${used.length} shaders, ${count} textures, ${shown.size} pictures of devices.`);
