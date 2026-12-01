using System;
using System.Collections.Generic;
using System.Linq;

namespace CardGame.Core
{
    public enum PlayerKind { Human, Cpu }

    public enum CpuDifficulty { Weak, Normal, Strong }

    /// <summary>席の設定（data-model.md SeatConfig）。</summary>
    public sealed class SeatConfig
    {
        public int Seat { get; }
        public string Name { get; }
        public PlayerKind Kind { get; }
        public CpuDifficulty Difficulty { get; }

        public SeatConfig(int seat, string name, PlayerKind kind, CpuDifficulty difficulty = CpuDifficulty.Normal)
        {
            if (seat < 0 || seat >= BoardLayout.MaxPlayers)
            {
                throw new ArgumentOutOfRangeException(nameof(seat));
            }
            Seat = seat;
            Name = name;
            Kind = kind;
            Difficulty = difficulty;
        }

        public static string DefaultName(int seat) => $"プレイヤー{seat + 1}";

        /// <summary>空欄（空白のみを含む）なら「プレイヤーN」。前後の空白は取り除く。</summary>
        public string DisplayName => string.IsNullOrWhiteSpace(Name) ? DefaultName(Seat) : Name.Trim();
    }

    /// <summary>試合設定（data-model.md MatchConfig）。</summary>
    public sealed class MatchConfig
    {
        public IReadOnlyList<SeatConfig> Seats { get; }
        public int InitialChips { get; }
        public int PairPoint { get; }

        /// <summary>全員の手番が 1 周するごとに配る利息（002 FR-104）。</summary>
        public int InterestPerRound { get; }

        /// <summary>このペアを取ると金庫の中身を総取りできる図柄（002 FR-102）。</summary>
        public SymbolShape JackpotShape { get; }

        public int PlayerCount => Seats.Count;
        public int HumanCount => Seats.Count(s => s.Kind == PlayerKind.Human);

        public MatchConfig(IReadOnlyList<SeatConfig> seats, int initialChips = 10, int pairPoint = 10,
            int interestPerRound = 1, SymbolShape jackpotShape = SymbolShape.Safe)
        {
            if (interestPerRound < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(interestPerRound));
            }
            InterestPerRound = interestPerRound;
            JackpotShape = jackpotShape;
            if (seats == null)
            {
                throw new ArgumentNullException(nameof(seats));
            }
            if (seats.Count < BoardLayout.MinPlayers || seats.Count > BoardLayout.MaxPlayers)
            {
                throw new ArgumentException("席は 2〜4", nameof(seats));
            }
            for (var i = 0; i < seats.Count; i++)
            {
                if (seats[i] == null || seats[i].Seat != i)
                {
                    throw new ArgumentException("席番号は並び順と一致しなければならない", nameof(seats));
                }
            }
            if (initialChips < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(initialChips));
            }
            if (pairPoint <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(pairPoint));
            }
            Seats = seats.ToList();
            InitialChips = initialChips;
            PairPoint = pairPoint;
        }

        /// <summary>種別だけを並べて既定名・CPU「ふつう」の設定を作る。</summary>
        public static MatchConfig Create(params PlayerKind[] kinds)
        {
            if (kinds == null || kinds.Length < BoardLayout.MinPlayers || kinds.Length > BoardLayout.MaxPlayers)
            {
                throw new ArgumentException("席は 2〜4", nameof(kinds));
            }
            return new MatchConfig(kinds.Select((k, i) => new SeatConfig(i, null, k)).ToList());
        }
    }
}
