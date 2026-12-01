using System;
using System.Linq;
using NUnit.Framework;

namespace CardGame.Core.Tests
{
    public class ScoringTests
    {
        private static PlayerStanding P(int seat, int pairs, int chips) => new PlayerStanding(seat, "P" + seat, pairs, chips);

        [Test]
        public void Score_IsPairsTimesPointPlusChips()
        {
            var result = Scoring.Rank(new[] { P(0, 4, 7), P(1, 5, 0), P(2, 3, 15) }, 10);
            var byseat = result.Entries.ToDictionary(e => e.Seat);
            Assert.AreEqual(47, byseat[0].Score);
            Assert.AreEqual(50, byseat[1].Score);
            Assert.AreEqual(45, byseat[2].Score);
            CollectionAssert.AreEqual(new[] { 1, 0, 2 }, result.Entries.Select(e => e.Seat).ToArray());
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, result.Entries.Select(e => e.Rank).ToArray());
            Assert.AreEqual("P1", result.Entries[0].Name);
            Assert.AreEqual(5, result.Entries[0].Pairs);
            Assert.AreEqual(0, result.Entries[0].Chips);
        }

        [Test]
        public void SameScore_MorePairsRanksHigher()
        {
            // 席0: 3ペア+10=40, 席1: 4ペア+0=40
            var result = Scoring.Rank(new[] { P(0, 3, 10), P(1, 4, 0) }, 10);
            Assert.AreEqual(1, result.Entries[0].Seat);
            Assert.AreEqual(1, result.Entries[0].Rank);
            Assert.AreEqual(2, result.Entries[1].Rank);
        }

        [Test]
        public void SameScoreAndPairs_ShareRank_AndNextRankSkips()
        {
            var result = Scoring.Rank(new[] { P(0, 2, 5), P(1, 2, 5), P(2, 1, 0) }, 10);
            CollectionAssert.AreEqual(new[] { 1, 1, 3 }, result.Entries.Select(e => e.Rank).ToArray());
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, result.Entries.Select(e => e.Seat).ToArray());
            Assert.AreEqual(2, result.Winners.Count);
        }

        [Test]
        public void US10_1_SameScoreAndPairs_SafePairHolderRanksHigher()
        {
            var result = Scoring.Rank(new[]
            {
                new PlayerStanding(0, "A", 2, 5, safePairs: 0, lastPairTurn: 9),
                new PlayerStanding(1, "B", 2, 5, safePairs: 1, lastPairTurn: 3),
            }, 10);
            Assert.AreEqual(1, result.Entries[0].Seat);
            CollectionAssert.AreEqual(new[] { 1, 2 }, result.Entries.Select(e => e.Rank).ToArray());
        }

        [Test]
        public void US10_2_ThenMostRecentPairRanksHigher()
        {
            var result = Scoring.Rank(new[]
            {
                new PlayerStanding(0, "A", 2, 5, safePairs: 1, lastPairTurn: 4),
                new PlayerStanding(1, "B", 2, 5, safePairs: 1, lastPairTurn: 7),
            }, 10);
            Assert.AreEqual(1, result.Entries[0].Seat);
            Assert.AreEqual(2, result.Entries[1].Rank);
        }

        [Test]
        public void US10_3_NoPairsAtAll_SharesRank()
        {
            var result = Scoring.Rank(new[]
            {
                new PlayerStanding(0, "A", 0, 5),
                new PlayerStanding(1, "B", 0, 5),
            }, 10);
            CollectionAssert.AreEqual(new[] { 1, 1 }, result.Entries.Select(e => e.Rank).ToArray());
            Assert.AreEqual(0, result.Entries[0].SafePairs);
        }

        [Test]
        public void InvalidInput_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => Scoring.Rank(null, 10));
            Assert.Throws<ArgumentException>(() => Scoring.Rank(new PlayerStanding[0], 10));
        }
    }
}
