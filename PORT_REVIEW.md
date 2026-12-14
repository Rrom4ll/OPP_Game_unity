# Sunken Ward — Unity port verification

The existing Java game is ported to native C# in `OPP_Game_unity`, retaining its
gameplay, content, original ASCII art, UI structure, controls and WAV audio.
Implementation was completed with two AGY / Antigravity workers and reviewed,
compiled and exercised by Codex in the running Unity 6000.7.0f1 Editor.

## Confirmed validation

| Check | Result |
|---|---|
| Unchanged copied Java reference build | All 22 original required suites passed |
| Native C# regression suites | 5 suites, 4,908 assertions passed |
| Java/C# gameplay replay | 2,072 snapshots, 3,881,649 comparison points, zero mismatches |
| Catalog data | 787 comparison points, zero mismatches |
| RNG and shuffle | 336 exact Java/C# comparisons passed |
| Original base/role art | All 34 evaluated glyph/mask SHA-256 hashes match |
| Original font layout | 10,512 width/ascent/descent/height comparisons passed |
| Core and presentation compatibility | C# 9 / .NET Standard 2.1, zero warnings/errors |
| Presentation logic smoke | 23 scenarios, 1,806 paint calls at 1024×720, 1280×800 and 1920×1080 |
| Unity compilation | Completed successfully; no current compile errors |
| Live Unity input/audio | 57 checks passed through temporary Input System keyboard/mouse devices; hold suppression, menus, pause, all 34 clips and background playback |
| Unity mesh preparation | All 23 scenarios; UInt16 meshes, largest observed mesh 21,944 vertices; death through enemy phase and restart passed |
| Live runtime console | No new errors after the rendering/lifecycle fixes |
| Windows player | Succeeded; 0 errors; 154,161,575 bytes; 344.5 seconds |

Gameplay fixtures cover all 23 review rooms and 12 class/seed combinations.
Reflection comparisons skip shared-reference/opaque markers (31,456 in the full
replay); subsequent commands and the independent regression suites check behavior.
These are automated checks, not a complete user-driven manual playthrough or user acceptance.

The Windows build contains 210 shader warnings, all from the existing `com.unity.ai.inference` package ConvGeneric kernels; no other build-warning sources were reported. These kernels are not used by this game. See `Verification/windows-build-warnings.txt` and the warning summary. A hidden, bounded startup probe stayed alive and initialized Direct3D 12; it is not a full standalone playthrough.

The runner disable/enable lifecycle was also exercised: the menu was restored and exactly one runner remained.

Windows executable: `Builds/SunkenWard/SunkenWard.exe` (keep its companion data files).

## Visual review

Real Unity captures were reviewed for the main menu, class selection, ranged
gallery, Warden introduction, Rootbound Grove and character/equipment screen.
The gallery was compared with a fresh render of the unchanged Java source at the
same 1920×1080 resolution.

- [Main menu](Verification/main-menu-fixed.png)
- [Class selection](Verification/class-select-unity.png)
- [Original Java gallery](Verification/ranged-gallery-java.png) / [Unity gallery](Verification/ranged-gallery-unity.png)
- [Warden introduction](Verification/warden-intro-unity.png)
- [Rootbound Grove](Verification/grove-unity.png)
- [Character and equipment](Verification/character-unity.png)

Original art data, palette definitions and Java layout metrics are retained.
Unity and Java2D rasterize fonts differently, so glyph stroke thickness and edge
antialiasing are slightly different. Small primitive curves also have minor
tessellation/rounding differences. This is preservation of the original visual
design and assets, not a claim of pixel-identical output.

## Runtime fixes made during integration

- CanvasRenderer meshes use UInt16 indices, with batches capped below the limit.
- Java record accessors are correctly bound to the native C# properties.
- Warden inactive charge coordinates retain Java's nullable state.
- Runtime resources are disposed and reinitialized through OnDisable/OnEnable,
  so a Play Mode script reload returns to a working menu instead of a blank canvas.
- Default standalone window is 1280×800, titled The Sunken Ward.

## Java preservation and restore point

- Original reference commit: `6a0c1e4`.
- Original `src`/`resources`: 228 saved hashes, rechecked unchanged; original Git
  working tree remains clean.
- Persistent hash manifest: `Tools/Parity/Fixtures/java-source-sha256.json`.
- Pre-port Unity assets/settings: `PortBackups/pre-java-port-20261214` (Git ignored).
- Java builds ran only in `Temp/java-reference`; the separate Java project was
  never built or edited in place.

## Reproduction

See [Tools/Parity/README.md](Tools/Parity/README.md). Detailed logs are retained in
`Verification/`. Temporary reference fixtures can be regenerated with
`Tools/Parity/Prepare-JavaReference.ps1`, using the read-only sibling Java project.

The long CLI recompile wait timed out once even though direct Editor checks
showed successful compilation; Pipeline's recompile-status command confirmed it.
A continuous ScreenCapture-based test was replaced with deterministic mesh checks
and Pipeline captures. Those interrupted attempts are not counted as passed tests.

