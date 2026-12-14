using UnityEngine;
using UnityEngine.UI;

namespace SunkenWard.Runtime
{
    /// <summary>
    /// Non-destructive Unity runtime bootstrap.
    /// Automatically creates a ScreenSpaceOverlay <see cref="Canvas"/> and <see cref="SunkenWardRunner"/>
    /// after scene load so pressing Play in any open scene runs the complete game without destroying
    /// existing scene objects.
    /// </summary>
    public static class SunkenWardBootstrap
    {
        public const string RootObjectName = "SunkenWardRoot";

        /// <summary>Can be set false by automated tests that want to control instantiation manually.</summary>
        public static bool AutoLaunch = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OnAfterSceneLoad()
        {
            if (!AutoLaunch) return;
            EnsureRunning();
        }

        public static SunkenWardRunner EnsureRunning()
        {
            SunkenWardRunner existing = UnityEngine.Object.FindAnyObjectByType<SunkenWardRunner>();
            if (existing != null) return existing;

            var root = new GameObject(RootObjectName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            UnityEngine.Object.DontDestroyOnLoad(root);

            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            canvas.pixelPerfect = true;

            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 1f;
            scaler.referencePixelsPerUnit = 100f;

            var runner = root.AddComponent<SunkenWardRunner>();
            runner.Initialize(root.GetComponent<RectTransform>());
            return runner;
        }
    }
}
