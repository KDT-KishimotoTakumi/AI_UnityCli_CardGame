using System;

namespace CardGame.Core
{
    /// <summary>人数ごとの盤面の大きさとペア数（data-model.md BoardLayout）。</summary>
    public readonly struct BoardLayout
    {
        public const int MinPlayers = 2;
        public const int MaxPlayers = 4;

        public int Rows { get; }
        public int Columns { get; }
        public int Pairs { get; }

        public BoardLayout(int rows, int columns)
        {
            if (rows <= 0 || columns <= 0 || rows * columns % 2 != 0)
            {
                throw new ArgumentOutOfRangeException(nameof(rows), "盤面の枚数は正の偶数でなければならない");
            }
            Rows = rows;
            Columns = columns;
            Pairs = rows * columns / 2;
        }

        public static BoardLayout ForPlayers(int playerCount)
        {
            switch (playerCount)
            {
                case 2: return new BoardLayout(4, 4);
                case 3: return new BoardLayout(4, 5);
                case 4: return new BoardLayout(4, 6);
                default: throw new ArgumentOutOfRangeException(nameof(playerCount), "人数は 2〜4 人");
            }
        }
    }
}
