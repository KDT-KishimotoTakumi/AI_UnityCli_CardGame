using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CardGame.Core;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace CardGame.App.Tests.E2E
{
    /// <summary>US1: 入札めくりのルールで1試合を最後まで遊ぶ（受け入れシナリオ 1〜11）。</summary>
    public class US1_MatchFlowTests : E2ETestBase
    {
        private static readonly int[] Layout2 = { 0, 1, 2, 3, 0, 1, 2, 3, 4, 5, 6, 7, 4, 5, 6, 7 };

        private ScriptedCpu _cpu;
        private readonly Queue<int> _cpuBids = new Queue<int>();
        private readonly Queue<int> _cpuFirsts = new Queue<int>();
        private readonly Queue<int> _cpuSeconds = new Queue<int>();

        private IEnumerator StartScriptedMatch(int firstPlayer)
        {
            yield return StartApp();
            _cpu = new ScriptedCpu(1)
            {
                First = v => _cpuFirsts.Dequeue(),
                Bid = v => _cpuBids.Count > 0 ? _cpuBids.Dequeue() : 0,
                Second = v => _cpuSeconds.Count > 0 ? _cpuSeconds.Dequeue() : PartnerOf(v.FirstCard.Value, v),
            };
            App.Settings.CpuFactory = (seat, rng) => _cpu;
            App.Settings.MatchFactory = config => Match.StartWith(config, Board.FromSymbols(4, 4, Layout2), firstPlayer);
            App.StartMatch(new MatchConfig(new[]
            {
                new SeatConfig(0, "あなた", PlayerKind.Human),
                new SeatConfig(1, "CPU", PlayerKind.Cpu),
            }));
            yield return WaitUntil(() => IsShown(UiNames.ScreenMatch));
        }

        private static int PartnerOf(int index, IMatchView v)
        {
            return Enumerable.Range(0, 16).First(i => i != index && Layout2[i] == Layout2[index] && v.GetCardState(i) == CardState.FaceDown);
        }

        [UnityTest]
        public IEnumerator Scenario1_InitialBoardAndSeats()
        {
            yield return StartScriptedMatch(firstPlayer: 0);
            for (var i = 0; i < 16; i++)
            {
                Assert.IsTrue(IsShown(UiNames.Card(i)), "カード " + i);
                Assert.IsTrue(App.Screens.Match.IsShowingBack(i), "裏向き " + i);
            }
            Assert.IsFalse(IsShown(UiNames.Card(16)));
            Assert.AreEqual("10", TextOf(UiNames.SeatChips(1)));
            Assert.AreEqual("10", TextOf(UiNames.SeatChips(2)));
            Assert.AreEqual("0", TextOf(UiNames.SeatPairs(1)));
            Assert.IsTrue(IsShown(UiNames.SeatTurnMarker(1)), "手番の強調");
            Assert.IsFalse(IsShown(UiNames.SeatTurnMarker(2)));
            StringAssert.Contains("あなた", TextOf(UiNames.LabelPhase));
        }

        [UnityTest]
        public IEnumerator Scenarios2to10_TurnFlow()
        {
            yield return StartScriptedMatch(firstPlayer: 0);

            // --- ターン1: 手番=あなた。1枚目をめくる（US1-2）
            yield return WaitForHumanInput();
            yield return ClickCard(0);
            yield return WaitUntil(() => View.Phase == MatchPhase.Bidding);
            yield return WaitUntil(() => App.Screens.Match.IsShowingFace(0), what: "1枚目が表になる");

            // 入札: あなた 2、CPU 5 → CPU が落札し、5 枚は場へ消える（US1-3, US1-4、004 FR-201）
            _cpuBids.Enqueue(5);
            _cpuSeconds.Enqueue(1); // はずれ
            yield return BidByMouse(2);
            yield return WaitUntil(() => IsShown(UiNames.PanelReveal), what: "入札の公開");
            StringAssert.Contains("2", TextOf(UiNames.RevealBid(1)));
            StringAssert.Contains("5", TextOf(UiNames.RevealBid(2)));
            StringAssert.Contains("CPU", TextOf(UiNames.RevealWinner));
            StringAssert.Contains("5 枚 → 場へ", TextOf(UiNames.RevealWinner));
            yield return WaitUntil(() => TextOf(UiNames.SeatChips(1)) == "10" && TextOf(UiNames.SeatChips(2)) == "5", what: "支払いの反映");

            // 2枚目ははずれ → 2枚とも裏に戻る（US1-9）、手番は CPU へ（US1-10）
            yield return WaitUntil(() => View.CurrentPlayer == 1 && View.Phase == MatchPhase.SelectingFirst, what: "手番の移動");
            yield return WaitUntil(() => App.Screens.Match.IsShowingBack(0) && App.Screens.Match.IsShowingBack(1), what: "裏に戻る");
            Assert.IsTrue(IsShown(UiNames.SeatTurnMarker(2)));

            // --- ターン2: 手番=CPU。同額 3 で手番の CPU が落札 → 場へ消える（US1-5, US1-7）、ペア成立（US1-8）
            _cpuFirsts.Enqueue(2);
            _cpuBids.Enqueue(3);
            _cpuSeconds.Enqueue(6);
            yield return WaitUntil(() => View.Phase == MatchPhase.Bidding && App.Controller.IsAwaitingHuman, what: "あなたの入札待ち");
            yield return BidByMouse(3);
            yield return WaitUntil(() => View.CurrentPlayer == 0 && View.Phase == MatchPhase.SelectingFirst, what: "ターン2終了");
            // 落札した 3 枚は場へ消える。2 ターンで 1 周したので全員に利息 +1。
            Assert.AreEqual(5 - 3 + 1, View.GetChips(1), "落札者だけが払う");
            Assert.AreEqual(10 + 1, View.GetChips(0), "あなたのチップは利息分だけ増える");
            Assert.AreEqual(1, View.GetPairs(1));
            Assert.AreEqual("1", TextOf(UiNames.SeatPairs(2)));
            Assert.IsFalse(App.Screens.Match.IsCardVisible(2), "取られたカードは消える");
            Assert.IsFalse(App.Screens.Match.IsCardVisible(6));

            // --- ターン3: 手番=あなた。全員 0 → あなたが無償で落札（US1-6）、ペア成立
            yield return WaitForHumanInput();
            yield return ClickCard(8);
            _cpuBids.Enqueue(0);
            yield return BidByMouse(0);
            yield return WaitUntil(() => View.Phase == MatchPhase.SelectingSecond && App.Controller.IsAwaitingHuman, what: "2枚目の選択");
            Assert.AreEqual(0, View.Winner);
            Assert.AreEqual(0, View.Price);
            Assert.AreEqual(11, View.GetChips(0), "全員 0 なので支払いなし");
            yield return ClickCard(12);
            yield return WaitUntil(() => View.GetPairs(0) == 1, what: "ペア獲得");
            yield return WaitUntil(() => TextOf(UiNames.SeatPairs(1)) == "1");
        }

        [UnityTest]
        public IEnumerator Scenario11_PlayToEndShowsResult()
        {
            yield return StartScriptedMatch(firstPlayer: 0);
            // CPU は 1枚目に残っている最小の位置を選び、入札はいつも 0。あなたは毎回 1 を入札して相方を当てる。
            _cpu.First = v => FirstFaceDown();

            var guard = 0;
            while (View.Phase != MatchPhase.Finished && guard++ < 40)
            {
                yield return WaitUntil(() => View.Phase == MatchPhase.Finished || App.Controller.IsAwaitingHuman, what: "入力待ちか終了");
                if (View.Phase == MatchPhase.Finished)
                {
                    break;
                }
                var serial = App.Controller.AwaitSerial;
                switch (View.Phase)
                {
                    case MatchPhase.SelectingFirst:
                        yield return ClickCard(FirstFaceDown());
                        break;
                    case MatchPhase.Bidding:
                        yield return BidByMouse(1);
                        break;
                    case MatchPhase.SelectingSecond:
                        yield return ClickCard(PartnerOf(View.FirstCard.Value, View));
                        break;
                }
                yield return WaitForInputConsumed(serial);
            }

            yield return WaitUntil(() => IsShown(UiNames.ScreenResult), what: "結果画面");
            Assert.AreEqual(MatchPhase.Finished, View.Phase);
            var result = App.LastResult;
            Assert.IsNotNull(result);
            for (var r = 0; r < result.Entries.Count; r++)
            {
                var e = result.Entries[r];
                var row = TextOf(UiNames.ResultRow(r));
                StringAssert.Contains(e.Rank + "位", row);
                StringAssert.Contains(e.Name, row);
                StringAssert.Contains("ペア " + e.Pairs, row);
                StringAssert.Contains("チップ " + e.Chips, row);
                StringAssert.Contains("得点 " + e.Score, row);
                Assert.AreEqual(e.Pairs * 10 + e.Chips, e.Score);
            }
        }
    }
}
