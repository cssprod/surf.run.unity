// Read-only integrity check. This does not execute the simulation.
import assert from 'node:assert/strict';
import {createHash} from 'node:crypto';
import {readFileSync} from 'node:fs';

const root = new URL('../Docs/ReferenceV3/', import.meta.url);
const bytes = path => readFileSync(new URL(path, root));
const hash = path => createHash('sha256').update(bytes(path)).digest('hex');
const json = path => JSON.parse(bytes(path).toString('utf8'));
assert.equal(hash('MANIFEST.json'), '86ec2c45b73c41252956ba9155704544c9c19a86f304b914e721842a1b9607a0',
  'Unexpected reference manifest. Check the December 9 pin.');
const manifest = json('MANIFEST.json');
const paths = Object.keys(manifest.files);
for (const path of paths) assert.equal(hash(path).slice(0,16), manifest.files[path], path);

const runs = json('replays/index.json');
assert.deepEqual(runs.map(r => 'replays/' + r.file).sort(),
  paths.filter(p => p.startsWith('replays/') && p !== 'replays/index.json').sort());
let ticks = 0, checks = 0;
for (const row of runs) {
  const r = json('replays/' + row.file);
  // sim-spec section 15 and the actual files supersede manifest.replayVersion.
  assert.equal(r.version, 4, row.file);
  assert.equal(r.tuning.tickHz, 60, row.file);
  assert.equal(r.level, row.level, row.file);
  assert.match(r.course.hash, /^[0-9a-f]{8}$/, row.file);
  let total = 0;
  for (const frame of r.frames) {
    const [steer, flags, count] = frame;
    assert(frame.length === 3 && frame.every(Number.isSafeInteger) &&
      Math.abs(steer) <= 20 && flags >= 0 && flags <= 255 && count > 0, row.file);
    total += count;
  }
  assert.equal(total, row.ticks, row.file);
  for (const key of ['ticks','coins','gems','mode','cause','score','s'])
    assert.equal(r.expect[key], row[key], row.file + ' ' + key);
  assert.equal(r.checkpoints.length, Math.floor(total / 300), row.file);
  r.checkpoints.forEach((c,i) => assert.equal(c.tick, (i+1)*300, row.file));
  ticks += total;
  checks += r.checkpoints.length;
}
console.log({files: paths.length, runs: runs.length, ticks, checks,
  manifestLabel: manifest.replayVersion, inputVersion: 4, simulationExecuted: false});
