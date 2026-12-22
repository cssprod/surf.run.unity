# Surf Run • Android launch and CrazyGames update

22 December 2026 • Production plan • Both releases gated

**Ship one campaign in two builds.** Android gets a native Unity player distributed through Google Play. CrazyGames gets a Unity Web build on the existing game listing, subject to a successful save migration and browser performance trial. Keep the current live build available until the replacement passes. Each channel can ship independently after owner approval. No cross-platform account or shared wallet is assumed.

## Working agreement

Develop in cssprod/surf.run.unity on claude/phase5-sim-port. The December 9 web reference is read-only at [04dcbbd](https://github.com/cssprod/surf.run.web/commit/04dcbbdd070ce58c29b90f82a03f552124413882). Keep Docs/ReferenceV3 immutable. Old README instructions to regenerate the web handoff are superseded. Document every intentional change with its reason, old and new replay evidence and a reversible flag or commit. Keep the original artwork, logo, wave silhouette, free positioning, campaign priority and supplementary modes.

Work on the first unblocked item. For each change record the starting SHA, acceptance test, result, regression and next action in handoff.md. Keep logs small, link large outputs, use local tests and skip paid CI. Stop before irreversible identifiers, signing enrollment, paid services, external uploads or publication for owner approval. A blocked device test leaves that gate open while independent work continues.

## Phase tracker and exit criteria

### 0 • Establish trustworthy inputs — integrity passed, toolchain open

- [x] Verify manifest and 36 indexed runs with `node tools/verify-reference-v3.mjs`. See handoff.md. The handoff is provisional. Its manifest label 3 conflicts with the actual version 4 input format. Reject v3 input. Preserve the discrepancy as evidence.
- [ ] Reproduce 6000.0.58f2 in an isolated checkout. Resolve the package lock, project settings, initial scene, GUIDs and Android/Web build profiles. Capture baseline compiler and Console results. Pinned packages include URP 17.0.3 and Input System 1.11.2.
- [ ] Evaluate the latest production [Unity LTS](https://unity.com/releases/unity-6), currently 6.7 LTS, with Android and Web modules. Compare packages, native plug-ins, APK and browser smoke tests, replay results, graphics and memory. Pin the exact passing patch in a separate change. Avoid a blind upgrade.
- [ ] Before porting saves, identify the existing CrazyGames game ID, launch stage, live build, storage origin, SDK and rollback procedure. Capture anonymized returning-player fixtures. The pinned reference is not proof of deployed state.

### 1 • Reproduce the game rules — .NET passed, Unity and player checks open

- [x] Port state, tuning, v4 input codec and deterministic hashing into the engine-independent C# assembly. Reject invalid flags, unknown versions, bad counts and truncated input. Test round trips and held/released actions.
- [x] Port lateral motion and wave sampling, course compilation and seeded Endless generation, hazards and pickups, air control, tricks, loadouts, scoring, revive and final summary in that order. Use double precision at 60 simulation ticks per second. Rendering interpolates poses. Keep input samples and replay ticks independent of render rate.
- [x] Verify 36/36 reference runs in .NET Debug and Release, including 339 checkpoints and all final results. See [handoff](../handoff.md).
- [ ] Replace obsolete runtime data and tests together once the new loader is proven. Exclude probes and replay fixtures from player downloads. Check course hash before playing, every checkpoint field every 300 ticks, then exact distance, ticks, score, coins, gems, mode and cause. Print the first differing tick and field. No tolerance or rewriting goldens to mask differences.
- [ ] First diagnostic is Sunset Cove clean at 4,999 ticks, 6,235 points, 170 coins and five gems. Require all 36 in .NET, Unity EditMode, ARM64 IL2CPP and the Web player. Keep verified baseline rules separately runnable after tuning changes.

### 2 • Make the first minute playable on both targets

- [ ] Deliver a Sunset Cove development APK and local Unity Web preview early. A new player starts on a safe wave with the original artwork. Show one context hint, then fade it after the first deliberate carve. Returning players can resume campaign, retry or open the original home menu.
- [ ] Offer touch drag with sensitivity, dead zone and reversal tests, plus keyboard and pointer input on Web. Cancel stale deltas on focus loss, UI touches and interrupted gestures. Check identical movement at 30 and 60 FPS. Record touch-to-screen response on hardware. Distinguish command reversal from physical momentum.
- [ ] Drive mesh, board orientation and collisions from one wave sampler. Add weight shift, spray on hard turns, readable takeoff and landing poses, speed-sensitive sound and optional haptics. Keep the next exit visible during aerials. Reduce camera roll and flashes in reduced-motion mode.
- [ ] Test 320 × 581 equivalent, safe areas, landscape iframe, text scaling, mute, pause, interruption, offline Android resume and ten consecutive retries. First usability target is eight of ten new testers independently carving and starting another attempt or the next level. Record failures separately from portal conversion.

### 3 • Give each break a distinct skill

Preserve original layouts first. Trial the following enhancements with paired replays and human tests. Retain a forgiving path on the stock Longboard and an optional higher-risk reward path.

| Break | Proposed signature moment | Regression to catch |
| --- | --- | --- |
| Sunset Cove | A broad coin arc teaches a low-to-high carve into a ramp with a clear bypass | Collecting the last coin forces a crash |
| Coral Shallows | Alternate coral openings with a high pearl detour and recovery water | Repetitive walls force the same turn |
| Bioluminescent Night | Outline jellyfish against the glow and mark exits by shape | Bloom or colour alone obscures hazards |
| Hurricane Alley | Fin and sound cues precede shark leaps | Spray hides the landing |
| Arctic Fjord | Separate iceberg edge changes from shark timing | A moving obstacle closes both exits |
| Lava Tubes • bonus | Telegraph vent launches and reward controlled barrel exits | A collectible path ends in a blind landing |

- [ ] Simulate collect-then-escape from each reachable reward with actual speed, board turn limits, hazard motion and multiple reaction delays. Flag any pickup with no safe exit. Save failing seed, tick and trajectory. Confirm failures manually before altering courses.
- [ ] Compare clean, trick, repetitive and high-risk routes. Preserve clean landing and close-call rewards, prevent repeated scoring on one hazard and cap repeated-trick benefits. Make distinct rotations, grabs and stalls readable with short score feedback. Test that effects never obscure a warning.
- [ ] Verify all five campaign finishes, bonus unlock, board variants, par feasibility, Daily seed and Endless progression. Compare new challenge replays against baseline. Keep intentional differences in a separate versioned suite.

### 4 • Protect progression and give players reasons to return

- [ ] Port coins, gems, board ownership, selected gear, missions, achievements, shop, personal bests and leaderboard states. Show handling tradeoffs before purchase and one achievable goal after each run. Compare novice and skilled earnings to unlock prices. No paid power advantage.
- [ ] Version saves and test migration, backup recovery, interrupted writes, duplicate rewards, clock changes, offline play and upgrades. Persist a purchase and its debit as one transaction. Never overwrite an unknown newer save.
- [ ] Measure first carve, first completion, zero-run sessions, retry, run count, failure location, active time, unlocks and D1/D7/D30. Exclude loading, pause, ads, menus and idle time. Report sample size and platform separately. Twenty active minutes is a design goal, never a release claim or an excuse for forced waiting.
- [ ] Keep ads, purchases, consent, achievements, saves and leaderboards behind platform interfaces. Default to offline-safe behavior. Start with an ad-free test. Evaluate optional rewarded extras and capped post-run ads only after testing. No launch ads, interrupted rides, blocked retries or rewards on failed callbacks.

### 5A • Google Play release candidate

- [ ] Build an ARM64 IL2CPP APK for development and a non-development signed AAB for Play. Confirm package ID and key custody with owner. Keep signing secrets outside Git. Increment versionCode, archive symbols and inspect merged permissions, every native library and delivered splits.
- [ ] Target [API 36 or higher](https://developer.android.com/google/play/requirements/target-sdk) and recheck at upload. Decide minimum Android version from device coverage. Validate [16 KB pages](https://developer.android.com/guide/practices/page-sizes) including third-party libraries and test 4 KB and 16 KB environments. Verify [Play App Signing](https://developer.android.com/studio/publish/preparing).
- [ ] On low, mid and high devices record cold start, p50/p95/p99 frame times, CPU/GPU, GC, memory, thermals, battery, ANRs and crashes during a 30-minute ride/retry loop. Target stable 60 FPS midrange and 30 fallback. Test Android 10 where supported, recent Android, process death, airplane mode, audio interruption and clean install/update via Play.
- [ ] Prepare privacy policy, Data safety and SDK inventory, audience, content rating, ad declaration, app access, localized listing, icon, feature graphic, real screenshots and support contact. Test billing and restore only if enabled. Review pre-launch report. Confirm account eligibility for [closed testing](https://support.google.com/googleplay/android-developer/answer/14151465) early. Personal accounts created after 13 November 2023 require 12 continuously opted-in testers for 14 days before applying for production access.

### 5B • CrazyGames existing-listing update

- [ ] Confirm the [update workflow](https://docs.crazygames.com/faq/). Basic Launch changes can become visible immediately. Get approval before uploading. Keep the last known good package, version and launch-stage evidence. No duplicate listing.
- [ ] Prove legacy progress survives the engine change. Reference meta/src/save.ts uses `surfrun.save`. Check actual live keys and [storage mode](https://docs.crazygames.com/other/aps/). Read via a scoped browser bridge before writing defaults. Validate, back up and migrate once into a separate versioned slot. Re-read and compare unlocks, balances, missions, settings and records before marking complete. Preserve old data. Test guest, signed-in, conflicting cloud/local, blocked storage, reload, interrupted migration and rollback. Avoid summing balances. If old storage is inaccessible, hold the update and investigate with the portal.
- [ ] Profile cold cache in the portal preview. [Limits](https://docs.crazygames.com/requirements/technical/) are 50 MB initial, 250 MB total with SDK, 1,500 files, and 20 MB initial for mobile homepage eligibility. Load Cove first. Defer later biomes, strip unused shaders and cap texture sizes. Check real WebGL memory and touch browsers. Do not promise iOS availability.
- [ ] Verify [gameplay events](https://docs.crazygames.com/sdk/game/) on actual start, pause, results and resume, with no duplicate focus events. Respect mute and portal fullscreen. Test keyboard, pointer, touch, resize, 800 × 450 iframe and ad blockers. Keep first play direct. Follow [stage requirements](https://docs.crazygames.com/requirements/intro/). Disable ads during Basic Launch. Use only authorized portal SDK ads when eligible. Exclude Android billing and native plug-ins.
- [ ] Compare to the live build on the same devices for load-to-control, conversion, retention, crash rate and returning saves. Prepare update notes, controls, gameplay footage and truthful cover art. If browser performance regresses, optimize the Web profile independently and leave the live version in place.

### 6 • Approval and live operations

- [ ] For each channel record commit, artifact checksum, exact toolchain, signed-off test matrix, open issues, asset rights, compliance checks and recovery drill. Require zero unresolved blockers affecting startup, controls, saves, purchase integrity or privacy. Obtain separate approval for distribution.
- [ ] Android goes through internal and applicable closed testing before production. Monitor vitals and feedback, halt eligible rollouts or ship a corrected higher version code. On CrazyGames, verify the updated build after cache refresh and restore the known-good package if needed. Preserve recoverable saves across rollback.
- [ ] Compare first-day and first-week results to prior cohorts. Prioritize crashes, lost progress and unfair exits before new modes, cosmetics, advanced water effects or extra ad placements.
