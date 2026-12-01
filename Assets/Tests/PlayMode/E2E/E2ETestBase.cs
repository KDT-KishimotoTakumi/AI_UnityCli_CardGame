using System;
using System.Collections;
using System.Linq;
using CardGame.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CardGame.App.Tests.E2E
{
    /// <summary>
    /// E2E の共通処理。操作はすべて InputTestFixture の仮想マウス・キーボードから送り、
    /// アプリの状態は AppRoot.CurrentMatch（読み取り専用）と画面の GameObject で確認する。
    /// </summary>
    public abstract class E2ETestBase : InputTestFixture
    {
        protected Mouse Mouse;
        protected Keyboard Keyboard;
        protected AppRoot App;

        public override void Setup()
        {
            base.Setup();
            Mouse = InputSystem.AddDevice<Mouse>();
            Keyboard = InputSystem.AddDevice<Keyboard>();
        }

        public override void TearDown()
        {
            if (App != null)
            {
                UnityEngine.Object.DestroyImmediate(App.gameObject);
                App = null;
            }
            base.TearDown();
        }

        protected IEnumerator StartApp(int seed = 1, float timeScale = 0.02f)
        {
            App = AppRoot.Create(new AppSettings { Seed = seed, TimeScale = timeScale });
            yield return null;
            yield return null;
        }

        protected IMatchView View => App.CurrentMatch;

        protected GameObject Find(string name)
        {
            var go = App.transform.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
            return go == null ? null : go.gameObject;
        }

        protected bool IsShown(string name)
        {
            var go = Find(name);
            return go != null && go.activeInHierarchy;
        }

        protected string TextOf(string name)
        {
            var go = Find(name);
            Assert.IsNotNull(go, name + " がない");
            var text = go.GetComponent<Text>() ?? go.GetComponentInChildren<Text>(true);
            return text == null ? null : text.text;
        }

        /// <summary>要素の中心を仮想マウスでクリックする。</summary>
        protected IEnumerator Click(string name)
        {
            var go = Find(name);
            Assert.IsNotNull(go, name + " がない");
            Assert.IsTrue(go.activeInHierarchy, name + " が表示されていない");
            var rt = (RectTransform)go.transform;
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(null, rt.TransformPoint(rt.rect.center));
            Move(Mouse.position, screen);
            yield return null;
            Press(Mouse.leftButton);
            yield return null;
            Release(Mouse.leftButton);
            yield return null;
        }

        protected IEnumerator ClickCard(int index) => Click(UiNames.Card(index));

        protected IEnumerator Tap(Key key)
        {
            Press(Keyboard[key]);
            yield return null;
            Release(Keyboard[key]);
            yield return null;
        }

        protected IEnumerator WaitUntil(Func<bool> condition, float timeoutSeconds = 20f, string what = null)
        {
            var start = Time.realtimeSinceStartup;
            while (!condition())
            {
                if (Time.realtimeSinceStartup - start > timeoutSeconds)
                {
                    Assert.Fail("待機がタイムアウトした: " + (what ?? "条件") + " / " + Describe());
                }
                yield return null;
            }
        }

        /// <summary>失敗時の手がかり（フェーズ・待ち状態・選択中の要素）。</summary>
        protected string Describe()
        {
            if (App == null)
            {
                return "App なし";
            }
            var selected = UnityEngine.EventSystems.EventSystem.current != null && UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject != null
                ? UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject.name
                : "(なし)";
            var phase = View != null ? View.Phase.ToString() : "-";
            var awaiting = App.Controller != null ? App.Controller.Awaiting + "/席" + App.Controller.AwaitingSeat : "-";
            return $"phase={phase} awaiting={awaiting} paused={App.Clock.Paused} selected={selected}";
        }

        /// <summary>
        /// 入力が反映されるまで待つ。次の入力待ちがすぐに始まる場合もあるので、
        /// 「待ちが解けた」か「別の待ちに変わった（AwaitSerial が進んだ）」か「試合が終わった」で判定する。
        /// </summary>
        protected IEnumerator WaitForInputConsumed(int serialBefore)
        {
            yield return WaitUntil(
                () => View.Phase == MatchPhase.Finished || !App.Controller.IsAwaitingHuman || App.Controller.AwaitSerial != serialBefore,
                what: "入力の反映");
        }

        /// <summary>人間の入力待ち（演出が終わり、入力を受け付ける状態）になるまで待つ。</summary>
        protected IEnumerator WaitForHumanInput(float timeoutSeconds = 20f)
        {
            yield return WaitUntil(() => App.Controller != null && App.Controller.IsAwaitingHuman, timeoutSeconds, "人間の入力待ち");
        }

        /// <summary>席の設定画面で人数と種別を選び、開始する。</summary>
        protected IEnumerator SetupAndBegin(int players, params PlayerKind[] kinds)
        {
            yield return Click(UiNames.ButtonStart);
            yield return WaitUntil(() => IsShown(UiNames.ScreenSetup));
            yield return Click(UiNames.PlayerCount(players));
            for (var i = 0; i < kinds.Length; i++)
            {
                var label = TextOf(UiNames.SeatKind(i + 1));
                var want = kinds[i] == PlayerKind.Human ? "人間" : "CPU";
                if (label != want)
                {
                    yield return Click(UiNames.SeatKind(i + 1));
                }
                Assert.AreEqual(want, TextOf(UiNames.SeatKind(i + 1)));
            }
            yield return Click(UiNames.ButtonBegin);
            yield return WaitUntil(() => IsShown(UiNames.ScreenMatch));
        }

        /// <summary>裏向きのカードのうち、指定した条件を満たす最初の位置。</summary>
        protected int FirstFaceDown(Func<int, bool> filter = null)
        {
            return Enumerable.Range(0, View.CardCount)
                .First(i => View.GetCardState(i) == CardState.FaceDown && (filter == null || filter(i)));
        }

        /// <summary>入札パネルで入札額をクリックで合わせて確定する。</summary>
        protected IEnumerator BidByMouse(int amount)
        {
            yield return WaitUntil(() => IsShown(UiNames.PanelBid), what: "入札パネル");
            var guard = 0;
            while (int.Parse(TextOf(UiNames.PanelBidAmount)) < amount && guard++ < 50)
            {
                yield return Click(UiNames.ButtonBidPlus);
            }
            while (int.Parse(TextOf(UiNames.PanelBidAmount)) > amount && guard++ < 100)
            {
                yield return Click(UiNames.ButtonBidMinus);
            }
            Assert.AreEqual(amount.ToString(), TextOf(UiNames.PanelBidAmount));
            yield return Click(UiNames.ButtonBidConfirm);
        }
    }
}
