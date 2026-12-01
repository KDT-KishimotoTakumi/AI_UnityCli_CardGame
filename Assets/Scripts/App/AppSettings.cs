using System;
using CardGame.Ai;
using CardGame.Core;

namespace CardGame.App
{
    /// <summary>アプリの実行設定（contracts/ui-contract.md「テスト用フック」）。</summary>
    public sealed class AppSettings
    {
        /// <summary>CPU の待ち時間と演出時間の倍率。製品は 1。</summary>
        public float TimeScale { get; set; } = 1f;

        /// <summary>乱数のシード。null なら時刻から決める。</summary>
        public int? Seed { get; set; }

        /// <summary>試合の生成方法。null なら設定どおりにシャッフルして開始する。</summary>
        public Func<MatchConfig, Match> MatchFactory { get; set; }

        /// <summary>CPU の生成方法。null なら強さに応じた CpuPlayer。</summary>
        public Func<SeatConfig, IRandom, ICpuBrain> CpuFactory { get; set; }
    }

    /// <summary>ポーズで止まる時計。CPU の待ち時間と演出はこの時計で進める。</summary>
    public sealed class PausableClock
    {
        public float Now { get; private set; }
        public bool Paused { get; set; }

        public void Tick(float deltaSeconds)
        {
            if (!Paused && deltaSeconds > 0f)
            {
                Now += deltaSeconds;
            }
        }
    }
}
