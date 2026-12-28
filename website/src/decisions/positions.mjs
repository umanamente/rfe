// The examples use relative time on a steady, straight Mk.III line and a stipulated
// route. Coordinates denote the point on the ground, without the drone's lean.
export function beltPosition(clock) {
  const tick = Math.ceil(clock);
  const owner = Math.floor(tick / 13);
  // TransitMotion.Clock can trail the last completed tick by up to one tick.
  // This includes the first frame of a handoff, when the new record looks back.
  return { tick, owner, centre: 10.5 + owner, x: 10.5 + clock / 13 };
}

export const paths = {
  wall: [
    [3, 2],
    [3, 1],
    [4, 1],
    [5, 1],
    [5, 2],
  ],
  clear: [
    [3, 2],
    [4, 2],
    [5, 2],
  ],
};

export function returnFlight(path, step) {
  const index = Math.floor(step);
  const current = path[index];
  const next = path[index + 1] ?? current;
  const fraction = step - index;
  const centre = current.map((v, i) => v + 0.5 + (next[i] - v) * fraction);
  return { current, next, fraction, centre, arrived: index === path.length - 1 };
}

// Read the published measurements from the table in the ADR. A row is a pair of
// builds measured on one layout. No extrapolation between layouts.
export function measurements(rows) {
  const number = (value) => Number(value.replaceAll(',', '').trim());
  const pair = (value) => value.split('→').map(number);
  return rows.map(([belts, loads, cpu, gpu, fps]) => ({
    belts: number(belts),
    loads: number(loads),
    cpu: pair(cpu),
    gpu: pair(gpu),
    fps: pair(fps),
  }));
}
