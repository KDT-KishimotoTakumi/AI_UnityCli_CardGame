using System.Collections;
using CardGame.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CardGame.App.Tests.E2E
{
    /// <summary>SC-006: 人間の操作への反応が 0.1 秒以内に画面に現れる（製品と同じ TimeScale 1 で計測）。</summary>
    public class ResponsivenessTests : E2ETestBase
    {
        private static readonly int[] Layout2 = { 0, 1, 2, 3, 0, 1, 2, 3, 4, 5, 6, 7, 4, 5, 6, 7 };

        [UnityTest]
        public IEnumerator CardClick_StartsFlipWithin100ms()
        {
            yield return StartApp(timeScale: 1f);
            App.Settings.MatchFactory = config => Match.StartWith(config, Board.FromSymbols(4, 4, Layout2), 0);
            App.StartMatch(MatchConfig.Create(PlayerKind.Human, PlayerKind.Cpu));
            yield return WaitForHumanInput();

            var card = (RectTransform)Find(UiNames.Card(3)).transform;
            yield return Click(UiNames.Card(3));
            var clickedAt = Time.realtimeSinceStartup;
            yield return WaitUntil(() => card.localScale.x < 0.999f || App.Screens.Match.IsShowingFace(3), 2f, "反転の開始");
            var elapsed = Time.realtimeSinceStartup - clickedAt;
            Assert.Less(elapsed, 0.1f, $"反応まで {elapsed * 1000f:F0} ms");
        }

        [UnityTest]
        public IEnumerator BidButton_UpdatesAmountWithin100ms()
        {
            yield return StartApp(timeScale: 1f);
            App.Settings.MatchFactory = config => Match.StartWith(config, Board.FromSymbols(4, 4, Layout2), 0);
            App.StartMatch(MatchConfig.Create(PlayerKind.Human, PlayerKind.Cpu));
            yield return WaitForHumanInput();
            yield return ClickCard(0);
            yield return WaitUntil(() => IsShown(UiNames.PanelBid), 5f);
            yield return Click(UiNames.ButtonBidPlus);
            var clickedAt = Time.realtimeSinceStartup;
            yield return WaitUntil(() => TextOf(UiNames.PanelBidAmount) == "1", 2f);
            Assert.Less(Time.realtimeSinceStartup - clickedAt, 0.1f);
        }
    }
}
