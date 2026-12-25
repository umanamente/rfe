/** Tells the search engines of IndexNow, such as Bing and Yandex, which pages are new or changed. "before" keeps the hashes of the published site, "send" compares them with the new ones. */
import { existsSync, readFileSync, writeFileSync } from 'node:fs';

export const changed = (old, now) => [...new Set([...Object.keys(now), ...Object.keys(old)])].filter(page => old[page] !== now[page]);

const [action, from, to] = process.argv.slice(2);
if (process.argv[1]?.endsWith('indexnow.mjs')) {
  const config = JSON.parse(readFileSync(new URL('../../config/site.json', import.meta.url), 'utf8')), home = `${config.site}${config.base}/`;
  if (action === 'before') {
    const response = await fetch(home + 'page-hashes.json');
    if (response.ok) writeFileSync(from, await response.text());
    else console.log(`No hashes on the site yet: ${response.status}`);
  } else {
    const read = file => JSON.parse(readFileSync(file, 'utf8'));
    const pages = changed(existsSync(from) ? read(from) : {}, read(to));
    if (!pages.length || !config.indexed) console.log('Nothing to tell.');
    else {
      const response = await fetch('https://api.indexnow.org/indexnow', { method: 'POST', headers: { 'content-type': 'application/json; charset=utf-8' },
        body: JSON.stringify({ host: new URL(home).host, key: config.indexNow, keyLocation: `${home}${config.indexNow}.txt`, urlList: pages.map(p => home + p) }) });
      console.log(`${pages.length} pages, answer ${response.status}`);
      if (!response.ok) process.exitCode = 1;
    }
  }
}
