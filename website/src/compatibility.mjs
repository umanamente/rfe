export const statuses = {
  compatible: 'Compatible',
  limited: 'Partially compatible',
  patch_required: 'Patch required',
  incompatible: 'Incompatible',
  untested: 'Not tested',
};

// A scenario uses the features of the mod. The general check only starts, saves and loads a colony with it.
export const checks = { feature: 'Scenario', smoke: 'Load and save' };
export const newBuild = 'New build on Steam since this test';

export const gameVersion = value => value?.match(/^\d+\.\d+/)?.[0];

export function result(mod, build) {
  const latest = mod.tests.at(-1);
  const status = latest?.status ?? 'untested';
  if (!Object.hasOwn(statuses, status)) throw Error('Unknown result for ' + mod.name);
  const game = gameVersion(latest?.rimWorldVersion);
  const changed = mod.latestManifestId && mod.latestManifestId !== latest?.workshopManifestId;
  const warning = !latest ? '' : changed ? newBuild : game !== build.game ? 'Older game version'
    : latest.rfeVersion !== build.version ? 'Retest needed' : '';
  const check = latest ? latest.coverage ?? 'feature' : '';
  if (latest && !Object.hasOwn(checks, check)) throw Error('Unknown kind of check for ' + mod.name);
  return {
    ...mod, latest, status, game, warning, check,
    search: [mod.name, mod.packageId, mod.workshopId, mod.description, mod.author, mod.relationship,
      mod.category, latest?.modVersion, latest?.rfeVersion, ...(latest?.testedFeatures ?? [])].join(' ').toLowerCase(),
  };
}
