using System;
using System.Collections.Generic;
using System.Linq;

namespace CardGame.Core
{
    /// <summary>得点計算の入力。</summary>
    public readonly struct PlayerStanding
    {
        public int Seat { get; }
        public string Name { get; }
        public int Pairs { get; }
        public int Chips { get; }

        /// <summary>取った金庫のペアの数（同点の決着用）。</summary>
        public int SafePairs { get; }

        /// <summary>最後にペアを取ったターン番号（なければ 0。同点の決着用）。</summary>
        public int LastPairTurn { get; }

        public PlayerStanding(int seat, string name, int pairs, int chips, int safePairs = 0, int lastPairTurn = 0)
        {
            Seat = seat;
            Name = name;
            Pairs = pairs;
            Chips = chips;
            SafePairs = safePairs;
            LastPairTurn = lastPairTurn;
        }
    }

    /// <summary>結果の1行（data-model.md MatchResult.ResultEntry）。</summary>
    public sealed class ResultEntry
    {
        public int Seat { get; }
        public string Name { get; }
        public int Pairs { get; }
        public int Chips { get; }
        public int Score { get; }
        public int Rank { get; }
        public int SafePairs { get; }
        public int LastPairTurn { get; }

        public ResultEntry(int seat, string name, int pairs, int chips, int score, int rank, int safePairs = 0, int lastPairTurn = 0)
        {
            Seat = seat;
            Name = name;
            Pairs = pairs;
            Chips = chips;
            Score = score;
            Rank = rank;
            SafePairs = safePairs;
            LastPairTurn = lastPairTurn;
        }
    }

    public sealed class MatchResult
    {
        public IReadOnlyList<ResultEntry> Entries { get; }
        public IReadOnlyList<ResultEntry> Winners => Entries.Where(e => e.Rank == 1).ToList();

        public MatchResult(IReadOnlyList<ResultEntry> entries)
        {
            Entries = entries;
        }
    }

    public static class Scoring
    {
        /// <summary>
        /// 得点 = ペア数×pairPoint＋チップ。得点 → ペア数 → 金庫のペア数 → 最後にペアを取ったターン（遅いほど上）の順。
        /// すべて同じなら同順位（1,1,3）。
        /// </summary>
        public static MatchResult Rank(IReadOnlyList<PlayerStanding> players, int pairPoint)
        {
            if (players == null)
            {
                throw new ArgumentNullException(nameof(players));
            }
            if (players.Count == 0)
            {
                throw new ArgumentException("プレイヤーがいない", nameof(players));
            }

            var ordered = players
                .Select(p => new { p, score = p.Pairs * pairPoint + p.Chips })
                .OrderByDescending(x => x.score)
                .ThenByDescending(x => x.p.Pairs)
                .ThenByDescending(x => x.p.SafePairs)
                .ThenByDescending(x => x.p.LastPairTurn)
                .ThenBy(x => x.p.Seat)
                .ToList();

            var entries = new List<ResultEntry>(ordered.Count);
            for (var i = 0; i < ordered.Count; i++)
            {
                var x = ordered[i];
                var rank = i + 1;
                if (i > 0)
                {
                    var prev = entries[i - 1];
                    if (prev.Score == x.score && prev.Pairs == x.p.Pairs
                        && prev.SafePairs == x.p.SafePairs && prev.LastPairTurn == x.p.LastPairTurn)
                    {
                        rank = prev.Rank;
                    }
                }
                entries.Add(new ResultEntry(x.p.Seat, x.p.Name, x.p.Pairs, x.p.Chips, x.score, rank, x.p.SafePairs, x.p.LastPairTurn));
            }
            return new MatchResult(entries);
        }
    }
}
