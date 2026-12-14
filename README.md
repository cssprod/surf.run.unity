# Surf Run (Unity 6 / Android)

Unity 6 port of **Surf Run**, the barrel-surfing arcade game. This repo is
Phases 5-8 of the "Surf Run: Concept to Release Plan": the Android release.

## Relation to the web repo
The web build (`surf.run.web`, TypeScript) is the **reference implementation**
and the only place gameplay is designed and tuned. It exports a handoff
package (`npm run handoff` there) that is copied verbatim into
`Assets/SurfRun/Handoff/`:

- `sim-spec.md` the simulation rules (tick order, math, replay pass rule)
- `unity-android.md` the technical guide for this repo (layout, web-to-C# code map, parity tests)
- `android-release-plan.md` schedule and gates for Phases 5-8
- `economy.md`, `ART_DIRECTION.md`, `asset-list.md`
- `data/*.json` tuning, tricks, boards, economy; `levels/*.json` incl. `campaign.json`
- `replays/*.json` 31 golden replays (`replays/index.json`) the C# sim must reproduce exactly
- `MANIFEST.json` a hash of every file above

The C# sim must replay every recorded web run exactly, so rules and numbers
are never changed here: change them in the web repo, regenerate the handoff
there, then sync it into this repo.

See [Handoff/unity-android.md](Assets/SurfRun/Handoff/unity-android.md) and
[Handoff/android-release-plan.md](Assets/SurfRun/Handoff/android-release-plan.md).

## Opening in Unity
1. Install the **latest Unity 6000.0 LTS** with Android Build Support
   (OpenJDK, Android SDK & NDK) through Unity Hub.
2. `git lfs install` before cloning (images, models, audio and fonts are in LFS).
3. Open the repo folder in Unity Hub. `ProjectSettings/ProjectVersion.txt` pins
   `6000.0.58f2`; opening with a newer 6000.0 LTS patch is fine and expected.
4. Package versions in `Packages/manifest.json` are the ones known for Unity
   6000.0; on first open Unity resolves them and may offer upgrades (accept
   patch upgrades, then commit `Packages/manifest.json` and the generated
   `Packages/packages-lock.json`). The first open also generates the rest of
   `ProjectSettings/` and the `.meta` files: commit them.

## Syncing the handoff package
```
node tools/sync-handoff.mjs                  # copy ../surf.run.web/handoff, then verify
node tools/sync-handoff.mjs /path/to/handoff # copy from another folder
node tools/sync-handoff.mjs --check          # verify Assets/SurfRun/Handoff only (CI does this)
tools/sync-handoff.sh [--check] [SRC]        # same thing in bash (needs sha256sum or shasum)
```
Verification checks every file in `MANIFEST.json` against its hash (first 16
hex chars of SHA-256 of the file) and fails non-zero on a mismatch, a missing
file or an unlisted file. The source is verified before anything is copied.
Unity `.meta` files in the folder are kept so asset GUIDs stay stable.
Line endings in `Handoff/` are never converted (`.gitattributes`), since the
hashes are over exact bytes.

## Tests
- **Headless (no Unity needed):** `dotnet test Tests/DotNet` (.NET 8 SDK). Builds
  the `SurfRun.Sim` / `SurfRun.Data` sources outside Unity and runs the golden
  replay parity tests.
- **In Unity:** Window > General > Test Runner > Edit Mode
  (`Assets/SurfRun/Tests`). Before every release, also run them on an ARM64
  phone with IL2CPP (see `unity-android.md` section 3).

## CI (`.github/workflows/ci.yml`)
| Job | When | Needs |
| --- | --- | --- |
| `verify` | every push and PR | nothing: `sync-handoff --check` + `dotnet test Tests/DotNet` |
| `unity-tests` | every push and PR | `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD` (skipped with a notice when missing) |
| `android-build` | manual run or `v*` tag | the three Unity secrets plus `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASS`, `ANDROID_KEYALIAS_NAME`, `ANDROID_KEYALIAS_PASS` |

Unity jobs use [GameCI](https://game.ci) (`unity-test-runner@v4`,
`unity-builder@v4`); see its docs for producing `UNITY_LICENSE`. The keystore
secret is the upload keystore, base64-encoded (`base64 -w0 surfrun.keystore`);
never commit a keystore.

## Status
- **Phase 5 started:** the deterministic sim port (`Assets/SurfRun/Sim`,
  `Assets/SurfRun/Data`) and its parity tests.
- Not yet: Game (tick driver, run flow, save), View, UI, input, audio,
  Services (ads, IAP, analytics), art.
- The handoff package is **PROVISIONAL** (tuning not frozen, no beta data; see
  `Handoff/MANIFEST.json`). Re-sync after the web repo's tuning freeze.
