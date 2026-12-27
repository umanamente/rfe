// The server renders every article once, in reading order. Move those same links
// into their sections so both views keep the covers, summaries and source URLs.
const root = document.querySelector('.decision-index');
const find = selector => root.querySelector(selector);
const stories = find('#stories');
const articles = [...stories.children];
const sections = [...root.querySelectorAll('.group')].map(section => ({
  section, tiles: section.querySelector('.tiles'), more: section.querySelector('.more'),
  articles: articles.filter(a => a.dataset.subject === section.id),
}));
const filter = find('#subject'), summaries = find('#summaries'), expand = find('#expand');
const results = find('#results'), sample = Number(results.dataset.sample);
const expandable = sections.filter(s => s.more);
const opened = new Set(history.state?.expandedSubjects);
const params = new URLSearchParams(location.search);
let grouped = params.get('view') === 'subjects';
let compact = params.get('layout') === 'list';
filter.value = params.get('subject') || '';
summaries.checked = params.get('summaries') === '1';

function showSections() {
  for (const { section, more, articles } of expandable) {
    const open = opened.has(section.id);
    more.hidden = Boolean(filter.value);
    more.setAttribute('aria-expanded', String(open));
    more.textContent = open ? 'Show first ' + sample : 'Show all ' + articles.length;
    for (const a of articles.slice(sample)) a.hidden = !filter.value && !open;
  }
  expand.textContent = opened.size === expandable.length ? 'Collapse all' : 'Expand all';
}

function display() {
  for (const [id, active] of [['recommended', !grouped], ['by-subject', grouped], ['cards', !compact], ['list', compact]]) {
    find('#' + id).setAttribute('aria-pressed', String(active));
  }
  results.classList.toggle('compact', compact);
  results.classList.toggle('summaries', summaries.checked);
  expand.hidden = !grouped || !!filter.value || !expandable.length;
  stories.hidden = grouped;
  const selected = filter.value;
  const count = selected ? articles.filter(a => a.dataset.subject === selected).length : articles.length;
  find('#count').textContent = count + ' articles' + (selected ? '' : ' · ' + sections.length + ' subjects');

  const search = new URLSearchParams();
  if (grouped) search.set('view', 'subjects');
  if (selected) search.set('subject', selected);
  if (compact) search.set('layout', 'list');
  if (summaries.checked) search.set('summaries', '1');
  for (const [i, link] of articles.entries()) {
    link.search = search.toString();
    link.hidden = !grouped && !!selected && selected !== link.dataset.subject;
    if (!grouped) link.querySelector('.pos').textContent = String(i + 1).padStart(2, '0');
  }
  for (const { section, tiles, articles } of sections) {
    section.hidden = !grouped || (!!selected && selected !== section.id);
    if (grouped) {
      if (!tiles.children.length) tiles.append(...articles);
      articles.forEach((a, i) => a.querySelector('.pos').textContent = String(i + 1).padStart(2, '0'));
    }
  }
  if (grouped) showSections();
  else if (!stories.children.length) stories.append(...articles);
  return search;
}

function change() {
  const search = display();
  const url = new URL(location.href);
  url.hash = '';
  for (const key of ['view', 'subject', 'layout', 'summaries']) {
    if (search.has(key)) url.searchParams.set(key, search.get(key));
    else url.searchParams.delete(key);
  }
  history.replaceState({ ...history.state, expandedSubjects: [...opened] }, '', url);
}

// Existing links such as #project-and-architecture still open the complete section.
function jump() {
  const target = sections.find(s => s.section.id === location.hash.slice(1));
  if (!target) return false;
  grouped = true;
  filter.value = '';
  if (target.more) opened.add(target.section.id);
  display();
  target.section.scrollIntoView();
  return true;
}

find('#recommended').onclick = () => { grouped = false; change(); };
find('#by-subject').onclick = () => { grouped = true; change(); };
find('#cards').onclick = () => { compact = false; change(); };
find('#list').onclick = () => { compact = true; change(); };
filter.onchange = summaries.onchange = change;
expand.onclick = () => {
  if (opened.size === expandable.length) opened.clear();
  else for (const { section } of expandable) opened.add(section.id);
  change();
};
for (const { section, more } of expandable) more.onclick = () => {
  if (opened.has(section.id)) opened.delete(section.id);
  else opened.add(section.id);
  change();
};
find('.options').hidden = false;
if (!jump()) display();
window.addEventListener('hashchange', jump);
