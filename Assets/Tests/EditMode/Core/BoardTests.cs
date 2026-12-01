using System;
using System.Linq;
using NUnit.Framework;

namespace CardGame.Core.Tests
{
    public class BoardTests
    {
        [Test]
        public void Symbol_DecomposesIdIntoShapeAndColor()
        {
            Assert.AreEqual(SymbolShape.Coin, new Symbol(0).Shape);
            Assert.AreEqual(SymbolColor.Gold, new Symbol(0).Color);
            Assert.AreEqual(SymbolShape.Banknote, new Symbol(5).Shape);
            Assert.AreEqual(SymbolShape.Coin, new Symbol(6).Shape);
            Assert.AreEqual(SymbolColor.Navy, new Symbol(6).Color);
            Assert.AreEqual(SymbolShape.Banknote, new Symbol(11).Shape);
            Assert.AreEqual(SymbolColor.Navy, new Symbol(11).Color);
            CollectionAssert.AreEqual(
                new[] { SymbolShape.Coin, SymbolShape.GoldBar, SymbolShape.MoneyBag, SymbolShape.Safe, SymbolShape.BankBuilding, SymbolShape.Banknote },
                Enumerable.Range(0, 6).Select(i => new Symbol(i).Shape).ToArray());
        }

        [TestCase(-1)]
        [TestCase(12)]
        public void Symbol_OutOfRange_Throws(int id)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new Symbol(id));
        }

        [Test]
        public void Symbol_Equality_ByIdOnly()
        {
            Assert.AreEqual(new Symbol(3), new Symbol(3));
            Assert.AreNotEqual(new Symbol(3), new Symbol(4));
            Assert.AreEqual(new Symbol(3).GetHashCode(), new Symbol(3).GetHashCode());
            Assert.IsTrue(new Symbol(2) == new Symbol(2));
            Assert.IsTrue(new Symbol(2) != new Symbol(1));
            Assert.IsFalse(new Symbol(2).Equals("2"));
            Assert.AreEqual("Symbol(2)", new Symbol(2).ToString());
        }

        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        public void Create_PlacesEachSymbolExactlyTwiceFaceDown(int players)
        {
            var layout = BoardLayout.ForPlayers(players);
            var board = Board.Create(layout, new SeededRandom(1));

            Assert.AreEqual(layout.Rows, board.Rows);
            Assert.AreEqual(layout.Columns, board.Columns);
            Assert.AreEqual(layout.Pairs * 2, board.Count);
            Assert.AreEqual(board.Count, board.RemainingCount);
            Assert.IsTrue(Enumerable.Range(0, board.Count).All(i => board.GetState(i) == CardState.FaceDown));

            var groups = Enumerable.Range(0, board.Count).GroupBy(i => board.GetSymbol(i).Id).ToList();
            Assert.AreEqual(layout.Pairs, groups.Count);
            Assert.IsTrue(groups.All(g => g.Count() == 2));
            Assert.IsTrue(groups.All(g => g.Key < layout.Pairs));
        }

        [Test]
        public void Create_IsShuffledAndReproducible()
        {
            var layout = BoardLayout.ForPlayers(4);
            var a = Board.Create(layout, new SeededRandom(10));
            var b = Board.Create(layout, new SeededRandom(10));
            var c = Board.Create(layout, new SeededRandom(11));
            var sa = Enumerable.Range(0, a.Count).Select(i => a.GetSymbol(i).Id).ToArray();
            var sb = Enumerable.Range(0, b.Count).Select(i => b.GetSymbol(i).Id).ToArray();
            var sc = Enumerable.Range(0, c.Count).Select(i => c.GetSymbol(i).Id).ToArray();
            CollectionAssert.AreEqual(sa, sb);
            CollectionAssert.AreNotEqual(sa, sc);
            var sorted = Enumerable.Range(0, 12).SelectMany(i => new[] { i, i }).ToArray();
            CollectionAssert.AreNotEqual(sorted, sa);
        }

        [Test]
        public void StateTransitions_FollowCardLifecycle()
        {
            var board = Board.Create(BoardLayout.ForPlayers(2), new SeededRandom(2));
            board.SetState(0, CardState.FaceUp);
            Assert.AreEqual(CardState.FaceUp, board.GetState(0));
            board.SetState(0, CardState.FaceDown);
            Assert.AreEqual(CardState.FaceDown, board.GetState(0));
            board.SetState(0, CardState.FaceUp);
            board.SetState(0, CardState.Taken);
            Assert.AreEqual(CardState.Taken, board.GetState(0));
            Assert.AreEqual(board.Count - 1, board.RemainingCount);
            Assert.Throws<InvalidOperationException>(() => board.SetState(0, CardState.FaceDown));
            Assert.Throws<InvalidOperationException>(() => board.SetState(1, CardState.Taken));
        }

        [Test]
        public void IsValidIndex_ChecksBounds()
        {
            var board = Board.Create(BoardLayout.ForPlayers(2), new SeededRandom(2));
            Assert.IsTrue(board.IsValidIndex(0));
            Assert.IsTrue(board.IsValidIndex(15));
            Assert.IsFalse(board.IsValidIndex(-1));
            Assert.IsFalse(board.IsValidIndex(16));
        }
    }
}
