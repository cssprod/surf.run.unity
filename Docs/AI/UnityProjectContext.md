# Surf Run Unity development context

Authoritative read-only reference: cssprod/surf.run.web, recovery/december-09-baseline, commit 04dcbbdd070ce58c29b90f82a03f552124413882. Only version 3 handoff and pinned source define gameplay parity. Version 2 is obsolete; do not target its replays. This supersedes conflicting legacy instructions. Never modify the web repository.

Unity starting revision: 630aa993557ff67cd668aca9abfa1826bf9e63b2. Existing Unity 6000.0.58f2 project has engine-independent C# simulation and data assemblies. Current code and handoff are incompatible with v3 until migrated.

## Tracker
- [x] Pin reference and inspect handoff mismatch.
- [ ] Verify and import v3 manifest files atomically.
- [ ] Port types, tuning, lateral, course, hash, step, items, tricks, loadout, summary and replay modules.
- [ ] Validate all 35 v3 golden replays in .NET and Unity.
- [ ] Implement fixed tick runtime, touch input, synchronized URP wave rendering, original Sunset Cove assets, HUD, audio and restart.
- [ ] Validate Android APK on physical hardware.

Preserve continuous free-flow surfing and stylized original art. No paid dependencies or manual CI dispatch. No release until validation and approval. No migration tests executed yet. Documentation only; existing runtime is not v3-compatible.
