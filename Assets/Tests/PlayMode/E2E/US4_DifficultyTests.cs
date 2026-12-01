using System.Collections;
using CardGame.Ai;
using CardGame.Core;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace CardGame.App.Tests.E2E
{
    /// <summary>US4: 設定画面で選んだ CPU の強さが試合の CPU に渡る。</summary>
    public class US4_DifficultyTests : E2ETestBase
    {
        [UnityTest]
        public IEnumerator SelectedDifficulty_IsUsedByCpuInMatch()
        {
            yield return StartApp();
            yield return Click(UiNames.ButtonStart);
            yield return Click(UiNames.PlayerCount(4));
            // 席2: ふつう→つよい、席3: ふつう→つよい→よわい、席4: ふつうのまま
            yield return Click(UiNames.SeatDifficulty(2));
            yield return Click(UiNames.SeatDifficulty(3));
            yield return Click(UiNames.SeatDifficulty(3));
            yield return Click(UiNames.ButtonBegin);
            yield return WaitUntil(() => IsShown(UiNames.ScreenMatch));

            Assert.AreEqual(CpuDifficulty.Strong, View.GetSeat(1).Difficulty);
            Assert.AreEqual(CpuDifficulty.Weak, View.GetSeat(2).Difficulty);
            Assert.AreEqual(CpuDifficulty.Normal, View.GetSeat(3).Difficulty);
            Assert.IsNull(App.Controller.BrainFor(0), "人間の席に CPU はいない");
            Assert.AreEqual(CpuDifficulty.Strong, ((CpuPlayer)App.Controller.BrainFor(1)).Profile.Difficulty);
            Assert.AreEqual(CpuDifficulty.Weak, ((CpuPlayer)App.Controller.BrainFor(2)).Profile.Difficulty);
            Assert.AreEqual(CpuDifficulty.Normal, ((CpuPlayer)App.Controller.BrainFor(3)).Profile.Difficulty);
            StringAssert.Contains("つよい", TextOf(UiNames.SeatPanelName(2)));
        }
    }
}
