using System.Collections.Generic;
using System.Linq;
using CardGame.Core;
using NUnit.Framework;

namespace CardGame.Ai.Tests
{
    /// <summary>
    /// 002 の数値目標（SC-101〜SC-104）。001 の分析と同じ条件（CPU 2 人戦、強さを順番に混ぜる）で測る。
    /// </summary>
    public class BalanceSimulationTests
    {
        private sealed class Stats
        {
            public double LastPairPrice;
            public double ChipShare;
            public double HalfLeaderWins;
            public double Ties;

            public override string ToString() =>
                $"最後のペアの平均落札額 {LastPairPrice:F2} / 得点に占めるチップ {ChipShare:P1} / 折り返し首位の勝率 {HalfLeaderWins:P1} / 同点優勝 {Ties:P1}";
        }

        private static Stats Simulate(int players, int games)
        {
            var difficulties = new[] { CpuDifficulty.Weak, CpuDifficulty.Normal, CpuDifficulty.Strong, CpuDifficulty.Normal };
            double lastPrice = 0, pairPoints = 0, chipPoints = 0, halfLeaderWins = 0, ties = 0;
            for (var g = 0; g < games; g++)
            {
                var seats = Enumerable.Range(0, players)
                    .Select(s => new SeatConfig(s, null, PlayerKind.Cpu, difficulties[(s + g) % 4]))
                    .ToList();
                var match = Match.Start(new MatchConfig(seats), new SeededRandom(g * 7 + players));
                var brains = Enumerable.Range(0, players).ToDictionary(
                    s => s,
                    s => new CpuPlayer(s, CpuProfile.For(seats[s].Difficulty), new SeededRandom(g * 13 + s)));
                foreach (var b in brains.Values)
                {
                    b.Attach(match);
                }
                var halfLeader = -1;
                while (match.Phase != MatchPhase.Finished)
                {
                    match.FlipFirst(brains[match.CurrentPlayer].ChooseFirst(match));
                    for (var s = 0; s < players; s++)
                    {
                        match.SubmitBid(s, brains[s].ChooseBid(match));
                    }
                    if (match.RemainingCount == 2)
                    {
                        lastPrice += match.Price;
                    }
                    match.FlipSecond(brains[match.Winner.Value].ChooseSecond(match));
                    match.AdvanceTurn();
                    if (halfLeader < 0 && match.RemainingCount <= match.CardCount / 2)
                    {
                        halfLeader = Enumerable.Range(0, players)
                            .OrderByDescending(s => match.GetPairs(s) * 10 + match.GetChips(s)).First();
                    }
                }
                var result = match.GetResult();
                for (var s = 0; s < players; s++)
                {
                    pairPoints += match.GetPairs(s) * match.PairPoint;
                    chipPoints += match.GetChips(s);
                }
                if (result.Entries[0].Seat == halfLeader)
                {
                    halfLeaderWins++;
                }
                if (result.Entries[1].Rank == 1)
                {
                    ties++;
                }
            }
            return new Stats
            {
                LastPairPrice = lastPrice / games,
                ChipShare = chipPoints / (pairPoints + chipPoints),
                HalfLeaderWins = halfLeaderWins / games,
                Ties = ties / games,
            };
        }

        [Test]
        public void TwoPlayers_MeetsEconomyTargets()
        {
            var stats = Simulate(2, 400);
            TestContext.WriteLine("2人: " + stats);
            Assert.GreaterOrEqual(stats.LastPairPrice, 3.0, "SC-101 最後のペアの競り合い");
            Assert.GreaterOrEqual(stats.ChipShare, 0.15, "SC-102 チップが得点に効く");
            Assert.LessOrEqual(stats.HalfLeaderWins, 0.75, "SC-103 逆転の余地");
            Assert.LessOrEqual(stats.Ties, 0.05, "SC-104 同点優勝が少ない");
        }

        [Test]
        public void ThreeAndFourPlayers_AreReported()
        {
            // 目標は 2 人戦で定めた。3・4 人戦は傾向の確認のため記録する（悪化していないこと）。
            var three = Simulate(3, 200);
            var four = Simulate(4, 200);
            TestContext.WriteLine("3人: " + three);
            TestContext.WriteLine("4人: " + four);
            Assert.GreaterOrEqual(three.ChipShare, 0.08, "改善前の 3 人戦（8%）より悪化しない");
            Assert.GreaterOrEqual(four.ChipShare, 0.11, "改善前の 4 人戦（11%）より悪化しない");
            Assert.LessOrEqual(three.Ties, 0.10);
            Assert.LessOrEqual(four.Ties, 0.10);
        }
    }
}
