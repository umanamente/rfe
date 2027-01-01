export const statuses = {
  compatible: 'Compatible',
  limited: 'Partially compatible',
  patch_required: 'Patch required',
  incompatible: 'Incompatible',
  untested: 'Not tested',
};

export const gameVersion = value => value?.match(/^\d+\.\d+/)?.[0];

export function result(mod, build) {
  const latest = mod.tests.at(-1);
  const status = latest?.status ?? 'untested';
  if (!Object.hasOwn(statuses, status)) throw Error('Unknown result for ' + mod.name);
  const game = gameVersion(latest?.rimWorldVersion);
  const changed = mod.latestManifestId && mod.latestManifestId !== latest?.workshopManifestId;
  const warning = !latest ? '' : game !== build.game ? 'Older game version'
    : changed || latest.rfeVersion !== build.version ? 'Retest needed' : '';
  return {
    ...mod, latest, status, game, warning,
    search: [mod.name, mod.packageId, mod.workshopId, mod.description, mod.author, mod.relationship,
      mod.category, latest?.modVersion, latest?.rfeVersion, ...(latest?.testedFeatures ?? [])].join(' ').toLowerCase(),
  };
}
