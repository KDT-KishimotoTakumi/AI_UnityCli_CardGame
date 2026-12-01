using System;
using CardGame.Ai;
using CardGame.Core;

namespace CardGame.App.Tests.E2E
{
    /// <summary>E2E 用の台本どおりに動く CPU（相手の判断だけを固定するテストダブル）。</summary>
    public sealed class ScriptedCpu : ICpuBrain
    {
        public int Seat { get; }
        public Func<IMatchView, int> First { get; set; }
        public Func<IMatchView, int> Bid { get; set; }
        public Func<IMatchView, int> Second { get; set; }

        public ScriptedCpu(int seat)
        {
            Seat = seat;
        }

        public void Attach(Match match) { }
        public void Detach(Match match) { }
        public int ChooseFirst(IMatchView view) => First(view);
        public int ChooseBid(IMatchView view) => Bid(view);
        public int ChooseSecond(IMatchView view) => Second(view);
    }
}
