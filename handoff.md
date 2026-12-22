# Surf Run • session handoff

Read this first. Work in cssprod/surf.run.unity on claude/phase5-sim-port. Keep the December 9 web branch read-only at 04dcbbdd070ce58c29b90f82a03f552124413882. The owner wants Google Play Android and an update to the existing CrazyGames game. Preserve stylized art and continuous free carving. No new listing, branch switch, merge, paid CI, upload or publishing.

## Resume

1. Check branch head, working tree, project guidance and [phase tracker](Docs/Android-CrazyGames.md). Preserve unrelated changes. Use Astra 6.3 medium when available. Checkpoint here after each milestone and before ending a session. Keep the latest status, evidence and next executable task concise.
2. Recheck `node tools/verify-reference-v3.mjs`, `node tools/sync-handoff.mjs --check` and `dotnet test Tests/DotNet -c Release`. In this session the local SDK executable was /tmp/srdotnet/dotnet. Use a fresh .NET 8 installation if absent.
3. Next wire SurfRun.Game.CampaignRide to the Unity scene and Input System. Pass format 2 Sunset Cove text and a resolved board loadout. Call Clock.Update with unscaled seconds, use Pause on focus loss, and rebind Clock.Stepped after Restart. Copy events synchronously. Use Position and Surface for board and wave mesh. Keep tests, probes and reference docs out of the player. Confirm art provenance, legacy save migration and device performance before release.
4. Run the new EditMode GoldenV4Tests in Unity. Compare ARM64 IL2CPP and Web output before switching from the legacy data path. Keep the legacy runner isolated. Never feed v4 recordings to the v2 parser. Verify project settings, package lock and the existing CrazyGames storage migration separately.

## Evidence • 2026-12-22

- Reference staged in 4879a80. Integrity checker aa15156 verified 63 manifest entries. Replay input commit 5bb3e88 added strict decoding, encoding and rejection tests. The reference manifest label 3 and narrative count 35 are stale.
- Simulation ab1f42a added the version 4 rules, level compilation, seeded Endless, scoring, loadouts, summaries, recording and exact replay checks. Both Debug and Release passed 181/181 tests under .NET SDK 8.0.408, up from 121 baseline. Sim and Data compiled for .NET Standard 2.1. The legacy handoff also passed its 51-file check.
- All 36 runs matched course hashes, 106,130 input ticks in total, 339 checkpoints and exact final results. This validates recorded cases only. Rules.Step mutates its owned state to avoid per-tick object copies. The reference returns a new state. The v4 reader rejects contradictory directional bits and invalid frame counts.
- Unity 6000.0.58f2 is the repository pin. No Unity Editor, Unity MCP, adb or physical device here. No APK, AAB, Web player, release or deployment yet. Hardware performance and live portal saves remain unverified.

## Phase 2 • first runtime checkpoint

- Added the engine-independent Game assembly, fixed 60 Hz clock, pause/restart, buffered touch controls, format 2 loader, wave geometry and interpolated poses. Hitches are capped at 8 simulation steps per frame. Dead zone and sensitivity are provisional. Reversal accumulates small movements as well as handling fast swipes.
- Debug and Release passed 191/191 each on .NET 8. Both reference checks passed. The new timing tests ran 18 non-Endless, non-probe recordings (69,492 ticks per schedule) at simulated 30, 60, 120 and irregular frame rates. Verified checkpoint x and s, final distance, mode and score. These are synthetic schedules, not measured frame rates.
- No scene, Unity Input System binding, rendered mesh, device test or distributable build yet. Test on hardware before handling changes.
