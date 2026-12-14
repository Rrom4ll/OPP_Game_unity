using System;
using System.Collections.Generic;
using SunkenWard.Core.Game;
using SunkenWard.Core.Review;
using SunkenWard.Presentation;
using SunkenWard.Presentation.Audio;
using SunkenWard.Presentation.Gfx;
using SunkenWard.Presentation.Menu;
using UnityEngine;

namespace SunkenWard.Runtime
{
    /// <summary>
    /// Main Unity MonoBehaviour driving Sunken Ward's presentation router, batched CanvasRenderer graphics,
    /// Unity dynamic fonts, WAV audio backend, and single-pass Input System routing.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SunkenWardRunner : MonoBehaviour
    {
        private RectTransform _canvasRect;
        private SwUnityFontBackend _fontBackend;
        private SwUnityCanvasGraphics _graphics;
        private SwUnityInputRouter _inputRouter;
        private AppRouter _appRouter;
        private readonly List<SwUnityAudioBackend> _audioBackends = new List<SwUnityAudioBackend>();
        private bool _initialized;

        public AppRouter Router => _appRouter;
        public SwUnityFontBackend FontBackend => _fontBackend;
        public int LastBatchLayerCount => _graphics != null ? _graphics.LastBatchLayerCount : 0;

        private void OnEnable()
        {
            // Unity keeps this component through a Play Mode script reload, while
            // its nonserialized C# router/backends are recreated. Rebuild them so
            // recompilation returns to a working menu instead of a blank canvas.
            if (Application.isPlaying && !_initialized && transform is RectTransform canvasRect)
                Initialize(canvasRect);
        }

        public void Initialize(RectTransform canvasRect)
        {
            if (_initialized) return;
            _initialized = true;
            _canvasRect = canvasRect;

            SwPlatform.TextResources = new UnityTextResourceLoader();
            SwPlatform.Prefs = new UnityPrefsStore();

            _fontBackend = new SwUnityFontBackend();
            TextAsset javaMetrics = Resources.Load<TextAsset>("fonts/java-layout-metrics");
            SwPlatform.FontMeasurer = javaMetrics != null
                ? (ISwFontMeasurer)new JavaLayoutFontMeasurer(_fontBackend, javaMetrics.text)
                : _fontBackend;

            _graphics = new SwUnityCanvasGraphics(_canvasRect, _fontBackend);
            _inputRouter = new SwUnityInputRouter();

            SoundManager.BackendFactory = CreateAudioBackend;

            _appRouter = new AppRouter(onApplicationQuit: HandleQuitRequest);

            // Honor supported Sunken Ward command-line launch args (--seed, --scenario, --fixed-map, --map-size)
            // while safely ignoring unrelated Unity Editor / Player flags.
            try
            {
                Game initialGame = LaunchArgsParser.TryCreateGameFromArgs(Environment.GetCommandLineArgs(), false);
                if (initialGame != null)
                {
                    _appRouter.startGame(initialGame);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[SunkenWard] Ignoring invalid game launch args: " + ex.Message);
            }
        }

        /// <summary>Programmatic entry point for automated Editor/Play Mode validation (no debug UI added).</summary>
        public void LoadScenario(string scenarioId, long? seed = null)
        {
            if (!_initialized || _appRouter == null) return;
            _appRouter.startGame(ReviewScenarios.createScenario(scenarioId, seed));
        }

        /// <summary>Programmatic entry point to launch a specific <see cref="Game"/> instance.</summary>
        public void LoadGame(Game game)
        {
            if (!_initialized || _appRouter == null) return;
            _appRouter.startGame(game);
        }

        /// <summary>Programmatic entry point to return to the Main Menu.</summary>
        public void ShowMainMenu()
        {
            if (!_initialized || _appRouter == null) return;
            _appRouter.showMainMenu();
        }

        /// <summary>Forces an immediate render pass (useful for automated visual capture).</summary>
        public void RenderFrameNow()
        {
            if (!_initialized || _appRouter == null || _canvasRect == null) return;
            ComputeLogicalViewport(out int logicalW, out int logicalH, out float canvasW, out float canvasH);
            RenderPass(logicalW, logicalH, canvasW, canvasH);
        }

        private ISwAudioBackend CreateAudioBackend()
        {
            var backend = new SwUnityAudioBackend(transform);
            _audioBackends.Add(backend);
            return backend;
        }

        private void HandleQuitRequest()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void Update()
        {
            if (!_initialized || _appRouter == null || _canvasRect == null) return;

            ComputeLogicalViewport(out int logicalW, out int logicalH, out float canvasW, out float canvasH);

            // 1. Poll input ONCE per frame (never in OnGUI)
            _inputRouter.Poll(_appRouter, logicalW, logicalH);

            // 2. Advance animation, toasts, menu backdrop, and audio fades
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.25f);
            _appRouter.tick(dt);
            for (int i = _audioBackends.Count - 1; i >= 0; i--)
            {
                var ab = _audioBackends[i];
                if (!ab.IsAvailable)
                {
                    _audioBackends.RemoveAt(i);
                }
                else
                {
                    ab.Tick(dt);
                }
            }

            // 3. Render into batched CanvasRenderer meshes; if a dynamic font atlas repacks mid-frame,
            //    re-emit once so every glyph quad uses valid post-repack UVs.
            RenderPass(logicalW, logicalH, canvasW, canvasH);
        }

        private void RenderPass(int logicalW, int logicalH, float canvasW, float canvasH)
        {
            for (int attempt = 0; attempt < 3; attempt++)
            {
                _fontBackend.ConsumeAtlasRebuiltFlag();
                _graphics.BeginFrame(logicalW, logicalH, canvasW, canvasH);
                _appRouter.paint(_graphics, logicalW, logicalH);
                _graphics.EndFrame();

                if (!_fontBackend.ConsumeAtlasRebuiltFlag())
                {
                    break;
                }
            }
        }

        private void ComputeLogicalViewport(out int logicalW, out int logicalH, out float canvasW, out float canvasH)
        {
            Rect r = _canvasRect.rect;
            canvasW = Mathf.Max(1f, r.width);
            canvasH = Mathf.Max(1f, r.height);

            int pixelW = Mathf.Max(1, Screen.width);
            int pixelH = Mathf.Max(1, Screen.height);

            // Preserve native 1:1 pixels at >= 1024x720 (preferred 1280x800).
            // In smaller Unity Game View panes, scale uniformly so at least 1024x720 logical space fits cleanly.
            if (pixelW >= GameSurface.MIN_WIDTH && pixelH >= GameSurface.MIN_HEIGHT)
            {
                logicalW = pixelW;
                logicalH = pixelH;
            }
            else
            {
                float scaleW = (float)GameSurface.MIN_WIDTH / pixelW;
                float scaleH = (float)GameSurface.MIN_HEIGHT / pixelH;
                float scale = Mathf.Max(scaleW, scaleH);
                logicalW = Mathf.Max(GameSurface.MIN_WIDTH, Mathf.RoundToInt(pixelW * scale));
                logicalH = Mathf.Max(GameSurface.MIN_HEIGHT, Mathf.RoundToInt(pixelH * scale));
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                _appRouter?.clearHeldKeys();
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                _appRouter?.clearHeldKeys();
            }
        }

        private void OnDisable()
        {
            DisposeRuntime();
        }

        private void OnDestroy()
        {
            DisposeRuntime();
        }

        private void DisposeRuntime()
        {
            if (!_initialized) return;
            _initialized = false;

            _appRouter?.shutdown();
            _appRouter = null;

            for (int i = 0; i < _audioBackends.Count; i++)
            {
                _audioBackends[i].Dispose();
            }
            _audioBackends.Clear();

            if (SoundManager.BackendFactory == (Func<ISwAudioBackend>)CreateAudioBackend)
            {
                SoundManager.BackendFactory = null;
            }

            _graphics?.Dispose();
            _graphics = null;

            _fontBackend?.Dispose();
            _fontBackend = null;
        }
    }
}
