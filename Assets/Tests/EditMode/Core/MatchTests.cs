using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace CardGame.Core.Tests
{
    public class MatchTests
    {
        // 2人戦の固定盤面（4×4）。位置 i の絵柄 = Layout2[i]
        private static readonly int[] Layout2 = { 0, 1, 2, 3, 0, 1, 2, 3, 4, 5, 6, 7, 4, 5, 6, 7 };

        private static Match NewMatch(int firstPlayer = 0, int players = 2, int[] symbols = null)
        {
            var kinds = Enumerable.Repeat(PlayerKind.Human, players).ToArray();
            var config = MatchConfig.Create(kinds);
            var layout = BoardLayout.ForPlayers(players);
            if (symbols == null)
            {
                symbols = players == 2
                    ? Layout2
                    : Enumerable.Range(0, layout.Pairs).SelectMany(i => new[] { i, i }).ToArray();
            }
            var board = Board.FromSymbols(layout.Rows, layout.Columns, symbols);
            return Match.StartWith(config, board, firstPlayer);
        }

        private static void BidAll(Match m, params int[] bids)
        {
            for (var s = 0; s < bids.Length; s++)
            {
                Assert.IsTrue(m.SubmitBid(s, bids[s]).Ok, "bid seat " + s);
            }
        }

        // ---- 開始 ----

        [Test]
        public void Start_InitialState()
        {
            var m = Match.Start(MatchConfig.Create(PlayerKind.Human, PlayerKind.Cpu), new SeededRandom(5));
            Assert.AreEqual(MatchPhase.SelectingFirst, m.Phase);
            Assert.AreEqual(2, m.PlayerCount);
            Assert.AreEqual(4, m.Rows);
            Assert.AreEqual(4, m.Columns);
            Assert.AreEqual(16, m.CardCount);
            Assert.AreEqual(16, m.RemainingCount);
            Assert.AreEqual(10, m.GetChips(0));
            Assert.AreEqual(10, m.GetChips(1));
            Assert.AreEqual(0, m.GetPairs(0));
            Assert.AreEqual(0, m.BankChips);
            Assert.IsNull(m.FirstCard);
            Assert.IsNull(m.Winner);
            Assert.IsEmpty(m.RevealedBids);
            Assert.AreEqual(PlayerKind.Cpu, m.GetSeat(1).Kind);
            Assert.That(m.CurrentPlayer, Is.InRange(0, 1));
        }

        [Test]
        public void Start_FirstPlayerIsRandomAcrossSeeds()
        {
            var config = MatchConfig.Create(PlayerKind.Human, PlayerKind.Human, PlayerKind.Human, PlayerKind.Human);
            var firsts = new HashSet<int>();
            for (var seed = 0; seed < 50; seed++)
            {
                firsts.Add(Match.Start(config, new SeededRandom(seed)).CurrentPlayer);
            }
            Assert.AreEqual(4, firsts.Count);
        }

        [Test]
        public void StartWith_InvalidArgs_Throw()
        {
            var config = MatchConfig.Create(PlayerKind.Human, PlayerKind.Human);
            var board = Board.FromSymbols(4, 4, Layout2);
            Assert.Throws<ArgumentOutOfRangeException>(() => Match.StartWith(config, board, 2));
            Assert.Throws<ArgumentException>(() => Match.StartWith(config, Board.FromSymbols(4, 5, Enumerable.Range(0, 10).SelectMany(i => new[] { i, i }).ToArray()), 0));
            Assert.Throws<ArgumentNullException>(() => Match.Start(null, new SeededRandom(1)));
            Assert.Throws<ArgumentNullException>(() => Match.Start(config, null));
        }

        // ---- 1枚目 ----

        [Test]
        public void FlipFirst_RevealsCardAndMovesToBidding()
        {
            var m = NewMatch();
            var revealed = new List<(int, int)>();
            m.CardRevealed += (i, s) => revealed.Add((i, s));
            var r = m.FlipFirst(2);
            Assert.IsTrue(r.Ok);
            Assert.AreEqual(MatchPhase.Bidding, m.Phase);
            Assert.AreEqual(2, m.FirstCard);
            Assert.AreEqual(CardState.FaceUp, m.GetCardState(2));
            Assert.AreEqual(2, m.GetVisibleSymbol(2));
            CollectionAssert.AreEqual(new[] { (2, 2) }, revealed);
        }

        [Test]
        public void FlipFirst_Invalid_IsRejectedWithoutChange()
        {
            var m = NewMatch();
            Assert.IsFalse(m.FlipFirst(-1).Ok);
            Assert.IsFalse(m.FlipFirst(16).Ok);
            Assert.AreEqual(MatchPhase.SelectingFirst, m.Phase);
            m.FlipFirst(0);
            var again = m.FlipFirst(1);
            Assert.IsFalse(again.Ok);
            Assert.AreEqual(ActionError.WrongPhase, again.Error);
            Assert.AreEqual(CardState.FaceDown, m.GetCardState(1));
        }

        [Test]
        public void VisibleSymbol_IsHiddenForFaceDownCards()
        {
            var m = NewMatch();
            Assert.IsNull(m.GetVisibleSymbol(0));
            Assert.IsNull(m.GetVisibleSymbol(99));
        }

        // ---- 入札 ----

        [Test]
        public void SubmitBid_ValidatesAmountPhaseAndDuplicates()
        {
            var m = NewMatch();
            Assert.AreEqual(ActionError.WrongPhase, m.SubmitBid(0, 1).Error);
            m.FlipFirst(0);
            Assert.AreEqual(ActionError.InvalidAmount, m.SubmitBid(0, -1).Error);
            Assert.AreEqual(ActionError.InvalidAmount, m.SubmitBid(0, 11).Error);
            Assert.AreEqual(ActionError.InvalidSeat, m.SubmitBid(2, 0).Error);
            Assert.IsTrue(m.SubmitBid(0, 3).Ok);
            Assert.IsTrue(m.HasSubmittedBid(0));
            Assert.IsFalse(m.HasSubmittedBid(1));
            Assert.AreEqual(ActionError.AlreadySubmitted, m.SubmitBid(0, 2).Error);
            Assert.IsEmpty(m.RevealedBids, "全員がそろうまで公開しない");
            Assert.AreEqual(MatchPhase.Bidding, m.Phase);
        }

        [Test]
        public void AllBids_RevealAndPayTurnPlayer()
        {
            var m = NewMatch(firstPlayer: 0);
            m.FlipFirst(0);
            BidAll(m, 2, 5);
            Assert.AreEqual(MatchPhase.SelectingSecond, m.Phase);
            CollectionAssert.AreEqual(new[] { 2, 5 }, m.RevealedBids);
            Assert.AreEqual(1, m.Winner);
            Assert.AreEqual(5, m.Price);
            Assert.AreEqual(0, m.PaidTo);
            Assert.AreEqual(15, m.GetChips(0));
            Assert.AreEqual(5, m.GetChips(1));
            Assert.AreEqual(0, m.BankChips);
        }

        [Test]
        public void TurnPlayerWins_PaysBank()
        {
            var m = NewMatch(firstPlayer: 1);
            m.FlipFirst(0);
            BidAll(m, 1, 4);
            Assert.AreEqual(1, m.Winner);
            Assert.IsNull(m.PaidTo);
            Assert.AreEqual(6, m.GetChips(1));
            Assert.AreEqual(10, m.GetChips(0));
            Assert.AreEqual(4, m.BankChips);
        }

        [Test]
        public void AllZero_TurnPlayerFlipsForFree()
        {
            var m = NewMatch(firstPlayer: 1);
            m.FlipFirst(0);
            BidAll(m, 0, 0);
            Assert.AreEqual(1, m.Winner);
            Assert.AreEqual(0, m.Price);
            Assert.AreEqual(10, m.GetChips(1));
        }

        // ---- 2枚目 ----

        [Test]
        public void FlipSecond_Match_TakesPairForWinner()
        {
            var m = NewMatch(firstPlayer: 0);
            var taken = new List<int>();
            m.CardTaken += taken.Add;
            m.FlipFirst(0);          // 絵柄0
            BidAll(m, 0, 1);         // 席1が落札
            var r = m.FlipSecond(4); // 絵柄0
            Assert.IsTrue(r.Ok);
            Assert.AreEqual(MatchPhase.TurnResolved, m.Phase);
            Assert.AreEqual(true, m.LastMatched);
            Assert.AreEqual(1, m.GetPairs(1));
            Assert.AreEqual(CardState.Taken, m.GetCardState(0));
            Assert.AreEqual(CardState.Taken, m.GetCardState(4));
            Assert.AreEqual(14, m.RemainingCount);
            CollectionAssert.AreEquivalent(new[] { 0, 4 }, taken);
        }

        [Test]
        public void FlipSecond_Mismatch_FlipsBothBack()
        {
            var m = NewMatch(firstPlayer: 0);
            m.FlipFirst(0);
            BidAll(m, 0, 0);
            var revealed = new List<int>();
            m.CardRevealed += (i, s) => revealed.Add(i);
            Assert.IsTrue(m.FlipSecond(1).Ok);
            Assert.AreEqual(false, m.LastMatched);
            Assert.AreEqual(CardState.FaceDown, m.GetCardState(0));
            Assert.AreEqual(CardState.FaceDown, m.GetCardState(1));
            Assert.AreEqual(1, m.CurrentTurn.SecondCard);
            Assert.AreEqual(1, m.CurrentTurn.SecondSymbol);
            CollectionAssert.AreEqual(new[] { 1 }, revealed);
            Assert.AreEqual(0, m.GetPairs(0));
        }

        [Test]
        public void FlipSecond_Invalid_IsRejected()
        {
            var m = NewMatch();
            Assert.AreEqual(ActionError.WrongPhase, m.FlipSecond(1).Error);
            m.FlipFirst(0);
            BidAll(m, 0, 0);
            Assert.AreEqual(ActionError.InvalidCard, m.FlipSecond(0).Error, "1枚目は選べない");
            Assert.AreEqual(ActionError.InvalidCard, m.FlipSecond(16).Error);
            Assert.AreEqual(MatchPhase.SelectingSecond, m.Phase);
        }

        // ---- ターン進行 ----

        [Test]
        public void AdvanceTurn_AlwaysMovesToNextSeat()
        {
            var m = NewMatch(firstPlayer: 1, players: 3);
            Assert.AreEqual(ActionError.WrongPhase, m.AdvanceTurn().Error);
            m.FlipFirst(0);
            BidAll(m, 0, 0, 3);
            m.FlipSecond(1); // 0,0 が並ぶ盤面なので成立
            Assert.AreEqual(true, m.LastMatched);
            Assert.IsTrue(m.AdvanceTurn().Ok);
            Assert.AreEqual(2, m.CurrentPlayer, "成功しても手番は次の席へ");
            Assert.AreEqual(MatchPhase.SelectingFirst, m.Phase);
            Assert.IsNull(m.FirstCard);
            Assert.IsEmpty(m.RevealedBids);
            Assert.AreEqual(1, m.History.Count);
            Assert.AreEqual(2, m.History[0].Winner);
            Assert.AreEqual(1, m.History[0].TurnPlayer);
            Assert.AreEqual(3, m.History[0].Price);
            Assert.AreEqual(1, m.History[0].PaidTo);
            Assert.AreEqual(true, m.History[0].Matched);
            CollectionAssert.AreEqual(new[] { 0, 0, 3 }, m.History[0].Bids);
        }

        [Test]
        public void AdvanceTurn_WrapsAroundSeats()
        {
            var m = NewMatch(firstPlayer: 1);
            m.FlipFirst(0);
            BidAll(m, 0, 0);
            m.FlipSecond(1);
            m.AdvanceTurn();
            Assert.AreEqual(0, m.CurrentPlayer);
        }

        // ---- 終了 ----

        [Test]
        public void PlayToEnd_FinishesAndRanks()
        {
            var m = NewMatch(firstPlayer: 0);
            var pairsInOrder = Enumerable.Range(0, 8)
                .Select(sym => Enumerable.Range(0, 16).Where(i => Layout2[i] == sym).ToArray())
                .ToList();
            var turn = 0;
            foreach (var pair in pairsInOrder)
            {
                Assert.AreEqual(MatchPhase.SelectingFirst, m.Phase);
                Assert.IsTrue(m.FlipFirst(pair[0]).Ok);
                // 席0は毎回1、席1は0を入札 → 席0が落札（手番が席1のときは席1へ支払い）
                BidAll(m, Math.Min(1, m.GetChips(0)), 0);
                Assert.IsTrue(m.FlipSecond(pair[1]).Ok);
                Assert.IsTrue(m.AdvanceTurn().Ok);
                turn++;
            }
            Assert.AreEqual(MatchPhase.Finished, m.Phase);
            Assert.AreEqual(0, m.RemainingCount);
            Assert.AreEqual(8, m.GetPairs(0));
            Assert.AreEqual(ActionError.WrongPhase, m.FlipFirst(0).Error);
            Assert.AreEqual(ActionError.WrongPhase, m.AdvanceTurn().Error);

            var result = m.GetResult();
            Assert.AreEqual(0, result.Entries[0].Seat);
            Assert.AreEqual(1, result.Entries[0].Rank);
            Assert.AreEqual(m.GetChips(0) + 80, result.Entries[0].Score);
            // 手番が席0のときは金庫へ、席1のときは席1へ。4 ターン目（絵柄 3 = 金庫）で金庫の 2 枚を席0が獲得。
            // 2・4・6 ターン後に利息 +1（8 ターン目は試合終了なので配らない）。最後のペアで残りの金庫 2 枚も席0へ。
            Assert.AreEqual(0, m.BankChips);
            Assert.AreEqual(17, m.GetChips(1));
            Assert.AreEqual(9, m.GetChips(0));
            Assert.AreEqual(6, m.InterestPaidTotal);
        }

        [Test]
        public void GetResult_BeforeFinish_Throws()
        {
            var m = NewMatch();
            Assert.Throws<InvalidOperationException>(() => m.GetResult());
        }

        [Test]
        public void LastPair_StillGoesToAuction()
        {
            // 残り2枚の状況を作る: 7ペアを先に取る
            var m = NewMatch(firstPlayer: 0);
            for (var sym = 0; sym < 7; sym++)
            {
                var idx = Enumerable.Range(0, 16).Where(i => Layout2[i] == sym).ToArray();
                m.FlipFirst(idx[0]);
                BidAll(m, 0, 0);
                m.FlipSecond(idx[1]);
                m.AdvanceTurn();
            }
            Assert.AreEqual(2, m.RemainingCount);
            var last = Enumerable.Range(0, 16).Where(i => Layout2[i] == 7).ToArray();
            var turnPlayer = m.CurrentPlayer;
            m.FlipFirst(last[0]);
            Assert.AreEqual(MatchPhase.Bidding, m.Phase, "最後の1ペアも入札する");
            var other = 1 - turnPlayer;
            var bids = new int[2];
            bids[other] = 6;
            BidAll(m, bids);
            Assert.AreEqual(other, m.Winner);
            m.FlipSecond(last[1]);
            m.AdvanceTurn();
            Assert.AreEqual(MatchPhase.Finished, m.Phase);
        }

        [Test]
        public void ZeroChipPlayer_CanOnlyBidZero()
        {
            var m = NewMatch(firstPlayer: 0);
            m.FlipFirst(0);
            BidAll(m, 0, 10);  // 席1が全額払う
            Assert.AreEqual(0, m.GetChips(1));
            m.FlipSecond(1);
            m.AdvanceTurn();
            m.FlipFirst(2);
            Assert.AreEqual(ActionError.InvalidAmount, m.SubmitBid(1, 1).Error);
            Assert.IsTrue(m.SubmitBid(1, 0).Ok);
        }

        [Test]
        public void ActionResult_DescribesSuccessAndFailure()
        {
            Assert.IsTrue(ActionResult.Success.Ok);
            Assert.AreEqual(ActionError.None, ActionResult.Success.Error);
            var f = ActionResult.Fail(ActionError.InvalidCard);
            Assert.IsFalse(f.Ok);
            Assert.AreEqual("InvalidCard", f.ToString());
            Assert.AreEqual("Ok", ActionResult.Success.ToString());
        }
    }
}
