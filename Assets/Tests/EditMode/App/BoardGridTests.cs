using CardGame.App.Play;
using NUnit.Framework;
using UnityEngine;

namespace CardGame.App.Tests
{
    public class BoardGridTests
    {
        [TestCase(4, 4)]
        [TestCase(4, 5)]
        [TestCase(4, 6)]
        public void Cells_FitInsideArea_WithoutOverlap(int rows, int columns)
        {
            var area = new Vector2(1180, 880);
            var grid = BoardGrid.Compute(area, rows, columns);
            Assert.AreEqual(rows * columns, grid.Positions.Length);
            Assert.That(grid.CardSize.x / grid.CardSize.y, Is.EqualTo(0.75f).Within(0.01f));
            var half = area / 2f;
            for (var i = 0; i < grid.Positions.Length; i++)
            {
                var p = grid.Positions[i];
                Assert.LessOrEqual(Mathf.Abs(p.x) + grid.CardSize.x / 2f, half.x + 0.01f, "横に収まる");
                Assert.LessOrEqual(Mathf.Abs(p.y) + grid.CardSize.y / 2f, half.y + 0.01f, "縦に収まる");
            }
            // 隣同士が重ならない
            var right = grid.Positions[1] - grid.Positions[0];
            Assert.GreaterOrEqual(right.x, grid.CardSize.x);
            var down = grid.Positions[0] - grid.Positions[columns];
            Assert.GreaterOrEqual(down.y, grid.CardSize.y);
        }

        [Test]
        public void IndexIsRowMajor_TopLeftFirst()
        {
            var grid = BoardGrid.Compute(new Vector2(800, 800), 2, 2);
            Assert.Less(grid.Positions[0].x, grid.Positions[1].x);
            Assert.Greater(grid.Positions[0].y, grid.Positions[2].y);
        }

        [Test]
        public void InvalidSize_Throws()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => BoardGrid.Compute(new Vector2(100, 100), 0, 4));
        }
    }
}
