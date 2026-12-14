using System;
using SunkenWard.Core.Reward;

namespace SunkenWard.Presentation
{
    /// <summary>
    /// View-only presentation state for the reward card overlay.
    /// Exact port of <c>dungeon.swing.RewardUiState</c>.
    /// </summary>
    public sealed class RewardUiState
    {
        public const double FLIP_DURATION_SECONDS = 0.34;
        public const double LEGENDARY_BURST_DURATION_SECONDS = 0.85;

        private RewardOffer _trackedOffer;
        private int _flippingCardIndex = -1;
        private double _flipProgress;
        private bool[] _faceVisible = Array.Empty<bool>();
        private double[] _faceRevealAge = Array.Empty<double>();
        private double _pulseTime;

        public void reset()
        {
            _trackedOffer = null;
            _flippingCardIndex = -1;
            _flipProgress = 0.0;
            _faceVisible = Array.Empty<bool>();
            _faceRevealAge = Array.Empty<double>();
            _pulseTime = 0.0;
        }

        public void syncWithOffer(RewardOffer offer)
        {
            if (offer == null)
            {
                reset();
                return;
            }
            if (!ReferenceEquals(offer, _trackedOffer))
            {
                _trackedOffer = offer;
                _flippingCardIndex = -1;
                _flipProgress = 0.0;
                int count = offer.getCardCount();
                _faceVisible = new bool[count];
                _faceRevealAge = new double[count];
                for (int i = 0; i < count; i++)
                {
                    bool alreadyRevealed = offer.isRevealed(i);
                    _faceVisible[i] = alreadyRevealed;
                    _faceRevealAge[i] = alreadyRevealed ? LEGENDARY_BURST_DURATION_SECONDS : 0.0;
                }
            }
            else
            {
                for (int i = 0; i < _faceVisible.Length; i++)
                {
                    if (offer.isRevealed(i) && !_faceVisible[i] && _flippingCardIndex != i)
                    {
                        _faceVisible[i] = true;
                        _faceRevealAge[i] = 0.0;
                    }
                }
            }
        }

        public bool startFlip(RewardOffer offer, int index)
        {
            syncWithOffer(offer);
            if (offer == null || index < 0 || index >= _faceVisible.Length || _flippingCardIndex != -1)
            {
                return false;
            }
            _flippingCardIndex = index;
            _flipProgress = 0.0;
            _faceVisible[index] = false;
            _faceRevealAge[index] = 0.0;
            return true;
        }

        public void update(double dtSeconds, RewardOffer offer)
        {
            syncWithOffer(offer);
            if (offer == null || dtSeconds <= 0.0) return;

            double dt = Math.Min(dtSeconds, 0.25);
            _pulseTime += dt;

            if (_flippingCardIndex >= 0 && _flippingCardIndex < _faceVisible.Length)
            {
                _flipProgress = Math.Min(1.0, _flipProgress + dt / FLIP_DURATION_SECONDS);
                if (_flipProgress >= 0.5 && !_faceVisible[_flippingCardIndex])
                {
                    _faceVisible[_flippingCardIndex] = true;
                    _faceRevealAge[_flippingCardIndex] = 0.0;
                }
                if (_flipProgress >= 1.0)
                {
                    _faceVisible[_flippingCardIndex] = true;
                    _flippingCardIndex = -1;
                    _flipProgress = 1.0;
                }
            }

            for (int i = 0; i < _faceVisible.Length; i++)
            {
                if (_faceVisible[i])
                {
                    _faceRevealAge[i] += dt;
                }
            }
        }

        public void completeFlip(RewardOffer offer)
        {
            syncWithOffer(offer);
            if (offer == null) return;
            if (_flippingCardIndex >= 0 && _flippingCardIndex < _faceVisible.Length)
            {
                _faceVisible[_flippingCardIndex] = true;
                if (_faceRevealAge[_flippingCardIndex] <= 0.0)
                {
                    _faceRevealAge[_flippingCardIndex] = 0.12;
                }
                _flippingCardIndex = -1;
                _flipProgress = 1.0;
            }
        }

        public bool isFlipping() => _flippingCardIndex != -1;
        public int getFlippingCardIndex() => _flippingCardIndex;
        public double getFlipProgress() => _flipProgress;
        public double getPulseTime() => _pulseTime;

        public bool isFaceVisible(RewardOffer offer, int index)
        {
            if (offer == null || !offer.isRevealed(index)) return false;
            if (!ReferenceEquals(offer, _trackedOffer)) return true;
            return index >= 0 && index < _faceVisible.Length && _faceVisible[index];
        }

        public bool areAllFacesVisible(RewardOffer offer)
        {
            if (offer == null || !offer.areAllRevealed() || isFlipping()) return false;
            for (int i = 0; i < offer.getCardCount(); i++)
            {
                if (!isFaceVisible(offer, i)) return false;
            }
            return true;
        }

        public double getFaceRevealAge(int index)
        {
            if (index < 0 || index >= _faceRevealAge.Length) return 0.0;
            return _faceRevealAge[index];
        }

        public double getHorizontalScale(int index)
        {
            if (_flippingCardIndex != index) return 1.0;
            return Math.Max(0.06, Math.Abs(1.0 - 2.0 * _flipProgress));
        }

        public double[] getFaceRevealAgesCopy()
        {
            double[] copy = new double[_faceRevealAge.Length];
            Array.Copy(_faceRevealAge, copy, _faceRevealAge.Length);
            return copy;
        }
    }
}
