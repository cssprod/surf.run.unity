# Surf Run • session handoff

Read this first. Work in cssprod/surf.run.unity on claude/phase5-sim-port. Keep the December 9 web branch read-only at 04dcbbdd070ce58c29b90f82a03f552124413882. The owner wants Google Play Android and an update to the existing CrazyGames game. Preserve stylized art and continuous free carving. No new listing, branch switch, merge, paid CI, upload or publishing.

## Resume

1. Check branch head, working tree, project guidance and [phase tracker](Docs/Android-CrazyGames.md). Preserve unrelated changes. Use Astra 6.3 medium when available. Checkpoint here after each milestone and before ending a session. Keep the latest status, evidence and next executable task concise.
2. Recheck `node tools/verify-reference-v3.mjs`, `node tools/sync-handoff.mjs --check` and `dotnet test Tests/DotNet -c Release`. In this session the local SDK executable was /tmp/srdotnet/dotnet. Use a fresh .NET 8 installation if absent.
3. Open Assets/SurfRun/Scenes/SunsetCove.unity in the Unity Editor with Input System enabled. Check console, shader, camera framing, horizon, board and safe area. Test pointer, multi-touch, pause/resume, retry, orientation and the leaping shark on a phone. Run the scene in isolation before including it in either build profile. No change to startup or production build settings was made.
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

## Phase 2 • Sunset Cove scene source

- Unity scene and View assembly now bind the clock, original format 2 course, stock Longboard, sampled procedural mesh, chase camera, simple rider poses, item cutouts, touch, pointer, keyboard, pause and restart. The earlier no-scene note is superseded. Play or Enter starts. Drag or use arrows. Jump/Space and Stall/Down become Spin and Grab in air. Escape pauses. Focus loss requires manual resume.
- Eight original textures from web/public/art at the pinned SHA were decoded from WebP into PNG in Resources/Cove. The rider is a simplified procedural stand-in. The wax, ramp, leaping fin and HUD are provisional. No full trick gestures, audio, spray, final rig, rendered validation or shipping profile yet.
- 193/193 .NET tests passed in both configurations. Roslyn parsed the three View scripts as C# 9. The scene script GUID, texture presence and level source were checked. The headless harness excludes UnityEngine and Input System. Actual Editor compilation, shader validation, visual inspection, frame time and device input remain open. Verify supported render pipeline and generated metadata in Unity before distribution.

## Phase 2 • Sunset Cove ride feedback

- Added tick-driven bank, tuck and landing compression, procedural limb positioning and a grab reach. Added a 96-slot foam and spray mesh, smoother speed-sensitive camera and timed clean landing, combo and near-miss captions. Shark warnings take priority.
- Synthesized a surf loop and eight cues at startup. Menu switches control sound, reduced motion and Android vibration. Vibration defaults off, limited to clean landings and wipeouts with a 45-tick cooldown. Switches last for this scene only. The reduced-motion option suppresses new spray, dynamic FOV, impact dip and lateral camera lead.
- Debug and Release passed 197/197. All 18 non-probe, non-Endless recordings exercised feedback over 69,492 ticks per schedule at 30/60/120 and irregular frame schedules. Audio sample headroom and endpoints passed. Roslyn syntax check passed on five View scripts. No Editor, Web or Android playback or performance validation.
- Next verify Editor compilation and the actual ride, especially board and foot alignment, spray visibility, camera on the wall, clean landings and caption priority. Check pause, mute and retry for duplicate audio, Android vibration opt-in, Web audio unlock, and device frame pacing. Keep the existing listing and all build profiles unchanged.

## Phase 3 • campaign preview

- Use the SunsetCove scene. Finish to advance in reference order, retry on wipe, complete Arctic Fjord to open Lava Tubes. Finishing the bonus returns to the first break. Session-only progression, no persistent unlocks or shop changes.
- Pinned format 2 courses, par, sky and water values. Added the original buoy and rocket textures and provisional geometric markers for other new props. Cove horizon only in Cove. Verify the coloured markers, wave tints and closed tube camera before visual sign-off. Airborne front/back buttons or Q/E choose flip direction. Full-loop completion has a caption.
- Twelve recorded routes (clean and tricks for each break) finished at expected scores. No EV.STUMBLE, EV.SHIELD or EV.WIPE within 30 ticks after EV.PICKUP on these routes. This samples successful paths only. Next test delayed steering and alternate reward paths before changing layouts. Editor and device gates remain open.
- 199/199 .NET tests passed in Debug and Release. Five View scripts passed Roslyn syntax checks.
