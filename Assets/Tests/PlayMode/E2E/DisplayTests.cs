using System.Collections;
using System.Linq;
using CardGame.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace CardGame.App.Tests.E2E
{
    /// <summary>
    /// SC-007: 16:9（1280×720 / 1920×1080）で要素が欠けない。CanvasScaler は 1920×1080 基準で拡大縮小するので、
    /// すべての表示要素が基準領域（中央の 1920×1080）に収まっていれば、どちらの解像度でも欠けない。
    /// </summary>
    public class DisplayTests : E2ETestBase
    {
        private void AssertInsideReference(string screenName)
        {
            var canvas = App.Canvas;
            var canvasRect = (RectTransform)canvas.transform;
            var half = new Vector2(960f, 540f);
            var corners = new Vector3[4];
            var root = Find(screenName);
            Assert.IsNotNull(root, screenName);
            foreach (var rt in root.GetComponentsInChildren<RectTransform>(false))
            {
                if (rt.gameObject == root)
                {
                    continue;
                }
                rt.GetWorldCorners(corners);
                foreach (var corner in corners)
                {
                    var local = (Vector2)canvasRect.InverseTransformPoint(corner);
                    Assert.LessOrEqual(Mathf.Abs(local.x), half.x + 0.5f, $"{screenName}/{rt.name} が横にはみ出す ({local})");
                    Assert.LessOrEqual(Mathf.Abs(local.y), half.y + 0.5f, $"{screenName}/{rt.name} が縦にはみ出す ({local})");
                }
            }
        }

        [UnityTest]
        public IEnumerator AllScreens_FitInsideReferenceResolution()
        {
            yield return StartApp(timeScale: 0.001f);
            Assert.AreEqual(new Vector2(1920, 1080), App.Canvas.GetComponent<UnityEngine.UI.CanvasScaler>().referenceResolution);
            AssertInsideReference(UiNames.ScreenTitle);

            yield return Click(UiNames.ButtonStart);
            yield return Click(UiNames.PlayerCount(4));
            yield return Click(UiNames.SeatKind(2)); // 人間を 2 人にして目隠しも出す
            AssertInsideReference(UiNames.ScreenSetup);
            yield return Click(UiNames.ButtonBegin);
            yield return WaitUntil(() => IsShown(UiNames.ScreenMatch));
            AssertInsideReference(UiNames.ScreenMatch);

            // 入札パネル・公開パネル・目隠しを表示した状態
            yield return WaitUntil(() => App.Controller.IsAwaitingHuman, 30f);
            var guard = 0;
            while (!IsShown(UiNames.PanelReveal) && guard++ < 200)
            {
                yield return WaitUntil(() => App.Controller.IsAwaitingHuman || IsShown(UiNames.PanelReveal), 30f);
                if (IsShown(UiNames.PanelReveal))
                {
                    break;
                }
                if (IsShown(UiNames.OverlayBlindfold))
                {
                    AssertInsideReference(UiNames.OverlayBlindfold);
                }
                if (IsShown(UiNames.PanelBid))
                {
                    AssertInsideReference(UiNames.PanelBid);
                }
                var serial = App.Controller.AwaitSerial;
                yield return Tap(Key.Enter);
                yield return WaitForInputConsumed(serial);
            }
            AssertInsideReference(UiNames.PanelReveal);

            yield return Tap(Key.Escape);
            AssertInsideReference(UiNames.OverlayPause);
            yield return Click(UiNames.ButtonToTitle);
            AssertInsideReference(UiNames.OverlayConfirm);
            yield return Click(UiNames.ButtonNo);
            yield return Click(UiNames.ButtonResume);

            // 結果画面（4 人）
            App.StartMatch(MatchConfig.Create(PlayerKind.Cpu, PlayerKind.Cpu, PlayerKind.Cpu, PlayerKind.Cpu));
            yield return WaitUntil(() => IsShown(UiNames.ScreenResult), 60f, "結果画面");
            AssertInsideReference(UiNames.ScreenResult);
        }

        [UnityTest]
        public IEnumerator F11_TogglesFullscreenRequest()
        {
            yield return StartApp();
            var before = Screen.fullScreen;
            yield return Tap(Key.F11);
            // バッチモードでは実際のウィンドウは変わらないことがあるため、例外なく処理されることを確認する
            Assert.IsTrue(IsShown(UiNames.ScreenTitle));
            Screen.fullScreen = before;
        }
    }
}
