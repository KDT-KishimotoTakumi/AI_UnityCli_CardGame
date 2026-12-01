using System;
using System.Linq;

namespace CardGame.Core
{
    public enum CardState { FaceDown, FaceUp, Taken }

    /// <summary>盤面（data-model.md Card / Board）。絵柄は Core の内部だけが読める。</summary>
    public sealed class Board
    {
        private readonly Symbol[] _symbols;
        private readonly CardState[] _states;

        public int Rows { get; }
        public int Columns { get; }
        public int Count => _symbols.Length;
        public int RemainingCount { get; private set; }

        private Board(int rows, int columns, Symbol[] symbols)
        {
            Rows = rows;
            Columns = columns;
            _symbols = symbols;
            _states = new CardState[symbols.Length];
            RemainingCount = symbols.Length;
        }

        /// <summary>レイアウトに合わせて絵柄 0..Pairs-1 を2枚ずつ用意し、Fisher–Yates でシャッフルする。</summary>
        public static Board Create(BoardLayout layout, IRandom random)
        {
            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }
            var symbols = Enumerable.Range(0, layout.Pairs)
                .SelectMany(id => new[] { new Symbol(id), new Symbol(id) })
                .ToArray();
            for (var i = symbols.Length - 1; i > 0; i--)
            {
                var j = random.Next(i + 1);
                (symbols[i], symbols[j]) = (symbols[j], symbols[i]);
            }
            return new Board(layout.Rows, layout.Columns, symbols);
        }

        /// <summary>指定した並びで盤面を作る（テスト・再現用）。各絵柄はちょうど2枚でなければならない。</summary>
        public static Board FromSymbols(int rows, int columns, int[] symbolIds)
        {
            if (symbolIds == null)
            {
                throw new ArgumentNullException(nameof(symbolIds));
            }
            var layout = new BoardLayout(rows, columns);
            if (symbolIds.Length != rows * columns)
            {
                throw new ArgumentException("枚数が盤面の大きさと一致しない", nameof(symbolIds));
            }
            if (symbolIds.GroupBy(id => id).Any(g => g.Count() != 2) || symbolIds.Distinct().Count() != layout.Pairs)
            {
                throw new ArgumentException("各絵柄はちょうど2枚でなければならない", nameof(symbolIds));
            }
            return new Board(rows, columns, symbolIds.Select(id => new Symbol(id)).ToArray());
        }

        public bool IsValidIndex(int index) => index >= 0 && index < _symbols.Length;

        public Symbol GetSymbol(int index) => _symbols[index];

        public CardState GetState(int index) => _states[index];

        /// <summary>状態遷移: FaceDown⇄FaceUp、FaceUp→Taken。Taken からは戻らない。</summary>
        public void SetState(int index, CardState next)
        {
            var current = _states[index];
            var allowed =
                (current == CardState.FaceDown && next == CardState.FaceUp) ||
                (current == CardState.FaceUp && (next == CardState.FaceDown || next == CardState.Taken));
            if (!allowed)
            {
                throw new InvalidOperationException($"{current} から {next} には遷移できない");
            }
            _states[index] = next;
            if (next == CardState.Taken)
            {
                RemainingCount--;
            }
        }
    }
}
