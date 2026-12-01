using System.Collections;
using System.Linq;
using CardGame.Core;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace CardGame.App.Tests.E2E
{
    /// <summary>US2: 席を設定して2〜4人で遊び、もう一度遊ぶ（受け入れシナリオ 1〜8）。</summary>
    public class US2_SetupFlowTests : E2ETestBase
    {
        [UnityTest]
        public IEnumerator Scenario1_TitleStartOpensSetup()
        {
            yield return StartApp();
            Assert.IsTrue(IsShown(UiNames.ScreenTitle));
            StringAssert.Contains("めくりオークション", TextOf("Title.Logo"));
            Assert.IsTrue(IsShown(UiNames.ButtonQuit));
            yield return Click(UiNames.ButtonStart);
            Assert.IsTrue(IsShown(UiNames.ScreenSetup));
            Assert.IsFalse(IsShown(UiNames.ScreenTitle));
        }

        [UnityTest]
        public IEnumerator Scenario2and3_PlayerCountAndCpuDifficulty()
        {
            yield return StartApp();
            yield return Click(UiNames.ButtonStart);
            foreach (var n in new[] { 3, 4, 2 })
            {
                yield return Click(UiNames.PlayerCount(n));
                for (var s = 1; s <= 4; s++)
                {
                    Assert.AreEqual(s <= n, IsShown(UiNames.Seat(s)), $"{n}人のとき席{s}");
                }
            }
            // 席1は人間（難易度なし）、席2は CPU（難易度あり）が初期値
            Assert.AreEqual("人間", TextOf(UiNames.SeatKind(1)));
            Assert.IsFalse(IsShown(UiNames.SeatDifficulty(1)));
            Assert.AreEqual("CPU", TextOf(UiNames.SeatKind(2)));
            Assert.IsTrue(IsShown(UiNames.SeatDifficulty(2)));
            Assert.AreEqual("ふつう", TextOf(UiNames.SeatDifficulty(2)));

            yield return Click(UiNames.SeatKind(1));
            Assert.AreEqual("CPU", TextOf(UiNames.SeatKind(1)));
            Assert.IsTrue(IsShown(UiNames.SeatDifficulty(1)), "CPU にすると強さが選べる");
            yield return Click(UiNames.SeatDifficulty(1));
            Assert.AreEqual("つよい", TextOf(UiNames.SeatDifficulty(1)));
            yield return Click(UiNames.SeatDifficulty(1));
            Assert.AreEqual("よわい", TextOf(UiNames.SeatDifficulty(1)));
            yield return Click(UiNames.SeatKind(1));
            Assert.AreEqual("人間", TextOf(UiNames.SeatKind(1)));
            Assert.IsFalse(IsShown(UiNames.SeatDifficulty(1)));
        }

        [UnityTest]
        public IEnumerator Scenario4_ThreePlayersUse4x5()
        {
            yield return StartApp();
            yield return SetupAndBegin(3, PlayerKind.Human, PlayerKind.Cpu, PlayerKind.Cpu);
            Assert.AreEqual(3, View.PlayerCount);
            Assert.AreEqual(4, View.Rows);
            Assert.AreEqual(5, View.Columns);
            Assert.IsTrue(IsShown(UiNames.Card(19)));
            Assert.IsNull(Find(UiNames.Card(20)));
            Assert.IsTrue(IsShown(UiNames.SeatPanel(3)));
        }

        [UnityTest]
        public IEnumerator Scenario5_FourPlayersUse4x6()
        {
            yield return StartApp();
            yield return SetupAndBegin(4, PlayerKind.Human, PlayerKind.Cpu, PlayerKind.Cpu, PlayerKind.Cpu);
            Assert.AreEqual(4, View.Rows);
            Assert.AreEqual(6, View.Columns);
            Assert.IsTrue(IsShown(UiNames.Card(23)));
            Assert.IsTrue(IsShown(UiNames.SeatPanel(4)));
        }

        [UnityTest]
        public IEnumerator Scenario8_AllCpuFinishesAutomatically_ThenAgainAndTitle()
        {
            yield return StartApp(timeScale: 0.001f);
            yield return SetupAndBegin(4, PlayerKind.Cpu, PlayerKind.Cpu, PlayerKind.Cpu, PlayerKind.Cpu);
            yield return WaitUntil(() => IsShown(UiNames.ScreenResult), 60f, "CPU 同士の試合が終わる");
            Assert.AreEqual(MatchPhase.Finished, View.Phase);
            Assert.IsTrue(IsShown(UiNames.ResultRow(3)));

            // US2-6: もう一度 → 同じ設定で新しい対戦
            var previous = View;
            yield return Click(UiNames.ButtonAgain);
            yield return WaitUntil(() => IsShown(UiNames.ScreenMatch));
            Assert.AreNotSame(previous, View);
            Assert.AreEqual(4, View.PlayerCount);
            Assert.IsTrue(Enumerable.Range(0, 4).All(s => View.GetSeat(s).Kind == PlayerKind.Cpu));

            // US2-7: 結果 → タイトルへ
            yield return WaitUntil(() => IsShown(UiNames.ScreenResult), 60f, "2試合目が終わる");
            yield return Click(UiNames.ButtonResultToTitle);
            Assert.IsTrue(IsShown(UiNames.ScreenTitle));
            Assert.IsFalse(IsShown(UiNames.ScreenResult));
        }

        [UnityTest]
        public IEnumerator Setup_NamesAndBackButton()
        {
            yield return StartApp();
            yield return Click(UiNames.ButtonStart);
            Assert.AreEqual("プレイヤー1", TextOf(UiNames.SeatName(1)));
            yield return Click(UiNames.ButtonBack);
            Assert.IsTrue(IsShown(UiNames.ScreenTitle));
            yield return Click(UiNames.ButtonStart);
            yield return Click(UiNames.PlayerCount(3));
            yield return Click(UiNames.ButtonBegin);
            yield return WaitUntil(() => IsShown(UiNames.ScreenMatch));
            Assert.AreEqual("プレイヤー1", View.GetSeat(0).DisplayName);
            Assert.AreEqual(PlayerKind.Human, View.GetSeat(0).Kind);
            Assert.AreEqual(PlayerKind.Cpu, View.GetSeat(2).Kind);
        }
    }
}
