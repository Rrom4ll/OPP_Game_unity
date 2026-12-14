using System;
using System.Collections.Generic;

namespace SunkenWard.Presentation
{
    /// <summary>
    /// Manages transient 4-second lower-left toasts and the persistent Journal message history.
    /// Exact port of <c>dungeon.swing.MessageFeed</c>.
    /// </summary>
    public sealed class MessageFeed
    {
        public const double TOAST_DURATION_SECONDS = 4.0;
        public const double TOAST_FADE_SECONDS = 0.6;
        private const int MAX_VISIBLE_TOASTS = 4;
        private const int MAX_JOURNAL_ENTRIES = 250;

        public enum Kind
        {
            INFO,
            COMBAT_HIT,
            COMBAT_HURT,
            HEAL,
            EXP,
            KEY_GOLD,
            WARNING,
            EQUIP,
            VICTORY,
            GAME_OVER
        }

        public sealed class Entry
        {
            public readonly string text;
            public readonly Kind kind;
            public readonly int actionNumber;
            internal double ageSeconds;

            public Entry(string text, Kind kind, int actionNumber)
            {
                this.text = text;
                this.kind = kind;
                this.actionNumber = actionNumber;
                this.ageSeconds = 0.0;
            }

            public double getAgeSeconds() => ageSeconds;

            public float getOpacity()
            {
                double remaining = TOAST_DURATION_SECONDS - ageSeconds;
                if (remaining <= 0.0) return 0.0f;
                if (remaining < TOAST_FADE_SECONDS)
                {
                    return (float)Math.Max(0.0, Math.Min(1.0, remaining / TOAST_FADE_SECONDS));
                }
                return 1.0f;
            }
        }

        private readonly List<Entry> _journal = new List<Entry>();
        private readonly List<Entry> _activeToasts = new List<Entry>();

        public void clear()
        {
            _journal.Clear();
            _activeToasts.Clear();
        }

        public void post(string text, Kind kind, int actionNumber)
        {
            if (string.IsNullOrEmpty(text)) return;
            _journal.Add(new Entry(text, kind, actionNumber));
            while (_journal.Count > MAX_JOURNAL_ENTRIES)
            {
                _journal.RemoveAt(0);
            }
            addToastOnly(text, kind, actionNumber);
        }

        public void recordJournalOnly(string text, Kind kind, int actionNumber)
        {
            if (string.IsNullOrEmpty(text)) return;
            _journal.Add(new Entry(text, kind, actionNumber));
            while (_journal.Count > MAX_JOURNAL_ENTRIES)
            {
                _journal.RemoveAt(0);
            }
        }

        public void addToastOnly(string text, Kind kind, int actionNumber)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (_activeToasts.Count > 0)
            {
                Entry last = _activeToasts[_activeToasts.Count - 1];
                if (last.text == text && last.kind == kind)
                {
                    last.ageSeconds = 0.0;
                    return;
                }
            }
            _activeToasts.Add(new Entry(text, kind, actionNumber));
            while (_activeToasts.Count > MAX_VISIBLE_TOASTS)
            {
                _activeToasts.RemoveAt(0);
            }
        }

        public void update(double dtSeconds)
        {
            if (dtSeconds <= 0.0) return;
            for (int i = _activeToasts.Count - 1; i >= 0; i--)
            {
                Entry e = _activeToasts[i];
                e.ageSeconds += dtSeconds;
                if (e.ageSeconds >= TOAST_DURATION_SECONDS)
                {
                    _activeToasts.RemoveAt(i);
                }
            }
        }

        public IReadOnlyList<Entry> getActiveToasts() => _activeToasts;
        public IReadOnlyList<Entry> getJournalEntries() => _journal;
    }
}
