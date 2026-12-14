// Per-tick state dump of a replay from the TypeScript reference sim, for
// diffing against the C# port when a parity test diverges:
//   Tests/DotNet/gen/run.sh dump-ticks.ts Assets/SurfRun/Handoff/replays/<file>.json > ts.txt
//   SURF_DUMP_REPLAY=<file>.json SURF_DUMP_OUT=$PWD/cs.txt dotnet test Tests/DotNet --filter TickDump
//   diff ts.txt cs.txt | head
// One line per tick (format in dumpline.ts / TickDump.cs).
import fs from 'node:fs';
import type { Replay } from '../../../../surf.run.web/sim/src/index';
import { dump } from './dumpline';

const file = process.argv[2];
if (!file) throw new Error('usage: dump-ticks.mjs <replay.json>');
process.stdout.write(dump(JSON.parse(fs.readFileSync(file, 'utf8')) as Replay));
