using System;
using System.Collections.Generic;
using CardGame.Core;

namespace CardGame.Ai.Tests
{
    /// <summary>CPU 同士の試合を最後まで進めるテスト用ヘルパー。ルール違反があれば例外にする。</summary>
    public static class MatchSimulator
    {
        public static MatchResult Play(Match match, IReadOnlyDictionary<int, ICpuBrain> brains, int maxSteps = 10000)
        {
            foreach (var brain in brains.Values)
            {
                brain.Attach(match);
            }
            var steps = 0;
            while (match.Phase != MatchPhase.Finished)
            {
                if (steps++ > maxSteps)
                {
                    throw new InvalidOperationException("試合が終わらない");
                }
                switch (match.Phase)
                {
                    case MatchPhase.SelectingFirst:
                        Require(match.FlipFirst(brains[match.CurrentPlayer].ChooseFirst(match)));
                        break;
                    case MatchPhase.Bidding:
                        for (var s = 0; s < match.PlayerCount; s++)
                        {
                            var bid = brains[s].ChooseBid(match);
                            if (bid < 0 || bid > match.GetChips(s))
                            {
                                throw new InvalidOperationException($"範囲外の入札: 席{s} {bid}");
                            }
                            Require(match.SubmitBid(s, bid));
                        }
                        break;
                    case MatchPhase.SelectingSecond:
                        Require(match.FlipSecond(brains[match.Winner.Value].ChooseSecond(match)));
                        break;
                    case MatchPhase.TurnResolved:
                        Require(match.AdvanceTurn());
                        break;
                }
            }
            foreach (var brain in brains.Values)
            {
                brain.Detach(match);
            }
            return match.GetResult();
        }

        private static void Require(ActionResult r)
        {
            if (!r.Ok)
            {
                throw new InvalidOperationException("ルール違反: " + r);
            }
        }
    }
}
