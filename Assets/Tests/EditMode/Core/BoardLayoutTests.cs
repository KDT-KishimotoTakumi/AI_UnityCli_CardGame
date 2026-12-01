using System;
using NUnit.Framework;

namespace CardGame.Core.Tests
{
    public class BoardLayoutTests
    {
        [TestCase(2, 4, 4, 8)]
        [TestCase(3, 4, 5, 10)]
        [TestCase(4, 4, 6, 12)]
        public void ForPlayers_ReturnsLayoutPerPlayerCount(int players, int rows, int columns, int pairs)
        {
            var layout = BoardLayout.ForPlayers(players);
            Assert.AreEqual(rows, layout.Rows);
            Assert.AreEqual(columns, layout.Columns);
            Assert.AreEqual(pairs, layout.Pairs);
            Assert.AreEqual(rows * columns, layout.Pairs * 2);
        }

        [TestCase(1)]
        [TestCase(5)]
        public void ForPlayers_OutOfRange_Throws(int players)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => BoardLayout.ForPlayers(players));
        }
    }
}
