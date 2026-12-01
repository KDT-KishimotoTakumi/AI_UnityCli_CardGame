using System;
using UnityEngine;

namespace CardGame.App.Play
{
    /// <summary>盤面エリア内のカードの大きさと位置（行優先、左上が 0）を計算する。</summary>
    public readonly struct BoardGrid
    {
        public const float CardAspect = 0.75f; // 幅 / 高さ
        private const float Fill = 0.9f;

        public Vector2 CardSize { get; }
        public Vector2[] Positions { get; }

        private BoardGrid(Vector2 cardSize, Vector2[] positions)
        {
            CardSize = cardSize;
            Positions = positions;
        }

        public static BoardGrid Compute(Vector2 area, int rows, int columns)
        {
            if (rows <= 0 || columns <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(rows));
            }
            var cellW = area.x / columns;
            var cellH = area.y / rows;
            var cardH = Mathf.Min(cellH * Fill, cellW * Fill / CardAspect);
            var cardW = cardH * CardAspect;
            var positions = new Vector2[rows * columns];
            for (var r = 0; r < rows; r++)
            {
                for (var c = 0; c < columns; c++)
                {
                    var x = (c - (columns - 1) / 2f) * cellW;
                    var y = ((rows - 1) / 2f - r) * cellH;
                    positions[r * columns + c] = new Vector2(x, y);
                }
            }
            return new BoardGrid(new Vector2(cardW, cardH), positions);
        }
    }
}
