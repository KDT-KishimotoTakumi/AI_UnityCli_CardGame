using System.Collections;
using CardGame.Core;
using NUnit.Framework;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace CardGame.App.Tests.E2E
{
    /// <summary>US3: 複数の人間が1台の PC で秘密に入札する（受け入れシナリオ 1〜5）。</summary>
    public class US3_BlindfoldTests : E2ETestBase
    {
        private static readonly int[] Layout2 = { 0, 1, 2, 3, 0, 1, 2, 3, 4, 5, 6, 7, 4, 5, 6, 7 };

        private IEnumerator StartTwoHumans()
        {
            yield return StartApp();
            App.Settings.MatchFactory = config => Match.StartWith(config, Board.FromSymbols(4, 4, Layout2), 0);
            App.StartMatch(new MatchConfig(new[]
            {
                new SeatConfig(0, "あき", PlayerKind.Human),
                new SeatConfig(1, "はる", PlayerKind.Human),
            }));
            yield return WaitUntil(() => IsShown(UiNames.ScreenMatch));
        }

        [UnityTest]
        public IEnumerator Scenarios1to5_BlindfoldBetweenHumanBids()
        {
            yield return StartTwoHumans();
            yield return WaitForHumanInput();
            yield return ClickCard(0);

            // US3-1: 手番（あき）から。目隠し画面に名前と「準備OK」だけ
            yield return WaitUntil(() => IsShown(UiNames.OverlayBlindfold), what: "目隠し（あき）");
            StringAssert.Contains("あきさんの入札です", TextOf(UiNames.LabelBlindfold));
            StringAssert.Contains("他の人は見ないでください", TextOf(UiNames.LabelBlindfold));
            Assert.IsTrue(IsShown(UiNames.ButtonReady));
            AssertBlindfoldHidesEverything();
            Assert.IsFalse(IsShown(UiNames.PanelBid), "目隠し中は入札パネルを出さない");

            // US3-2: 準備OK → あきの入力画面
            yield return Click(UiNames.ButtonReady);
            yield return WaitUntil(() => IsShown(UiNames.PanelBid));
            Assert.IsFalse(IsShown(UiNames.OverlayBlindfold));
            StringAssert.Contains("あき", TextOf(UiNames.PanelBidTitle));
            yield return BidByMouse(4);

            // US3-3: 次の人（はる）の前に再び目隠し
            yield return WaitUntil(() => IsShown(UiNames.OverlayBlindfold), what: "目隠し（はる）");
            StringAssert.Contains("はるさんの入札です", TextOf(UiNames.LabelBlindfold));
            yield return Click(UiNames.ButtonReady);
            yield return WaitUntil(() => IsShown(UiNames.PanelBid));
            StringAssert.Contains("はる", TextOf(UiNames.PanelBidTitle));
            Assert.AreEqual("0", TextOf(UiNames.PanelBidAmount), "前の人の入札額は表示しない");
            Assert.IsFalse(IsShown(UiNames.PanelReveal), "公開前に結果を出さない");
            Assert.IsTrue(View.RevealedBids.Count == 0);

            // US3-5: 全員そろったら同時に公開
            yield return BidByMouse(2);
            yield return WaitUntil(() => IsShown(UiNames.PanelReveal), what: "公開");
            StringAssert.Contains("4", TextOf(UiNames.RevealBid(1)));
            StringAssert.Contains("2", TextOf(UiNames.RevealBid(2)));
        }

        [UnityTest]
        public IEnumerator Scenario4_SingleHumanHasNoBlindfold()
        {
            yield return StartApp();
            App.Settings.MatchFactory = config => Match.StartWith(config, Board.FromSymbols(4, 4, Layout2), 0);
            App.StartMatch(MatchConfig.Create(PlayerKind.Human, PlayerKind.Cpu));
            yield return WaitForHumanInput();
            yield return ClickCard(0);
            yield return WaitUntil(() => IsShown(UiNames.PanelBid), what: "入札パネル");
            Assert.IsFalse(IsShown(UiNames.OverlayBlindfold));
        }

        private void AssertBlindfoldHidesEverything()
        {
            var overlay = Find(UiNames.OverlayBlindfold);
            var image = overlay.GetComponent<Image>();
            Assert.AreEqual(1f, image.color.a, 0.001f, "不透明で盤面を隠す");
            Assert.IsTrue(image.raycastTarget, "背後の操作を受け付けない");
            var rt = (UnityEngine.RectTransform)overlay.transform;
            Assert.AreEqual(UnityEngine.Vector2.zero, rt.anchorMin);
            Assert.AreEqual(UnityEngine.Vector2.one, rt.anchorMax);
            Assert.AreEqual(overlay.transform.parent.childCount - 1, overlay.transform.GetSiblingIndex(), "最前面");
        }
    }
}
