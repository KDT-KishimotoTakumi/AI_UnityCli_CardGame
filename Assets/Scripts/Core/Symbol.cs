using System;

namespace CardGame.Core
{
    /// <summary>絵柄の図柄（銀行にちなんだモチーフ）。</summary>
    public enum SymbolShape { Coin, GoldBar, MoneyBag, Safe, BankBuilding, Banknote }

    /// <summary>絵柄の色。紺は縞模様も付けて、色以外でも区別できるようにする。</summary>
    public enum SymbolColor { Gold, Navy }

    /// <summary>カードの絵柄。Id 0〜11 を「図柄 × 色」に対応させる（data-model.md Symbol）。</summary>
    public readonly struct Symbol : IEquatable<Symbol>
    {
        public const int ShapeCount = 6;
        public const int Count = 12;

        public int Id { get; }

        public Symbol(int id)
        {
            if (id < 0 || id >= Count)
            {
                throw new ArgumentOutOfRangeException(nameof(id));
            }
            Id = id;
        }

        public SymbolShape Shape => (SymbolShape)(Id % ShapeCount);
        public SymbolColor Color => (SymbolColor)(Id / ShapeCount);

        public bool Equals(Symbol other) => Id == other.Id;
        public override bool Equals(object obj) => obj is Symbol other && Equals(other);
        public override int GetHashCode() => Id;
        public override string ToString() => $"Symbol({Id})";
        public static bool operator ==(Symbol a, Symbol b) => a.Equals(b);
        public static bool operator !=(Symbol a, Symbol b) => !a.Equals(b);
    }
}
