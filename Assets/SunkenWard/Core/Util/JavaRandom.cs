using System;
using System.Collections.Generic;

namespace SunkenWard.Core.Util
{
    /// <summary>
    /// Exact port of OpenJDK 21 <c>java.util.Random</c> (48-bit LCG) and
    /// <c>java.util.Collections.shuffle</c> for deterministic parity with Java.
    /// </summary>
    public sealed class JavaRandom
    {
        private const long Multiplier = 0x5DEECE66DL;
        private const long Addend = 0xBL;
        private const long Mask = (1L << 48) - 1;
        private const double DoubleUnit = 1.0 / (1L << 53); // 0x1.0p-53

        private long _seed;
        private double _nextNextGaussian;
        private bool _haveNextNextGaussian;

        public JavaRandom()
            : this(GenerateSeedUniquifier() ^ DateTime.UtcNow.Ticks)
        {
        }

        public JavaRandom(long seed)
        {
            setSeed(seed);
        }

        private static long _seedUniquifier = 8682522807148012L;

        private static long GenerateSeedUniquifier()
        {
            unchecked
            {
                _seedUniquifier *= 1181783497276652981L;
                return _seedUniquifier;
            }
        }

        public void setSeed(long seed)
        {
            unchecked
            {
                _seed = (seed ^ Multiplier) & Mask;
                _haveNextNextGaussian = false;
            }
        }

        private int next(int bits)
        {
            unchecked
            {
                _seed = (_seed * Multiplier + Addend) & Mask;
                return (int)((ulong)_seed >> (48 - bits));
            }
        }

        public int nextInt()
        {
            return next(32);
        }

        public int nextInt(int bound)
        {
            if (bound <= 0)
            {
                throw new ArgumentException("bound must be positive");
            }

            unchecked
            {
                int r = next(31);
                int m = bound - 1;
                if ((bound & m) == 0)
                {
                    r = (int)((bound * (long)r) >> 31);
                }
                else
                {
                    for (int u = r; u - (r = u % bound) + m < 0; u = next(31))
                    {
                    }
                }

                return r;
            }
        }

        /// <summary>
        /// Exact port of OpenJDK 21 <c>RandomGenerator.nextInt(int origin, int bound)</c>.
        /// </summary>
        public int nextInt(int origin, int bound)
        {
            if (origin >= bound)
            {
                throw new ArgumentException("bound must be greater than origin");
            }

            unchecked
            {
                int r = nextInt();
                int n = bound - origin;
                int m = n - 1;
                if ((n & m) == 0)
                {
                    r = (r & m) + origin;
                }
                else if (n > 0)
                {
                    for (int u = (int)((uint)r >> 1); u + m - (r = u % n) < 0; u = (int)((uint)nextInt() >> 1))
                    {
                    }
                    r += origin;
                }
                else
                {
                    while (r < origin || r >= bound)
                    {
                        r = nextInt();
                    }
                }

                return r;
            }
        }

        public long nextLong()
        {
            unchecked
            {
                return ((long)next(32) << 32) + next(32);
            }
        }

        public bool nextBoolean()
        {
            return next(1) != 0;
        }

        public float nextFloat()
        {
            return next(24) / (float)(1 << 24);
        }

        public double nextDouble()
        {
            unchecked
            {
                return (((long)next(26) << 27) + next(27)) * DoubleUnit;
            }
        }

        public double nextGaussian()
        {
            if (_haveNextNextGaussian)
            {
                _haveNextNextGaussian = false;
                return _nextNextGaussian;
            }

            double v1, v2, s;
            do
            {
                v1 = 2.0 * nextDouble() - 1.0;
                v2 = 2.0 * nextDouble() - 1.0;
                s = v1 * v1 + v2 * v2;
            }
            while (s >= 1.0 || s == 0.0);

            double multiplier = Math.Sqrt(-2.0 * Math.Log(s) / s);
            _nextNextGaussian = v2 * multiplier;
            _haveNextNextGaussian = true;
            return v1 * multiplier;
        }
    }

    public static class JavaCollections
    {
        /// <summary>
        /// Exact port of <c>java.util.Collections.shuffle(List, Random)</c>.
        /// </summary>
        public static void shuffle<T>(IList<T> list, JavaRandom rnd)
        {
            if (list == null)
            {
                throw new ArgumentNullException(nameof(list));
            }

            for (int i = list.Count; i > 1; i--)
            {
                int j = rnd.nextInt(i);
                T tmp = list[i - 1];
                list[i - 1] = list[j];
                list[j] = tmp;
            }
        }
    }

    public static class JavaMath
    {
        public static long UnsignedRightShift(long value, int shift)
        {
            return (long)((ulong)value >> (shift & 63));
        }

        public static int UnsignedRightShift(int value, int shift)
        {
            return (int)((uint)value >> (shift & 31));
        }

        public static int FloorMod(int x, int y)
        {
            int r = x % y;
            if ((x ^ y) < 0 && r != 0)
            {
                r += y;
            }
            return r;
        }

        public static long FloorMod(long x, long y)
        {
            long r = x % y;
            if ((x ^ y) < 0 && r != 0)
            {
                r += y;
            }
            return r;
        }

        public static int FloorDiv(int x, int y)
        {
            int r = x / y;
            if ((x ^ y) < 0 && (r * y != x))
            {
                r--;
            }
            return r;
        }

        public static int Clamp(int value, int min, int max)
        {
            return value < min ? min : (value > max ? max : value);
        }

        public static double Clamp(double value, double min, double max)
        {
            return value < min ? min : (value > max ? max : value);
        }

        public static float Clamp(float value, float min, float max)
        {
            return value < min ? min : (value > max ? max : value);
        }

        public static int JavaStringHashCode(string s)
        {
            if (string.IsNullOrEmpty(s))
            {
                return 0;
            }

            unchecked
            {
                int h = 0;
                for (int i = 0; i < s.Length; i++)
                {
                    h = 31 * h + s[i];
                }
                return h;
            }
        }
    }
}
