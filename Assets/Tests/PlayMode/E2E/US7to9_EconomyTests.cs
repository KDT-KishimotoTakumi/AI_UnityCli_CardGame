using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CardGame.Core;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace CardGame.App.Tests.E2E
{
    /// <summary>002: 金庫（US7）・利息（US8）・入札の履歴（US9）を画面から確認する。</summary>
    public class US7to9_EconomyTests : E2ETestBase
    {
        // 位置 3 と 7 が金庫（絵柄 3）
        private static readonly int[] Layout2 = { 0, 1, 2, 3, 0, 1, 2, 3, 4, 5, 6, 7, 4, 5, 6, 7 };

        private readonly Queue<int> _cpuFirsts = new Queue<int>();
        private readonly Queue<int> _cpuBids = new Queue<int>();
        private readonly Queue<int> _cpuSeconds = new Queue<int>();

        private IEnumerator StartScripted()
        {
            yield return StartApp(timeScale: 0.05f);
            var cpu = new ScriptedCpu(1)
            {
                First = v => _cpuFirsts.Count > 0 ? _cpuFirsts.Dequeue() : FirstFaceDown(),
                Bid = v => _cpuBids.Count > 0 ? _cpuBids.Dequeue() : 0,
                Second = v => _cpuSeconds.Count > 0 ? _cpuSeconds.Dequeue() : FirstFaceDown(i => i != v.FirstCard),
            };
            App.Settings.CpuFactory = (seat, rng) => cpu;
            App.Settings.MatchFactory = config => Match.StartWith(config, Board.FromSymbols(4, 4, Layout2), 0);
            App.StartMatch(new MatchConfig(new[]
            {
                new SeatConfig(0, "あなた", PlayerKind.Human),
                new SeatConfig(1, "CPU", PlayerKind.Cpu),
            }));
            yield return WaitUntil(() => IsShown(UiNames.ScreenMatch));
        }

        /// <summary>条件を満たすまで待ち、その間に見えたフェーズの文言を集める。</summary>
        private IEnumerator WatchPhaseUntil(System.Func<bool> done, List<string> seen, string what)
        {
            yield return WaitUntil(() =>
            {
                var text = TextOf(UiNames.LabelPhase);
                if (seen.Count == 0 || seen[seen.Count - 1] != text)
                {
                    seen.Add(text);
                }
                return done();
            }, what: what);
        }

        [UnityTest]
        public IEnumerator US7_and_US8_VaultJackpotAndInterest()
        {
            yield return StartScripted();
            Assert.IsTrue(IsShown(UiNames.PanelVault));
            Assert.AreEqual("0", TextOf(UiNames.LabelVault));

            // ターン1: あなたの手番。4 枚で自分が落札 → 金庫へ（US7-1）
            yield return WaitForHumanInput();
            yield return ClickCard(0);
            yield return BidByMouse(4);
            yield return WaitUntil(() => TextOf(UiNames.LabelVault) == "4", what: "金庫 4");
            yield return WaitUntil(() => App.Controller.Awaiting == Play.MatchController.AwaitMode.SecondCard);
            yield return ClickCard(1); // はずれ

            // ターン2: CPU が金庫をめくり、2 枚で自分が落札して金庫のペアを取る（US7-2）。1 周したので利息（US8-1）
            _cpuFirsts.Enqueue(3);
            _cpuBids.Enqueue(2);
            _cpuSeconds.Enqueue(7);
            yield return WaitUntil(() => App.Controller.Awaiting == Play.MatchController.AwaitMode.Bid, what: "あなたの入札");
            var seen = new List<string>();
            var sawToken = false;
            yield return BidByMouse(0);
            yield return WatchPhaseUntil(() =>
            {
                sawToken |= Find("ChipToken") != null;
                return View.CurrentPlayer == 0 && View.Phase == MatchPhase.SelectingFirst && App.Controller.IsAwaitingHuman;
            }, seen, "ターン2の終了");

            Assert.IsTrue(seen.Any(t => t.Contains("金庫を開けた") && t.Contains("6")), "金庫の獲得の告知: " + string.Join(" | ", seen));
            Assert.IsTrue(seen.Any(t => t.Contains("利息")), "利息の告知: " + string.Join(" | ", seen));
            Assert.IsTrue(sawToken, "チップが動く演出");
            Assert.AreEqual("0", TextOf(UiNames.LabelVault), "金庫は空になる");
            Assert.AreEqual(10 - 4 + 1, View.GetChips(0), "あなた: 10 - 4 + 利息 1");
            Assert.AreEqual(10 - 2 + 6 + 1, View.GetChips(1), "CPU: 10 - 2 + 金庫 6 + 利息 1");
            Assert.AreEqual("7", TextOf(UiNames.SeatChips(1)));
            Assert.AreEqual("15", TextOf(UiNames.SeatChips(2)));
        }

        [UnityTest]
        public IEnumerator US9_HistoryShowsRecentFiveTurnsNewestFirst()
        {
            yield return StartScripted();
            Assert.IsTrue(IsShown(UiNames.PanelHistory));

            // 6 ターン進める（あなたの手番は 1 枚目に左上の裏カード、入札は 1、2 枚目も左上から。CPU は入札 0）
            var guard = 0;
            while (View.CurrentTurn.Number <= 6 && guard++ < 60)
            {
                yield return WaitUntil(() => App.Controller.IsAwaitingHuman, what: "入力待ち");
                var serial = App.Controller.AwaitSerial;
                switch (App.Controller.Awaiting)
                {
                    case Play.MatchController.AwaitMode.FirstCard:
                        yield return ClickCard(FirstFaceDown());
                        break;
                    case Play.MatchController.AwaitMode.Bid:
                        yield return BidByMouse(View.GetChips(0) > 0 ? 1 : 0);
                        break;
                    default:
                        yield return ClickCard(FirstFaceDown(i => i != View.FirstCard));
                        break;
                }
                yield return WaitForInputConsumed(serial);
            }
            yield return WaitUntil(() => View.History.Count >= 6, what: "6 ターン終了");
            yield return null;

            var lines = TextOf(UiNames.LabelHistory).Split('\n').Where(l => l.Trim().Length > 0).ToList();
            Assert.AreEqual(5, lines.Count, "直近 5 ターンだけ: " + string.Join(" | ", lines));
            StringAssert.StartsWith("#6", lines[0], "新しい順");
            StringAssert.StartsWith("#2", lines[4]);
            Assert.IsFalse(lines.Any(l => l.StartsWith("#1 ")));

            // 各行に全員の入札額と落札者・結果がある（US9-1）
            var t6 = View.History[5];
            StringAssert.Contains("あなた " + t6.Bids[0], lines[0]);
            StringAssert.Contains("CPU " + t6.Bids[1], lines[0]);
            StringAssert.Contains("★", lines[0]);
            StringAssert.Contains(t6.Matched == true ? "成立" : "はずれ", lines[0]);
        }

        [UnityTest]
        public IEnumerator History_ResetsOnNewMatch()
        {
            yield return StartScripted();
            yield return WaitForHumanInput();
            yield return ClickCard(0);
            yield return BidByMouse(0);
            yield return WaitUntil(() => App.Controller.Awaiting == Play.MatchController.AwaitMode.SecondCard);
            yield return ClickCard(1);
            yield return WaitUntil(() => View.History.Count == 1);
            yield return null;
            StringAssert.StartsWith("#1", TextOf(UiNames.LabelHistory));
            // 実際の入力経路で「やり直し」（Esc → ポーズ → やり直し）
            yield return Tap(UnityEngine.InputSystem.Key.Escape);
            yield return Click(UiNames.ButtonRestart);
            yield return WaitUntil(() => App.Controller.IsRunning);
            Assert.AreEqual("まだありません", TextOf(UiNames.LabelHistory));
        }
    }
}
