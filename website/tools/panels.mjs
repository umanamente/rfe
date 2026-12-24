/**
 * Puts the interactive panels into the articles about decisions. The Markdown in the mod has only pictures and invisible marks:
 *   <!-- decision-figure: a.png -->   the pictures and the caption below it become the panel of the same name, which keeps the caption
 *   <!-- decision-widget: widget-1 --> the panel appears here, and GitHub shows nothing
 * content/decisions/<article>.html holds the panels under the same marks. Pictures and frames there are named media/<file>,
 * and content/manifests/decisions/media.json tells where each file is.
 */
import { existsSync, readFileSync } from 'node:fs';
import { basename, join } from 'node:path';

const mark = /<!-- decision-(figure|widget): (\S+) -->/;

/** The panels of one article: "figure a.png" => HTML. */
export function panels(text) {
  const parts = text.split(new RegExp(mark, 'g')), found = new Map();
  for (let i = 1; i < parts.length; i += 3) found.set(`${parts[i]} ${parts[i + 1]}`, parts[i + 2].trim().replace(/\n\s*\n/g, '\n'));
  return found;
}

const inline = text => text.trim().replace(/^\*([\s\S]*)\*$/, '$1')
  .replace(/\[([^\]]+)\]\(([^)\s]+)\)/g, '<a href="$2">$1</a>').replace(/\*\*(.+?)\*\*/g, '<b>$1</b>').replace(/\*(.+?)\*/g, '<em>$1</em>').replace(/`(.+?)`/g, '<code>$1</code>');

/** Replaces the marks of an article. Every panel must find its mark, so a renamed picture stops the build. */
export function place(body, found, article) {
  const left = new Set(found.keys());
  const take = key => { left.delete(key); return `<div class="panel ${article}" data-pagefind-ignore>\n${found.get(key)}\n</div>`; };
  const result = body
    .replace(/<!-- decision-figure: (\S+) -->\n\n(!\[|\[!\[)[\s\S]*?\n\n(\*[\s\S]*?\*)(?=\n\n|\n*$)/g, (all, name, _, caption) => found.has(`figure ${name}`) ? take(`figure ${name}`).replace('{{caption}}', () => inline(caption)) : all)
    .replace(/<!-- decision-widget: (\S+) -->/g, (all, name) => found.has(`widget ${name}`) ? take(`widget ${name}`) : all);
  if (left.size) throw Error(`${article}: no place in the text for ${[...left].join(', ')}`);
  return result;
}

/**
 * Pictures that follow each other without an empty line stand in one row with their caption, as in the HTML version of an article.
 * src/styles/figures.css has the layout. `about(url)` tells what the import knows about a picture: its file in Git and its transparency.
 */
export function figures(body, article, about) {
  return body.replace(/(?:<!-- decision-figure: (\S+)\.\w+ -->\n\n)?((?:(?:!\[|\[!\[).*\n)+)\n(\*[\s\S]*?\*)(?=\n\n|\n*$)/g, (_, name, block, caption) => {
    const pictures = block.trim().split('\n'), known = pictures.map(p => about(/!\[[^\]]*\]\(([^)\s]+)\)/.exec(p)[1]) ?? {});
    const classes = ['shots', article, pictures.length > 1 ? `series cols-${pictures.length}` : 'single'];
    if (pictures.some((p, i) => p.startsWith('[') || /\.gif$/i.test(known[i].file))) classes.push('film');
    else if (known.every(k => k.alpha)) classes.push('cutout');
    return `<figure class="${classes.join(' ')}"${name ? ` data-figure="${name}"` : ''}>\n<div>\n${pictures.join('\n')}\n</div>\n<figcaption>${inline(caption)}</figcaption>\n</figure>`;
  });
}

/** Reads the panels of the articles and names their files with the addresses on the site. */
export function decisionPanels(root, base) {
  const files = JSON.parse(readFileSync(join(root, 'content/manifests/decisions/media.json'), 'utf8')), frames = new Map();
  return {
    frames, count: 0,
    insert(body, page, source, resolve) {
      const article = basename(page), file = join(root, 'content/decisions', article + '.html');
      if (!existsSync(file)) return body;
      // The pictures belong to the commit that the article names.
      const pinned = /https:\/\/github\.com\/[\w.-]+\/[\w.-]+\/blob\/[0-9a-f]{40}\//.exec(source)[0];
      const found = panels(readFileSync(file, 'utf8').replace(/media\/([\w.%-]+)/g, (_, name) => {
        if (!files[name]) throw Error(`${article}: ${name} is not in content/manifests/decisions/media.json`);
        if (!name.endsWith('.html')) return resolve(`${pinned}${files[name]}`, page);
        frames.set(name, join(root, files[name]));
        return `${base}/library/frames/${name}`;
      }));
      this.count += found.size;
      return place(body, found, article);
    },
  };
}
