/** The retexture packs of the live demos, as the build of the scenes has left them. */
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

const read = name => JSON.parse(readFileSync(join(process.cwd(), 'public/live/packs', name), 'utf8'));
const machines = read('demos.json');
/** `demos` names the live demos in which the pack changes something. */
export const packs = read('packs.json').map(p => ({ ...p, demos: Object.entries(machines).filter(([, inside]) => inside.some(m => p.machines.includes(m))).map(([demo]) => demo) }));
