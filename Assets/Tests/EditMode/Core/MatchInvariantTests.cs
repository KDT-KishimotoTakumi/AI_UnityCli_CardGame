using System.Linq;
using NUnit.Framework;

namespace CardGame.Core.Tests
{
    /// <summary>ランダムな合法手で多数の試合を行い、不変条件を検証する（data-model.md Match 不変条件）。</summary>
    public class MatchInvariantTests
    {
        [Test]
        public void RandomLegalPlay_KeepsInvariants([Values(2, 3, 4)] int players)
        {
            var rng = new SeededRandom(1234 + players);
            var kinds = Enumerable.Repeat(PlayerKind.Cpu, players).ToArray();
            var config = MatchConfig.Create(kinds);
            var totalChips = players * config.InitialChips;

            for (var game = 0; game < 300; game++)
            {
                var m = Match.Start(config, new SeededRandom(game * 31 + players));
                var guard = 0;
                while (m.Phase != MatchPhase.Finished)
                {
                    Assert.Less(guard++, 10000, "進行が止まった");
                    switch (m.Phase)
                    {
                        case MatchPhase.SelectingFirst:
                            Assert.IsTrue(m.FlipFirst(RandomFaceDown(m, rng, -1)).Ok);
                            Assert.AreEqual(1, Enumerable.Range(0, m.CardCount).Count(i => m.GetCardState(i) == CardState.FaceUp));
                            break;
                        case MatchPhase.Bidding:
                            for (var s = 0; s < m.PlayerCount; s++)
                            {
                                Assert.IsTrue(m.SubmitBid(s, rng.Next(m.GetChips(s) + 1)).Ok);
                            }
                            break;
                        case MatchPhase.SelectingSecond:
                            Assert.IsTrue(m.FlipSecond(RandomFaceDown(m, rng, m.FirstCard.Value)).Ok);
                            break;
                        case MatchPhase.TurnResolved:
                            if (m.LastMatched == false)
                            {
                                Assert.AreEqual(0, Enumerable.Range(0, m.CardCount).Count(i => m.GetCardState(i) == CardState.FaceUp));
                            }
                            Assert.IsTrue(m.AdvanceTurn().Ok);
                            break;
                    }

                    var chips = Enumerable.Range(0, m.PlayerCount).Select(m.GetChips).ToArray();
                    Assert.IsTrue(chips.All(c => c >= 0));
                    var paid = m.History.Sum(t => t.Price) + (m.Phase == MatchPhase.SelectingSecond || m.Phase == MatchPhase.TurnResolved ? m.Price : 0);
                    Assert.AreEqual(totalChips + m.InterestPaidTotal - paid, chips.Sum(), "004: Σチップ = 初期 + 利息 − 支払い");
                    var pairs = Enumerable.Range(0, m.PlayerCount).Sum(m.GetPairs);
                    Assert.AreEqual(m.CardCount, pairs * 2 + m.RemainingCount);
                    for (var i = 0; i < m.CardCount; i++)
                    {
                        if (m.GetCardState(i) != CardState.FaceUp)
                        {
                            Assert.IsNull(m.GetVisibleSymbol(i), "裏・取得済みの絵柄は見えない");
                        }
                    }
                }
                var result = m.GetResult();
                Assert.AreEqual(players, result.Entries.Count);
                Assert.AreEqual(1, result.Entries[0].Rank);
            }
        }

        private static int RandomFaceDown(IMatchView m, IRandom rng, int except)
        {
            var candidates = Enumerable.Range(0, m.CardCount)
                .Where(i => i != except && m.GetCardState(i) == CardState.FaceDown)
                .ToArray();
            return candidates[rng.Next(candidates.Length)];
        }
    }
}
