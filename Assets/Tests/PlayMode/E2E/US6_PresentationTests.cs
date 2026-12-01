using System.Collections;
using CardGame.App.Presentation;
using CardGame.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CardGame.App.Tests.E2E
{
    /// <summary>US6: 演出と効果音で状況が分かる（受け入れシナリオ 1〜5）。</summary>
    public class US6_PresentationTests : E2ETestBase
    {
        private static readonly int[] Layout2 = { 0, 1, 2, 3, 0, 1, 2, 3, 4, 5, 6, 7, 4, 5, 6, 7 };

        private IEnumerator StartScripted(float timeScale, int cpuBid)
        {
            yield return StartApp(timeScale: timeScale);
            var cpu = new ScriptedCpu(1) { First = v => 1, Bid = v => cpuBid, Second = v => 15 };
            App.Settings.CpuFactory = (seat, rng) => cpu;
            App.Settings.MatchFactory = config => Match.StartWith(config, Board.FromSymbols(4, 4, Layout2), 0);
            App.StartMatch(MatchConfig.Create(PlayerKind.Human, PlayerKind.Cpu));
            yield return WaitForHumanInput();
        }

        [UnityTest]
        public IEnumerator Scenario1and5_FlipAnimates_AndInputIsLockedDuringIt()
        {
            yield return StartScripted(timeScale: 1f, cpuBid: 0);
            var flips = App.Sfx.PlayCount(SfxKind.Flip);
            var card0 = (RectTransform)Find(UiNames.Card(0)).transform;
            yield return ClickCard(0);

            // 反転中（横幅が縮む）を観測し、その間に別のカードをクリックしても受け付けない
            var minScale = 1f;
            var clickedDuringAnimation = false;
            var startedAt = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - startedAt < 10f && (App.Presentation.IsAnimating || !clickedDuringAnimation))
            {
                minScale = Mathf.Min(minScale, card0.localScale.x);
                if (App.Presentation.IsAnimating && !clickedDuringAnimation)
                {
                    Assert.IsFalse(App.Controller.IsAwaitingHuman, "演出中は入力を受け付けない");
                    yield return ClickCard(2);
                    clickedDuringAnimation = true;
                    continue;
                }
                yield return null;
            }
            Assert.IsTrue(clickedDuringAnimation, "演出が観測できた");
            Assert.Less(minScale, 0.5f, "裏返るアニメーション");
            Assert.AreEqual(flips + 1, App.Sfx.PlayCount(SfxKind.Flip), "反転の効果音");
            Assert.AreEqual(0, View.FirstCard);
            Assert.AreEqual(CardState.FaceDown, View.GetCardState(2), "演出中のクリックは無視される");
            Assert.AreEqual(Vector3.one, card0.localScale);
        }

        [UnityTest]
        public IEnumerator Scenarios2to4_RevealPaymentAndPair()
        {
            yield return StartScripted(timeScale: 0.3f, cpuBid: 3);
            var reveals = App.Sfx.PlayCount(SfxKind.Reveal);
            var chips = App.Sfx.PlayCount(SfxKind.Chip);
            var pairs = App.Sfx.PlayCount(SfxKind.Pair);
            var misses = App.Sfx.PlayCount(SfxKind.Miss);

            yield return ClickCard(0);
            yield return BidByMouse(5); // あなた 5 > CPU 3 → あなたが落札、手番なので銀行へ

            // US6-2: 入札額の公開に効果音、US6-3: チップが動く演出（支払う人 → 銀行）
            var sawToken = false;
            yield return WaitUntil(() =>
            {
                sawToken |= Find("ChipToken") != null && Find("ChipToken").activeInHierarchy;
                return App.Controller.Awaiting == Play.MatchController.AwaitMode.SecondCard;
            }, what: "2枚目の選択");
            Assert.AreEqual(reveals + 1, App.Sfx.PlayCount(SfxKind.Reveal));
            Assert.AreEqual(chips + 1, App.Sfx.PlayCount(SfxKind.Chip));
            Assert.IsTrue(sawToken, "チップが移動する演出");
            Assert.IsNull(Find("ChipToken"), "演出が終わったら片付ける");

            // US6-4: ペア獲得の演出と効果音、ペア数表示の更新
            yield return ClickCard(4);
            yield return WaitUntil(() => View.CurrentPlayer == 1, what: "ターン終了");
            Assert.AreEqual(pairs + 1, App.Sfx.PlayCount(SfxKind.Pair));
            Assert.AreEqual("1", TextOf(UiNames.SeatPairs(1)));

            // はずれの効果音（CPU の手番で CPU が 1 と 15 をめくる）
            yield return WaitUntil(() => App.Controller.Awaiting == Play.MatchController.AwaitMode.Bid, what: "あなたの入札");
            yield return BidByMouse(0);
            yield return WaitUntil(() => View.CurrentPlayer == 0, what: "CPU のターン終了");
            Assert.AreEqual(misses + 1, App.Sfx.PlayCount(SfxKind.Miss));
        }

        [UnityTest]
        public IEnumerator Payment_ToTurnPlayer_MovesTokenBetweenSeats()
        {
            yield return StartScripted(timeScale: 0.3f, cpuBid: 4);
            yield return ClickCard(0);
            yield return BidByMouse(0); // CPU 4 > 0 → CPU があなたに 4 枚払う
            var sawToken = false;
            yield return WaitUntil(() =>
            {
                sawToken |= Find("ChipToken") != null;
                return View.Phase == MatchPhase.SelectingSecond && !App.Presentation.IsAnimating;
            }, what: "支払いの演出");
            Assert.IsTrue(sawToken);
            Assert.AreEqual(14, View.GetChips(0));
        }
    }
}
