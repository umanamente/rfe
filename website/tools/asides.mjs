/**
 * Quotes in the articles about decisions have two uses. GitHub shows both as ordinary quotes.
 *   > **From the maintainer**   a letter, with an optional line in handwriting (*…*) and a signature (— Name) at its end
 *   > **Refactoring**           a programming term, and below it what the term means. It belongs to the paragraph above
 * src/styles/asides.css has the look: a sheet of paper, and a note in the margin that looks like a comment in code.
 */
const quote = /(^[^\n>#<|![-][^\n]*\n\n)?((?:^>.*(?:\n|$))+)/gm;
const letter = 'From the maintainer';

export function asides(body, article) {
  return body.replace(quote, (all, above = '', block) => {
    const [head, ...rest] = block.replace(/^> ?/gm, '').trim().split(/\n\n+/), title = /^\*\*([^*]+)\*\*$/.exec(head)?.[1];
    if (!title || !rest.length) throw Error(`${article}: a quote needs a line in bold and a text below it`);
    if (title === letter) return above + paper(rest);
    if (!above) throw Error(`${article}: the term "${title}" needs a paragraph above it`);
    return `<div class="noted">\n\n${above}<aside class="term" aria-label="Programming term">\n<b>${title}</b>\n\n${rest.join('\n\n')}\n\n</aside>\n</div>\n`;
  });
}

function paper(parts) {
  const name = /^— (.+)$/.exec(parts.at(-1))?.[1];
  if (name) parts.pop();
  const hand = /^\*([^*]+)\*$/.exec(parts.at(-1))?.[1];
  if (hand) parts.pop();
  const end = (hand ? `<p class="hand">${hand}</p>` : '') + (name ? `<p class="sign"><b>${name}</b><span>maintainer of RimFactory Evolved</span></p>` : '');
  return `<section class="letter" aria-label="${letter}">\n<header>${letter}</header>\n<div class="words">\n\n${parts.join('\n\n')}\n\n</div>\n${end && `<div class="end-row">${end}</div>\n`}</section>\n`;
}
