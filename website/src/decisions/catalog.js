/** Build-time data for the index and the previous/next links. */
import groups from '../generated/decisions.json' with { type: 'json' };

export const subjects = groups;
export const grouped = groups.flatMap(g => g.records.map((r, i) => ({
  ...r, subject: g.id, group: g.name, position: i + 1,
})));
export const recommended = [...grouped].sort((a, b) => a.rank - b.rank);
