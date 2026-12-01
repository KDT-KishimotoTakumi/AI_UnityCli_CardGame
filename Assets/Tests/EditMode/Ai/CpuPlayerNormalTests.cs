using System.Linq;
using CardGame.Core;
using NUnit.Framework;

namespace CardGame.Ai.Tests
{
    public class CpuPlayerNormalTests
    {
        // 2人戦 4×4。位置 i の絵柄
        private static readonly int[] Layout2 = { 0, 1, 2, 3, 0, 1, 2, 3, 4, 5, 6, 7, 4, 5, 6, 7 };

        private static Match NewMatch(int firstPlayer = 0)
        {
            var config = MatchConfig.Create(PlayerKind.Cpu, PlayerKind.Cpu);
            return Match.StartWith(config, Board.FromSymbols(4, 4, Layout2), firstPlayer);
        }

        private static CpuPlayer Normal(int seat, double remember = 1.0, int seed = 1)
            => new CpuPlayer(seat, new CpuProfile(CpuDifficulty.Normal, remember), new SeededRandom(seed));

        [Test]
        public void Profile_ForNormal_UsesSpecDefaults()
        {
            var p = CpuProfile.For(CpuDifficulty.Normal);
            Assert.AreEqual(CpuDifficulty.Normal, p.Difficulty);
            Assert.AreEqual(0.70, p.RememberChance, 1e-9);
        }

        [Test]
        public void ChooseSecond_PicksRememberedPartner()
        {
            var m = NewMatch();
            var cpu = Normal(1);
            cpu.Observe(4, 0); // 絵柄0の位置を覚えている
            m.FlipFirst(0);    // 絵柄0
            m.SubmitBid(0, 0);
            m.SubmitBid(1, 3);
            Assert.AreEqual(1, m.Winner);
            Assert.AreEqual(4, cpu.ChooseSecond(m));
        }

        [Test]
        public void ChooseSecond_WithoutMemory_PicksUnknownFaceDownCard()
        {
            var m = NewMatch();
            var cpu = Normal(1);
            cpu.Observe(1, 1); // 絵柄1 は相方ではないと分かっている
            m.FlipFirst(0);
            m.SubmitBid(0, 0);
            m.SubmitBid(1, 1);
            for (var seed = 0; seed < 50; seed++)
            {
                var c = new CpuPlayer(1, new CpuProfile(CpuDifficulty.Normal, 1.0), new SeededRandom(seed));
                c.Observe(1, 1);
                var pick = c.ChooseSecond(m);
                Assert.AreNotEqual(0, pick, "1枚目は選ばない");
                Assert.AreNotEqual(1, pick, "相方でないと分かっているカードは選ばない");
                Assert.AreEqual(CardState.FaceDown, m.GetCardState(pick));
            }
        }

        [Test]
        public void ChooseSecond_WhenOnlyKnownNonPartnersRemain_StillPicksFaceDown()
        {
            // すべての裏向きカードを「覚えている」が相方の位置は忘れたケースでも、合法手を返す
            var m = NewMatch();
            var cpu = Normal(1);
            for (var i = 1; i < 16; i++)
            {
                if (i != 4)
                {
                    cpu.Observe(i, Layout2[i]);
                }
            }
            cpu.Observe(4, 9); // 誤った記憶は起きないが、相方として見つからない状況を作る
            m.FlipFirst(0);
            m.SubmitBid(0, 0);
            m.SubmitBid(1, 1);
            var pick = cpu.ChooseSecond(m);
            Assert.AreNotEqual(0, pick);
            Assert.AreEqual(CardState.FaceDown, m.GetCardState(pick));
        }

        [Test]
        public void ChooseFirst_PrefersUnknownCards()
        {
            var m = NewMatch();
            var cpu = Normal(0);
            for (var i = 0; i < 15; i++)
            {
                cpu.Observe(i, Layout2[i]);
            }
            Assert.AreEqual(15, cpu.ChooseFirst(m), "覚えていない唯一のカードを選ぶ");
        }

        [Test]
        public void ChooseFirst_AllKnown_PicksAnyFaceDown()
        {
            var m = NewMatch();
            var cpu = Normal(0);
            for (var i = 0; i < 16; i++)
            {
                cpu.Observe(i, Layout2[i]);
            }
            var pick = cpu.ChooseFirst(m);
            Assert.AreEqual(CardState.FaceDown, m.GetCardState(pick));
        }

        [Test]
        public void ChooseBid_KnownPartner_BidsHigh_WithinChips()
        {
            var m = NewMatch(firstPlayer: 0);
            m.FlipFirst(0);
            for (var seed = 0; seed < 30; seed++)
            {
                var cpu = Normal(1, seed: seed);
                cpu.Observe(4, 0);
                var bid = cpu.ChooseBid(m);
                Assert.That(bid, Is.InRange(4, 6));
            }
        }

        [Test]
        public void ChooseBid_UnknownPartner_BidsLow()
        {
            var m = NewMatch(firstPlayer: 0);
            m.FlipFirst(0);
            for (var seed = 0; seed < 30; seed++)
            {
                var bid = Normal(1, seed: seed).ChooseBid(m);
                Assert.That(bid, Is.InRange(0, 1));
            }
        }

        [Test]
        public void ChooseBid_NeverExceedsChips()
        {
            var m = NewMatch(firstPlayer: 0);
            m.FlipFirst(0);
            m.SubmitBid(0, 0);
            m.SubmitBid(1, 9); // 席1の残りは1枚
            m.FlipSecond(1);
            m.AdvanceTurn();   // 手番は席1
            m.FlipFirst(2);    // 絵柄2
            var cpu = Normal(1);
            cpu.Observe(6, 2);
            Assert.AreEqual(1, m.GetChips(1));
            Assert.AreEqual(1, cpu.ChooseBid(m));
        }

        [Test]
        public void ObserveAndForget_FollowMatchEvents()
        {
            var m = NewMatch();
            var cpu = Normal(1);
            cpu.Attach(m);
            m.FlipFirst(0);
            Assert.IsTrue(cpu.Memory.Knows(0));
            m.SubmitBid(0, 0);
            m.SubmitBid(1, 0);
            m.FlipSecond(4);
            Assert.IsFalse(cpu.Memory.Knows(0), "取られたカードは記憶から消える");
            Assert.IsFalse(cpu.Memory.Knows(4));
            cpu.Detach(m);
            m.AdvanceTurn();
            m.FlipFirst(1);
            Assert.IsFalse(cpu.Memory.Knows(1), "Detach 後は観測しない");
        }

        [Test]
        public void Choices_UseOnlyVisibleInformation()
        {
            // IMatchView には裏向きの絵柄を返す手段がない（型で保証）。ここでは記憶なしの CPU が
            // 相方を「偶然以上」に当てないことを、多数の試行で確認する。
            var hits = 0;
            const int trials = 600;
            for (var t = 0; t < trials; t++)
            {
                var m = NewMatch();
                var cpu = new CpuPlayer(1, new CpuProfile(CpuDifficulty.Normal, 0.0), new SeededRandom(t));
                m.FlipFirst(0);
                m.SubmitBid(0, 0);
                m.SubmitBid(1, 1);
                if (Layout2[cpu.ChooseSecond(m)] == 0)
                {
                    hits++;
                }
            }
            // 15枚から1枚を当てる確率は 1/15 ≒ 0.067
            Assert.That(hits / (double)trials, Is.LessThan(0.12));
        }

        [Test]
        public void Constructor_Validates()
        {
            Assert.Throws<System.ArgumentNullException>(() => new CpuPlayer(0, null, new SeededRandom(1)));
            Assert.Throws<System.ArgumentNullException>(() => new CpuPlayer(0, CpuProfile.For(CpuDifficulty.Normal), null));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new CpuPlayer(-1, CpuProfile.For(CpuDifficulty.Normal), new SeededRandom(1)));
            Assert.AreEqual(2, new CpuPlayer(2, CpuProfile.For(CpuDifficulty.Normal), new SeededRandom(1)).Seat);
        }
    }
}
