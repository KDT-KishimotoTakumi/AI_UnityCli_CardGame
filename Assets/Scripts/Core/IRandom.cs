using System;

namespace CardGame.Core
{
    /// <summary>注入可能な乱数源。テストでは固定シードで結果を再現する。</summary>
    public interface IRandom
    {
        /// <summary>0 以上 maxExclusive 未満の整数を返す。</summary>
        int Next(int maxExclusive);

        /// <summary>0.0 以上 1.0 未満の実数を返す。</summary>
        double NextDouble();
    }

    /// <summary>System.Random を包んだシード付き乱数。</summary>
    public sealed class SeededRandom : IRandom
    {
        private readonly Random _random;

        public SeededRandom(int seed)
        {
            _random = new Random(seed);
        }

        public int Next(int maxExclusive)
        {
            if (maxExclusive <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxExclusive));
            }
            return _random.Next(maxExclusive);
        }

        public double NextDouble() => _random.NextDouble();
    }
}
