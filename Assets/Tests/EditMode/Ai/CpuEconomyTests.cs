using System.Linq;
using CardGame.Core;
using NUnit.Framework;

namespace CardGame.Ai.Tests
{
    /// <summary>004: CPU は支払いが常に場へ消える前提で入札する（FR-205）。002: 残り 1 枚の推理（FR-109）。</summary>
    public class CpuEconomyTests
    {
        // 位置 3 と 7 が以前の金庫の絵柄（絵柄 3）
        private static readonly int[] Layout2 = { 0, 1, 2, 3, 0, 1, 2, 3, 4, 5, 6, 7, 4, 5, 6, 7 };

        private static Match NewMatch(int firstPlayer)
            => Match.StartWith(MatchConfig.Create(PlayerKind.Cpu, PlayerKind.Cpu), Board.FromSymbols(4, 4, Layout2), firstPlayer);

        private static CpuPlayer Make(CpuDifficulty d, int seat, int seed = 1)
            => new CpuPlayer(seat, new CpuProfile(d, 1.0), new SeededRandom(seed));

        /// <summary>
        /// 席0が自分の手番で amount 枚払い（場へ消える）、次の席1の手番は全員 0（どちらもはずれ）。
        /// 1 周したので利息 +1。戻り値の時点で手番は席0、検証する CPU は手番でない席1（チップ 11）。
        /// </summary>
        private static Match AfterPayments(int amount)
        {
            var m = NewMatch(0);
            m.FlipFirst(0);
            m.SubmitBid(0, amount);
            m.SubmitBid(1, 0);
            m.FlipSecond(1);
            m.AdvanceTurn();
            m.FlipFirst(2);
            m.SubmitBid(0, 0);
            m.SubmitBid(1, 0);
            m.FlipSecond(8);
            m.AdvanceTurn();
            Assert.AreEqual(0, m.CurrentPlayer);
            Assert.AreEqual(11, m.GetChips(1));
            return m;
        }

        [Test]
        public void Strong_FormerSafeSymbol_IsValuedLikeAnyPair()
        {
            var m = AfterPayments(8);
            m.FlipFirst(3);             // 以前の金庫の絵柄
            var cpu = Make(CpuDifficulty.Strong, 1);
            cpu.Observe(7, 3);
            Assert.AreEqual(5, cpu.ChooseBid(m), "004 FR-205: 10 × 0.5 = 5（金庫の上乗せなし）");
        }

        [Test]
        public void Strong_SameShareOnOwnAndOtherTurns()
        {
            var m = AfterPayments(1);   // 両者とも 5 枚以上持っている（席0 は 10 - 1 + 1）
            m.FlipFirst(5);             // 絵柄 1。相方は位置 1
            var other = Make(CpuDifficulty.Strong, 1);
            other.Observe(1, 1);
            var own = Make(CpuDifficulty.Strong, 0);
            own.Observe(1, 1);
            Assert.AreEqual(5, other.ChooseBid(m), "手番でなくても支払いは場へ消えるので 5 割");
            Assert.AreEqual(5, own.ChooseBid(m));
        }

        [Test]
        public void Normal_FormerSafeSymbol_NoVaultBonus()
        {
            var m = AfterPayments(8);
            m.FlipFirst(3);
            for (var seed = 0; seed < 30; seed++)
            {
                var cpu = Make(CpuDifficulty.Normal, 1, seed);
                cpu.Observe(7, 3);
                Assert.That(cpu.ChooseBid(m), Is.InRange(4, 6), "004 FR-205: 金庫の上乗せなし");
            }
        }

        [Test]
        public void Weak_DoesNotUseDeduction()
        {
            var m = AfterPayments(8);
            m.FlipFirst(3);
            var bids = Enumerable.Range(0, 200).Select(seed =>
            {
                var cpu = Make(CpuDifficulty.Weak, 1, seed);
                cpu.Observe(7, 3);
                return cpu.ChooseBid(m);
            }).ToList();
            Assert.LessOrEqual(bids.Max(), 3);
        }

        [Test]
        public void Deduction_LastRemainingCardIsThePartner()
        {
            // 7 ペアを取り、残り 2 枚（絵柄 7: 位置 11 と 15）。記憶がなくても相方は確定する。
            var m = NewMatch(0);
            for (var sym = 0; sym < 7; sym++)
            {
                var idx = Enumerable.Range(0, 16).Where(i => Layout2[i] == sym).ToArray();
                m.FlipFirst(idx[0]);
                m.SubmitBid(0, 0);
                m.SubmitBid(1, 0);
                m.FlipSecond(idx[1]);
                m.AdvanceTurn();
            }
            m.FlipFirst(11);
            var normal = new CpuPlayer(1, new CpuProfile(CpuDifficulty.Normal, 0.0), new SeededRandom(3));
            var strong = new CpuPlayer(1, new CpuProfile(CpuDifficulty.Strong, 0.0), new SeededRandom(3));
            Assert.That(normal.ChooseBid(m), Is.InRange(4, 6), "ふつうも確定として高く入札");
            Assert.AreEqual(5, strong.ChooseBid(m), "確定なら 10 × 0.5");
            m.SubmitBid(0, 0);
            m.SubmitBid(1, 1);
            Assert.AreEqual(15, normal.ChooseSecond(m));
        }

        [Test]
        public void Deduction_ExcludesKnownNonPartners()
        {
            // 記憶上「相方でない」と分かっているカードを除いた候補が 1 枚なら確定
            var m = NewMatch(0);
            m.FlipFirst(0);              // 絵柄 0、相方は位置 4
            var cpu = Make(CpuDifficulty.Normal, 1);
            for (var i = 1; i < 16; i++)
            {
                if (i != 4)
                {
                    cpu.Observe(i, Layout2[i]);
                }
            }
            Assert.That(cpu.ChooseBid(m), Is.InRange(4, 6));
        }
    }
}
