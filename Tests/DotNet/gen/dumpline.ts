// Shared by dump-ticks.ts and fixtures.ts: the per-tick state line format that
// TickDump.cs reproduces in C#. Doubles as IEEE-754 hex bits (-0 written as 0).
import { ALL_LEVELS } from '../../../../surf.run.web/levels/index';
import {
  buildEndless, compileLevel, createState, decodeFrames, replayRevive, step,
  type Course, type Replay, type SimState,
} from '../../../../surf.run.web/sim/src/index';

const buf = new DataView(new ArrayBuffer(8));
export const hex = (x: number): string => {
  if (x === 0) x = 0;
  buf.setFloat64(0, x);
  return buf.getBigUint64(0).toString(16).padStart(16, '0');
};

export const line = (st: SimState): string => [
  st.tick, st.mode, st.cause || '-', st.event || '-', st.seg, st.nextItem, st.hits.join(',') || '-',
  hex(st.s), hex(st.v), hex(st.theta), hex(st.gap), hex(st.airH), hex(st.airVy), hex(st.spin), hex(st.flip),
  st.grab, st.grabTicks, hex(st.points), hex(st.coins), st.combo, hex(st.comboT), st.bestCombo, hex(st.lastTrick),
  hex(st.stunT), hex(st.foilT), hex(st.magnetT), hex(st.nitroT), hex(st.gustPush), hex(st.gustEnd), hex(st.landTheta),
  hex(st.graceT), st.revives, JSON.stringify(st.lastLabel),
].join(' ');

export function courseFor(r: Replay): Course {
  return r.level === 'endless'
    ? buildEndless(ALL_LEVELS, r.seed!, r.tuning)
    : compileLevel(ALL_LEVELS.find((l) => l.id === r.level)!, r.tuning);
}

export function dump(r: Replay): string {
  const course = courseFor(r);
  const out: string[] = [];
  let st = createState(course, r.tuning);
  out.push(line(st));
  for (const inp of decodeFrames(r.frames)) {
    st = step(replayRevive(r, st, course), inp, r.tuning, course);
    out.push(line(st));
  }
  return out.join('\n') + '\n';
}
