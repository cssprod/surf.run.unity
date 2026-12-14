# Surf Run (Unity 6 / Android)

Unity 6 port of the web game in `../surf.run.web` (the reference). Phases 5-8.
Read `Assets/SurfRun/Handoff/unity-android.md` sections 1-3 and `sim-spec.md`
before touching the sim.

## Rules
- Never re-tune or change gameplay rules in Unity. Numbers, levels, tricks,
  boards and rules come from the web repo via its handoff package and
  `tools/sync-handoff.*`. If something looks wrong, fix it in the web repo.
- Never edit `Assets/SurfRun/Handoff/` by hand (only `.meta` files Unity makes).
- `SurfRun.Sim` and `SurfRun.Data` have no `UnityEngine` references
  (`noEngineReferences: true`): `double` only (no `float`, `Mathf`, `Vector3`),
  `SimMath.Cos` only (never `System.Math.Cos`), no `DateTime`, no
  `System.Random`, no `Time`; randomness only from `Mulberry32` in sim state.
- Follow the tick order in `sim-spec.md` exactly; when the spec and the web code
  (`sim/src/index.ts`, `sim/src/replay.ts`) disagree, the web code wins.
- Before every commit both must pass:
  `dotnet test Tests/DotNet` and `node tools/sync-handoff.mjs --check`.
- No real ads or purchases until the Services phase; nothing sold changes a run
  (`economy.md`).

## Layout
- `Assets/SurfRun/Handoff/` verbatim copy of the web `handoff/` (MANIFEST.json hashes)
- `Assets/SurfRun/Sim/` deterministic sim (SurfRun.Sim.asmdef)
- `Assets/SurfRun/Data/` JSON -> C# (SurfRun.Data.asmdef)
- `Assets/SurfRun/Tests/` Unity Test Runner tests (Edit Mode parity)
- `Tests/DotNet/` plain .NET 8 test project compiling the Sim/Data sources
- Planned: `Game/`, `View/`, `UI/`, `Services/` (see unity-android.md section 1)
- `tools/sync-handoff.mjs|.sh` copy + verify the handoff package
- `.github/workflows/ci.yml` verify (no license), unity-tests, android-build

## Commands
- `dotnet test Tests/DotNet` headless parity tests
- `node tools/sync-handoff.mjs [SRC]` sync from `../surf.run.web/handoff` (default)
- `node tools/sync-handoff.mjs --check` verify without copying
- Unity: open with latest 6000.0 LTS; Test Runner > Edit Mode
