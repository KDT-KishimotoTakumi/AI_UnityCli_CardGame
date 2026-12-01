using System.Collections;
using CardGame.Core;
using NUnit.Framework;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace CardGame.App.Tests.E2E
{
    /// <summary>US5: Esc でポーズし、再開・やり直し・タイトルへ（受け入れシナリオ 5〜8）。</summary>
    public class US5_PauseTests : E2ETestBase
    {
        private IEnumerator StartCpuMatch()
        {
            yield return StartApp(timeScale: 0.05f);
            App.StartMatch(MatchConfig.Create(PlayerKind.Cpu, PlayerKind.Cpu, PlayerKind.Cpu));
            yield return WaitUntil(() => IsShown(UiNames.ScreenMatch));
            yield return WaitUntil(() => View.CardCount > 0 && App.Controller.IsRunning);
        }

        private string Snapshot() => $"{View.Phase}/{View.CurrentPlayer}/{View.RemainingCount}/{View.FirstCard}/{App.Clock.Now:F4}";

        [UnityTest]
        public IEnumerator Scenario5and6_PauseStopsProgress_ResumeContinues()
        {
            yield return StartCpuMatch();
            yield return Tap(Key.Escape);
            Assert.IsTrue(IsShown(UiNames.OverlayPause), "Esc でポーズメニュー");
            Assert.IsTrue(App.Clock.Paused);
            var before = Snapshot();
            for (var i = 0; i < 60; i++)
            {
                yield return null;
            }
            Assert.AreEqual(before, Snapshot(), "ポーズ中は CPU も時計も止まる");

            yield return Click(UiNames.ButtonResume);
            Assert.IsFalse(IsShown(UiNames.OverlayPause));
            Assert.IsFalse(App.Clock.Paused);
            yield return WaitUntil(() => Snapshot() != before, what: "再開後に進む");

            // Esc でもう一度開いて Esc で閉じる
            yield return Tap(Key.Escape);
            Assert.IsTrue(IsShown(UiNames.OverlayPause));
            yield return Tap(Key.Escape);
            Assert.IsFalse(IsShown(UiNames.OverlayPause));
            Assert.IsFalse(App.Clock.Paused);
        }

        [UnityTest]
        public IEnumerator Scenario7_RestartStartsNewMatchWithSameSeats()
        {
            yield return StartCpuMatch();
            var previous = View;
            yield return Tap(Key.Escape);
            yield return Click(UiNames.ButtonRestart);
            yield return WaitUntil(() => App.Controller.IsRunning);
            Assert.AreNotSame(previous, View);
            Assert.AreEqual(3, View.PlayerCount);
            Assert.AreEqual(View.CardCount, View.RemainingCount);
            Assert.IsFalse(IsShown(UiNames.OverlayPause));
            Assert.IsFalse(App.Clock.Paused);
        }

        [UnityTest]
        public IEnumerator Scenario8_ToTitleRequiresConfirmation()
        {
            yield return StartCpuMatch();
            yield return Tap(Key.Escape);
            yield return Click(UiNames.ButtonToTitle);
            Assert.IsTrue(IsShown(UiNames.OverlayConfirm), "確認ダイアログ");
            yield return Click(UiNames.ButtonNo);
            Assert.IsFalse(IsShown(UiNames.OverlayConfirm));
            Assert.IsTrue(IsShown(UiNames.OverlayPause), "いいえ ならポーズに戻る");
            Assert.IsTrue(IsShown(UiNames.ScreenMatch));

            yield return Click(UiNames.ButtonToTitle);
            yield return Click(UiNames.ButtonYes);
            Assert.IsTrue(IsShown(UiNames.ScreenTitle));
            Assert.IsFalse(IsShown(UiNames.OverlayPause));
            Assert.IsFalse(IsShown(UiNames.OverlayConfirm));
            Assert.IsFalse(App.Clock.Paused);
        }

        [UnityTest]
        public IEnumerator Escape_IsIgnoredOutsideMatch()
        {
            yield return StartApp();
            yield return Tap(Key.Escape);
            Assert.IsFalse(IsShown(UiNames.OverlayPause));
            Assert.IsTrue(IsShown(UiNames.ScreenTitle));
        }

        [UnityTest]
        public IEnumerator Escape_WhileConfirmOpen_ReturnsToPause()
        {
            yield return StartCpuMatch();
            yield return Tap(Key.Escape);
            yield return Click(UiNames.ButtonToTitle);
            yield return Tap(Key.Escape);
            Assert.IsFalse(IsShown(UiNames.OverlayConfirm));
            Assert.IsTrue(IsShown(UiNames.OverlayPause));
        }
    }
}
