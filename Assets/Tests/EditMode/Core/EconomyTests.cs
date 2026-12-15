using System.Linq;
using NUnit.Framework;

namespace CardGame.Core.Tests
{
    /// <summary>004: 支払いは場へ消える（US13）・金庫なし（US14）。002: 利息（US8）。</summary>
    public class EconomyTests
    {
        // 2人戦 4×4。絵柄 3 は以前の「金庫」（金）。位置 3 と 7。
        private static readonly int[] Layout2 = { 0, 1, 2, 3, 0, 1, 2, 3, 4, 5, 6, 7, 4, 5, 6, 7 };

        private static Match NewMatch(int firstPlayer = 0, int interest = 1)
        {
            var config = new MatchConfig(new[]
            {
                new SeatConfig(0, "A", PlayerKind.Human),
                new SeatConfig(1, "B", PlayerKind.Human),
            }, interestPerRound: interest);
            return Match.StartWith(config, Board.FromSymbols(4, 4, Layout2), firstPlayer);
        }

        private static void Turn(Match m, int first, int second, int bid0, int bid1)
        {
            Assert.IsTrue(m.FlipFirst(first).Ok);
            Assert.IsTrue(m.SubmitBid(0, bid0).Ok);
            Assert.IsTrue(m.SubmitBid(1, bid1).Ok);
            Assert.IsTrue(m.FlipSecond(second).Ok);
            Assert.IsTrue(m.AdvanceTurn().Ok);
        }

        [Test]
        public void US13_1_SelfWinPaymentDisappears()
        {
            var m = NewMatch(firstPlayer: 0);
            Turn(m, 0, 1, 4, 0); // 手番の A が 4 枚で落札 → 場へ消える
            Assert.AreEqual(6, m.GetChips(0), "10 - 4（利息はまだ）");
            Assert.AreEqual(10, m.GetChips(1), "他の人は変わらない");
        }

        [Test]
        public void US13_2_OtherWinPaymentDisappears_TurnPlayerGetsNothing()
        {
            var m = NewMatch(firstPlayer: 0);
            Turn(m, 0, 1, 1, 3); // 手番は A、B が 3 枚で落札 → 場へ消える（A には入らない）
            Assert.AreEqual(1, m.History[0].Winner);
            Assert.AreEqual(3, m.History[0].Price);
            Assert.AreEqual(10, m.GetChips(0), "手番の人のチップは増えない");
            Assert.AreEqual(7, m.GetChips(1), "落札者だけが払う");
        }

        [Test]
        public void US14_2_FormerSafePairIsNormalPair()
        {
            // 絵柄 3 は以前の「金庫」。先に支払いを発生させてから取っても、チップは増えない
            var m = NewMatch(firstPlayer: 0);
            Turn(m, 0, 1, 3, 0);     // A が 3 枚払う（はずれ）
            Turn(m, 8, 9, 0, 5);     // B が 5 枚払う（はずれ）。1 周したので利息 +1
            var before = new[] { m.GetChips(0), m.GetChips(1) };
            Assert.IsTrue(m.FlipFirst(3).Ok);
            Assert.IsTrue(m.SubmitBid(0, 1).Ok);
            Assert.IsTrue(m.SubmitBid(1, 0).Ok);
            Assert.IsTrue(m.FlipSecond(7).Ok);
            Assert.AreEqual(true, m.LastMatched);
            Assert.AreEqual(1, m.GetPairs(0));
            Assert.AreEqual(before[0] - 1, m.GetChips(0), "払った 1 枚が減るだけで、総取りはない");
            Assert.AreEqual(before[1], m.GetChips(1));
        }

        [Test]
        public void US14_3_LastPairIsNormalPair()
        {
            var m = NewMatch(firstPlayer: 0);
            Turn(m, 0, 1, 2, 0);                 // A が 2 枚払う（はずれ）
            foreach (var sym in new[] { 0, 1, 2, 3, 4, 5, 6 })
            {
                var idx = Enumerable.Range(0, 16).Where(i => Layout2[i] == sym).ToArray();
                Turn(m, idx[0], idx[1], 0, 0);   // 全員 0（手番が無償で取る）
            }
            var tp = m.CurrentPlayer;
            Assert.IsTrue(m.FlipFirst(11).Ok);   // 最後のペア（絵柄 7）
            Assert.IsTrue(m.SubmitBid(tp, 3).Ok);
            Assert.IsTrue(m.SubmitBid(1 - tp, 0).Ok);
            var before = m.GetChips(tp);
            Assert.IsTrue(m.FlipSecond(15).Ok);
            Assert.AreEqual(true, m.LastMatched);
            Assert.AreEqual(before, m.GetChips(tp), "最後のペアでもチップは増えない");
        }

        [Test]
        public void ChipTotal_IsInitialPlusInterestMinusPayments()
        {
            var m = NewMatch(firstPlayer: 0);
            Turn(m, 0, 1, 4, 2);
            Turn(m, 8, 9, 1, 3);
            Turn(m, 2, 6, 0, 2);
            var paid = m.History.Sum(t => t.Price);
            Assert.AreEqual(10 * 2 + m.InterestPaidTotal - paid, m.GetChips(0) + m.GetChips(1));
        }

        [Test]
        public void TurnRecordBids_AreReadOnly()
        {
            var m = NewMatch(firstPlayer: 0);
            Turn(m, 0, 1, 2, 1);
            Assert.IsFalse(m.History[0].Bids is int[], "外から書き換えられない");
            CollectionAssert.AreEqual(new[] { 2, 1 }, m.History[0].Bids);
        }

        [Test]
        public void US8_1_InterestAfterEachFullRound()
        {
            var m = NewMatch(firstPlayer: 0);
            Turn(m, 0, 1, 0, 0);
            Assert.AreEqual(10, m.GetChips(0), "1 人目の手番の後はまだ");
            Assert.AreEqual(0, m.History[0].InterestPaid);
            Turn(m, 0, 1, 0, 0);
            Assert.AreEqual(11, m.GetChips(0), "全員の手番が 1 周した");
            Assert.AreEqual(11, m.GetChips(1));
            Assert.AreEqual(1, m.History[1].InterestPaid);
            Assert.AreEqual(2, m.InterestPaidTotal);
            Assert.AreEqual(2, m.History[1].Number);
        }

        [Test]
        public void US8_1_InterestAmountIsConfigurable()
        {
            var m = NewMatch(firstPlayer: 0, interest: 0);
            Turn(m, 0, 1, 0, 0);
            Turn(m, 0, 1, 0, 0);
            Assert.AreEqual(10, m.GetChips(0));
            Assert.AreEqual(0, m.InterestPaidTotal);
        }

        [Test]
        public void US8_2_NoInterestAfterFinalTurn()
        {
            var m = NewMatch(firstPlayer: 0);
            for (var sym = 0; sym < 8; sym++)
            {
                var idx = Enumerable.Range(0, 16).Where(i => Layout2[i] == sym).ToArray();
                Turn(m, idx[0], idx[1], 0, 0);
            }
            Assert.AreEqual(MatchPhase.Finished, m.Phase);
            Assert.AreEqual(0, m.History.Last().InterestPaid, "8 ターン目は 1 周の区切りだが、試合終了なので配らない");
            Assert.AreEqual(3 * 2, m.InterestPaidTotal);
        }

        [Test]
        public void LastPairTurn_TracksMostRecentPair()
        {
            var m = NewMatch(firstPlayer: 0);
            Assert.AreEqual(0, m.GetLastPairTurn(0));
            Turn(m, 0, 4, 0, 0);    // A がペア（ターン 1）
            Turn(m, 1, 5, 0, 0);    // B がペア（ターン 2）
            Turn(m, 2, 6, 0, 0);    // A がペア（ターン 3）
            Assert.AreEqual(3, m.GetLastPairTurn(0));
            Assert.AreEqual(2, m.GetLastPairTurn(1));
        }

        [Test]
        public void Config_RejectsNegativeInterest()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new MatchConfig(new[]
            {
                new SeatConfig(0, "A", PlayerKind.Human),
                new SeatConfig(1, "B", PlayerKind.Human),
            }, interestPerRound: -1));
        }
    }
}
