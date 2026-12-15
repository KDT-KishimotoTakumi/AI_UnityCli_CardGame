using System.Linq;
using CardGame.Core;
using NUnit.Framework;

namespace CardGame.Ai.Tests
{
    /// <summary>US4: よわい / つよい の判断（research.md R4）。</summary>
    public class CpuPlayerDifficultyTests
    {
        private static readonly int[] Layout2 = { 0, 1, 2, 3, 0, 1, 2, 3, 4, 5, 6, 7, 4, 5, 6, 7 };

        private static Match NewMatch(int firstPlayer)
            => Match.StartWith(MatchConfig.Create(PlayerKind.Cpu, PlayerKind.Cpu), Board.FromSymbols(4, 4, Layout2), firstPlayer);

        private static CpuPlayer Make(CpuDifficulty d, int seat, int seed = 1, double remember = 1.0)
            => new CpuPlayer(seat, new CpuProfile(d, remember), new SeededRandom(seed));

        [Test]
        public void Profiles_UseSpecDefaults()
        {
            Assert.AreEqual(0.40, CpuProfile.For(CpuDifficulty.Weak).RememberChance, 1e-9);
            Assert.AreEqual(0.95, CpuProfile.For(CpuDifficulty.Strong).RememberChance, 1e-9);
            Assert.AreEqual(CpuDifficulty.Weak, CpuProfile.For(CpuDifficulty.Weak).Difficulty);
            Assert.AreEqual(CpuDifficulty.Strong, CpuProfile.For(CpuDifficulty.Strong).Difficulty);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new CpuProfile(CpuDifficulty.Weak, 2.0));
        }

        [Test]
        public void Weak_BidsSmallRandomAmounts_EvenWhenKnowingPartner()
        {
            var m = NewMatch(0);
            m.FlipFirst(0);
            var seen = Enumerable.Range(0, 200).Select(seed =>
            {
                var cpu = Make(CpuDifficulty.Weak, 1, seed);
                cpu.Observe(4, 0);
                return cpu.ChooseBid(m);
            }).Distinct().OrderBy(x => x).ToArray();
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3 }, seen);
        }

        [Test]
        public void Weak_FirstCardIsAnyFaceDown()
        {
            var m = NewMatch(0);
            var picks = Enumerable.Range(0, 300).Select(seed =>
            {
                var cpu = Make(CpuDifficulty.Weak, 0, seed);
                for (var i = 0; i < 8; i++)
                {
                    cpu.Observe(i, Layout2[i]);
                }
                return cpu.ChooseFirst(m);
            }).ToList();
            Assert.IsTrue(picks.Any(p => p < 8), "覚えているカードも選ぶ（気まぐれ）");
            Assert.IsTrue(picks.All(p => m.GetCardState(p) == CardState.FaceDown));
        }

        [Test]
        public void Strong_KnownPartner_AsNonTurnPlayer_BidsHalfValue()
        {
            var m = NewMatch(0);
            m.FlipFirst(0);
            var cpu = Make(CpuDifficulty.Strong, 1);
            cpu.Observe(4, 0);
            Assert.AreEqual(5, cpu.ChooseBid(m), "004 FR-205: 支払いは場へ消えるので手番でなくても 10 点の 5 割");
        }

        [Test]
        public void Strong_KnownPartner_AsTurnPlayer_BidsHalfValue()
        {
            var m = NewMatch(1);
            m.FlipFirst(0);
            var cpu = Make(CpuDifficulty.Strong, 1);
            cpu.Observe(4, 0);
            Assert.AreEqual(5, cpu.ChooseBid(m), "銀行に消えるので 10 点の半分まで");
        }

        [Test]
        public void Strong_UnknownPartner_BidsByProbability()
        {
            var m = NewMatch(1);
            m.FlipFirst(0);
            var cpu = Make(CpuDifficulty.Strong, 1);
            Assert.AreEqual(0, cpu.ChooseBid(m), "15 枚から当てる確率は低いので 0");

            // 相方でないと分かっているカードを除くと候補が 2 枚 → p=1/2 → 手番なら floor(10×1/2×0.5)=2
            for (var i = 1; i < 16; i++)
            {
                if (i != 4 && i != 15)
                {
                    cpu.Observe(i, Layout2[i]);
                }
            }
            Assert.AreEqual(2, cpu.ChooseBid(m));
        }

        [Test]
        public void Strong_BidNeverExceedsChips()
        {
            var m = NewMatch(0);
            m.FlipFirst(0);
            m.SubmitBid(0, 0);
            m.SubmitBid(1, 8); // 席1 の残りは 2
            m.FlipSecond(1);
            m.AdvanceTurn();
            m.FlipFirst(2);
            var cpu = Make(CpuDifficulty.Strong, 1);
            cpu.Observe(6, 2);
            Assert.AreEqual(2, cpu.ChooseBid(m));
        }

        [Test]
        public void Strong_FirstCard_TakesAKnownPairWhenAvailable()
        {
            var m = NewMatch(0);
            var cpu = Make(CpuDifficulty.Strong, 0);
            cpu.Observe(3, 3);
            cpu.Observe(7, 3);
            cpu.Observe(5, 1);
            var pick = cpu.ChooseFirst(m);
            Assert.That(pick, Is.EqualTo(3).Or.EqualTo(7));
        }

        [Test]
        public void Strong_FirstCard_WithoutKnownPair_PrefersUnknown()
        {
            var m = NewMatch(0);
            var cpu = Make(CpuDifficulty.Strong, 0);
            for (var i = 0; i < 15; i++)
            {
                if (i != 4 && i != 12)
                {
                    cpu.Observe(i, Layout2[i]);
                }
            }
            // 既知で相方も既知の組がある（0 と 4 ではなく、1 と 5 など）ので、それを取りにいく
            var pick = cpu.ChooseFirst(m);
            Assert.IsTrue(cpu.Memory.FindPartner(cpu.Memory.Recall(pick).Value, pick).HasValue);

            var fresh = Make(CpuDifficulty.Strong, 0);
            fresh.Observe(0, 0);
            Assert.AreNotEqual(0, fresh.ChooseFirst(m), "組がそろっていなければ未知のカードを選ぶ");
        }
    }
}
