using CardGame.Core;

namespace CardGame.App
{
    /// <summary>画面に出す日本語の文言（FR-040）。</summary>
    public static class Labels
    {
        public static string Difficulty(CpuDifficulty difficulty)
        {
            switch (difficulty)
            {
                case CpuDifficulty.Weak: return "よわい";
                case CpuDifficulty.Strong: return "つよい";
                default: return "ふつう";
            }
        }

        public static string SeatSuffix(SeatConfig seat)
            => seat.Kind == PlayerKind.Cpu ? $"（CPU・{Difficulty(seat.Difficulty)}）" : "";
    }
}
