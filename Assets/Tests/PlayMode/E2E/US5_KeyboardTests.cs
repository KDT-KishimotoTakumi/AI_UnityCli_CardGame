using System.Collections;
using System.Linq;
using CardGame.Core;
using NUnit.Framework;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace CardGame.App.Tests.E2E
{
    /// <summary>US5: キーボードだけで操作する（受け入れシナリオ 1〜4, 9）。マウスは一切使わない。</summary>
    public class US5_KeyboardTests : E2ETestBase
    {
        private static int SelectedCard()
        {
            var go = EventSystem.current.currentSelectedGameObject;
            if (go == null || !go.name.StartsWith("Card."))
            {
                return -1;
            }
            return int.Parse(go.name.Substring("Card.".Length));
        }

        [UnityTest]
        public IEnumerator KeyboardOnly_FullMatch()
        {
            yield return StartApp(seed: 3);

            // US5-9: ボタンは矢印で選んで Enter（タイトル → 設定 → 開始）
            Assert.AreEqual(UiNames.ButtonStart, EventSystem.current.currentSelectedGameObject.name);
            yield return Tap(Key.Enter);
            yield return WaitUntil(() => IsShown(UiNames.ScreenSetup));
            Assert.AreEqual(UiNames.ButtonBegin, EventSystem.current.currentSelectedGameObject.name);
            yield return Tap(Key.Enter);
            yield return WaitUntil(() => IsShown(UiNames.ScreenMatch));

            var checkedNavigation = false;
            var checkedBidKeys = false;
            var guard = 0;
            while (View.Phase != MatchPhase.Finished && guard++ < 200)
            {
                yield return WaitUntil(() => View.Phase == MatchPhase.Finished || App.Controller.IsAwaitingHuman, 30f, "入力待ちか終了");
                if (View.Phase == MatchPhase.Finished)
                {
                    break;
                }
                var serial = App.Controller.AwaitSerial;
                switch (App.Controller.Awaiting)
                {
                    case Play.MatchController.AwaitMode.FirstCard:
                    case Play.MatchController.AwaitMode.SecondCard:
                        var before = SelectedCard();
                        Assert.GreaterOrEqual(before, 0, "カードが選択されている");
                        if (!checkedNavigation)
                        {
                            // US5-1: 矢印で上下左右に移動し、選べるカードだけに止まる
                            yield return Tap(Key.RightArrow);
                            var right = SelectedCard();
                            Assert.AreNotEqual(before, right);
                            Assert.AreEqual(CardState.FaceDown, View.GetCardState(right));
                            yield return Tap(Key.DownArrow);
                            var down = SelectedCard();
                            Assert.AreNotEqual(right, down);
                            Assert.AreEqual(CardState.FaceDown, View.GetCardState(down));
                            checkedNavigation = true;
                        }
                        var selected = SelectedCard();
                        Assert.AreEqual(CardState.FaceDown, View.GetCardState(selected));
                        Assert.AreNotEqual(View.FirstCard, selected, "1枚目には止まらない");
                        // US5-2: Enter でめくる
                        yield return Tap(Key.Enter);
                        break;
                    case Play.MatchController.AwaitMode.Bid:
                        if (!checkedBidKeys)
                        {
                            // US5-3: ↑↓で 1 ずつ増減、範囲外にならない
                            Assert.AreEqual("0", TextOf(UiNames.PanelBidAmount));
                            yield return Tap(Key.DownArrow);
                            Assert.AreEqual("0", TextOf(UiNames.PanelBidAmount));
                            yield return Tap(Key.UpArrow);
                            yield return Tap(Key.UpArrow);
                            Assert.AreEqual("2", TextOf(UiNames.PanelBidAmount));
                            yield return Tap(Key.DownArrow);
                            Assert.AreEqual("1", TextOf(UiNames.PanelBidAmount));
                            for (var i = 0; i < 15; i++)
                            {
                                yield return Tap(Key.UpArrow);
                            }
                            Assert.AreEqual(View.GetChips(App.Controller.AwaitingSeat).ToString(), TextOf(UiNames.PanelBidAmount));
                            while (TextOf(UiNames.PanelBidAmount) != "1")
                            {
                                yield return Tap(Key.DownArrow);
                            }
                            checkedBidKeys = true;
                        }
                        // US5-4: Enter で確定
                        Assert.AreEqual(UiNames.ButtonBidConfirm, EventSystem.current.currentSelectedGameObject.name);
                        yield return Tap(Key.Enter);
                        break;
                }
                yield return WaitForInputConsumed(serial);
            }
            Assert.IsTrue(checkedNavigation && checkedBidKeys);

            // 結果画面でも Enter（もう一度）
            yield return WaitUntil(() => IsShown(UiNames.ScreenResult), 30f, "結果画面");
            Assert.AreEqual(UiNames.ButtonAgain, EventSystem.current.currentSelectedGameObject.name);
            yield return Tap(Key.Enter);
            yield return WaitUntil(() => IsShown(UiNames.ScreenMatch));
        }

        private static readonly int[] Layout2 = { 0, 1, 2, 3, 0, 1, 2, 3, 4, 5, 6, 7, 4, 5, 6, 7 };

        [UnityTest]
        public IEnumerator ArrowKeys_SkipTakenCards()
        {
            yield return StartApp(seed: 5);
            var cpu = new ScriptedCpu(1)
            {
                First = v => Enumerable.Range(0, 16).First(i => v.GetCardState(i) == CardState.FaceDown),
                Bid = v => 0,
                Second = v => 15,
            };
            App.Settings.CpuFactory = (seat, rng) => cpu;
            App.Settings.MatchFactory = config => Match.StartWith(config, Board.FromSymbols(4, 4, Layout2), 0);
            App.StartMatch(MatchConfig.Create(PlayerKind.Human, PlayerKind.Cpu));

            // 準備（ここだけマウスで素早く進める）: あなたが 0-4 と 1-5 のペアを取る
            yield return WaitForHumanInput();
            yield return ClickCard(0);
            yield return BidByMouse(0);
            yield return WaitForHumanInput();
            yield return ClickCard(4);
            yield return WaitUntil(() => View.CurrentPlayer == 1, what: "CPU の手番");
            yield return WaitUntil(() => App.Controller.Awaiting == Play.MatchController.AwaitMode.Bid, what: "あなたの入札");
            yield return BidByMouse(1);
            yield return WaitUntil(() => App.Controller.Awaiting == Play.MatchController.AwaitMode.SecondCard, what: "2枚目");
            yield return ClickCard(5);
            yield return WaitUntil(() => App.Controller.Awaiting == Play.MatchController.AwaitMode.FirstCard, what: "1枚目の選択");
            Assert.AreEqual(4, Enumerable.Range(0, 16).Count(i => View.GetCardState(i) == CardState.Taken));
            for (var i = 0; i < 30; i++)
            {
                yield return Tap(i % 2 == 0 ? Key.RightArrow : Key.DownArrow);
                var card = SelectedCard();
                Assert.GreaterOrEqual(card, 0);
                Assert.AreEqual(CardState.FaceDown, View.GetCardState(card), "取得済みのカードに止まらない");
            }
            Assert.IsTrue(Enumerable.Range(0, View.CardCount).Any(i => View.GetCardState(i) == CardState.Taken));
        }
    }
}
