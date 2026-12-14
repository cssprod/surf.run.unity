// Generates the TypeScript-side fixtures for the headless C# parity tests.
// Run with gen/run.sh (bundles this file with the web repo's rolldown and runs
// it under node). Doubles are written as 16-digit hex of their IEEE-754 bits
// so they cross into C# without any decimal round trip.
import { createHash } from 'node:crypto';
import fs from 'node:fs';
import path from 'node:path';
import { ALL_LEVELS } from '../../../../surf.run.web/levels/index';
import { DEFAULT_TUNING, buildEndless, compileLevel, rng, type Replay } from '../../../../surf.run.web/sim/src/index';
import { dump } from './dumpline';

const out = process.argv[2];
if (!out) throw new Error('usage: fixtures.mjs <Fixtures dir>');

const buf = new DataView(new ArrayBuffer(8));
const hex = (x: number): string => {
  buf.setFloat64(0, x);
  return buf.getBigUint64(0).toString(16).padStart(16, '0');
};
const fromBits = (h: string): number => {
  buf.setBigUint64(0, BigInt('0x' + h));
  return buf.getFloat64(0);
};

// --- cos table ---------------------------------------------------------------
const inputs: number[] = [];
const DEG = Math.PI / 180;
for (let d = 0; d <= 360; d++) inputs.push(d * DEG);
for (let d = -360; d < 0; d++) inputs.push(d * DEG);
for (let k = 0; k <= 400; k++) inputs.push((k * 0.375) * DEG); // 0..150 deg, sim range
const r = rng(12345);
for (let k = 0; k < 300; k++) inputs.push((r() * 150) * DEG);
for (let k = 0; k < 200; k++) inputs.push((r() - 0.5) * 20);
for (let k = 0; k < 200; k++) inputs.push((r() - 0.5) * 2e3);
for (let k = 0; k < 100; k++) inputs.push((r() - 0.5) * 2e6); // still medium path near 2^19*pi/2
for (let k = 0; k < 100; k++) inputs.push((r() - 0.5) * 2 * Math.pow(10, 6 + r() * 300)); // large path
for (let k = 0; k < 30; k++) inputs.push(Math.pow(2, -k * 2) * (r() + 0.1)); // small
const special = [
  '0000000000000000', '8000000000000000', '0000000000000001', '3fe921fb54442d18', '3fe921fb54442d19',
  '3fe921fb00000000', '4002d97c7f3321d2', '4002d97c00000000', '3ff921fb54442d18', 'bff921fb54442d18',
  '400921fb54442d18', '401921fb54442d18', '413921fb54442d18', '413921fc00000000', '7fefffffffffffff',
  'ffefffffffffffff', '3e40000000000000', '3e3fffffffffffff', '3fd3333333333333', '3fe9000000000000',
  '3fe9000000000001', '7ff0000000000000', 'fff0000000000000', '7ff8000000000000',
];
for (const h of special) inputs.push(fromBits(h));
// multiples of pi/2 (cancellation cases in the reduction)
for (let n = 1; n <= 64; n++) inputs.push(n * (Math.PI / 2), -n * (Math.PI / 2));
for (const x of [6381956970095103 * Math.pow(2, 797), 5.319372648326541e255, 1e22, 1e300, 3.14159e100]) inputs.push(x, -x);
fs.writeFileSync(path.join(out, 'cos-table.json'),
  '[\n' + inputs.map((x) => `["${hex(x)}","${hex(Math.cos(x))}"]`).join(',\n') + '\n]\n');

// --- compiled courses ---------------------------------------------------------
const courses = ALL_LEVELS.map((l) => {
  const c = compileLevel(l, DEFAULT_TUNING);
  return {
    id: c.id, length: hex(c.length),
    segs: c.segs.map((g) => [g.id, g.biome, hex(g.s0), hex(g.s1), hex(g.waveSpeed), hex(g.radius), hex(g.close0), hex(g.close1)]),
    items: c.items.map((it) => [it.t, hex(it.s), hex(it.th)]),
  };
});
fs.writeFileSync(path.join(out, 'courses.json'), JSON.stringify(courses) + '\n');

// --- endless -----------------------------------------------------------------
const endless = [];
for (let seed = 1; seed <= 20; seed++) {
  const c = buildEndless(ALL_LEVELS, seed, DEFAULT_TUNING);
  let sum = 0;
  for (const it of c.items) sum += it.s;
  endless.push({
    seed, length: hex(c.length), itemCount: c.items.length, itemSumS: hex(sum),
    segs: c.segs.map((g) => [g.id, g.biome, hex(g.s0), hex(g.waveSpeed)]),
  });
}
fs.writeFileSync(path.join(out, 'endless.json'), JSON.stringify(endless) + '\n');

// --- rng ---------------------------------------------------------------------
const rngOut: Record<string, string[]> = {};
for (const seed of [0, 1, 2, 100, 4294967295, 123456789]) {
  const g = rng(seed);
  rngOut[String(seed)] = Array.from({ length: 50 }, () => hex(g()));
}
fs.writeFileSync(path.join(out, 'rng.json'), JSON.stringify(rngOut) + '\n');
// --- per-tick state hashes of every golden replay ------------------------------
// SHA-256 of the full per-tick dump (every state field, every tick) from the
// reference sim run on the handoff copy of each replay.
const replayDir = path.join(out, '..', '..', '..', 'Assets', 'SurfRun', 'Handoff', 'replays');
const index = JSON.parse(fs.readFileSync(path.join(replayDir, 'index.json'), 'utf8')) as Array<{ file: string }>;
const hashes: Record<string, { ticks: number; sha256: string }> = {};
for (const { file } of index) {
  const text = dump(JSON.parse(fs.readFileSync(path.join(replayDir, file), 'utf8')) as Replay);
  hashes[file] = { ticks: text.split('\n').length - 2, sha256: createHash('sha256').update(text, 'utf8').digest('hex') };
}
fs.writeFileSync(path.join(out, 'tick-hashes.json'), JSON.stringify(hashes, null, 1) + '\n');
// --- JSON numbers ------------------------------------------------------------
// Number texts as JavaScript writes them (String(x), the form JSON.stringify
// uses) plus longer non-shortest forms, each with the bits JSON.parse reads.
// Dense around 1e-18..1e-10, where System.Decimal's 28 fractional digits are
// not enough to hold a 17-digit value.
const nr = rng(20261213);
const u53 = (): number => nr() + nr() * Math.pow(2, -32); // ~53 random bits in [0, 1)
const numTexts: string[] = [];
const sci = (lo: number, hi: number): number => (1 + 9 * u53()) * Math.pow(10, Math.floor(lo + nr() * (hi - lo)));
for (let k = 0; k < 3000; k++) numTexts.push(String(sci(-18, -10)));
for (let k = 0; k < 1500; k++) numTexts.push(String((nr() < 0.5 ? -1 : 1) * sci(-320, 308)));
for (let k = 0; k < 300; k++) numTexts.push(String(u53() * Math.pow(2, -1022))); // subnormal
for (let k = 0; k < 500; k++) numTexts.push(sci(-30, 30).toPrecision(17 + Math.floor(nr() * 5)));
for (let k = 0; k < 500; k++) numTexts.push(String(u53() * 2000 - 1000)); // the sim's usual range
numTexts.push('5e-324', '2.4703282292062327e-324', '2.4703282292062328e-324', '1.7976931348623157e308',
  '2.2250738585072014e-308', '2.2250738585072011e-308', '0.1', '-0.0', '1e-7', '960.073698276808',
  '9.226736038052481e-14', '3.540837636003661e-14', '3.6427959998729943e-13', '1.2345678901234567e-25',
  '8.47842766036889956997e-32', '123456789012345678.5', '0.30000000000000004', '1E+21', '1e400', '1e-400');
fs.writeFileSync(path.join(out, 'json-numbers.json'),
  '[\n' + numTexts.map((t) => `["${t}","${hex(JSON.parse(t) as number)}"]`).join(',\n') + '\n]\n');
console.log(`wrote ${inputs.length} cos inputs, ${courses.length} courses, ${endless.length} endless seeds, ${numTexts.length} json numbers`);
