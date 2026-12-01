using System;
using NUnit.Framework;

namespace CardGame.Core.Tests
{
    public class BidResolverTests
    {
        [Test]
        public void HighestBidWins_AndPaysTurnPlayer()
        {
            var r = BidResolver.Resolve(0, new[] { 2, 5, 3, 0 });
            Assert.AreEqual(1, r.Winner);
            Assert.AreEqual(5, r.Price);
            Assert.AreEqual(0, r.PaidTo);
        }

        [Test]
        public void TurnPlayerWins_PaysBank()
        {
            var r = BidResolver.Resolve(2, new[] { 1, 0, 4, 3 });
            Assert.AreEqual(2, r.Winner);
            Assert.AreEqual(4, r.Price);
            Assert.IsNull(r.PaidTo);
        }

        [Test]
        public void AllZero_TurnPlayerWinsForFree()
        {
            var r = BidResolver.Resolve(1, new[] { 0, 0, 0 });
            Assert.AreEqual(1, r.Winner);
            Assert.AreEqual(0, r.Price);
            Assert.IsNull(r.PaidTo);
        }

        [Test]
        public void Tie_IncludingTurnPlayer_TurnPlayerWins()
        {
            var r = BidResolver.Resolve(1, new[] { 3, 3, 3, 1 });
            Assert.AreEqual(1, r.Winner);
            Assert.IsNull(r.PaidTo);
        }

        [Test]
        public void Tie_WithoutTurnPlayer_ClosestAfterTurnPlayerWins()
        {
            // 手番=2。候補は席0と席1。2→3→0→1 の順なので席0が勝つ。
            var r = BidResolver.Resolve(2, new[] { 4, 4, 1, 0 });
            Assert.AreEqual(0, r.Winner);
            Assert.AreEqual(4, r.Price);
            Assert.AreEqual(2, r.PaidTo);
        }

        [Test]
        public void Tie_WrapsAroundSeatOrder()
        {
            // 手番=3。候補は席1と席2。3→0→1→2 なので席1が勝つ。
            var r = BidResolver.Resolve(3, new[] { 0, 2, 2, 1 });
            Assert.AreEqual(1, r.Winner);
            Assert.AreEqual(3, r.PaidTo);
        }

        [Test]
        public void InvalidInput_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => BidResolver.Resolve(0, null));
            Assert.Throws<ArgumentException>(() => BidResolver.Resolve(0, new[] { 1 }));
            Assert.Throws<ArgumentOutOfRangeException>(() => BidResolver.Resolve(3, new[] { 1, 2 }));
            Assert.Throws<ArgumentOutOfRangeException>(() => BidResolver.Resolve(0, new[] { 1, -1 }));
        }
    }
}
