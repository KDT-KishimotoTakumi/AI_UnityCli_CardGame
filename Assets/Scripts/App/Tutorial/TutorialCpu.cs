using System;
using CardGame.Ai;
using CardGame.Core;

namespace CardGame.App.Tutorial
{
    /// <summary>練習試合の「先生」。台本どおりに 1 枚目・入札・2 枚目を選ぶ。</summary>
    public sealed class TutorialCpu : ICpuBrain
    {
        public int Seat { get; }

        public TutorialCpu(int seat)
        {
            Seat = seat;
        }

        public void Attach(Match match) { }
        public void Detach(Match match) { }

        public int ChooseFirst(IMatchView view) => Turn(view).First;

        public int ChooseBid(IMatchView view) => Math.Min(view.GetChips(Seat), Turn(view).TeacherBid);

        public int ChooseSecond(IMatchView view) => Turn(view).Second;

        /// <summary>台本の範囲外（長いフレームで練習の後に進んだ場合）は、残っている裏向きカードで合法な手を返す。</summary>
        private static TutorialTurn Turn(IMatchView view)
        {
            var index = view.CurrentTurn.Number - 1;
            if (index < TutorialScript.Turns.Length)
            {
                return TutorialScript.Turns[index];
            }
            var pick = System.Linq.Enumerable.First(System.Linq.Enumerable.Range(0, view.CardCount),
                i => view.GetCardState(i) == CardState.FaceDown && i != view.FirstCard);
            return new TutorialTurn(view.CurrentPlayer, pick, 0, 0, pick, false);
        }
    }
}
