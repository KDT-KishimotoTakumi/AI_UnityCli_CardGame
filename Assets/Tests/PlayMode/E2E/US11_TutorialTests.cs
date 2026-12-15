using System.Collections;
using CardGame.App.Tutorial;
using CardGame.Core;
using NUnit.Framework;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace CardGame.App.Tests.E2E
{
    /// <summary>003: チュートリアル（US11・US12）。</summary>
    public class US11_TutorialTests : E2ETestBase
    {
        private TutorialController Tutorial => App.Tutorial;

        private IEnumerator OpenTutorial()
        {
            yield return StartApp(timeScale: 0.05f);
            Assert.AreEqual("あそびかた", TextOf(UiNames.ButtonTutorial));
            yield return Click(UiNames.ButtonTutorial);
            yield return WaitUntil(() => IsShown(UiNames.PanelTutorial), what: "説明パネル");
        }

        private IEnumerator WaitStep(int step)
        {
            yield return WaitUntil(() => Tutorial != null && Tutorial.Step == step && Tutorial.IsWaitingForPlayer, what: "手順 " + step);
        }

        private bool NextShown => IsShown(UiNames.ButtonTutorialNext);

        private IEnumerator Next(int step)
        {
            yield return WaitStep(step);
            Assert.IsTrue(NextShown, $"手順 {step} は説明だけ");
            Assert.IsTrue(App.Clock.Paused, "説明中は試合が止まる（FR-204）");
            yield return Click(UiNames.ButtonTutorialNext);
        }

        private IEnumerator FlipGuided(int step, int card)
        {
            yield return WaitStep(step);
            Assert.IsFalse(NextShown);
            Assert.IsTrue(IsShown(UiNames.TutorialHighlight(card)), $"カード {card} が光る（FR-205）");
            // 光っていないカードは押しても何も起きない
            var other = card == 15 ? 14 : 15;
            var stateBefore = View.GetCardState(other);
            yield return ClickCard(other);
            Assert.AreEqual(stateBefore, View.GetCardState(other));
            yield return ClickCard(card);
        }

        private IEnumerator BidGuided(int step, int amount)
        {
            yield return WaitStep(step);
            yield return WaitUntil(() => IsShown(UiNames.PanelBid), what: "入札パネル");
            var confirm = Find(UiNames.ButtonBidConfirm).GetComponent<Button>();
            if (amount > 0)
            {
                Assert.IsFalse(confirm.interactable, "指示と違う額（0）では確定できない（FR-206）");
            }
            yield return BidByMouse(amount);
        }

        [UnityTest]
        public IEnumerator MouseWalkthrough()
        {
            yield return OpenTutorial();
            StringAssert.Contains($"1 / {TutorialScript.StepCount}", TextOf(UiNames.LabelTutorialStep));
            StringAssert.Contains("得点", TextOf(UiNames.LabelTutorial));

            yield return Next(1);                         // 目的と得点
            yield return FlipGuided(2, 0);                // 1 枚目
            yield return BidGuided(3, 3);                 // 3 枚で入札
            yield return Next(4);                         // 入札結果と支払い
            Assert.AreEqual(7, View.GetChips(0), "3 枚は場へ消える（004）");
            Assert.AreEqual(10, View.GetChips(1));
            yield return FlipGuided(5, 4);                // 2 枚目 → ペア
            yield return Next(6);                         // ペア獲得、次は先生
            Assert.AreEqual(1, View.GetPairs(0));
            yield return BidGuided(7, 0);                 // 先生の手番で 0 入札
            yield return Next(8);                         // 先生の支払いと利息
            Assert.AreEqual(10 - 2 + 1, View.GetChips(1));
            Assert.AreEqual(1, View.History[1].InterestPaid);
            yield return FlipGuided(9, 3);                // 1 枚目
            yield return BidGuided(10, 5);                // 5 枚で入札
            yield return FlipGuided(11, 7);               // ペア
            yield return Next(12);                        // ペアと履歴
            Assert.AreEqual(2, View.GetPairs(0));
            Assert.AreEqual(10 - 3 + 1 - 5, View.GetChips(0));
            StringAssert.Contains("#3", TextOf(UiNames.LabelHistory));

            // 完了画面（FR-207）
            yield return WaitStep(13);
            Assert.IsTrue(IsShown(UiNames.ButtonTutorialToTitle));
            Assert.IsTrue(IsShown(UiNames.ButtonTutorialPlay));
            yield return Click(UiNames.ButtonTutorialPlay);
            Assert.IsTrue(IsShown(UiNames.ScreenSetup), "対戦をはじめる → 席の設定");
            Assert.IsNull(App.Tutorial);
        }

        [UnityTest]
        public IEnumerator KeyboardWalkthrough()
        {
            yield return StartApp(timeScale: 0.05f);
            // タイトル: ↓ で「あそびかた」へ移って Enter
            yield return Tap(Key.DownArrow);
            Assert.AreEqual(UiNames.ButtonTutorial, EventSystem.current.currentSelectedGameObject.name);
            yield return Tap(Key.Enter);
            yield return WaitUntil(() => IsShown(UiNames.PanelTutorial));

            var guard = 0;
            while (Tutorial != null && Tutorial.Step < TutorialScript.StepCount && guard++ < 200)
            {
                yield return WaitUntil(() => Tutorial.IsWaitingForPlayer && (NextShown || App.Controller.IsAwaitingHuman), 20f, "手順の待ち");
                if (NextShown)
                {
                    Assert.AreEqual(UiNames.ButtonTutorialNext, EventSystem.current.currentSelectedGameObject.name);
                    var step = Tutorial.Step;
                    yield return Tap(Key.Enter);
                    yield return WaitUntil(() => Tutorial.Step != step, what: "次の手順へ");
                    continue;
                }
                var serial = App.Controller.AwaitSerial;
                if (App.Controller.Awaiting == Play.MatchController.AwaitMode.Bid)
                {
                    while (int.Parse(TextOf(UiNames.PanelBidAmount)) < App.Controller.RequiredBid)
                    {
                        yield return Tap(Key.UpArrow);
                    }
                }
                // カードの手順では、選べるのは光っているカードだけなので最初から選択されている
                yield return Tap(Key.Enter);
                yield return WaitForInputConsumed(serial);
            }
            yield return WaitStep(TutorialScript.StepCount);
            Assert.AreEqual(13, View.GetChips(0));
            Assert.AreEqual(UiNames.ButtonTutorialToTitle, EventSystem.current.currentSelectedGameObject.name);
            yield return Tap(Key.Enter);
            Assert.IsTrue(IsShown(UiNames.ScreenTitle));
        }

        [UnityTest]
        public IEnumerator QuitButton_ReturnsToTitle()
        {
            yield return OpenTutorial();
            yield return Next(1);
            yield return WaitStep(2);
            yield return Click(UiNames.ButtonTutorialQuit);
            Assert.IsTrue(IsShown(UiNames.ScreenTitle));
            Assert.IsFalse(IsShown(UiNames.PanelTutorial));
            Assert.IsNull(App.Tutorial);
            Assert.IsFalse(App.Clock.Paused);
        }

        [UnityTest]
        public IEnumerator EscapeQuits_WithoutPauseMenu()
        {
            yield return OpenTutorial();
            yield return WaitStep(1);
            yield return Tap(Key.Escape);
            Assert.IsTrue(IsShown(UiNames.ScreenTitle));
            Assert.IsFalse(IsShown(UiNames.OverlayPause));
            Assert.IsNull(App.Tutorial);
        }
    }
}
