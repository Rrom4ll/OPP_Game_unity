# Final runtime verification — completed by Codex

Unity runtime verified: CanvasRenderer UInt16 fix, lifecycle recovery, 57 live Input System/audio checks, 34 audio clips, 23 scenario mesh preparations, enemy-phase Game Over/restart, and reviewed menu/class/ranged/Warden/Grove/character captures. Windows build succeeded with zero errors; all 210 warnings are from existing AI Inference shaders. See PORT_REVIEW.md. Older pending markers below are historical.

# Sunken Ward — Presentation & Unity Runtime Status (`PORT_RENDER_STATUS.md`)

Last updated: 2026-12-14 (Antigravity Presentation & Runtime Worker)

## Current Status
**ALL PRESENTATION & UNITY RUNTIME CODE IMPLEMENTED — READY FOR UNITY EDITOR COMPILE & PLAY MODE VERIFICATION**

- `.NET Standard 2.1` compatibility build (`Temp/compatibility-build.log`): **PASSED** (0 Warning(s), 0 Error(s)).
- Codex Presentation logic smoke (`PORT_COORDINATION.md`): **PASSED** (23 scenarios / 1,806 paint calls at three viewport sizes).
- Unity Editor compilation, Play Mode GPU rendering, audio playback, and Input System interactive verification: **PENDING CODEX EXECUTION** (in progress per `PORT_COORDINATION.md`).

## Scope & Ownership
- **Owned**: `Assets/SunkenWard/Presentation/**` (EXCEPT Codex-owned `Presentation/Render/AsciiArt.cs`, `Presentation/Render/RoleAsciiArt.cs`, and `Presentation/Gfx/JavaLayoutFontMeasurer.cs`), `Assets/SunkenWard/Runtime/**`, and `PORT_RENDER_STATUS.md`.
- **Read-only reference**: `Temp/java-reference/src/dungeon/swing/**`.
- **Untouched**: `Assets/SunkenWard/Core/**`, `Assets/SunkenWard/Tests/**`, `Tools/Parity/**`, `PORT_COORDINATION.md`, `PORT_STATUS.md`, `AsciiArt.cs`, `RoleAsciiArt.cs`, `JavaLayoutFontMeasurer.cs`.

## Core & Codex Integration Contract
- **Core APIs**: Consumes exact Java-style camelCase Core APIs across `SunkenWard.Core.{Game,World,Item,Skill,Reward,Enemy,Trade,Review}`, preserving Codex's mechanical C# record-property reconciliation (`EnemyTurnEvent.*`, `ProjectileShot.*`, `Merchant.Offer.*`, `InventoryPolicy.Row.*`, `RewardPreview.*`, `FusionTable.*`, `DungeonMap.SporeCloud.*`, `Accessory.Change.*`) and `*Extensions` enum helpers.
- **Exact ASCII Sprites**: Uses Codex-owned `AsciiArt.cs` (24 sprites) and `RoleAsciiArt.cs` (10 role sprites) unmodified (`glyphs`, `masks`, `width`, `height`). Role sprite selection logic (`select`/`variant`) is placed in `Presentation/Render/RoleAsciiArtSelector.cs` so Codex-owned `RoleAsciiArt.cs` remains untouched.
- **Exact Java Font Layout Metrics**: Integrates Codex-owned `JavaLayoutFontMeasurer.cs` + `Resources/fonts/java-layout-metrics.txt` (10,512/10,512 exact comparisons):
  - `SunkenWardRunner.Initialize` loads `Resources.Load<TextAsset>("fonts/java-layout-metrics")` and sets `SwPlatform.FontMeasurer = new JavaLayoutFontMeasurer(_fontBackend, javaMetrics.text)` (with fallback to `_fontBackend` if absent).
  - `SwUnityCanvasGraphics.DrawString` and `DrawChars` step `cursorX` using fractional `JavaLayoutFontMeasurer.GetGlyphAdvance(_state.Font, c)` so synthetic-bold strings and UI labels match Java2D widths and wrap points.
  - `SwUnityCanvasGraphics.DrawMonospaceRun` preserves explicit integer `cellWidth` stepping for the first-person 2.5D raycast ASCII grid.
- **Namespace Collision Guard**: `dungeon.swing.render.Presentation` is named `PresentationState` in `SunkenWard.Presentation.Render` to avoid C# `CS0118` collision with parent namespace `SunkenWard.Presentation`.

## Implemented File Inventory

### 1. Graphics & Platform Abstraction (`Assets/SunkenWard/Presentation/Gfx/`)
- `SwColor.cs` — RGBA struct matching `java.awt.Color` (`Brighter`, `Darker`, `MultiplyAlpha`, `ToRgb`, etc.).
- `SwGeom.cs` — `SwPoint`, `SwRect`, `SwFont`, `SwFontFamily`, `SwFontMetrics`, `ISwFontMeasurer`, `FallbackFontMeasurer`, `SwGradient`.
- `ISwGraphics.cs` — Graphics2D-equivalent drawing interface (`PushState`/`PopState`, `SetColor`, `SetGradient`, `SetAlpha`, `SetFont`, `ClipRect`/`SetClip`/`GetClip`, `Translate`/`Scale`/`Rotate`, `FillRect`/`DrawRect`/`DrawLine`/`FillOval`/`DrawOval`/`FillPolygon`/`DrawPolygon`, `DrawString`, `DrawChars`, `DrawMonospaceRun`) + `NullSwGraphics`.
- `SwResources.cs` — `ISwTextResourceLoader`, `ISwPrefsStore`, `MemoryPrefsStore`, `FileSystemTextResourceLoader`, `SwPlatform`.
- `JavaLayoutFontMeasurer.cs` — *(Codex-owned, UNTOUCHED)*.

### 2. Audio (`Assets/SunkenWard/Presentation/Audio/`)
- `AudioSettings.cs` — Volume (0..100) and mute persistence via `SwPlatform.Prefs`.
- `SoundManager.cs` — All 32 `Cue` values + filenames (including `chest-unlock` -> `chest-open` -> `door` fallback), `BackgroundTrack` (`AMBIENCE`, `BOSS_FIGHT`), `DEFAULT_VOLUME = 65`, `BACKGROUND_GAIN = 0.65`, `ISwAudioBackend`, `BackendFactory`.
- `ActionSoundPolicy.cs` — Exact port of immediate, impact, and completion sound cue rules.

### 3. Presentation Controller, Animator & Surface (`Assets/SunkenWard/Presentation/`)
- `OverlayMode.cs`
- `MessageFeed.cs` — Journal history + decaying toasts.
- `RewardUiState.cs` — Staged reward reveal, keyboard/hover selection, confirmation state.
- `SkillStatusView.cs` — Bottom skill/class-technique strip state and availability labels.
- `ActionOutcome.cs` — Typed before/after capture around `Game.handleCommand`.
- `GameAnimator.cs` — Smooth camera interpolation, phased combat beats, queued multi-enemy steps/strikes, dragon breath, projectiles, chest bursts, floating damage/status text, staged HUD deltas, end-overlay gating.
- `GameController.cs` — Keyboard/mouse routing, anti-repeat `heldKeys`, modal & animation lock, all overlays (`BOSS_INTRO`, `RISK_CONFIRM`, `REWARD`, `CHARACTER`, `TRADE`, `FUSION`, `INVENTORY_CHOICE`, `SKILLS`, `INVENTORY`, `MAP`, `JOURNAL`, `PAUSE`, `VICTORY`, `GAME_OVER`), deterministic `_quitDelayRemaining` countdown in `tick()`.
- `GameSurface.cs` — Pure C# equivalent of `GamePanel.java` (1280x800 preferred / 1024x720 min, 44px top strip, 68px bottom HUD, 38px skill strip, context hint, toasts, boss status bar, thorn warning, hit regions).

### 4. Renderers (`Assets/SunkenWard/Presentation/Render/`)
- `AsciiArt.cs` — *(Codex-owned, UNTOUCHED)*.
- `RoleAsciiArt.cs` — *(Codex-owned, UNTOUCHED)*.
- `RoleAsciiArtSelector.cs` — `select()` and `variant()` from `RoleAsciiArt.java`.
- `Presentation.cs` — `PresentationState` camera/effect/weapon/entity snapshot state.
- `UiTheme.cs`, `ScenePalette.cs`, `RarityStyle.cs`, `WallTorch.cs`, `ItemArtCatalog.cs`, `ItemArtPainter.cs`, `FirearmView.cs`.
- `SceneRenderer.cs` — Complete port of `SceneRenderer.java` (2,207 lines): cached static perspective raycast grid (`_staticBgRuns`, `_staticGlyphRuns`, `_staticCharPool`), stonework/doors/torches/pillars/grove trunks & roots/lava/dragon & treant telegraphs/spore clouds/ceiling & canopy, depth-sorted continuous enemy sprites with column-strip occlusion clipping, floor items, chests & chest burst particles, dragon breath, projectiles, foreground weapons (iron sword swing frames, unarmed strike, firearms via `FirearmView` with chamber/muzzle flash, aimed bow/crossbow, melee arcs), non-overlapping enemy nameplates, floating text, and 4-edge hurt vignette.
- `BossIntroRenderer.cs`, `CharacterRenderer.cs`, `MerchantRenderer.cs`, `FusionRenderer.cs`, `InventoryChoiceRenderer.cs`, `RewardOverlayRenderer.cs`, `OverlayRenderer.cs`.

### 5. Menus & Startup Routing (`Assets/SunkenWard/Presentation/Menu/`)
- `MenuBackdrop.cs` — 7-second cycling eased camera preview across random dungeon + 6 review scenarios.
- `MainMenuScreen.cs` — Animated backdrop, left shade gradient, 48px title, gold underline, New Run / Settings / Quit buttons.
- `ClassSelectionScreen.cs` — Vanguard / Duelist / Arcanist cards with exact ASCII portraits, stats preview, starting loadout, traits, masteries.
- `SettingsModal.cs` — Volume slider + `[-]`/`[+]` buttons, Mute checkbox, Cancel / Done.
- `AppRouter.cs` — Screen router (`MAIN_MENU`, `CLASS_SELECT`, `GAMEPLAY`, plus `SettingsModal`).
- `LaunchArgsParser.cs` — Supports `--seed <code>` / `--seed=`, `--scenario <id>` / `--scenario=`, `--fixed-map`, `--map-size small|medium|large` / `--map-size=` while safely ignoring unrelated Unity Player / Editor command-line arguments.

### 6. Unity Runtime Backend (`Assets/SunkenWard/Runtime/`)
- `SwUnityFontBackend.cs` — Loads `Resources/fonts/PixelifySans` and Windows OS monospace font (`Consolas`, `Cascadia Mono`, `DejaVu Sans Mono`, `Lucida Console`, `Courier New`), prewarms ASCII + UI punctuation/arrows (`·`, `×`, `–`, `—`, etc.), tracks `Font.textureRebuilt` and resets prewarm cache on atlas repack.
- `SwUnityCanvasGraphics.cs` — URP-compatible batched `CanvasRenderer` mesh backend (`Canvas.GetDefaultCanvasMaterial()`, zero per-cell GameObjects):
  - Splits batches before `MaxBatchVertices = 56000` (with `IndexFormat.UInt32`) and preserves strict draw order across texture switches.
  - Exact Java `DrawRect` inclusive +1 stroke semantics; analytical UV/color-interpolated axis-aligned quad clipping and Sutherland-Hodgman polygon clipping; user-space `GetClip()` / `SetClip()` round-trip under transforms.
  - Fractional `JavaLayoutFontMeasurer.GetGlyphAdvance` stepping in `DrawString`/`DrawChars`; explicit integer `cellWidth` in `DrawMonospaceRun`.
- `SwUnityAudioBackend.cs` — `UnityPrefsStore`, `UnityTextResourceLoader`, `SwUnityAudioBackend` (all 34 WAVs via `Resources.Load<AudioClip>("audio/...")`, dual looping fade-switched music `AudioSource`s at `0.65x` gain, 8-voice SFX pool, non-destructive `AudioListener` fallback only if scene lacks one).
- `SwUnityInputRouter.cs` — Single-pass `Update()` New Input System (`ENABLE_INPUT_SYSTEM` with legacy fallback) keyboard press/release edge routing matching `GamePanel.installKeyBindings`, anti-repeat, mouse logical mapping, double-click, and wheel rotation. No `OnGUI` input handling.
- `SunkenWardRunner.cs` — MonoBehaviour wiring `SwPlatform`, `JavaLayoutFontMeasurer`, `SwUnityCanvasGraphics`, `SwUnityAudioBackend`, `SwUnityInputRouter`, `AppRouter`, and `LaunchArgsParser`; retries frame emission (up to 3 passes) if a dynamic font atlas repacks mid-frame so no stale glyph UVs are rendered; clears held keys on focus/pause loss. Exposes programmatic validation hooks (no debug menus in UI):
  - `LoadScenario(string scenarioId, long? seed = null)`
  - `LoadGame(Game game)`
  - `ShowMainMenu()`
  - `RenderFrameNow()`
  - Properties: `Router`, `FontBackend`, `LastBatchLayerCount`
- `SunkenWardBootstrap.cs` — `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]` non-destructively spawning `DontDestroyOnLoad` `SunkenWardRoot` with `ScreenSpaceOverlay` `Canvas` (`sortingOrder = 100`, `pixelPerfect = true`, `ConstantPixelSize`). No `.unity`/`.prefab`/`.asset` YAML hand-written.

## Implementation Progress
- [x] Phase 0: Read `PORT_COORDINATION.md`, `PORT_STATUS.md`, inspect Codex `AsciiArt.cs` / `RoleAsciiArt.cs` / `JavaLayoutFontMeasurer.cs` and Core conventions.
- [x] Phase 1: Complete reading all Java `dungeon/swing/**` sources.
- [x] Phase 2: Implement `Presentation/Gfx/` and `Presentation/Audio/`.
- [x] Phase 3: Implement `Presentation/` core classes (`OverlayMode`, `ActionOutcome`, `GameAnimator`, `GameController`, `MessageFeed`, `RewardUiState`, `SkillStatusView`, `GameSurface`).
- [x] Phase 4: Implement `Presentation/Render/` (`UiTheme`, `ScenePalette`, `RarityStyle`, `Presentation`, `WallTorch`, `ItemArtCatalog`, `ItemArtPainter`, `FirearmView`, `SceneRenderer`, `RoleAsciiArtSelector`).
- [x] Phase 5: Implement `Presentation/Render/` overlays (`BossIntroRenderer`, `CharacterRenderer`, `MerchantRenderer`, `FusionRenderer`, `InventoryChoiceRenderer`, `RewardOverlayRenderer`, `OverlayRenderer`).
- [x] Phase 6: Implement `Presentation/Menu/` (`MenuBackdrop`, `MainMenuScreen`, `ClassSelectionScreen`, `SettingsModal`, `AppRouter`, `LaunchArgsParser`).
- [x] Phase 7: Implement `Runtime/` Unity backend (`SwUnityFontBackend`, `SwUnityCanvasGraphics`, `SwUnityAudioBackend`, `SwUnityInputRouter`, `SunkenWardRunner`, `SunkenWardBootstrap`).
- [x] Phase 8: Reconcile Core API integration & `.NET Standard 2.1` compatibility build (`0 Warning(s), 0 Error(s)`) + integrate `JavaLayoutFontMeasurer` and `LaunchArgsParser`.
- [ ] Phase 9: Unity Editor compilation, Play Mode visual/audio/input verification, and fixing any GPU/runtime/visual feedback from Codex in `PORT_COORDINATION.md`.

## Honest Rasterizer & Platform Differences
1. **Dynamic Font Rasterization (Unity FreeType vs Java2D)**:
   - Layout metrics (ascent, descent, line height, string widths, fractional synthetic-bold advances, and ASCII cell grid width/height) match Java2D via `JavaLayoutFontMeasurer` (`java-layout-metrics.txt`).
   - Individual glyph bitmap rasterization uses Unity's FreeType dynamic font engine (`PixelifySans.ttf` and Windows OS `Consolas` via `Font.CreateDynamicFontFromOSFont`), which may produce minor subpixel/antialiasing or synthetic-bold stroke thickness differences compared to Java2D's AWT rasterizer on Windows.
2. **Primitive Antialiasing & Curves**:
   - `DrawLine` for diagonal lines emits a 1px quad and `FillOval`/`DrawOval` approximate ellipses with 16-segment fans/polylines (sufficient for the small HUD/item/muzzle/projectile ovals used in Sunken Ward; slightly different corner pixel rounding than Java2D Bresenham/AA).
3. **Viewport Scaling Below Minimum Size**:
   - At `>= 1024x720` (including original preferred `1280x800`), logical pixels map 1:1 to screen pixels. In smaller Unity Editor Game View panes (`< 1024x720`), `SunkenWardRunner` uniformly scales a `>= 1024x720` logical canvas to fit rather than clipping UI off-screen.
4. **Pending Live Verification**:
   - Dynamic font rendering with `Canvas.GetDefaultCanvasMaterial()` (`Alpha8` font atlas `_TextureSampleAdd`), OS `Consolas` lookup in Unity 6000.7.0f1, audio clip import/playback, and Input System live key/mouse routing are implemented and awaiting Codex's Unity Editor compile & Play Mode run.

