using System.Collections;
using CardGame.Core;

namespace CardGame.App.Play
{
    /// <summary>出来事の見せ方（アニメーション・効果音）。MatchController は完了まで待ってから次へ進む。</summary>
    public interface IPresentation
    {
        bool IsAnimating { get; }
        IEnumerator Reveal(MatchScreen screen, int cardIndex, int symbol);
        IEnumerator Payment(MatchScreen screen, IMatchView view);
        IEnumerator Take(MatchScreen screen, int first, int second);
        IEnumerator FlipBack(MatchScreen screen, int first, int second);

        /// <summary>利息を配る演出（002）。</summary>
        IEnumerator Interest(MatchScreen screen, int playerCount);
    }
}
