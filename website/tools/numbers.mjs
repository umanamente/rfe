/** Numbers of the guide, read from the mod. An article writes {{PRF_Sprinkler_I.power}} and the build puts "250 W" there. */
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { catalog } from 'rfe-pack-studio/game-code';

const thousands = n => String(+(+n).toFixed(3)).replace(/^-?\d+/, i => i.replace(/\B(?=(\d{3})+$)/g, ','));
const words = ['no', 'one', 'two', 'three', 'four', 'five', 'six', 'seven', 'eight', 'nine', 'ten', 'eleven', 'twelve'];
const upper = s => s.charAt(0).toUpperCase() + s.slice(1);

/** How a value is written: {{def.field|word}}. */
const formats = {
  word: v => words[v] ?? thousands(v),
  Word: v => upper(words[v] ?? thousands(v)),
  signed: v => (v > 0 ? '+' : '') + thousands(v),
  percent: v => thousands(Math.round(v * 100)) + '%',
  oneIn: v => 'one in ' + words[Math.round(1 / v)],
  kw: v => thousands(v / 1000) + ' kW',
  watts: v => thousands(v) + ' W',
  lower: v => String(v).toLowerCase(),
  Upper: v => upper(String(v)),
};

/** The game's own research projects are not in the mod, so their names stand here. */
const gameResearch = { Stonecutting: 'stonecutting', Machining: 'machining', Brewing: 'beer brewing', MultiAnalyzer: 'multi-analyzer', ColoredLights: 'colored lights', Electricity: 'electricity', ResearchProject_RTCircuitBreakers: 'circuit breakers (RT Fuse)' };

/** Short names of the materials in costs and recipes. */
const materials = {
  steel: 'Steel', plasteel: 'Plasteel', silver: 'Silver', gold: 'Gold', wood: 'WoodLog', hay: 'Hay', chemfuel: 'Chemfuel', components: 'ComponentIndustrial', advanced: 'ComponentSpacer', persona: 'AIPersonaCore',
  arms: 'PRF_RoboticArm', drones: 'PRF_DroneModule', reels: 'PRF_DataDisk', basicChips: 'PRF_ElectronicChip_I', cores: 'PRF_ElectronicChip_II', qubits: 'PRF_ElectronicChip_III', smallFrames: 'PRF_MachineFrame_I', mediumFrames: 'PRF_MachineFrame_II', advancedFrames: 'PRF_MachineFrame_III',
};
const frames = { smallFrames: 'small', mediumFrames: 'medium', advancedFrames: 'advanced' };
const chips = { basicChips: 'basic AI chip', cores: 'advanced AI core', qubits: 'qubit processor', persona: 'AI persona core' };

/** Numbers that the mod keeps in its code. The build stops when the code no longer looks like this. */
const code = {
  storagePower: ['Core/Framework/Utilities/MachineNumbers.cs', /StoragePowerPerStack = (\d+);/],
  engineSlowest: ['Modules/Logistics/Wagons/Code/Supply/WagonEconomy.cs', /Speed\(int level\) => level switch \{ 0 => ([\d.]+)f/],
  engineFastest: ['Modules/Logistics/Wagons/Code/Supply/WagonEconomy.cs', /Speed\(int level\) => level switch \{.*_ => ([\d.]+)f/],
  courierSlots: ['Modules/Logistics/Wagons/Code/Supply/WagonEconomy.cs', /Slots\(.*=> network \? (\d+) \+/],
  wagonSlots: ['Modules/Logistics/Wagons/Code/Supply/WagonEconomy.cs', /Slots\(.*switch \{ 0 => (\d+)/],
  wagonMostSlots: ['Modules/Logistics/Wagons/Code/Supply/WagonEconomy.cs', /Slots\(.*_ => (\d+) \}/],
  wireReach: ['Modules/Logistics/Wagons/Code/Supply/WagonEconomy.cs', /WireReach\(int level\) => (\d+) \+/],
  dronePower: ['Modules/Drones/Code/Buildings/Building_DroneStationRefuelable.cs', /"Drone Count\", .*\* (\d+)/],
  memorialChance: ['Modules/Memorials/Code/PRFGameComponent.Memorials.cs', /Rand\.Chance\(([\d.]+)f\)/],
};

export function numbers(mod) {
  const get = catalog(mod);
  const path = (def, name) => name.split('/').reduce((nodes, part) => nodes.flatMap(n => n.children.filter(c => c.name === part || c.attributes.Class?.split('.').pop() === part)), [def]);
  /** A field by its path in the definition. The last one wins, as in the game. */
  const text = (def, name) => path(def, name).at(-1)?.value.trim();
  const need = (def, name) => text(def, name) || fail(`has no field ${name}`);
  const number = (def, name) => { const v = Number(need(def, name)); return Number.isFinite(v) ? v : fail(`${name} is not a number`); };
  const fail = why => { throw Error(why); };
  const cost = (def, short) => Number(text(def, 'costList/' + materials[short]) ?? 0);
  /** The game reads a range as "1~4" or as one number. */
  const range = (def, name) => { const [a, b = a] = need(def, 'comps/CompProperties_PowerWorkSetting/' + name).split('~').map(Number); return [a, b]; };
  const setting = (def, name) => Number(text(def, 'comps/CompProperties_PowerWorkSetting/' + name) ?? 1);
  /** Extra power at the highest level of the Power supply tab. The formula is the one of CompPowerWorkSetting. */
  const extra = (def, kind) => { const [low, high] = range(def, `floatrange_${kind === 'speed' ? 'SpeedFactor' : 'Range'}`); return kind === 'speed' ? (high - low) * setting(def, 'powerPerStepSpeed') : (high - low) * setting(def, 'powerPerStepRange'); };
  const sprinkler = def => {
    const radius = number(def, 'specialDisplayRadius'), ext = 'modExtensions/CultivatorDefModExtension/';
    let cells = 0;
    for (let x = -Math.ceil(radius); x <= radius; x++) for (let z = -Math.ceil(radius); z <= radius; z++) if (x * x + z * z <= radius * radius) cells++;
    return { interval: number(def, ext + 'TickFrequencyDivisor'), gain: number(def, ext + 'GrowRate'), cells };
  };
  const learning = (def, name) => need(def, 'modExtensions/ModExtension_LearningAssembler/' + name);
  const side = n => `${2 * n + 1} × ${2 * n + 1}`;
  const label = def => need(def, 'label');
  const recipe = (def, thing) => { const li = path(def, 'ingredients/li').find(n => path(n, 'filter/thingDefs/li').some(t => t.value.trim() === thing)); return li ? Number(need(li, 'count')) : 0; };
  const minutes = ticks => ticks / 2500 * 60;
  const glower = def => `comps/CompProperties_Glower${path(def, 'comps/CompProperties_Glower_ColorPick').length ? '_ColorPick' : ''}/`;

  const fields = {
    cells: d => (text(d, 'size') ?? '1,1').match(/\d+/g).reduce((a, b) => a * b, 1), square: d => fields.size(d).replaceAll(' ', ''),
    size: d => (text(d, 'size') ?? '1,1').match(/\d+/g).join(' × '),
    label, power: d => formats.watts(number(d, 'comps/CompProperties_Power/basePowerConsumption')),
    watts: d => number(d, 'comps/CompProperties_Power/basePowerConsumption'),
    hp: d => number(d, 'statBases/MaxHitPoints'), work: d => number(d, 'statBases/WorkToBuild'),
    beauty: d => number(d, 'statBases/Beauty'), cleanliness: d => Number(text(d, 'statBases/Cleanliness') ?? 0),
    build: d => number(d, 'constructionSkillPrerequisite'), stuff: d => number(d, 'costStuffCount'),
    research: d => researchOf(d).join(' and '), researchList: d => researchOf(d).join(', '),
    points: d => number(d, 'baseCost'),
    frame: d => Object.keys(frames).filter(k => cost(d, k)).map(k => frames[k]).join(' and ') || 'none',
    chip: d => Object.keys(chips).filter(k => cost(d, k)).map(k => (cost(d, k) > 1 ? cost(d, k) + ' ' : '') + chips[k] + (cost(d, k) > 1 ? 's' : '')).join(' and ') || 'none',
    // Power supply tab
    range: d => { const [a, b] = range(d, 'floatrange_Range'); return a === b ? `${a} cell${a === 1 ? '' : 's'}` : `${a} to ${b} cells`; },
    rangeLow: d => range(d, 'floatrange_Range')[0], rangeHigh: d => range(d, 'floatrange_Range')[1],
    rangePower: d => formats.watts(extra(d, 'range')), cellPower: d => formats.watts(setting(d, 'powerPerStepRange')),
    speedLow: d => range(d, 'floatrange_SpeedFactor')[0], speedHigh: d => range(d, 'floatrange_SpeedFactor')[1],
    speedUp: d => range(d, 'floatrange_SpeedFactor')[1] / range(d, 'floatrange_SpeedFactor')[0], topSpeed: d => fields.speed(d) * range(d, 'floatrange_SpeedFactor')[1],
    speedPower: d => formats.watts(extra(d, 'speed')), speedWatts: d => extra(d, 'speed'), topPower: d => formats.watts(number(d, 'comps/CompProperties_Power/basePowerConsumption') + extra(d, 'speed')),
    /** A square in front of a slaughterhouse. */
    squareLow: d => 2 * range(d, 'floatrange_Range')[0] + 1, squareHigh: d => 2 * range(d, 'floatrange_Range')[1] + 1,
    fieldLow: d => side(range(d, 'floatrange_Range')[0]), fieldHigh: d => side(range(d, 'floatrange_Range')[1]),
    // Assemblers
    speed: d => number(d, 'modExtensions/AssemblerDefModExtension/workSpeedBaseFactor'),
    learnLow: d => Number(learning(d, 'MinSpeed')), learnHigh: d => Number(learning(d, 'MaxSpeed')), qualityLow: d => learning(d, 'MinQuality').toLowerCase(), qualityHigh: d => learning(d, 'MaxQuality').toLowerCase(),
    baseSkill: d => number(d, 'modExtensions/ModExtension_Skills/BaseSkill'),
    // Storage and energy
    capacity: d => number(d, 'modExtensions/DefModExtension_Crate/limit'),
    energy: d => number(d, 'comps/CompProperties_Battery/storedEnergyMax'), efficiency: d => number(d, 'comps/CompProperties_Battery/efficiency'),
    rain: d => need(d, 'comps/CompProperties_Battery/shortCircuitInRain') === 'true' ? 'needs a roof' : 'yes',
    surge: d => number(d, 'comps/CompProperties_RTFuse/surgeMitigation'),
    fuel: d => number(d, 'comps/CompProperties_Refuelable/fuelCapacity'), fuelPerDay: d => number(d, 'comps/CompProperties_Refuelable/fuelConsumptionRate'),
    // Fields
    radius: d => number(d, 'specialDisplayRadius'),
    round: d => { const s = sprinkler(d); return (s.cells * s.interval / 2500).toFixed(1) + ' hours'; },
    visit: d => { const m = Math.round(minutes(sprinkler(d).gain)); return m === 60 ? '1 hour' : `${m} minutes`; },
    boost: d => { const s = sprinkler(d); return s.gain / (s.cells * s.interval); },
    perSecond: d => +(60 / number(d, 'modExtensions/CultivatorDefModExtension/TickFrequencyDivisor')).toFixed(1),
    cellTime: d => (number(d, 'modExtensions/CultivatorDefModExtension/TickFrequencyDivisor') / 60).toFixed(1) + ' seconds',
    field: d => side(number(d, text(d, 'modExtensions/CultivatorDefModExtension/squareAreaRadius') ? 'modExtensions/CultivatorDefModExtension/squareAreaRadius' : 'modExtensions/DefModExtension_DroneStation/SquareJobRadius')),
    stationDrones: d => Number(text(d, 'modExtensions/DefModExtension_DroneStation/maxNumDrones') ?? 0) || number(d, 'comps/CompProperties_Refuelable/fuelCapacity'),
    // Belts, drills and lights
    beltSpeed: d => +(range(d, 'floatrange_SpeedFactor')[0] * 600).toFixed(1),
    findHours: d => number(d, 'modExtensions/DeepQuarryDefModExtension/TickCount'),
    light: d => number(d, glower(d) + 'glowRadius'),
    growLight: d => number(d, glower(d) + 'overlightRadius'),
    from: d => clock(number(d, 'comps/CompProperties_Schedule/startTime')), until: d => clock(number(d, 'comps/CompProperties_Schedule/endTime')),
    focus: d => number(d, 'statBases/MeditationFocusStrength'),
    bonus: d => number(d, 'comps/CompProperties_Facility/statOffsets/ResearchSpeedFactor'), bonusCount: d => number(d, 'comps/CompProperties_Facility/maxSimultaneous'), deskSpeed: d => number(d, 'statBases/ResearchSpeedFactor'),
    // Recipes
    recipeWork: d => number(d, 'workAmount'), makes: d => { const p = path(d, 'products').at(-1)?.children[0]; return p ? Number(p.value) : fail('makes nothing'); },
    /** A recipe with its machine: {{PRF_RefinePlasteel.fastest:PRF_MetalRefinery}} is the time at the highest speed. */
    hours: d => +(number(d, 'workAmount') / 2500).toFixed(1),
  };
  const clock = share => `${String(Math.floor(share * 24)).padStart(2, '0')}:${String(Math.round(share * 1440) % 60).padStart(2, '0')}`;
  const researchOf = def => path(def, 'researchPrerequisites/li').map(li => li.value.trim()).filter(r => r !== 'Electricity')
    .map(r => gameResearch[r] ?? label(get(r))).map((r, i) => i ? r : upper(r));

  function read(name, field) {
    if (name === 'code') {
      const [file, pattern] = code[field] ?? fail(`is not listed in tools/numbers.mjs`);
      return Number((readFileSync(join(mod, file), 'utf8').match(pattern) ?? fail(`was not found in ${file}`))[1]);
    }
    const def = get(name);
    if (field.startsWith('skill:')) return Number(path(def, 'modExtensions/ModExtension_Skills/skills/li').filter(li => text(li, 'def') === field.slice(6)).map(li => text(li, 'levelInt')).at(-1) ?? number(def, 'modExtensions/ModExtension_Skills/BaseSkill'));
    if (field.startsWith('fastest:')) return +(number(def, 'workAmount') / 2500 / range(get(field.slice(8)), 'floatrange_SpeedFactor')[1]).toFixed(1);
    if (field.startsWith('uses:')) return recipe(def, materials[field.slice(5)] ?? field.slice(5)) || 'none';
    if (materials[field]) return cost(def, field) || 'none';
    return (fields[field] ?? fail('is not a field of tools/numbers.mjs'))(def);
  }
  /** One reference: "PRF_Sprinkler_I.power" or "PRF_Sprinkler_I.boost|percent". */
  return reference => {
    const [, name, field, format] = reference.match(/^([\w]+)\.([\w:]+)(?:\|(\w+))?$/) ?? fail(`{{${reference}}} is not written as {{definition.field}}`);
    try {
      const value = read(name, field);
      if (format) return String((formats[format] ?? fail(`has no format ${format}`))(value));
      return typeof value === 'number' ? thousands(value) : value;
    } catch (error) { throw Error(`{{${reference}}}: ${error.message}`); }
  };
}
