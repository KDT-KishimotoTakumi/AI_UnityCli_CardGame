using CardGame.Core;

namespace CardGame.Ai
{
    /// <summary>CPU の判断の抽象。製品では CpuPlayer、E2E では台本どおりのテストダブルを使う。</summary>
    public interface ICpuBrain
    {
        int Seat { get; }
        void Attach(Match match);
        void Detach(Match match);
        int ChooseFirst(IMatchView view);
        int ChooseBid(IMatchView view);
        int ChooseSecond(IMatchView view);
    }
}
