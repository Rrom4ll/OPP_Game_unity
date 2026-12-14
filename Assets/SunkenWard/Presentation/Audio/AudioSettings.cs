using System;
using SunkenWard.Presentation.Gfx;

namespace SunkenWard.Presentation.Audio
{
    public sealed class AudioSettings
    {
        private const string PrefKey = "sunkenward.audio";

        public readonly int volume;
        public readonly bool muted;

        public AudioSettings(int volume, bool muted)
        {
            this.volume = Math.Max(0, Math.Min(100, volume));
            this.muted = muted;
        }

        public static AudioSettings load()
        {
            string value = SwPlatform.Prefs != null ? SwPlatform.Prefs.GetString(PrefKey, "") : "";
            string[] parts = (value ?? "").Split(',');
            if (parts.Length == 2
                && int.TryParse(parts[0], out int v)
                && bool.TryParse(parts[1], out bool m))
            {
                return new AudioSettings(v, m);
            }
            return new AudioSettings(SoundManager.DEFAULT_VOLUME, false);
        }

        public void save()
        {
            SwPlatform.Prefs?.SetString(PrefKey, volume + "," + muted);
        }
    }
}
