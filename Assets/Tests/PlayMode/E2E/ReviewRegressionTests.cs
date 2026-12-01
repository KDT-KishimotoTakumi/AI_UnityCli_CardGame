using System.Collections;
using CardGame.App.Tutorial;
using CardGame.Core;
using NUnit.Framework;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace CardGame.App.Tests.E2E
{
    /// <summary>reviewer の指摘（重大 1・2）の回帰テスト。</summary>
    public class ReviewRegressionTests : E2ETestBase
    {
        private IEnumerator TutorialUntilBidStep(int step)
        {
            yield return Click(UiNames.ButtonTutorial);
            yield return WaitUntil(() => App.Tutorial != null && App.Tutorial.Step == 1 && App.Tutorial.IsWaitingForPlayer);
            yield return Click(UiNames.ButtonTutorialNext);
            yield return WaitUntil(() => App.Tutorial.Step == 2 && App.Tutorial.IsWaitingForPlayer);
            yield return ClickCard(0);
            yield return WaitUntil(() => App.Tutorial.Step == step && App.Tutorial.IsWaitingForPlayer, what: "入札の手順");
            Assert.AreEqual(3, App.Controller.RequiredBid);
        }

        /// <summary>通常対戦の入札パネルで、指示額でない 1 枚でも確定できることを確かめる。</summary>
        private IEnumerator AssertNormalMatchBidIsFree()
        {
            yield return Click(UiNames.ButtonStart);
            yield return Click(UiNames.ButtonBegin);
            yield return WaitUntil(() => IsShown(UiNames.ScreenMatch));
            yield return WaitUntil(() => App.Controller.IsAwaitingHuman && App.Controller.Awaiting == Play.MatchController.AwaitMode.FirstCard
                                         || App.Controller.Awaiting == Play.MatchController.AwaitMode.Bid, 30f, "人間の操作");
            if (App.Controller.Awaiting == Play.MatchController.AwaitMode.FirstCard)
            {
                yield return ClickCard(FirstFaceDown());
            }
            yield return WaitUntil(() => IsShown(UiNames.PanelBid), 30f, "入札パネル");
            Assert.IsNull(App.Controller.RequiredBid);
            yield return Click(UiNames.ButtonBidPlus);
            Assert.IsTrue(Find(UiNames.ButtonBidConfirm).GetComponent<Button>().interactable, "通常対戦では好きな額で確定できる");
            var serial = App.Controller.AwaitSerial;
            yield return Click(UiNames.ButtonBidConfirm);
            yield return WaitForInputConsumed(serial);
        }

        [UnityTest]
        public IEnumerator QuitTutorialDuringBidStep_DoesNotLockNormalMatchBid()
        {
            yield return StartApp(timeScale: 0.05f);
            yield return TutorialUntilBidStep(3);
            yield return Click(UiNames.ButtonTutorialQuit);
            Assert.IsTrue(IsShown(UiNames.ScreenTitle));
            yield return AssertNormalMatchBidIsFree();
        }

        [UnityTest]
        public IEnumerator EscapeTutorialDuringBidStep_DoesNotLockNormalMatchBid()
        {
            yield return StartApp(timeScale: 0.05f);
            yield return TutorialUntilBidStep(3);
            yield return Tap(Key.Escape);
            Assert.IsTrue(IsShown(UiNames.ScreenTitle));
            yield return AssertNormalMatchBidIsFree();
        }

        [UnityTest]
        public IEnumerator RestartDuringPaymentAnimation_LeavesNoChipToken()
        {
            yield return StartApp(timeScale: 1f);
            var layout = new[] { 0, 1, 2, 3, 0, 1, 2, 3, 4, 5, 6, 7, 4, 5, 6, 7 };
            App.Settings.MatchFactory = config => Match.StartWith(config, Board.FromSymbols(4, 4, layout), 0);
            App.Settings.CpuFactory = (seat, rng) => new ScriptedCpu(seat.Seat) { First = v => 1, Bid = v => 0, Second = v => 9 };
            App.StartMatch(MatchConfig.Create(PlayerKind.Human, PlayerKind.Cpu));
            yield return WaitForHumanInput();
            yield return ClickCard(0);
            yield return BidByMouse(3); // 自分で落札 → 金庫へチップが動く演出
            yield return WaitUntil(() => Find("ChipToken") != null, 10f, "チップの演出");
            yield return Tap(Key.Escape);
            Assert.IsTrue(IsShown(UiNames.OverlayPause));
            yield return Click(UiNames.ButtonRestart);
            yield return WaitUntil(() => App.Controller.IsRunning);
            yield return null;
            Assert.IsNull(Find("ChipToken"), "演出の途中でやり直してもチップの駒が残らない");
            Assert.IsFalse(App.Presentation.IsAnimating);
        }

        [UnityTest]
        public IEnumerator TutorialCpu_BeyondScript_DoesNotThrow()
        {
            yield return StartApp();
            var match = TutorialScript.CreateMatch(TutorialScript.CreateConfig());
            foreach (var turn in TutorialScript.Turns)
            {
                match.FlipFirst(turn.First);
                match.SubmitBid(0, turn.PlayerBid);
                match.SubmitBid(1, turn.TeacherBid);
                match.FlipSecond(turn.Second);
                match.AdvanceTurn();
            }
            var teacher = new TutorialCpu(1);
            var first = teacher.ChooseFirst(match);
            Assert.AreEqual(CardState.FaceDown, match.GetCardState(first), "台本の後も合法な手を返す");
            Assert.IsTrue(match.FlipFirst(first).Ok);
            Assert.That(teacher.ChooseBid(match), Is.InRange(0, match.GetChips(1)));
            match.SubmitBid(0, 0);
            match.SubmitBid(1, teacher.ChooseBid(match));
            var second = teacher.ChooseSecond(match);
            Assert.IsTrue(match.FlipSecond(second).Ok);
        }
    }
}
