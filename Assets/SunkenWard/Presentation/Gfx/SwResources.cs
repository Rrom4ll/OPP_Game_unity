using System;
using System.Collections.Generic;
using System.IO;

namespace SunkenWard.Presentation.Gfx
{
    public interface ISwTextResourceLoader
    {
        /// <summary>Loads a text asset relative to Resources/ without extension (e.g. "art/items/equip_axe").</summary>
        string LoadText(string resourcePathNoExt);
    }

    public interface ISwPrefsStore
    {
        string GetString(string key, string defaultValue);
        void SetString(string key, string value);
    }

    public sealed class MemoryPrefsStore : ISwPrefsStore
    {
        private readonly Dictionary<string, string> _values = new Dictionary<string, string>();
        public string GetString(string key, string defaultValue) => _values.TryGetValue(key, out string v) ? v : defaultValue;
        public void SetString(string key, string value) => _values[key] = value;
    }

    /// <summary>
    /// Fallback filesystem text resource loader for non-Unity headless tests.
    /// </summary>
    public sealed class FileSystemTextResourceLoader : ISwTextResourceLoader
    {
        private readonly string _rootDir;

        public FileSystemTextResourceLoader(string rootDir)
        {
            _rootDir = rootDir;
        }

        public string LoadText(string resourcePathNoExt)
        {
            if (string.IsNullOrEmpty(_rootDir)) return null;
            string rel = resourcePathNoExt.Replace('/', Path.DirectorySeparatorChar) + ".txt";
            string full = Path.Combine(_rootDir, rel);
            return File.Exists(full) ? File.ReadAllText(full) : null;
        }
    }

    /// <summary>
    /// Central service locator for platform-provided text assets, preferences, and font measurement.
    /// Configured at Unity startup by <c>SunkenWardBootstrap</c>.
    /// </summary>
    public static class SwPlatform
    {
        public static ISwTextResourceLoader TextResources { get; set; }
        public static ISwPrefsStore Prefs { get; set; } = new MemoryPrefsStore();
        public static ISwFontMeasurer FontMeasurer { get; set; } = FallbackFontMeasurer.Instance;

        public static string LoadTextRequired(string resourcePathNoExt)
        {
            string text = TextResources != null ? TextResources.LoadText(resourcePathNoExt) : null;
            if (text == null)
            {
                // Fallback attempt relative to Unity Assets/SunkenWard/Resources during pure .NET tests
                string rel = resourcePathNoExt.Replace('/', Path.DirectorySeparatorChar) + ".txt";
                string[] probes =
                {
                    Path.Combine("Assets", "SunkenWard", "Resources", rel),
                    Path.Combine("Temp", "java-reference", "resources", rel)
                };
                for (int i = 0; i < probes.Length; i++)
                {
                    if (File.Exists(probes[i]))
                    {
                        text = File.ReadAllText(probes[i]);
                        break;
                    }
                }
            }
            if (text == null)
            {
                throw new InvalidOperationException("Missing text resource: " + resourcePathNoExt);
            }
            return text;
        }

        public static string[] SplitLinesStripTrailing(string raw)
        {
            if (raw == null) return Array.Empty<string>();
            // Java String.stripTrailing() removes trailing whitespace (char <= ' ' for ASCII)
            int end = raw.Length;
            while (end > 0 && char.IsWhiteSpace(raw[end - 1]))
            {
                end--;
            }
            string trimmed = raw.Substring(0, end);
            return trimmed.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.None);
        }
    }
}
