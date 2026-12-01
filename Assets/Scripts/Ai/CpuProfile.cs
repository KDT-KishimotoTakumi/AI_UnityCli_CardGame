using System;
using CardGame.Core;

namespace CardGame.Ai
{
    /// <summary>CPU の強さごとのパラメータ（research.md R4）。</summary>
    public sealed class CpuProfile
    {
        public CpuDifficulty Difficulty { get; }
        public double RememberChance { get; }

        public CpuProfile(CpuDifficulty difficulty, double rememberChance)
        {
            if (rememberChance < 0.0 || rememberChance > 1.0)
            {
                throw new ArgumentOutOfRangeException(nameof(rememberChance));
            }
            Difficulty = difficulty;
            RememberChance = rememberChance;
        }

        public static CpuProfile For(CpuDifficulty difficulty)
        {
            switch (difficulty)
            {
                case CpuDifficulty.Weak: return new CpuProfile(difficulty, 0.40);
                case CpuDifficulty.Strong: return new CpuProfile(difficulty, 0.95);
                default: return new CpuProfile(CpuDifficulty.Normal, 0.70);
            }
        }
    }
}
