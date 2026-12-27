import { execFile } from 'node:child_process';
import { createHash } from 'node:crypto';
import { existsSync, mkdirSync, readFileSync, renameSync, writeFileSync } from 'node:fs';
import { dirname, join, posix } from 'node:path';
import { promisify } from 'node:util';

const image = /\.(?:gif|png|webp|jpe?g|svg|avif)$/i, film = /\.(?:mp4|webm)$/i, bitmap = /\.(?:gif|png|jpe?g)$/i;
/** A film on YouTube, as an article links to it. */
export const youtube = /^https:\/\/youtu\.be\/([\w-]{11})$/;
const run = promisify(execFile);
/** A change of these settings also changes the names in the cache. */
const settings = { width: 1600, quality: 82, animated: 72 };

/** Resolve the two kinds of source links allowed in the mod's illustrated articles. The promo repository can have former names. */
export function sourceOf(link, page, repositories) {
  const repository = repositories.find(name => link.startsWith(name + '/blob/'));
  if (repository) {
    const ref = /^blob\/([0-9a-f]{40})\/([\w./-]+)(?:\?raw=true)?$/.exec(link.slice(repository.length + 1));
    if (ref && !ref[2].startsWith('assets/') && posix.normalize(ref[2]) === ref[2] && !image.test(ref[2]) && !ref[2].startsWith('.')) return null; // site code
    if (!ref || !ref[2].startsWith('assets/') || posix.normalize(ref[2]) !== ref[2] || !(image.test(ref[2]) || film.test(ref[2])))
      throw new Error(`${page}: expected a pinned promo asset, got ${link}`);
    return { revision: ref[1], file: ref[2] };
  }
  if (/^(?:[a-z]+:|\/|#)/i.test(link) || !image.test(link)) return null;
  const file = posix.join(posix.dirname(page), link);
  if (!/^(?:Core|Modules|Compatibility|Docs)\//.test(file) || file.includes('\\'))
    throw new Error(`${page}: invalid mod asset ${link}`);
  return { file };
}

/**
 * Exports only referenced files, in a size for the web. resolve() names the output at once, finish() writes the files.
 * The originals stay in Git. Converted pictures are kept in a cache, because the conversion is the slow part.
 */
export function libraryMedia({ promo, mod, output, cache, repositories, base, sharp }) {
  const outputs = new Map();
  function resolve(link, page) {
    const source = sourceOf(link, page, repositories);
    if (!source) return null;
    const { revision, file } = source;
    const key = revision ? revision + ':' + file : file;
    if (!outputs.has(key)) {
      if (!revision && !existsSync(join(mod, file))) throw new Error(`${page}: ENOENT ${file}`);
      const id = createHash('sha256').update(key).digest('hex').slice(0, 12);
      const target = `${id}/${posix.basename(file).replace(bitmap, '.webp')}`;
      outputs.set(key, { revision, file, target, url: base + '/library/' + target });
    }
    return outputs.get(key).url;
  }

  // Articles can name commits from before this repository started a new history. Their pictures come from the current files.
  const commits = new Map();
  const known = revision => commits.get(revision) ?? commits.set(revision, run('git', ['-C', promo, 'cat-file', '-e', `${revision}^{commit}`]).then(() => true, () => false)).get(revision);

  async function write(entry) {
    const { revision, file, target } = entry;
    const data = revision
      ? await known(revision)
        ? (await run('git', ['-C', promo, 'cat-file', 'blob', `${revision}:${file}`], { maxBuffer: 128 * 1024 * 1024, encoding: 'buffer' })).stdout
        : readFileSync(join(promo, file))
      : readFileSync(join(mod, file));
    const path = join(output, target);
    mkdirSync(dirname(path), { recursive: true });
    let result = data;
    if (bitmap.test(file)) {
      const name = createHash('sha256').update(JSON.stringify(settings)).update(data).digest('hex').slice(0, 32) + '.webp', stored = join(cache, name);
      if (!existsSync(stored)) {
        const animated = /\.gif$/i.test(file);
        mkdirSync(cache, { recursive: true });
        await sharp(data, { animated, limitInputPixels: false }).resize({ width: settings.width, withoutEnlargement: true })
          .webp({ quality: animated ? settings.animated : settings.quality, alphaQuality: 90, smartSubsample: !animated, effort: 4 }).toFile(stored + '.part');
        renameSync(stored + '.part', stored);
      }
      result = readFileSync(stored);
      const { width, pageHeight, height, hasAlpha } = await sharp(result, { animated: true }).metadata();
      Object.assign(entry, { width, height: pageHeight ?? height, alpha: hasAlpha });
    }
    // Reserve the chart's space before lazy loading. Otherwise a link to the diagram below it jumps.
    if (sharp && /\.svg$/i.test(file)) {
      const { width, height } = await sharp(data).metadata();
      Object.assign(entry, { width, height });
    }
    Object.assign(entry, { before: data.length, bytes: result.length });
    writeFileSync(path, result);
  }

  async function finish(workers = 4) {
    const queue = [...outputs.values()];
    await Promise.all(Array.from({ length: workers }, async () => { while (queue.length) await write(queue.shift()); }));
    const sum = name => [...outputs.values()].reduce((n, e) => n + e[name], 0);
    return { files: outputs.size, before: sum('before'), after: sum('bytes') };
  }

  /** Turns Markdown pictures into lazy ones with a fixed size, and a picture that links to a film into a player. A link to YouTube becomes the player of YouTube. */
  function present(text) {
    const known = new Map([...outputs.values()].map(e => [e.url, e]));
    const attribute = s => s.replaceAll('&', '&amp;').replaceAll('"', '&quot;').replaceAll('<', '&lt;');
    const picture = (alt, url) => {
      const { width, height } = known.get(url) ?? {};
      return `<img src="${url}" alt="${attribute(alt)}" loading="lazy"${width ? ` width="${width}" height="${height}"` : ''}>`;
    };
    return text.replace(/<!--[\s\S]*?-->\n*/g, '')
      .replace(/<img (?![^>]*width=)([^>]*src="([^"]+)")/g, (all, rest, url) => known.get(url)?.width ? `<img loading="lazy" width="${known.get(url).width}" height="${known.get(url).height}" ${rest}` : all)
      .replace(/\[!\[([^\]]*)\]\(([^)\s]+)\)\]\(([^)\s]+)\)/g, (all, alt, still, target) => !known.has(still) ? all : film.test(target)
        ? `<video src="${target}" poster="${still}" aria-label="${attribute(alt)}" controls playsinline loop muted preload="none"${known.get(still).width ? ` width="${known.get(still).width}" height="${known.get(still).height}"` : ''}></video>`
        : youtube.test(target)
          ? `<iframe src="https://www.youtube-nocookie.com/embed/${youtube.exec(target)[1]}?rel=0" title="${attribute(alt)}" loading="lazy" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture; web-share" referrerpolicy="strict-origin-when-cross-origin" allowfullscreen></iframe>`
          : `<a href="${target}">${picture(alt, still)}</a>`)
      .replace(/!\[([^\]]*)\]\(([^)\s]+)\)/g, (all, alt, url) => known.has(url) ? `<a href="${url}">${picture(alt, url)}</a>` : all);
  }
  return { resolve, finish, present, outputs };
}
