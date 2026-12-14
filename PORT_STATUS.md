# Final verification — completed by Codex

All 5 native regression suites passed (4,908 assertions). Full Java/C# replay passed (2,072 snapshots / 3,881,649 comparisons). Unity compilation, live keyboard/mouse/audio, all 23 scenario mesh preparations, Game Over/restart, selected visual captures, and Windows build passed. See PORT_REVIEW.md for exact scope and rendering differences. Original Java hashes and Git status remain unchanged. The older implementation notes below are retained as history; their pending markers are superseded by these final results.

# Sunken Ward — Unity C# Port Status

Last updated: 2026-12-14 (Antigravity Core Worker)

## CORE PARITY-VERIFIED (2,072 SNAPSHOTS / 3,881,649 VALUES / 0 MISMATCHES) — 3 REGRESSION TEST FIXES APPLIED, AWAITING CODEX RE-RUN

## Ownership Split (Per `PORT_COORDINATION.md`)
- **Main AGY (this worker)**: `Assets/SunkenWard/Core/**`, `Assets/SunkenWard/Tests/**`, `PORT_STATUS.md`.
- **Presentation/Runtime AGY worker**: `Assets/SunkenWard/Presentation/**` (except Codex-owned `AsciiArt.cs`, `RoleAsciiArt.cs`, `JavaLayoutFontMeasurer.cs`), `Assets/SunkenWard/Runtime/**`, `PORT_RENDER_STATUS.md`.
- **Codex**: `Tools/Parity/**`, `Temp/java-reference/**`, resources, `AsciiArt.cs`, `RoleAsciiArt.cs`, `JavaLayoutFontMeasurer.cs`, Unity CLI/compilation/Play Mode/Windows build/parity harness.

## Codex-Verified Results (from `PORT_COORDINATION.md`)
- `JavaRandom.cs` + `JavaCollections.shuffle`: **336 / 336** exact Java/C# RNG & shuffle comparisons PASSED.
- Core C# 9 compilation (`Temp/core-build.log`) & .NET Standard 2.1 compatibility (`Temp/compatibility-build.log`): **PASSED (0 warnings, 0 errors)**.
- Catalog reflection parity (`Temp/parity/catalogs.json`): **787 / 787** compared values, **0 mismatches**.
- All 12 class/seed command replays (3 classes × 4 seeds): **696 snapshots / 1,165,000 compared values / 0 mismatches**.
- **Full Core Replay (all 23 review scenarios + all 12 class/seed runs)**: **2,072 snapshots / 3,881,649 compared values / ZERO mismatches** (`Temp/core-full-parity.log`, retaining Codex's `WardenArena` nullable `Cell?` fix and `using` imports).
- Presentation logic smoke against Core API: **23 scenarios / 1,806 paint calls at 3 sizes PASSED**.
- `Tools/Parity/CoreTests.csproj` (with `#if UNITY_EDITOR || SUNKENWARD_HEADLESS_TESTS` guards): **compiles cleanly**. Previous run (`Temp/core-regression.log`) passed `BossBiomeTradeGenTests` (172 assertions) and `EndlessAndBossDeepTests` (1,186 assertions), with 3 test-code bugs in `ClassAccessoryRangedTests`, `CoreRuleAndTurnTests`, and `RewardChestInventoryTests`. All 3 test bugs (plus secondary `Frost Bind` / `Life Drain` test bugs in `CoreRuleAndTurnTests` and early-return reveal in `RevealAllAndFindStatSlot`) have now been fixed against the unchanged Java rules; awaiting Codex re-run of `CoreTests.csproj` to confirm 5/5 suites pass.

## Core Subsystem Progress Checklist
- [x] Phase 1: Java RNG / Collections / Core Utilities (`Assets/SunkenWard/Core/Util/JavaRandom.cs` — verified 336/336)
- [x] Phase 2: Items & Equipment Catalog (`Assets/SunkenWard/Core/Item/*.cs` — all 18 Java item files; catalog verified 787/787)
- [x] Phase 3: Skills & Loadout (`Assets/SunkenWard/Core/Skill/Skills.cs` — all 9 Java skill files; verified)
- [x] Phase 4: World, Map, Arenas, Procedural Generator, FloorValidator (`Assets/SunkenWard/Core/World/*.cs` — all 27 Java world files; verified)
- [x] Phase 5: Enemies, Behaviors, Pathfinder, Turn Scheduler (`Assets/SunkenWard/Core/Enemy/*.cs` — all 13 Java enemy files; verified)
- [x] Phase 6: Rewards, Rarity Policies, Cards (`Assets/SunkenWard/Core/Reward/*.cs` — all 25 Java reward files; verified)
- [x] Phase 7: Trade (Merchant & Fusion) (`Assets/SunkenWard/Core/Trade/Trade.cs` — `Merchant`, `FusionTable`; verified)
- [x] Phase 8: Game, Player, Classes, Masteries, InventoryPolicy, AccessoryEffects (`Assets/SunkenWard/Core/Game/*.cs` — all 9 Java game files; verified)
- [x] Phase 9: Review Scenarios (`Assets/SunkenWard/Core/Review/ReviewScenarios.cs` — all 23 deterministic review scenarios; verified in 2,072-snapshot replay)
- [x] Phase 10: Canonical Snapshot Exporter (`Assets/SunkenWard/Core/Parity/CanonicalSnapshot.cs`)
- [x] Phase 11: Ported C# Gameplay Regression Tests (`Assets/SunkenWard/Tests/*.cs` — 7 pure C# 9 files wrapped in `#if UNITY_EDITOR || SUNKENWARD_HEADLESS_TESTS ... #endif`, 5 suites discovered by `RunCoreTests.cs` and `CoreRegressionRunner.RunAll()`):
  - `CoreTestAssert.cs`
  - `CoreRuleAndTurnTests.cs` (fixed floor, turn costs, LOS/leash/windup, level-up without heal, Mana/WP/Surge, game over & reset, full 183-step win-route to VICTORY, tactical loadout skills & 4 enemy roles)
  - `RewardChestInventoryTests.cs` (reward curves, stat separation, fractional EXP carry, zero-leak chests, duplicate Surge half-unit precision, cursed/elite risk rules, inventory capacity/replacement/deferred chest enemy phase)
  - `ClassAccessoryRangedTests.cs` (Vanguard/Duelist/Arcanist, all 12 accessories, equipment chest rolls, Revolver/Sniper Rifle chambers/reload/alarm, `FIRE`/`POISON`/`PIERCING`/`SCATTER` ammo effects, Short Bow/Crossbow/dart throwing `H`/ammo cycling `B`/`N`/tactical armors, CanonicalSnapshot smoke)
  - `BossBiomeTradeGenTests.cs` (Merchant atomic buy/sell, Fusion recipes/consumables/equipped upgrades, Warden pillars/charge, Dragon breath/lava, Rootbound Grove & Treant, Small/Medium/Large procedural generation & validators, SeedCode 8/12-char round-trip, all 23 review scenarios)
  - `EndlessAndBossDeepTests.cs` (boss rotation F5/F10/F15/F20 & returning HP scaling, Dragon burn/lava/counter/backstep/retreat, Treant sweep/bark/trunk slam/double sweep, Rootbound Grove trunks/LOS/Rootbound Skill Chest, live Arcanist Prism+Echo+Briar & Duelist Slip Boots chains, shared 20-slot ammo pouch & partial pickup, L3 class masteries)
  - `CoreRegressionRunner.cs`
- [ ] Phase 12: Remaining External Verification (owned by Codex / Render Worker):
  - Re-run `Tools/Parity/CoreTests.csproj` after test repairs in `ClassAccessoryRangedTests.cs`, `CoreRuleAndTurnTests.cs`, and `RewardChestInventoryTests.cs` (previously 2/5 suites passed with 1,358 assertions; 3/5 failed due to test-side bugs now repaired).
  - Unity Editor full compilation, Play Mode GPU/audio verification, and Windows player build (Codex is running Unity compilation/verification).

