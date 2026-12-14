using System;
using System.Collections.Generic;
using SunkenWard.Presentation.Audio;
using SunkenWard.Presentation.Gfx;
using UnityEngine;

namespace SunkenWard.Runtime
{
    public sealed class UnityPrefsStore : ISwPrefsStore
    {
        public string GetString(string key, string defaultValue) => PlayerPrefs.GetString(key, defaultValue);

        public void SetString(string key, string value)
        {
            PlayerPrefs.SetString(key, value);
            PlayerPrefs.Save();
        }
    }

    public sealed class UnityTextResourceLoader : ISwTextResourceLoader
    {
        public string LoadText(string resourcePathNoExt)
        {
            TextAsset asset = Resources.Load<TextAsset>(resourcePathNoExt);
            return asset != null ? asset.text : null;
        }
    }

    /// <summary>
    /// Unity <see cref="AudioSource"/> implementation of <see cref="ISwAudioBackend"/>.
    /// Loads original WAV clips from <c>Resources/audio/</c>, maintains smooth ambience/boss music
    /// switching at 0.65x background gain, and pools 8 one-shot SFX voices matching Java <c>SoundManager</c>.
    /// </summary>
    public sealed class SwUnityAudioBackend : ISwAudioBackend
    {
        private const int MaxVoices = 8;
        private const float FadeSpeedPerSec = 3.0f;

        private readonly GameObject _host;
        private readonly AudioSource _ambienceSource;
        private readonly AudioSource _bossSource;
        private readonly AudioSource[] _sfxPool;
        private readonly Dictionary<SoundManager.Cue, AudioClip> _clips = new Dictionary<SoundManager.Cue, AudioClip>();

        private int _nextSfxIndex;
        private SoundManager.BackgroundTrack _track = SoundManager.BackgroundTrack.AMBIENCE;
        private int _volume = SoundManager.DEFAULT_VOLUME;
        private bool _muted;
        private float _ambienceGain;
        private float _bossGain;
        private bool _started;
        private bool _closed;

        public bool IsAvailable => !_closed && _host != null;

        public SwUnityAudioBackend(Transform parent)
        {
            _host = new GameObject("SwAudioHost");
            _host.transform.SetParent(parent, false);

            // Ensure there is an AudioListener in the scene without destroying any user camera/listener
            if (UnityEngine.Object.FindAnyObjectByType<AudioListener>() == null)
            {
                _host.AddComponent<AudioListener>();
            }

            _ambienceSource = CreateLoopSource("ambience");
            _bossSource = CreateLoopSource("bossfight");

            _sfxPool = new AudioSource[MaxVoices];
            for (int i = 0; i < MaxVoices; i++)
            {
                AudioSource src = _host.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = false;
                src.spatialBlend = 0f;
                _sfxPool[i] = src;
            }

            LoadClips();
        }

        private AudioSource CreateLoopSource(string resourceName)
        {
            AudioSource src = _host.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = true;
            src.spatialBlend = 0f;
            src.clip = Resources.Load<AudioClip>("audio/" + resourceName);
            src.volume = 0f;
            return src;
        }

        private void LoadClips()
        {
            foreach (SoundManager.Cue cue in Enum.GetValues(typeof(SoundManager.Cue)))
            {
                AudioClip clip = Resources.Load<AudioClip>("audio/" + SoundManager.GetFileName(cue));
                if (clip != null) _clips[cue] = clip;
            }
            if (!_clips.ContainsKey(SoundManager.Cue.CHEST_OPEN))
            {
                AudioClip legacy = Resources.Load<AudioClip>("audio/chest-open");
                if (legacy != null) _clips[SoundManager.Cue.CHEST_OPEN] = legacy;
                else if (_clips.TryGetValue(SoundManager.Cue.DOOR, out AudioClip door)) _clips[SoundManager.Cue.CHEST_OPEN] = door;
            }
        }

        public void Start()
        {
            if (_closed) return;
            _started = true;
            UpdateLoopPlayback(0.016f);
        }

        public void PlayCue(SoundManager.Cue cue)
        {
            if (_closed || _muted || _volume <= 0 || !_clips.TryGetValue(cue, out AudioClip clip) || clip == null)
            {
                return;
            }
            AudioSource voice = _sfxPool[_nextSfxIndex];
            _nextSfxIndex = (_nextSfxIndex + 1) % MaxVoices;
            voice.Stop();
            voice.clip = clip;
            voice.volume = _volume / 100f;
            voice.Play();
        }

        public void SetBackgroundTrack(SoundManager.BackgroundTrack track, bool restartCut)
        {
            _track = track;
            if (restartCut)
            {
                _ambienceGain = 0f;
                _bossGain = 0f;
                if (_ambienceSource != null) _ambienceSource.Stop();
                if (_bossSource != null) _bossSource.Stop();
            }
        }

        public void SetVolume(int percent)
        {
            _volume = Mathf.Clamp(percent, 0, 100);
            if (_volume == 0) CutPlayback();
        }

        public void SetMuted(bool muted)
        {
            _muted = muted;
            if (_muted) CutPlayback();
        }

        public void CutPlayback()
        {
            if (_host == null) return;
            for (int i = 0; i < _sfxPool.Length; i++)
            {
                if (_sfxPool[i] != null) _sfxPool[i].Stop();
            }
            _ambienceGain = 0f;
            _bossGain = 0f;
            if (_ambienceSource != null) { _ambienceSource.volume = 0f; _ambienceSource.Stop(); }
            if (_bossSource != null) { _bossSource.volume = 0f; _bossSource.Stop(); }
        }

        public void Tick(float dt)
        {
            if (!_started || _closed || _host == null) return;
            UpdateLoopPlayback(dt);
        }

        private void UpdateLoopPlayback(float dt)
        {
            bool audible = !_muted && _volume > 0;
            float master = audible ? (_volume / 100f) : 0f;
            float bgMax = (float)SoundManager.BACKGROUND_GAIN;

            float targetAmb = audible && _track == SoundManager.BackgroundTrack.AMBIENCE ? bgMax : 0f;
            float targetBoss = audible && _track == SoundManager.BackgroundTrack.BOSS_FIGHT ? bgMax : 0f;

            _ambienceGain = Mathf.MoveTowards(_ambienceGain, targetAmb, FadeSpeedPerSec * dt);
            _bossGain = Mathf.MoveTowards(_bossGain, targetBoss, FadeSpeedPerSec * dt);

            ApplyLoop(_ambienceSource, _ambienceGain * master);
            ApplyLoop(_bossSource, _bossGain * master);
        }

        private static void ApplyLoop(AudioSource src, float effectiveVolume)
        {
            if (src == null || src.clip == null) return;
            if (effectiveVolume > 0.001f)
            {
                src.volume = effectiveVolume;
                if (!src.isPlaying) src.Play();
            }
            else
            {
                src.volume = 0f;
                if (src.isPlaying) src.Stop();
            }
        }

        public void Close()
        {
            if (_closed) return;
            _closed = true;
            CutPlayback();
        }

        public void Dispose()
        {
            Close();
            if (_host != null) UnityEngine.Object.Destroy(_host);
        }
    }
}
