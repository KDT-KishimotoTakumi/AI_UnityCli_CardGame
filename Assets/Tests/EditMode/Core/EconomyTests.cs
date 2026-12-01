using System.Linq;
using NUnit.Framework;

namespace CardGame.Core.Tests
{
    /// <summary>002: 金庫（US7）と利息（US8）。</summary>
    public class EconomyTests
    {
        // 2人戦 4×4。絵柄 3 は「金庫」（金）。位置 3 と 7 が金庫のペア。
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
        public void JackpotShape_IsSafeByDefault()
        {
            var m = NewMatch();
            Assert.IsTrue(m.IsJackpotSymbol(3));
            Assert.IsTrue(m.IsJackpotSymbol(9));
            Assert.IsFalse(m.IsJackpotSymbol(0));
        }

        [Test]
        public void US7_1_SelfWinGoesToVault()
        {
            var m = NewMatch(firstPlayer: 0);
            Turn(m, 0, 1, 4, 0); // 手番の A が 4 枚で落札 → 金庫へ
            Assert.AreEqual(4, m.BankChips);
            Assert.AreEqual(6, m.GetChips(0), "10 - 4（利息はまだ）");
        }

        [Test]
        public void US7_2_SafePairTakesWholeVault()
        {
            var m = NewMatch(firstPlayer: 0);
            Turn(m, 0, 1, 3, 0);     // A: 金庫に 3
            Turn(m, 8, 9, 2, 5);     // B の手番で B が 5 で落札 → 金庫に 5（合計 8）。1周したので利息 +1
            Assert.AreEqual(8, m.BankChips);
            var before = m.GetChips(0);
            Assert.IsTrue(m.FlipFirst(3).Ok); // 金庫
            Assert.IsTrue(m.SubmitBid(0, 1).Ok);
            Assert.IsTrue(m.SubmitBid(1, 0).Ok);
            Assert.IsTrue(m.FlipSecond(7).Ok);
            Assert.AreEqual(true, m.LastMatched);
            Assert.AreEqual(9, m.CurrentTurn.Jackpot, "自分の支払い 1 枚も金庫に入ってから開ける");
            Assert.AreEqual(before - 1 + 9, m.GetChips(0));
            Assert.AreEqual(0, m.BankChips);
            Assert.AreEqual(1, m.GetSafePairs(0));
        }

        [Test]
        public void US7_3_EmptyVault_SafePairIsNormalPair()
        {
            var m = NewMatch(firstPlayer: 1);
            Assert.IsTrue(m.FlipFirst(3).Ok);
            Assert.IsTrue(m.SubmitBid(0, 0).Ok);
            Assert.IsTrue(m.SubmitBid(1, 0).Ok);
            Assert.IsTrue(m.FlipSecond(7).Ok);
            Assert.AreEqual(0, m.CurrentTurn.Jackpot);
            Assert.AreEqual(10, m.GetChips(1));
            Assert.AreEqual(1, m.GetPairs(1));
            Assert.AreEqual(1, m.GetSafePairs(1));
        }

        [Test]
        public void US7_4_OtherPairsDoNotOpenVault()
        {
            var m = NewMatch(firstPlayer: 0);
            Turn(m, 0, 1, 2, 0);    // 金庫 2
            Turn(m, 2, 6, 0, 0);    // B 手番、全員 0 → B が 2 番目の絵柄 2 のペアを取る
            Assert.AreEqual(true, m.History[1].Matched);
            Assert.AreEqual(0, m.History[1].Jackpot);
            Assert.AreEqual(2, m.BankChips);
        }

        [Test]
        public void US7_5_LastPairOpensRemainingVault()
        {
            // 金庫のペア（絵柄 3）を先に取らせず、金庫を残したまま最後の 1 ペア（絵柄 7）へ
            var m = NewMatch(firstPlayer: 0);
            Turn(m, 0, 4, 2, 0);                 // A が手番で 2 → 金庫 2、絵柄 0 のペア
            foreach (var sym in new[] { 1, 2, 3, 4, 5, 6 })
            {
                var idx = Enumerable.Range(0, 16).Where(i => Layout2[i] == sym).ToArray();
                Turn(m, idx[0], idx[1], 0, 0);   // 全員 0（手番が無償で取る）
            }
            // 絵柄 3（金庫）のペアで金庫 2 は開いている。もう一度金庫に貯める
            Assert.AreEqual(0, m.BankChips);
            var tp = m.CurrentPlayer;
            Assert.IsTrue(m.FlipFirst(11).Ok);   // 最後のペア（絵柄 7）
            Assert.IsTrue(m.SubmitBid(tp, 3).Ok);
            Assert.IsTrue(m.SubmitBid(1 - tp, 0).Ok);
            Assert.AreEqual(3, m.BankChips, "手番の自己落札で金庫に 3");
            var before = m.GetChips(tp);
            Assert.IsTrue(m.FlipSecond(15).Ok);
            Assert.AreEqual(3, m.CurrentTurn.Jackpot, "最後のペアは残っている金庫も開ける");
            Assert.AreEqual(before + 3, m.GetChips(tp));
            Assert.AreEqual(0, m.BankChips);
            Assert.AreEqual(1, m.GetSafePairs(0) + m.GetSafePairs(1), "最後のペアは金庫のペア数に数えない（金庫の図柄のペアだけ）");
        }

        [Test]
        public void SafePairAsLastPair_CountsOnceAndPaysOnce()
        {
            // 金庫のペア（絵柄 3）を最後に残し、金庫に 2 枚貯めてから取る
            var m = NewMatch(firstPlayer: 0);
            foreach (var sym in new[] { 0, 1, 2, 4, 5, 6, 7 })
            {
                var idx = Enumerable.Range(0, 16).Where(i => Layout2[i] == sym).ToArray();
                Turn(m, idx[0], idx[1], 0, 0);
            }
            var tp = m.CurrentPlayer;
            Assert.IsTrue(m.FlipFirst(3).Ok);
            Assert.IsTrue(m.SubmitBid(tp, 2).Ok);
            Assert.IsTrue(m.SubmitBid(1 - tp, 0).Ok);
            Assert.IsTrue(m.FlipSecond(7).Ok);
            Assert.AreEqual(2, m.CurrentTurn.Jackpot, "総取りは 1 回分だけ");
            Assert.AreEqual(1, m.GetSafePairs(tp), "金庫のペアとして 1 回だけ数える");
            Assert.AreEqual(0, m.BankChips);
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
