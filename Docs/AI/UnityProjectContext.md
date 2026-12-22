# Surf Run Unity development context

Authoritative read-only reference: cssprod/surf.run.web, recovery/december-09-baseline, commit 04dcbbdd070ce58c29b90f82a03f552124413882. Only version 3 handoff and pinned source define gameplay parity. Version 2 is obsolete. Do not target its replays. This supersedes conflicting legacy instructions. Never modify the web repository.

Unity starting revision: 630aa993557ff67cd668aca9abfa1826bf9e63b2. Existing Unity 6000.0.58f2 project has engine-independent C# simulation and data assemblies. Current code and handoff are incompatible with v3 until migrated.


## Active tracker

Read [handoff.md](../../handoff.md) first and [the Android and CrazyGames plan](../Android-CrazyGames.md) for acceptance tests. The Unity project supplies both targets. No web repository changes. Preserve the original rules as a testable baseline before enhancing them.

- [x] Pin December 9 and stage Docs/ReferenceV3 outside the player.
- [x] Verify all 63 manifest entries and 36 indexed replay inputs. Package label 3 is stale for replay parsing. All inputs use version 4.
- [ ] Port the runtime and tests together. Verify every course, checkpoint and exact final result.
- [ ] Validate Sunset Cove APK and Unity Web preview, then all six breaks, progression and performance.
- [ ] Complete Android distribution and existing CrazyGames listing update gates separately.

No approval to publish, merge, spend or change the reference. Fixture integrity is separate from gameplay parity.
