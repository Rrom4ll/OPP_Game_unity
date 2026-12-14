RUNTIME FIX (Codex): First Play Mode exposed CanvasRenderer assertions: CanvasRenderer expects meshes with 16 bit indices. Stopped Play immediately after reading console. I changed SwUnityCanvasGraphics.BatchLayer Mesh.indexFormat from UInt32 to UInt16; MaxBatchVertices=56000 already keeps batches below limit. Preserve this fix. This is mandatory for any UI mesh to render. Current source compile was successful, live game frames advanced, but GPU output needs recheck after this fix. Do not overwrite old files without rereading root API fixes.

RENDER WORKER: Codex is fixing current compiler-reported Java record accessor calls in existing Presentation files (EnemyTurnEvent/ProjectileShot properties called as methods). This is a mechanical API reconciliation only, preserving behavior. Please continue Runtime/ implementation and do not overwrite those older files without rereading them. Compatibility compile currently reports 106 CS1955 property calls plus 2 ProjectileShot.family() calls; Codex owns this edit pass and will report results. Read current Core API notes in PORT_STATUS.md: Java records use C# properties.

CORE TEST WORKER: Native test runner Tools/Parity/CoreTests.csproj compiled your first three suites and found failures. See Temp/core-regression.log. 1) ClassAccessoryRangedTests.cs:158 expects first R to load 1, actual0. Original Java first R OPENS a closed chamber, next R loads: fix test setup/expectation against Java. 2) CoreRuleAndTurnTests.cs:365 expects restoreMana amount5, actual7; inspect starting mana/spend amount against Java. 3) RewardChestInventoryTests.cs:171 expects +10% EXP, actual0; likely reward selection/config fixture differs from original TestFixtures. IMPORTANT: all 2072 recorded Java/C# gameplay states / 3.88million values already match; do NOT change production rules to satisfy incorrect test fixtures. Reproduce each failing test setup against unchanged Java first, then correct test or actual port only with source evidence. You own Tests; please resolve and add a CoreRegression aggregate if needed. Codex runner discovers every public *Tests.RunAll() method. Update PORT_STATUS.md with current real progress; continue until tests pass.

RENDER WORKER FONT FIDELITY UPDATE (Codex owns new file): I added Presentation/Gfx/JavaLayoutFontMeasurer.cs and Resources/fonts/java-layout-metrics.txt, exported from actual Java2D fonts on this machine, without copying OS font binaries. This preserves original Java ascent/descent/height and per-character advances for Pixelify Sans and Consolas, regular/bold, integer sizes 8..80. Please DO NOT overwrite this file. Wrap your Unity font measurer: SwPlatform.FontMeasurer = new JavaLayoutFontMeasurer(unityFontBackend, Resources.Load<TextAsset>("fonts/java-layout-metrics").text). DrawString should advance glyphs with SwPlatform.FontMeasurer.MeasureCharWidth (or equivalent) and preserve original baseline metrics; use Unity glyph UVs/geometry for rasterization. This reduces layout/ASCII-cell differences. Read the class contract. All actual fonts still come from PixelifySans.ttf and dynamic OS font. Font metric lookup falls back for other sizes/chars. Core worker unchanged.

PRIORITY TASK SPLIT: A second AGY worker now owns ALL Presentation/ and Runtime/ C# files, excluding Codex-owned Render/AsciiArt.cs and RoleAsciiArt.cs. Main AGY (ed52cd65-443e-4203-92fd-9e30cde391ec): focus exclusively on Core/ (all gameplay plus Review and Parity), gameplay Tests/, and PORT_STATUS.md. Do not implement or overwrite Presentation/Runtime: rendering worker is doing that concurrently. Keep exact Java-style camelCase public APIs; enums use C# enums with extension classes. Rendering worker mirrors source namespaces to SunkenWard.Presentation.*. Read PORT_RENDER_STATUS.md for integration contract. Codex owns Tools/Parity and resource copies, all Editor operations and compile feedback. Update PORT_STATUS.md when core files are ready to compile. No incomplete/stub implementations. Continue core until all behavior matches.

IMPORTANT OWNERSHIP UPDATE (Codex): I am implementing ONLY Presentation/Render/AsciiArt.cs and RoleAsciiArt.cs via exact reflection export of the original Java Sprite fields, plus their independent equivalence checks. Please do NOT overwrite these two files; use their public AsciiArt.Sprite API (glyphs, masks, width, height, public constructor). Namespace SunkenWard.Presentation.Render. You own all other C# implementation files. This reduces manual art transcription and guarantees every source glyph/mask is retained. Read the files once available. All 336 JavaRandom/Shuffle comparisons already pass.

# Codex / AGY coordination

Codex owns Tools/Parity/, Temp/java-reference, and all Unity CLI/Editor operations. AGY owns Assets/SunkenWard/**/*.cs and PORT_STATUS.md. Original Java must remain unchanged.

Resources copied: all original resources are available under Assets/SunkenWard/Resources. Only font is PixelifySans.ttf; preserve its OFL text. Scene mono font must be chosen or rendered from a font present on this Windows machine (original renderer prefers Consolas, Cascadia Mono, DejaVu Sans Mono, Lucida Console). Do not substitute a proportional font for the ASCII grid.

Java baseline: copied source compiled successfully with original --release 21 build. Original regression suite currently running inside Temp/java-reference only. Codex also added Tools/Parity/JavaReference.java rich reflection snapshot harness and RNG vectors at Temp/parity/baselines/rng.jsonl.

Do not stop to call MCP/shell. Scoped file permissions are now working. Continue implementing all phases. Write a package and file inventory as requested below.

## Source files
Temp\java-reference\src\Main.java
Temp\java-reference\src\dungeon\Main.java
Temp\java-reference\src\dungeon\cli\Renderer.java
Temp\java-reference\src\dungeon\cli\RenderSize.java
Temp\java-reference\src\dungeon\cli\SpriteLibrary.java
Temp\java-reference\src\dungeon\cli\TerminalDisplay.java
Temp\java-reference\src\dungeon\enemy\Enemy.java
Temp\java-reference\src\dungeon\enemy\EnemyAiConfig.java
Temp\java-reference\src\dungeon\enemy\EnemyArchetype.java
Temp\java-reference\src\dungeon\enemy\EnemyBehavior.java
Temp\java-reference\src\dungeon\enemy\EnemyCatalog.java
Temp\java-reference\src\dungeon\enemy\EnemyIntent.java
Temp\java-reference\src\dungeon\enemy\EnemyPathfinder.java
Temp\java-reference\src\dungeon\enemy\EnemyTurnContext.java
Temp\java-reference\src\dungeon\enemy\EnemyTurnEvent.java
Temp\java-reference\src\dungeon\enemy\EnemyTurnScheduler.java
Temp\java-reference\src\dungeon\enemy\GuardBehavior.java
Temp\java-reference\src\dungeon\enemy\PursuerBehavior.java
Temp\java-reference\src\dungeon\enemy\RoleBehavior.java
Temp\java-reference\src\dungeon\game\AccessoryEffects.java
Temp\java-reference\src\dungeon\game\AdventurerClass.java
Temp\java-reference\src\dungeon\game\Game.java
Temp\java-reference\src\dungeon\game\GameMode.java
Temp\java-reference\src\dungeon\game\InventoryDecision.java
Temp\java-reference\src\dungeon\game\InventoryPolicy.java
Temp\java-reference\src\dungeon\game\Mastery.java
Temp\java-reference\src\dungeon\game\Player.java
Temp\java-reference\src\dungeon\game\ProjectileShot.java
Temp\java-reference\src\dungeon\item\Accessory.java
Temp\java-reference\src\dungeon\item\Ammunition.java
Temp\java-reference\src\dungeon\item\Antidote.java
Temp\java-reference\src\dungeon\item\ArcheryWeapon.java
Temp\java-reference\src\dungeon\item\Armor.java
Temp\java-reference\src\dungeon\item\Bomb.java
Temp\java-reference\src\dungeon\item\EquipmentCatalog.java
Temp\java-reference\src\dungeon\item\EquipmentSlot.java
Temp\java-reference\src\dungeon\item\Firearm.java
Temp\java-reference\src\dungeon\item\Item.java
Temp\java-reference\src\dungeon\item\ItemDefinition.java
Temp\java-reference\src\dungeon\item\KeyItem.java
Temp\java-reference\src\dungeon\item\ManaPotion.java
Temp\java-reference\src\dungeon\item\Potion.java
Temp\java-reference\src\dungeon\item\RangedWeapon.java
Temp\java-reference\src\dungeon\item\Revolver.java
Temp\java-reference\src\dungeon\item\SniperRifle.java
Temp\java-reference\src\dungeon\item\Weapon.java
Temp\java-reference\src\dungeon\item\WeaponTrait.java
Temp\java-reference\src\dungeon\review\ReviewScenarios.java
Temp\java-reference\src\dungeon\reward\CapacityRewardDefinition.java
Temp\java-reference\src\dungeon\reward\ConfiguredRarityPolicy.java
Temp\java-reference\src\dungeon\reward\EquipmentRewardCard.java
Temp\java-reference\src\dungeon\reward\EquipmentRewardDefinition.java
Temp\java-reference\src\dungeon\reward\LevelRarityPolicy.java
Temp\java-reference\src\dungeon\reward\MasteryRewardCard.java
Temp\java-reference\src\dungeon\reward\RarityPolicy.java
Temp\java-reference\src\dungeon\reward\RewardCard.java
Temp\java-reference\src\dungeon\reward\RewardCatalog.java
Temp\java-reference\src\dungeon\reward\RewardCategory.java
Temp\java-reference\src\dungeon\reward\RewardConfig.java
Temp\java-reference\src\dungeon\reward\RewardDefinition.java
Temp\java-reference\src\dungeon\reward\RewardGenerator.java
Temp\java-reference\src\dungeon\reward\RewardOffer.java
Temp\java-reference\src\dungeon\reward\RewardPreview.java
Temp\java-reference\src\dungeon\reward\RewardQualityTier.java
Temp\java-reference\src\dungeon\reward\RewardRarity.java
Temp\java-reference\src\dungeon\reward\RewardSource.java
Temp\java-reference\src\dungeon\reward\RiskRewardConfig.java
Temp\java-reference\src\dungeon\reward\SkillRewardCard.java
Temp\java-reference\src\dungeon\reward\SkillRewardDefinition.java
Temp\java-reference\src\dungeon\reward\SkillSlotRewardDefinition.java
Temp\java-reference\src\dungeon\reward\StatusRewardCard.java
Temp\java-reference\src\dungeon\reward\StatusRewardDefinition.java
Temp\java-reference\src\dungeon\reward\StatusStatType.java
Temp\java-reference\src\dungeon\skill\AttackBoostSkill.java
Temp\java-reference\src\dungeon\skill\PendingSkillEffect.java
Temp\java-reference\src\dungeon\skill\Skill.java
Temp\java-reference\src\dungeon\skill\SkillCatalog.java
Temp\java-reference\src\dungeon\skill\SkillLoadout.java
Temp\java-reference\src\dungeon\skill\SkillPoolType.java
Temp\java-reference\src\dungeon\skill\SkillProgress.java
Temp\java-reference\src\dungeon\skill\SkillRegistry.java
Temp\java-reference\src\dungeon\skill\TacticalSkill.java
Temp\java-reference\src\dungeon\swing\ActionOutcome.java
Temp\java-reference\src\dungeon\swing\GameAnimator.java
Temp\java-reference\src\dungeon\swing\GameController.java
Temp\java-reference\src\dungeon\swing\GamePanel.java
Temp\java-reference\src\dungeon\swing\GameWindow.java
Temp\java-reference\src\dungeon\swing\MessageFeed.java
Temp\java-reference\src\dungeon\swing\OverlayMode.java
Temp\java-reference\src\dungeon\swing\ReviewScenarioLauncherMain.java
Temp\java-reference\src\dungeon\swing\RewardUiState.java
Temp\java-reference\src\dungeon\swing\SkillStatusView.java
Temp\java-reference\src\dungeon\swing\SwingMain.java
Temp\java-reference\src\dungeon\swing\audio\ActionSoundPolicy.java
Temp\java-reference\src\dungeon\swing\audio\AudioSettings.java
Temp\java-reference\src\dungeon\swing\audio\SoundManager.java
Temp\java-reference\src\dungeon\swing\menu\ClassSelectionPanel.java
Temp\java-reference\src\dungeon\swing\menu\MainMenuPanel.java
Temp\java-reference\src\dungeon\swing\menu\MenuBackdrop.java
Temp\java-reference\src\dungeon\swing\menu\SettingsDialog.java
Temp\java-reference\src\dungeon\swing\render\AsciiArt.java
Temp\java-reference\src\dungeon\swing\render\BossIntroRenderer.java
Temp\java-reference\src\dungeon\swing\render\CharacterRenderer.java
Temp\java-reference\src\dungeon\swing\render\FirearmView.java
Temp\java-reference\src\dungeon\swing\render\FusionRenderer.java
Temp\java-reference\src\dungeon\swing\render\InventoryChoiceRenderer.java
Temp\java-reference\src\dungeon\swing\render\ItemArtCatalog.java
Temp\java-reference\src\dungeon\swing\render\ItemArtPainter.java
Temp\java-reference\src\dungeon\swing\render\MerchantRenderer.java
Temp\java-reference\src\dungeon\swing\render\OverlayRenderer.java
Temp\java-reference\src\dungeon\swing\render\Presentation.java
Temp\java-reference\src\dungeon\swing\render\RarityStyle.java
Temp\java-reference\src\dungeon\swing\render\RewardOverlayRenderer.java
Temp\java-reference\src\dungeon\swing\render\RoleAsciiArt.java
Temp\java-reference\src\dungeon\swing\render\ScenePalette.java
Temp\java-reference\src\dungeon\swing\render\SceneRenderer.java
Temp\java-reference\src\dungeon\swing\render\UiTheme.java
Temp\java-reference\src\dungeon\swing\render\WallTorch.java
Temp\java-reference\src\dungeon\trade\FusionTable.java
Temp\java-reference\src\dungeon\trade\Merchant.java
Temp\java-reference\src\dungeon\world\Chest.java
Temp\java-reference\src\dungeon\world\ChestRiskType.java
Temp\java-reference\src\dungeon\world\ChestType.java
Temp\java-reference\src\dungeon\world\CompactFloorGenerator.java
Temp\java-reference\src\dungeon\world\CurseCostType.java
Temp\java-reference\src\dungeon\world\CurseSpec.java
Temp\java-reference\src\dungeon\world\Direction.java
Temp\java-reference\src\dungeon\world\Door.java
Temp\java-reference\src\dungeon\world\DragonArena.java
Temp\java-reference\src\dungeon\world\DungeonBiome.java
Temp\java-reference\src\dungeon\world\DungeonGenerationConfig.java
Temp\java-reference\src\dungeon\world\DungeonMap.java
Temp\java-reference\src\dungeon\world\DungeonMapFactory.java
Temp\java-reference\src\dungeon\world\DungeonSizePreset.java
Temp\java-reference\src\dungeon\world\DungeonValidationResult.java
Temp\java-reference\src\dungeon\world\DungeonValidator.java
Temp\java-reference\src\dungeon\world\FixedFloor1MapFactory.java
Temp\java-reference\src\dungeon\world\FloorPlan.java
Temp\java-reference\src\dungeon\world\FloorValidator.java
Temp\java-reference\src\dungeon\world\GroveTerrain.java
Temp\java-reference\src\dungeon\world\ProceduralDungeonGenerator.java
Temp\java-reference\src\dungeon\world\RiskPrompt.java
Temp\java-reference\src\dungeon\world\RunFloorFactory.java
Temp\java-reference\src\dungeon\world\SeedCode.java
Temp\java-reference\src\dungeon\world\TreantArena.java
Temp\java-reference\src\dungeon\world\WardenArena.java
Temp\java-reference\src\dungeon\world\WardLayout.java

## Resources
Assets\SunkenWard\Resources\art\held\revolver-aim.txt
Assets\SunkenWard\Resources\art\held\revolver-open.txt
Assets\SunkenWard\Resources\art\held\revolver-ready.txt
Assets\SunkenWard\Resources\art\held\rifle-aim.txt
Assets\SunkenWard\Resources\art\held\rifle-open.txt
Assets\SunkenWard\Resources\art\held\rifle-ready.txt
Assets\SunkenWard\Resources\art\items\antidote.txt
Assets\SunkenWard\Resources\art\items\arrow.txt
Assets\SunkenWard\Resources\art\items\bolt.txt
Assets\SunkenWard\Resources\art\items\bomb.txt
Assets\SunkenWard\Resources\art\items\charm_anchor.txt
Assets\SunkenWard\Resources\art\items\charm_ash.txt
Assets\SunkenWard\Resources\art\items\charm_bell.txt
Assets\SunkenWard\Resources\art\items\charm_briar.txt
Assets\SunkenWard\Resources\art\items\charm_cinder.txt
Assets\SunkenWard\Resources\art\items\charm_echo.txt
Assets\SunkenWard\Resources\art\items\charm_ember.txt
Assets\SunkenWard\Resources\art\items\charm_oath.txt
Assets\SunkenWard\Resources\art\items\charm_prism.txt
Assets\SunkenWard\Resources\art\items\charm_root.txt
Assets\SunkenWard\Resources\art\items\charm_slip.txt
Assets\SunkenWard\Resources\art\items\charm_vow.txt
Assets\SunkenWard\Resources\art\items\dart.txt
Assets\SunkenWard\Resources\art\items\equip_axe.txt
Assets\SunkenWard\Resources\art\items\equip_bulwark_mail.txt
Assets\SunkenWard\Resources\art\items\equip_cloth.txt
Assets\SunkenWard\Resources\art\items\equip_crossbow.txt
Assets\SunkenWard\Resources\art\items\equip_dagger.txt
Assets\SunkenWard\Resources\art\items\equip_iron_sword.txt
Assets\SunkenWard\Resources\art\items\equip_leather_armor.txt
Assets\SunkenWard\Resources\art\items\equip_plate.txt
Assets\SunkenWard\Resources\art\items\equip_revolver.txt
Assets\SunkenWard\Resources\art\items\equip_scout_leathers.txt
Assets\SunkenWard\Resources\art\items\equip_short_bow.txt
Assets\SunkenWard\Resources\art\items\equip_sniper_rifle.txt
Assets\SunkenWard\Resources\art\items\equip_spear.txt
Assets\SunkenWard\Resources\art\items\equip_staff.txt
Assets\SunkenWard\Resources\art\items\held_nocked_bow.txt
Assets\SunkenWard\Resources\art\items\key_copper.txt
Assets\SunkenWard\Resources\art\items\key_iron.txt
Assets\SunkenWard\Resources\art\items\key_silver.txt
Assets\SunkenWard\Resources\art\items\potion_healing.txt
Assets\SunkenWard\Resources\art\items\potion_mana.txt
Assets\SunkenWard\Resources\art\items\round.txt
Assets\SunkenWard\Resources\audio\ambience.wav
Assets\SunkenWard\Resources\audio\bossfight.wav
Assets\SunkenWard\Resources\audio\bow.wav
Assets\SunkenWard\Resources\audio\brace.wav
Assets\SunkenWard\Resources\audio\buy.wav
Assets\SunkenWard\Resources\audio\chest-unlock.wav
Assets\SunkenWard\Resources\audio\cleave.wav
Assets\SunkenWard\Resources\audio\crossbow.wav
Assets\SunkenWard\Resources\audio\dart.wav
Assets\SunkenWard\Resources\audio\defeat.wav
Assets\SunkenWard\Resources\audio\door.wav
Assets\SunkenWard\Resources\audio\dragon-attack.wav
Assets\SunkenWard\Resources\audio\dragon-hurt.wav
Assets\SunkenWard\Resources\audio\enemy-hit.wav
Assets\SunkenWard\Resources\audio\fire-bolt.wav
Assets\SunkenWard\Resources\audio\frost-bind.wav
Assets\SunkenWard\Resources\audio\level-up.wav
Assets\SunkenWard\Resources\audio\life-drain.wav
Assets\SunkenWard\Resources\audio\pickup.wav
Assets\SunkenWard\Resources\audio\player-hurt.wav
Assets\SunkenWard\Resources\audio\potion.wav
Assets\SunkenWard\Resources\audio\README.md
Assets\SunkenWard\Resources\audio\revolver-reload.wav
Assets\SunkenWard\Resources\audio\revolver.wav
Assets\SunkenWard\Resources\audio\rifle.wav
Assets\SunkenWard\Resources\audio\sell.wav
Assets\SunkenWard\Resources\audio\step.wav
Assets\SunkenWard\Resources\audio\surge.wav
Assets\SunkenWard\Resources\audio\sword.wav
Assets\SunkenWard\Resources\audio\ui-click.wav
Assets\SunkenWard\Resources\audio\ui-equip.wav
Assets\SunkenWard\Resources\audio\ui-inventory.wav
Assets\SunkenWard\Resources\audio\ui-skill.wav
Assets\SunkenWard\Resources\audio\ui-unequip.wav
Assets\SunkenWard\Resources\audio\victory.wav
Assets\SunkenWard\Resources\fonts\OFL-PixelifySans.txt
Assets\SunkenWard\Resources\fonts\PixelifySans.ttf

## Test sources
Temp\java-reference\test\AudioIntegrationVerification.java
Temp\java-reference\test\AudioPlaybackSmoke.java
Temp\java-reference\test\BossIntroVerification.java
Temp\java-reference\test\ChestVerification.java
Temp\java-reference\test\DragonVerification.java
Temp\java-reference\test\DungeonGenerationVerification.java
Temp\java-reference\test\EndlessProgressionVerification.java
Temp\java-reference\test\EnemyTurnVerification.java
Temp\java-reference\test\FinalIntegrationVerification.java
Temp\java-reference\test\FusionVerification.java
Temp\java-reference\test\InventoryCapacityVerification.java
Temp\java-reference\test\ManaSkillVerification.java
Temp\java-reference\test\MerchantVerification.java
Temp\java-reference\test\MonsterVisualVerifier.java
Temp\java-reference\test\RarityCurveVerification.java
Temp\java-reference\test\RewardVerification.java
Temp\java-reference\test\RiskRewardVerification.java
Temp\java-reference\test\RuleVerifier.java
Temp\java-reference\test\SeedSurvey.java
Temp\java-reference\test\SkillInventoryUiVerification.java
Temp\java-reference\test\SkillPoolVerification.java
Temp\java-reference\test\SwingVerification.java
Temp\java-reference\test\TestFixtures.java
Temp\java-reference\test\WardenVerification.java
Temp\java-reference\test\dungeon\game\AccessoryVerification.java
Temp\java-reference\test\dungeon\game\PlayerTestAccess.java
Temp\java-reference\test\dungeon\reward\RewardTestAccess.java
Temp\java-reference\test\dungeon\swing\render\ItemArtSeedSizeVerification.java
Temp\java-reference\test\dungeon\world\FloorTestAccess.java

## Verified results
Original Java baseline build and all 22 required suites PASSED (copied project only). JavaReference generated 770 richer command snapshots from 23 scenarios and 12 class/seed combinations. JavaRandom.cs passed all 336 exact Java/C# RNG and shuffle comparisons via dotnet harness. Maintain this implementation and don't replace it with System.Random/Unity Random. See Tools/Parity and Fixtures/java-rng.jsonl. Complete the rest of core, then Codex will compare states. Please read coordination again at each phase transition.


Codex-owned AsciiArt.cs and RoleAsciiArt.cs are READY. 24 base sprites and 10 role sprites are exported directly from Java reflection (evaluated and padded), avoiding manual transcription. All 34 glyph/mask SHA-256 hashes match exactly in C#. Use these classes unchanged; Sprite arrays glyphs/masks and width/height fields are public readonly. Constructor preserves the original row padding. Namespace SunkenWard.Presentation.Render. See Tools/Parity/Fixtures/java-ascii-sha256.txt.


## Core test interface
Tools/Parity/CoreParity.csproj will compile ALL Core/**/*.cs with C#9 and replay all Java fixtures. It expects exact source APIs Game(long), Game.createClassRun(long,bool,AdventurerClass), ReviewScenarios.createScenario(string,long?), Game.handleCommand(string), Game.toStateJson(). Its reflection comparison also covers original instance fields (normalizes leading underscore/backing properties). Preserve original field names and data layouts when practical. It compares richer map/player/arena/reward state, including extras missing from toStateJson. Please mark CORE READY in PORT_STATUS.md once all cross-dependent core types exist, then continue tests/Parity while Codex compiles.

Early pure-core compile checked C#9 syntax. Only expected missing cross-dependent types (Game/Player/DungeonMap/reward classes still being written); no syntax errors at this checkpoint. Main worker should continue all Core packages and read the PRIORITY TASK SPLIT at top: render worker owns Presentation/Runtime. Core compile log is Temp/core-build.log; no need to address missing type errors until full core files exist. Please update PORT_STATUS.md checklist soon so ownership/progress is visible.

Expanded baselines now include 2072 snapshots: correct core commands for inventory/map closure (0), ranged reload/close/fire, cast/learn skills, class actions, buy/sell/fusion attempts, and automatic full reward reveal/select/confirm. Java catalog static data is exported to Temp/parity/catalogs.json, and CoreParity supports --catalogs <path>. These are cross-language differential checks; baseline action attempts include valid and invalid actions, so they do not replace targeted scenario tests.



FONT CHECK RESULT: Native JavaLayoutFontMeasurer now passes 10,512 exact comparisons against original Java font string widths/ascent/descent/height. Important detail: Java synthetic bold has fractional glyph advances, so summing rounded CharWidth values is wrong for full strings. For DrawString glyph placement use JavaLayoutFontMeasurer.GetGlyphAdvance(font,c) (float) for cursor movement; for Mono glyph grid keep explicit cellWidth as original. MeasureStringWidth accumulates original fractional advances and Java rounds once, confirmed exact for all tested font families/styles/sizes. Font wrapper class and table are Codex-owned and ready; please integrate in Unity backend.

CORE COMPILATION UPDATE: All current core code now COMPILES under C#9/.NET10. Codex fixed only missing usings: System.Linq in Item/Accessory.cs and Trade/Trade.cs; Core.Reward in World/Validators.cs. No gameplay edits. Please preserve these imports. Core worker please finish ReviewScenarios and tests/Parity next, and ensure you read PRIORITY TASK SPLIT at top: render worker owns Presentation/Runtime. Codex will now run differential replay as soon as ReviewScenarios exists.

CATALOG CHECK: Core catalog fields now match original Java: 787 compared values, zero mismatches (76 shared/opaque references skipped). Native RoleBehavior is a singleton class vs Java enum; test harness canonically maps static singleton identity to enum name, without gameplay changes. This covers equipment definitions, skill catalog, enemy catalog, and reward definitions. Please preserve full behavior and finish ReviewScenarios API so command replays can run.

FIRST GAMEPLAY REPLAY: Vanguard seed42 passed all 58 snapshots / 92,273 compared values with zero mismatches (931 reference/opaque markers skipped). This verifies actual command transitions and richer player/map state against Java. Codex is extending to all 12 class/seed fixtures now.

ALL CLASS REPLAYS PASS: 696 command snapshots across 3 classes x 4 seed inputs, 1,165,000 compared state values, zero mismatches (10,452 shared/opaque references skipped). Native gameplay matches Java for this fixture set, including actual success/failure transitions; this is not full playthrough proof. Full scenarios await ReviewScenarios. Font layout also passed all 10,512 comparisons.

RENDER BACKEND REVIEW NOTES: Batch meshes before exceeding 60k vertices (fullscreen ASCII + overlays can exceed 65,535 vertices). Preserve draw order across texture/material changes, and handle dynamic font atlas rebuilds so earlier UVs do not go stale. Clip glyph quads AND their UVs to original viewport/hit layouts. Use original Java metrics wrapper and fractional GetGlyphAdvance for strings, explicit cellWidth for grid. Do not create an object per glyph. These are implementation requirements for faithful rendering, not new gameplay features.

FULL REPLAY FIX NOTE: Codex fixed WardenArena chargeStart/chargeEnd to Cell? and clears them to null, matching original Java inactive charge state (previous native structs retained default/old cells). Public warning calculations use .Value only when chargeDirection is active. Gameplay logic otherwise unchanged. Also fixed test canonical set sorting for Java Cell record vs C# struct ToString representation; do not change HashSet gameplay ordering for this. Full 2,072-snapshot replay rerunning; log Temp/core-full-parity.log.

FULL CORE REPLAY PASSED: 2,072 snapshots / 3,881,649 compared values / ZERO mismatches (31,456 shared/opaque graph reference markers skipped). This includes all 23 review scenarios and all 12 class/seed combinations. Log Temp/core-full-parity.log. Warden nullable-state fix described above is necessary to retain this result. Core worker may now focus on independent gameplay regression tests; do not duplicate presentation/runtime. Render worker: all core source/API is ready and compiled.

STARTUP COMPATIBILITY: Original SwingMain supports --seed <code> / --seed=, --scenario <id> / --scenario=, --fixed-map and --map-size small|medium|large (also = form), plus list/help. Please preserve supported game launch args in Unity player bootstrap where practical, especially --scenario for reproducing existing review rooms. Do not parse Unity Editor's own unrelated commandline args as game commands. For automated Editor validation expose AppRouter/Game load methods without adding debug menus to product UI.


TEST BUILD HYGIENE: Keep regression helpers out of Windows player code by wrapping each Tests/*.cs in #if UNITY_EDITOR || SUNKENWARD_HEADLESS_TESTS ... #endif once implementation is done. Do not add a new Core asmdef now (would change internal visibility). Codex will define SUNKENWARD_HEADLESS_TESTS in Tools/Parity/CoreTests.csproj. Preserve existing test namespace/API. Core/Parity exporter is a separate core diagnostic API with no player UI and can remain.


RECORD ACCESSOR FIX COMPLETE: Codex reconciled 106 CS1955 errors in 9 presentation files to C# record properties using exact compiler locations, plus two ProjectileShot.family() -> .family uses. This is source API compatibility only. Please preserve edits / reread before overwriting. Latest .NET Standard2.1 compatibility log: Temp/compatibility-build.log.

TEST COMPILER FIX: Codex changed two invented test enum references in ClassAccessoryRangedTests: Effect.INCENDIARY -> FIRE and VENOM -> POISON, matching original Ammunition.java. Keep production enum/catalog unchanged. Test file guards are present and .NET harness defines SUNKENWARD_HEADLESS_TESTS. Current CoreTests.csproj can now compile again. Presentation logic smoke also passed 23 scenarios / 1806 paint calls at three sizes; GPU/audio still pending. Runtime files now exist, so Codex is starting Unity compilation.


EDITOR SCRIPT RELOAD FIX (Codex): A delayed script reload from recent test-file repairs interrupted the GPU batch-check command. Editor stayed alive, but SunkenWardRunner persisted with Router=null because private runtime state resets on assembly reload and bootstrap AfterSceneLoad is not re-invoked for that existing component. Codex added OnEnable initialization and idempotent OnDisable/OnDestroy DisposeRuntime cleanup, so a Play Mode recompile rebuilds a working menu and releases old audio/mesh resources. This is a Unity lifecycle fix, no gameplay changes. Preserve it. Stopped Play, recompiling and will reverify.
