/** Keep the reading order independent of ADR numbers and of the order in the mod's index. */
export function readingOrder(groups, order) {
  const position = (keys, label) => {
    if (new Set(keys).size !== keys.length) throw Error('Duplicate ' + label + ' in decision-order.json');
    const index = new Map(keys.map((key, i) => [key, i]));
    return key => index.get(key) ?? keys.length;
  };
  const subject = position(order.subjects, 'subject');
  const article = position(order.recommended, 'article');
  // New articles and subjects follow the listed ones in their original order.
  // A version of the mod without a listed article simply skips it.
  const records = groups.flatMap(g => g.records);
  const key = r => article(r.route.split('/').at(-1));
  records.sort((a, b) => key(a) - key(b));
  const ranks = new Map(records.map((r, i) => [r.route, i + 1]));
  return groups.map(({ name, records }) => ({
    name,
    id: name.toLowerCase().replace(/[^a-z]+/g, '-'),
    records: records.map(r => ({ ...r, rank: ranks.get(r.route) })).sort((a, b) => a.rank - b.rank),
  })).sort((a, b) => subject(a.id) - subject(b.id));
}
