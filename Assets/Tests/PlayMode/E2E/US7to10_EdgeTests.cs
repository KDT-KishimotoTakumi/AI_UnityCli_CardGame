using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CardGame.Core;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace CardGame.App.Tests.E2E
{
    /// <summary>
    /// 002 の境界の受け入れシナリオを画面から確認する（US7-3, US7-4, US7-5, US8-2, US10）。
    /// 台本: ターンごとに 1 枚目・2 枚目・あなたの入札・CPU の入札を決め、あなたの操作はすべてマウスで行う。
    /// </summary>
    public class US7to10_EdgeTests : E2ETestBase
    {
        // 位置 3 と 7 が金庫（絵柄 3）。各絵柄の位置: 0→(0,4) 1→(1,5) 2→(2,6) 3→(3,7) 4→(8,12) 5→(9,13) 6→(10,14) 7→(11,15)
        private static readonly int[] Layout2 = { 0, 1, 2, 3, 0, 1, 2, 3, 4, 5, 6, 7, 4, 5, 6, 7 };

        private sealed class Plan
        {
            public int First;
            public int Second;
            public int PlayerBid;
            public int CpuBid;
        }

        private Dictionary<int, Plan> _plan;
        private readonly List<string> _phaseLog = new List<string>();

        private IEnumerator StartPlanned(Dictionary<int, Plan> plan)
        {
            _plan = plan;
            yield return StartApp(timeScale: 0.02f);
            App.Settings.MatchFactory = config => Match.StartWith(config, Board.FromSymbols(4, 4, Layout2), 0);
            App.Settings.CpuFactory = (seat, rng) => new ScriptedCpu(seat.Seat)
            {
                First = v => _plan[v.CurrentTurn.Number].First,
                Bid = v => _plan[v.CurrentTurn.Number].CpuBid,
                Second = v => _plan[v.CurrentTurn.Number].Second,
            };
            App.StartMatch(new MatchConfig(new[]
            {
                new SeatConfig(0, "あなた", PlayerKind.Human),
                new SeatConfig(1, "CPU", PlayerKind.Cpu),
            }));
            yield return WaitUntil(() => IsShown(UiNames.ScreenMatch));
        }

        /// <summary>指定したターンが終わるまで（または試合終了まで）台本どおりにマウスで操作し、表示された文言を記録する。</summary>
        private IEnumerator PlayUntil(int lastTurn)
        {
            var guard = 0;
            while (guard++ < 200)
            {
                yield return WaitUntil(() =>
                {
                    LogPhase();
                    return View.Phase == MatchPhase.Finished || View.History.Count >= lastTurn || App.Controller.IsAwaitingHuman;
                }, what: "入力待ち");
                if (View.Phase == MatchPhase.Finished || View.History.Count >= lastTurn)
                {
                    yield break;
                }
                var plan = _plan[View.CurrentTurn.Number];
                var serial = App.Controller.AwaitSerial;
                switch (App.Controller.Awaiting)
                {
                    case Play.MatchController.AwaitMode.FirstCard:
                        yield return ClickCard(plan.First);
                        break;
                    case Play.MatchController.AwaitMode.Bid:
                        yield return BidByMouse(plan.PlayerBid);
                        break;
                    default:
                        yield return ClickCard(plan.Second);
                        break;
                }
                yield return WaitUntil(() =>
                {
                    LogPhase();
                    return View.Phase == MatchPhase.Finished || !App.Controller.IsAwaitingHuman || App.Controller.AwaitSerial != serial;
                }, what: "入力の反映");
            }
        }

        private void LogPhase()
        {
            var text = TextOf(UiNames.LabelPhase);
            if (_phaseLog.Count == 0 || _phaseLog[_phaseLog.Count - 1] != text)
            {
                _phaseLog.Add($"#{View.CurrentTurn.Number}:{text}");
            }
        }

        private IEnumerable<string> PhasesOfTurn(int turn) => _phaseLog.Where(p => p.StartsWith($"#{turn}:"));

        [UnityTest]
        public IEnumerator US7_3_EmptyVaultSafePair_And_US7_4_OtherPairKeepsVault()
        {
            yield return StartPlanned(new Dictionary<int, Plan>
            {
                [1] = new Plan { First = 3, Second = 7, PlayerBid = 0, CpuBid = 0 },  // 金庫 0 枚で金庫のペア
                [2] = new Plan { First = 1, Second = 9, PlayerBid = 0, CpuBid = 0 },  // CPU はずれ
                [3] = new Plan { First = 0, Second = 4, PlayerBid = 2, CpuBid = 0 },  // 自分で 2 枚 → 金庫 2、金庫以外のペア
            });
            yield return PlayUntil(1);
            yield return WaitUntil(() => View.History.Count == 1);
            Assert.AreEqual(0, View.History[0].Jackpot);
            Assert.AreEqual("0", TextOf(UiNames.LabelVault), "US7-3: 金庫は 0 のまま");
            Assert.IsFalse(PhasesOfTurn(1).Any(p => p.Contains("金庫を開けた")), "US7-3: 総取りの告知は出ない: " + string.Join(" | ", _phaseLog));
            Assert.AreEqual(1, View.GetPairs(0), "通常のペアとして得点");

            yield return PlayUntil(3);
            yield return WaitUntil(() => View.History.Count == 3);
            yield return null;
            Assert.AreEqual(true, View.History[2].Matched);
            Assert.AreEqual(2, View.BankChips);
            Assert.AreEqual("2", TextOf(UiNames.LabelVault), "US7-4: 金庫以外のペアでは金庫は変わらない");
            Assert.IsFalse(PhasesOfTurn(3).Any(p => p.Contains("金庫を開けた")));
        }

        [UnityTest]
        public IEnumerator US7_5_LastPairOpensVault_And_US8_2_NoInterestAfterFinalTurn()
        {
            // 金庫のペアは 1 ターン目に 0 枚で取り、以降は手番の人が 1 枚ずつ金庫に入れる。最後のペアで残りを総取り。
            yield return StartPlanned(new Dictionary<int, Plan>
            {
                [1] = new Plan { First = 3, Second = 7, PlayerBid = 0, CpuBid = 0 },
                [2] = new Plan { First = 1, Second = 5, PlayerBid = 0, CpuBid = 1 },
                [3] = new Plan { First = 2, Second = 6, PlayerBid = 1, CpuBid = 0 },
                [4] = new Plan { First = 0, Second = 4, PlayerBid = 0, CpuBid = 1 },
                [5] = new Plan { First = 8, Second = 12, PlayerBid = 1, CpuBid = 0 },
                [6] = new Plan { First = 9, Second = 13, PlayerBid = 0, CpuBid = 1 },
                [7] = new Plan { First = 10, Second = 14, PlayerBid = 1, CpuBid = 0 },
                [8] = new Plan { First = 11, Second = 15, PlayerBid = 0, CpuBid = 1 },
            });
            yield return PlayUntil(8);
            yield return WaitUntil(() =>
            {
                LogPhase();
                return IsShown(UiNames.ScreenResult);
            }, what: "結果画面");

            Assert.AreEqual(7, View.History[7].Jackpot, "US7-5: 最後のペアで金庫の 7 枚を総取り");
            Assert.IsTrue(PhasesOfTurn(8).Any(p => p.Contains("金庫を開けた") && p.Contains("7")), "US7-5 の告知: " + string.Join(" | ", _phaseLog));
            Assert.AreEqual(0, View.History[7].InterestPaid, "US8-2: 最後のターンの後は利息を配らない");
            Assert.IsFalse(PhasesOfTurn(8).Any(p => p.Contains("利息")), "US8-2 の告知なし");
            Assert.IsTrue(PhasesOfTurn(6).Any(p => p.Contains("利息")), "途中の 1 周では利息の告知が出る");
            Assert.AreEqual(0, View.GetSafePairs(1), "最後のペアは金庫のペアに数えない");
        }

        [UnityTest]
        public IEnumerator US10_ResultTieBrokenBySafePair()
        {
            // 全員 0 入札 → 手番の人が無償でペアを取る。あなたは金庫のペアを含む 4 ペア、CPU も 4 ペア。
            // チップは利息だけで 13 / 13、得点 53 / 53、ペア数 4 / 4 → 金庫のペアを持つあなたが 1 位（US10-1）。
            yield return StartPlanned(new Dictionary<int, Plan>
            {
                [1] = new Plan { First = 3, Second = 7 },
                [2] = new Plan { First = 1, Second = 5 },
                [3] = new Plan { First = 0, Second = 4 },
                [4] = new Plan { First = 2, Second = 6 },
                [5] = new Plan { First = 8, Second = 12 },
                [6] = new Plan { First = 9, Second = 13 },
                [7] = new Plan { First = 10, Second = 14 },
                [8] = new Plan { First = 11, Second = 15 },
            });
            yield return PlayUntil(8);
            yield return WaitUntil(() => IsShown(UiNames.ScreenResult), what: "結果画面");

            Assert.AreEqual(53, View.GetPairs(0) * 10 + View.GetChips(0));
            Assert.AreEqual(53, View.GetPairs(1) * 10 + View.GetChips(1));
            Assert.AreEqual(View.GetPairs(0), View.GetPairs(1));
            StringAssert.Contains("1位", TextOf(UiNames.ResultRow(0)));
            StringAssert.Contains("あなた", TextOf(UiNames.ResultRow(0)), "金庫のペアを持つ方が上位");
            StringAssert.Contains("2位", TextOf(UiNames.ResultRow(1)), "同点優勝にならない");
            StringAssert.Contains("CPU", TextOf(UiNames.ResultRow(1)));
        }
    }
}
