# Surf Run • session handoff

Read this first. Work in cssprod/surf.run.unity on claude/phase5-sim-port. Keep the December 9 web branch read-only at 04dcbbdd070ce58c29b90f82a03f552124413882. The owner wants Google Play Android and an update to the existing CrazyGames game. Preserve stylized art and continuous free carving. No new listing, branch switch, merge, paid CI, upload or publishing.

## Resume

1. Check branch head, working tree, project guidance and [phase tracker](Docs/Android-CrazyGames.md). Preserve unrelated changes. Use Astra 6.3 medium when available. Checkpoint here after each milestone and before ending a session. Keep the latest status, evidence and next executable task concise.
2. Run `node tools/verify-reference-v3.mjs`. Next coding task is phase 1, a pure C# version 4 input decoder and tests against the 36 runs. Inspect Assets/SurfRun/Sim, Data and Tests/DotNet before editing. Follow Docs/ReferenceV3/sim-spec.md sections 13 and 15. Then port state, tuning and deterministic hashes. Do not enable v4 in the old runner until rules match.
3. In parallel with independent code work verify the pinned editor baseline, package lock, project settings and existing portal storage. Gather a live legacy save sample with consent before migration. Keep Android and Web test evidence separate. Track blockers without closing gates prematurely.

## Evidence • 2026-12-22

- Unity 4879a80 staged the immutable reference. aa15156 added the dependency-free verifier. Node 24.24.0 passed 63 truncated SHA-256 checks, 36 v4 inputs at 60 Hz, 106,130 encoded ticks and 339 checkpoint positions. A modified tuning file in a temporary copy failed as expected. Manifest label 3 and narrative count 35 are stale. No physics ticks executed.
- Editor pin 6000.0.58f2. Packages/packages-lock.json, ProjectSettings/ProjectSettings.asset and EditorBuildSettings.asset were unavailable at baseline. No Unity Editor, Unity MCP, .NET compiler or adb available here. Build, runtime parity, device measurements, Play account status and CrazyGames listing stage remain unverified.
- No APK, AAB or Unity Web candidate yet. No live changes. Existing portal progress migration is a release blocker. Recheck handoff at the current branch head before continuing.
