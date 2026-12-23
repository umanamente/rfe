/** Prepares the machine code of the mod for the browser build: the file list, single classes and building definitions. */
import { existsSync, readFileSync, rmSync } from 'node:fs';
import { join, posix as slash } from 'node:path';
import sharp from 'sharp';
import { checkout, posix, root, save, walk } from './lib.mjs';

/** Cuts one type out of a C# file whose other types belong to the user interface of the game. */
export function slice(text, name, file = '') {
  const start = new RegExp(`^[ \\t]*(?:(?:public|internal|private|static|sealed|abstract|readonly|partial)\\s+)*(?:class|interface|struct|enum|record(?:\\s+struct)?)\\s+${name}\\b`, 'm').exec(text);
  if (!start) throw Error(`${file}: type ${name} was not found.`);
  let depth = 0, i = start.index, mode = null;
  for (; i < text.length; i++) {
    const c = text[i], two = text.slice(i, i + 2);
    if (mode) {
      if (mode === '"' && c === '\\') i++;
      else if (mode === '//' ? c === '\n' : mode === '/*' ? two === '*/' : c === mode) mode = null;
      continue;
    }
    if (two === '//' || two === '/*') mode = two;
    else if (c === '"' || c === "'") mode = c;
    else if (c === ';' && !depth) { i++; break; }
    else if (c === '{') depth++;
    else if (c === '}' && !--depth) { i++; break; }
  }
  const usings = [...text.matchAll(/^\s*using\s+[^;(]+;/gm)].map(m => m[0].trim());
  const namespace = /^\s*namespace\s+([\w.]+)/m.exec(text)[1];
  return { usings, namespace, code: text.slice(start.index, i) };
}

/** A minimal XML reader for definition files. Text next to child elements is ignored. */
export function xml(text) {
  const top = { name: '', attributes: {}, children: [], value: '' }, stack = [top];
  for (const [, close, name, attributes, empty, value] of text.replace(/<!--[\s\S]*?-->|<\?[\s\S]*?\?>/g, '')
    .matchAll(/<(\/?)([\w.]+)((?:\s+[\w:]+\s*=\s*"[^"]*")*)\s*(\/?)>|([^<]+)/g)) {
    if (value !== undefined) { stack.at(-1).value += value; continue; }
    if (close) { stack.pop(); continue; }
    const node = { name, attributes: Object.fromEntries([...attributes.matchAll(/([\w:]+)\s*=\s*"([^"]*)"/g)].map(m => [m[1], m[2]])), children: [], value: '' };
    stack.at(-1).children.push(node);
    if (!empty) stack.push(node);
  }
  return top.children[0];
}

/** Applies definition inheritance as the game does. */
export function inherit(parent, child) {
  if (/^false$/i.test(child.attributes.Inherit ?? '')) return child;
  if (!child.children.length) return child.value.trim() || !parent.children.length ? child : parent;
  const children = [...parent.children];
  for (const c of child.children) {
    const at = c.name === 'li' ? -1 : children.findIndex(p => p.name === c.name);
    if (at < 0) children.push(c); else children[at] = inherit(children[at], c);
  }
  return { ...child, children, attributes: { ...parent.attributes, ...child.attributes } };
}

/** Pictures by the path that the game uses. A module maps its folders and single files to game paths. */
export function gameTextures(mod) {
  const files = [...walk(mod)].map(f => posix(mod, f)), found = new Map();
  for (const module of files.filter(f => /\/Module\.xml$/.test(f)))
    for (const [, from, to] of readFileSync(join(mod, module), 'utf8').matchAll(/<Map\s+From="([^"]*)"\s+To="(?:[^"]*\/)?Textures\/([^"]*)"/g)) {
      const source = slash.join(slash.dirname(module), from).replace(/\/$/, '');
      for (const file of files) if (file.endsWith('.png') && (file === source || file.startsWith(source + '/')))
        found.set(file === source ? to.slice(0, -4) : to + file.slice(source.length + 1, -4), file);
    }
  return found;
}

const text = s => s.replace(/&lt;/g, '<').replace(/&gt;/g, '>').replace(/&quot;/g, '"').replace(/&amp;/g, '&').trim();
// Attributes other than those of the definition system are values, such as the weight of a bonus.
const own = n => Object.entries(n.attributes).filter(([k]) => !/^(Class|Name|ParentName|Abstract|Inherit|MayRequire\w*)$/.test(k)).map(([name, value]) => ({ name, attributes: {}, children: [], value }));
const node = n => `N(${JSON.stringify(n.name)}, ${JSON.stringify(n.attributes.Class ?? null)}, ${JSON.stringify(n.children.length ? null : text(n.value))}${[...own(n), ...n.children].map(c => ',\n' + node(c)).join('')})`;

/** Reads all definitions of the mod. The result finds one by name, with its inheritance applied. */
export function catalog(mod) {
  const all = [], named = new Map();
  for (const file of walk(mod)) if (/[\\/](?:Data|Shaders)[\\/]Defs[\\/].*\.xml$/.test(file) && !/[\\/]Tests[\\/]/.test(file)) {
    for (const def of xml(readFileSync(file, 'utf8').replace(/^\uFEFF/, ''))?.children ?? []) {
      all.push(def);
      if (def.attributes.Name) named.set(def.attributes.Name, def);
    }
  }
  // Buildings for other mods and expansions arrive as patches. The guide shows them too.
  const added = node => node.name === 'value' ? node.children.filter(c => c.name === 'ThingDef' || c.name === 'RecipeDef') : node.children.flatMap(added);
  for (const file of walk(mod)) if (/[\\/]Data[\\/]Patches[\\/].*\.xml$/.test(file)) {
    const top = xml(readFileSync(file, 'utf8').replace(/^\uFEFF/, ''));
    if (top) all.push(...added(top));
  }
  const resolve = def => {
    const parent = named.get(def.attributes.ParentName);
    return parent ? inherit(resolve(parent), def) : def;
  };
  return name => {
    const def = all.find(d => d.children.some(c => c.name === 'defName' && c.value.trim() === name));
    if (!def) throw Error(`${name} is not defined in the mod any more. Update website/game/sources.json or the article that shows it.`);
    return resolve(def);
  };
}

export async function prepare(mod) {
  const settings = JSON.parse(readFileSync(join(root, 'game/sources.json'), 'utf8')), output = join(root, 'game/Generated');
  rmSync(output, { recursive: true, force: true });
  const files = settings.files.flatMap(entry => {
    const path = join(mod, entry);
    if (!existsSync(path)) throw Error(`${entry} is not in the mod any more. Update website/game/sources.json.`);
    return entry.endsWith('.cs') ? [path] : [...walk(path)].filter(f => f.endsWith('.cs'));
  });
  save(join(output, 'Sources.props'), `<Project>\n  <ItemGroup>\n${files.map(f => `    <Compile Include="${f}" />`).join('\n')}\n${Object.entries(settings.embedded).map(([name, f]) => `    <EmbeddedResource Include="${join(mod, f)}" LogicalName="${name}" />`).join('\n')}\n${settings.measured.map(name => `    <EmbeddedResource Include="${join(output, name + '.rgba')}" LogicalName="Site/Items/${name}" />`).join('\n')}\n  </ItemGroup>\n</Project>\n`);
  for (const entry of settings.types) {
    const [file, names] = entry.split('#'), source = readFileSync(join(mod, file), 'utf8').replace(/^\uFEFF/, '');
    const parts = names.split(',').map(name => slice(source, name, file));
    save(join(output, names.split(',')[0] + '.cs'), `${parts[0].usings.join('\n')}\nnamespace ${parts[0].namespace};\n${parts.map(p => p.code).join('\n')}\n`);
  }
  // Machines that measure a picture of goods, such as the art printer, get its pixels in a small size.
  for (const name of settings.measured) await sharp(join(root, 'game/Art/Items', name + '.svg')).resize(96, 96).ensureAlpha().raw().toBuffer().then(data => save(join(output, name + '.rgba'), data));
  // The English texts that machines write on their displays.
  const words = settings.words.flatMap(file => xml(readFileSync(join(mod, file), 'utf8').replace(/^\uFEFF/, '')).children);
  save(join(output, 'Words.cs'), `namespace Web;\ninternal static class Words\n{\n    internal static readonly System.Collections.Generic.Dictionary<string, string> English = new()\n    {\n${words.map(w => `        [${JSON.stringify(w.name)}] = ${JSON.stringify(w.value)},`).join('\n')}\n    };\n}\n`);
  const defs = settings.defs.map(catalog(mod));
  // Memorial works are entries of a catalog file. In the scenes they are buildings like all others.
  const leaf = (name, value) => ({ name, attributes: {}, children: [], value });
  for (const work of xml(readFileSync(join(mod, settings.works), 'utf8')).children) defs.push({ name: 'ThingDef', attributes: {}, value: '', children: [
    leaf('defName', work.children.find(c => c.name === 'id').value), work.children.find(c => c.name === 'graphicData'),
    { name: 'statBases', attributes: {}, value: '', children: [leaf('MaxHitPoints', '150')] }] });
  save(join(output, 'Defs.cs'), `namespace Web;\ninternal static partial class Defs\n{\n    private static readonly string[] Unused = [${settings.unusedParts.map(s => JSON.stringify(s)).join(', ')}];\n    private static Node[] Data() => [\n${defs.map(node).join(',\n')}];\n}\n`);
  return { files: files.length, types: settings.types.length, defs: defs.length };
}

if (import.meta.filename === process.argv[1]) {
  const mod = checkout().path, r = await prepare(mod);
  console.log(`Prepared ${r.files} source files, ${r.types} partial files and ${r.defs} definitions.`);
}
