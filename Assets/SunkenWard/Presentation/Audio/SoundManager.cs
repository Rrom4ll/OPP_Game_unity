using System;

namespace SunkenWard.Presentation.Audio
{
    public interface ISwAudioBackend : IDisposable
    {
        bool IsAvailable { get; }
        void Start();
        void PlayCue(SoundManager.Cue cue);
        void SetBackgroundTrack(SoundManager.BackgroundTrack track, bool restartCut);
        void SetVolume(int percent);
        void SetMuted(bool muted);
        void CutPlayback();
        void Close();
    }

    /// <summary>
    /// Audio controller mirroring <c>dungeon.swing.audio.SoundManager</c>.
    /// Delegates actual WAV mixing/playback to an <see cref="ISwAudioBackend"/> (Unity <c>AudioSource</c> at runtime).
    /// </summary>
    public sealed class SoundManager : IDisposable
    {
        public enum BackgroundTrack
        {
            AMBIENCE,
            BOSS_FIGHT,
            SILENT
        }

        public enum Cue
        {
            REVOLVER,
            RIFLE,
            RELOAD,
            DART,
            BOW,
            CROSSBOW,
            STEP,
            SWORD,
            ENEMY_HIT,
            PLAYER_HURT,
            DOOR,
            CHEST_OPEN,
            PICKUP,
            POTION,
            SURGE,
            CLEAVE,
            BRACE,
            FROST_BIND,
            FIRE_BOLT,
            LIFE_DRAIN,
            DRAGON_ATTACK,
            DRAGON_HURT,
            BUY,
            SELL,
            LEVEL_UP,
            VICTORY,
            DEFEAT,
            UI_CLICK,
            UI_EQUIP,
            UI_UNEQUIP,
            UI_INVENTORY,
            UI_SKILL
        }

        public const int DEFAULT_VOLUME = 65;
        public const double BACKGROUND_GAIN = 0.65;

        /// <summary>Optional runtime factory installed by Unity bootstrap so new SoundManager instances play audio.</summary>
        public static Func<ISwAudioBackend> BackendFactory { get; set; }

        public static string GetFileName(Cue cue)
        {
            return cue switch
            {
                Cue.REVOLVER => "revolver",
                Cue.RIFLE => "rifle",
                Cue.RELOAD => "revolver-reload",
                Cue.DART => "dart",
                Cue.BOW => "bow",
                Cue.CROSSBOW => "crossbow",
                Cue.STEP => "step",
                Cue.SWORD => "sword",
                Cue.ENEMY_HIT => "enemy-hit",
                Cue.PLAYER_HURT => "player-hurt",
                Cue.DOOR => "door",
                Cue.CHEST_OPEN => "chest-unlock",
                Cue.PICKUP => "pickup",
                Cue.POTION => "potion",
                Cue.SURGE => "surge",
                Cue.CLEAVE => "cleave",
                Cue.BRACE => "brace",
                Cue.FROST_BIND => "frost-bind",
                Cue.FIRE_BOLT => "fire-bolt",
                Cue.LIFE_DRAIN => "life-drain",
                Cue.DRAGON_ATTACK => "dragon-attack",
                Cue.DRAGON_HURT => "dragon-hurt",
                Cue.BUY => "buy",
                Cue.SELL => "sell",
                Cue.LEVEL_UP => "level-up",
                Cue.VICTORY => "victory",
                Cue.DEFEAT => "defeat",
                Cue.UI_CLICK => "ui-click",
                Cue.UI_EQUIP => "ui-equip",
                Cue.UI_UNEQUIP => "ui-unequip",
                Cue.UI_INVENTORY => "ui-inventory",
                Cue.UI_SKILL => "ui-skill",
                _ => "ui-click"
            };
        }

        private ISwAudioBackend _backend;
        private bool _started;
        private bool _closed;
        private BackgroundTrack _backgroundTrack = BackgroundTrack.AMBIENCE;
        private bool _muted;
        private int _volume = DEFAULT_VOLUME;

        public SoundManager(ISwAudioBackend backend = null)
        {
            _backend = backend;
        }

        public void start()
        {
            if (_started || _closed) return;
            _started = true;
            if (_backend == null && BackendFactory != null)
            {
                _backend = BackendFactory();
            }
            if (_backend != null)
            {
                _backend.SetVolume(_volume);
                _backend.SetMuted(_muted);
                _backend.SetBackgroundTrack(_backgroundTrack, false);
                _backend.Start();
            }
        }

        public bool play(Cue cue)
        {
            if (_closed || _muted || _volume == 0 || _backend == null || !_backend.IsAvailable)
            {
                return false;
            }
            _backend.PlayCue(cue);
            return true;
        }

        public void startAmbience() => selectBackground(BackgroundTrack.AMBIENCE);
        public void startBossMusic() => selectBackground(BackgroundTrack.BOSS_FIGHT);
        public void stopAmbience() => selectBackground(BackgroundTrack.SILENT);

        public BackgroundTrack getBackgroundTrack() => _backgroundTrack;

        private void selectBackground(BackgroundTrack track)
        {
            if (_closed || _backgroundTrack == track) return;
            bool restart = _backgroundTrack == BackgroundTrack.SILENT && track != BackgroundTrack.SILENT;
            _backgroundTrack = track;
            if (_backend != null)
            {
                if (restart)
                {
                    _backend.CutPlayback();
                }
                _backend.SetBackgroundTrack(track, restart);
            }
        }

        public bool isMuted() => _muted;

        public void setMuted(bool muted)
        {
            if (_muted == muted) return;
            _muted = muted;
            if (_backend != null)
            {
                if (muted) _backend.CutPlayback();
                _backend.SetMuted(muted);
            }
        }

        public int getVolume() => _volume;

        public void setVolume(int percent)
        {
            _volume = Math.Max(0, Math.Min(100, percent));
            if (_backend != null)
            {
                if (_volume == 0) _backend.CutPlayback();
                _backend.SetVolume(_volume);
            }
        }

        public void close()
        {
            if (_closed) return;
            _closed = true;
            _backgroundTrack = BackgroundTrack.SILENT;
            _backend?.Close();
            _backend?.Dispose();
            _backend = null;
        }

        public void Dispose() => close();
    }
}
