/**
 * The retexture packs of the live demos. config/packs.json lists the approved ones, each with a fixed revision.
 * node tools/packs.mjs try <folder or address> [revision]: shows a pack in the local demos. Nothing is approved, and the next build of the scenes removes it.
 * node tools/packs.mjs add <address> <license> [revision]: approves a pack, or a newer revision of an approved one.
 */
import { execFileSync } from 'node:child_process';
import { existsSync, mkdirSync, readFileSync, readdirSync, rmSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';
import sharp from 'sharp';
import { xml } from 'rfe-pack-studio/game-code';
import { bundle } from 'rfe-pack-studio/pack';
import { checkout, root, save } from './lib.mjs';
import { messages } from './portraits.mjs';

const list = join(root, '../config/packs.json'), live = join(root, 'public/live'), ready = join(live, 'packs/packs.json'), cache = join(root, '.cache/packs');
const json = file => JSON.parse(readFileSync(file, 'utf8')), write = (file, value) => save(file, JSON.stringify(value, null, 2) + '\n');
export const approved = () => json(list);

/** Takes one revision of a repository without its history. A branch or nothing gives the newest one. */
function fetch(repository, revision = 'HEAD') {
  if (!/^https:\/\//.test(repository) || revision.startsWith('-')) throw Error(`${repository} ${revision}: expected an https address and a revision.`);
  const known = join(cache, revision);
  if (/^[0-9a-f]{40}$/.test(revision) && existsSync(known)) return { folder: known, revision };
  const work = join(cache, 'fetch'), git = (...args) => execFileSync('git', ['-C', work, ...args], { maxBuffer: 1 << 30, stdio: ['ignore', 'pipe', 'inherit'] });
  rmSync(work, { recursive: true, force: true });
  mkdirSync(work, { recursive: true });
  git('init', '-q');
  git('fetch', '-q', '--depth', '1', repository, revision);
  const found = git('rev-parse', 'FETCH_HEAD').toString().trim(), folder = join(cache, found);
  if (!existsSync(folder)) {
    const files = git('archive', '--format=tar', 'FETCH_HEAD');
    mkdirSync(folder, { recursive: true });
    execFileSync('tar', ['-x', '-C', folder], { input: files });
  }
  rmSync(work, { recursive: true, force: true });
  return { folder, revision: found };
}

/** The pack itself lies in the folder Mod of its repository, or the folder is the pack. */
function inspect(folder) {
  const pack = [join(folder, 'Mod'), folder].find(f => existsSync(join(f, 'About/About.xml')));
  if (!pack) throw Error(`${folder} is not a pack: About/About.xml is missing.`);
  const about = xml(readFileSync(join(pack, 'About/About.xml'), 'utf8').replace(/^\uFEFF/, '')), value = name => about.children.find(c => c.name === name)?.value.trim() ?? '';
  const license = [pack, folder].flatMap(f => readdirSync(f).filter(n => /^LICEN[SC]E(\.\w+)?$/i.test(n)).map(n => join(f, n)))[0];
  // The icon that the game shows for a mod.
  const icon = join(pack, 'About/ModIcon.png');
  return { pack, icon: existsSync(icon) && icon, name: value('name').replace(/^RimFactory Evolved:\s*/, ''), author: value('author'), url: value('url'), text: license ? readFileSync(license, 'utf8') : '' };
}

/** A small picture for the tab of a pack, or for the title of the tabs. */
const picture = async (from, name) => {
  mkdirSync(join(live, 'packs'), { recursive: true });
  await sharp(from).resize(96, 96, { fit: 'contain', background: '#0000' }).webp({ quality: 90, alphaQuality: 95 }).toFile(join(live, 'packs', name + '.webp'));
  return `packs/${name}.webp`;
};

const publish = async ({ id, name, author, page, license, trial }, { pack, icon, text }, mod) => {
  const { size, machines } = await bundle({ pack, mod, output: join(live, 'packs', id + '.pack') });
  console.log(`Pack ${name}: ${machines.size} machines, ${(size / 1e6).toFixed(1)} MB.`);
  if (!icon) console.warn(`${name} has no icon, About/ModIcon.png. Its tab shows a palette.`);
  return { id, name, author, page, license, trial, text, icon: icon ? await picture(icon, id) : 'packs/palette.webp', machines: [...machines] };
};

/** Makes the files of all approved packs. */
export async function packs(mod) {
  const all = [];
  await picture(join(mod, 'Core/Graphics/Textures/Looks.png'), 'palette');
  for (const entry of approved()) {
    const found = inspect(fetch(entry.repository, entry.revision).folder);
    // The files of a pack are published here, and that needs the permission of its author.
    if (!entry.license || !found.text) throw Error(`config/packs.json: ${entry.id} needs a license, in the list and as a file in the pack.`);
    if (!/^[a-z0-9-]+$/.test(entry.id) || ['trial', 'palette'].includes(entry.id) || all.some(p => p.id === entry.id)) throw Error(`config/packs.json: ${entry.id} is not a free name of small letters, digits and hyphens.`);
    all.push(await publish(entry, found, mod));
  }
  write(ready, all);
  return all;
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  const [command, address, ...rest] = process.argv.slice(2);
  if (!address || !['try', 'add'].includes(command) || command === 'add' && !rest[0]) throw Error('Usage: node tools/packs.mjs try <folder or address> [revision], or add <address> <license> [revision]');
  if (command === 'add') {
    const [license, wanted] = rest, repository = address.replace(/\/$|\.git$/g, ''), { folder, revision } = fetch(repository, wanted), { name, author, url, text, icon } = inspect(folder);
    if (!text) throw Error(`${name} has no license file. Ask the author for one before the pack goes to the site.`);
    if (!icon) throw Error(`${name} has no icon, About/ModIcon.png. Ask the author for one: the tab of the pack shows it.`);
    const all = approved(), old = all.find(p => p.repository === repository);
    const id = old?.id ?? name.toLowerCase().replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, ''), entry = { id, name, author, page: old?.page ?? (url || repository), repository, revision, license };
    if (old) Object.assign(old, entry); else all.push(entry);
    write(list, all);
    console.log(`${old ? 'Updated' : 'Added'} ${name} by ${author} in config/packs.json. Build the scenes to see it: npm run live`);
  } else {
    if (!existsSync(ready)) throw Error('Build the live scenes first: npm run live');
    const folder = existsSync(address) ? resolve(address) : fetch(address, rest[0]).folder, found = inspect(folder);
    const made = await publish({ id: 'trial', name: found.name, author: found.author, page: found.url || address, license: '', trial: true }, found, checkout().path);
    write(ready, [...json(ready).filter(p => !p.trial), made]);
    const said = (await messages(live, ['trial'])).trial;
    console.log(said ? `The mod says about the pack:\n${said}` : 'The mod found no mistakes in the pack.');
    console.log('Open the demos with npm run dev and choose the pack above a scene.');
  }
}
