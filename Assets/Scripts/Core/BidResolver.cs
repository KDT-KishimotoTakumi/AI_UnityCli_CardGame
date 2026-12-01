using System;
using System.Collections.Generic;

namespace CardGame.Core
{
    /// <summary>入札の解決結果（data-model.md BidResolution）。PaidTo が null なら銀行。</summary>
    public readonly struct BidResolution
    {
        public int Winner { get; }
        public int Price { get; }
        public int? PaidTo { get; }

        public BidResolution(int winner, int price, int? paidTo)
        {
            Winner = winner;
            Price = price;
            PaidTo = paidTo;
        }
    }

    public static class BidResolver
    {
        /// <summary>
        /// 最高額の入札者を落札者とする。同額なら手番の人から席順に数えて最も近い人。
        /// 全員 0 なら手番の人が支払い 0 で落札する。
        /// </summary>
        public static BidResolution Resolve(int turnPlayer, IReadOnlyList<int> bids)
        {
            if (bids == null)
            {
                throw new ArgumentNullException(nameof(bids));
            }
            var n = bids.Count;
            if (n < BoardLayout.MinPlayers)
            {
                throw new ArgumentException("入札は2人以上", nameof(bids));
            }
            if (turnPlayer < 0 || turnPlayer >= n)
            {
                throw new ArgumentOutOfRangeException(nameof(turnPlayer));
            }

            var max = 0;
            for (var i = 0; i < n; i++)
            {
                if (bids[i] < 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(bids), "入札額は 0 以上");
                }
                max = Math.Max(max, bids[i]);
            }

            var winner = turnPlayer;
            for (var offset = 0; offset < n; offset++)
            {
                var seat = (turnPlayer + offset) % n;
                if (bids[seat] == max)
                {
                    winner = seat;
                    break;
                }
            }

            int? paidTo = winner == turnPlayer ? (int?)null : turnPlayer;
            return new BidResolution(winner, max, paidTo);
        }
    }
}
