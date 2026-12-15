using System.Collections.Generic;
using System.Linq;
using CardGame.Core;
using NUnit.Framework;

namespace CardGame.Ai.Tests
{
    /// <summary>SC-004: 強さの差が勝率に現れる。SC-005: CPU 4 人の耐久。</summary>
    public class CpuStrengthSimulationTests
    {
        private static double WinRate(CpuDifficulty a, CpuDifficulty b, int games)
        {
            var score = 0.0;
            for (var g = 0; g < games; g++)
            {
                // 席を入れ替えながら対戦する（席0が a のときと b のとき）
                var aSeat = g % 2;
                var difficulties = aSeat == 0 ? new[] { a, b } : new[] { b, a };
                var config = new MatchConfig(new[]
                {
                    new SeatConfig(0, "A", PlayerKind.Cpu, difficulties[0]),
                    new SeatConfig(1, "B", PlayerKind.Cpu, difficulties[1]),
                });
                var rng = new SeededRandom(10007 * (g + 1));
                var match = Match.Start(config, rng);
                var brains = new Dictionary<int, ICpuBrain>
                {
                    [0] = new CpuPlayer(0, CpuProfile.For(difficulties[0]), new SeededRandom(g * 2 + 1)),
                    [1] = new CpuPlayer(1, CpuProfile.For(difficulties[1]), new SeededRandom(g * 2 + 2)),
                };
                var result = MatchSimulator.Play(match, brains);
                var mine = result.Entries.First(e => e.Seat == aSeat);
                var theirs = result.Entries.First(e => e.Seat != aSeat);
                if (mine.Rank < theirs.Rank)
                {
                    score += 1.0;
                }
                else if (mine.Rank == theirs.Rank)
                {
                    score += 0.5;
                }
            }
            return score / games;
        }

        [Test]
        public void Strong_BeatsWeak_AtLeast70Percent()
        {
            var rate = WinRate(CpuDifficulty.Strong, CpuDifficulty.Weak, 200);
            TestContext.WriteLine($"つよい vs よわい: {rate:P1}");
            Assert.GreaterOrEqual(rate, 0.70);
        }

        [Test]
        public void Normal_BeatsWeak_AtLeast55Percent()
        {
            var rate = WinRate(CpuDifficulty.Normal, CpuDifficulty.Weak, 200);
            TestContext.WriteLine($"ふつう vs よわい: {rate:P1}");
            Assert.GreaterOrEqual(rate, 0.55);
        }

        [Test]
        public void FourCpus_1000Games_NoStallsOrViolations()
        {
            var difficulties = new[] { CpuDifficulty.Weak, CpuDifficulty.Normal, CpuDifficulty.Strong, CpuDifficulty.Normal };
            for (var g = 0; g < 1000; g++)
            {
                var config = new MatchConfig(Enumerable.Range(0, 4)
                    .Select(s => new SeatConfig(s, null, PlayerKind.Cpu, difficulties[(s + g) % 4])).ToList());
                var match = Match.Start(config, new SeededRandom(g));
                var brains = Enumerable.Range(0, 4).ToDictionary(
                    s => s,
                    s => (ICpuBrain)new CpuPlayer(s, CpuProfile.For(config.Seats[s].Difficulty), new SeededRandom(g * 4 + s)));
                var result = MatchSimulator.Play(match, brains);
                Assert.AreEqual(4, result.Entries.Count);
                Assert.IsTrue(Enumerable.Range(0, 4).All(s => match.GetChips(s) >= 0));
                Assert.AreEqual(40 + match.InterestPaidTotal - match.History.Sum(t => t.Price), Enumerable.Range(0, 4).Sum(match.GetChips));
            }
        }
    }
}
