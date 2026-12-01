using System.Linq;
using CardGame.App.Tutorial;
using CardGame.Core;
using NUnit.Framework;

namespace CardGame.App.Tests
{
    /// <summary>003: 練習試合の台本が盤面とルールに矛盾しないこと。</summary>
    public class TutorialScriptTests
    {
        [Test]
        public void Script_PlaysOutAsPlanned()
        {
            var match = TutorialScript.CreateMatch(TutorialScript.CreateConfig());
            Assert.AreEqual(0, match.CurrentPlayer, "最初の手番はあなた");
            Assert.AreEqual(PlayerKind.Human, match.GetSeat(0).Kind);
            Assert.AreEqual(PlayerKind.Cpu, match.GetSeat(1).Kind);
            Assert.AreEqual(TutorialScript.TeacherName, match.GetSeat(1).DisplayName);

            foreach (var turn in TutorialScript.Turns)
            {
                Assert.AreEqual(turn.TurnPlayer, match.CurrentPlayer);
                Assert.IsTrue(match.FlipFirst(turn.First).Ok);
                Assert.IsTrue(match.SubmitBid(0, turn.PlayerBid).Ok);
                Assert.IsTrue(match.SubmitBid(1, turn.TeacherBid).Ok);
                Assert.AreEqual(turn.TurnPlayer, match.Winner, "台本ではいつも手番の人が落札する（支払いは金庫へ）");
                Assert.IsTrue(match.FlipSecond(turn.Second).Ok);
                Assert.AreEqual(turn.ExpectMatch, match.LastMatched);
                Assert.IsTrue(match.AdvanceTurn().Ok);
            }

            var turns = match.History;
            Assert.AreEqual(3, turns.Count);
            Assert.AreEqual(1, turns[1].InterestPaid, "2 ターン目のあとに利息");
            Assert.AreEqual(10, turns[2].Jackpot, "3 ターン目は金庫のペアで 10 枚を総取り");
            Assert.IsTrue(match.IsJackpotSymbol(turns[2].FirstSymbol.Value));
            Assert.AreEqual(13, match.GetChips(0));
            Assert.AreEqual(9, match.GetChips(1));
            Assert.AreEqual(2, match.GetPairs(0));
            Assert.AreEqual(0, match.BankChips);
        }

        [Test]
        public void Steps_AreNumberedAndNonEmpty()
        {
            Assert.AreEqual(TutorialScript.StepCount, TutorialScript.Messages.Count);
            Assert.IsTrue(TutorialScript.Messages.All(m => !string.IsNullOrWhiteSpace(m)));
            StringAssert.Contains("得点", TutorialScript.Messages[0]);
            StringAssert.Contains("金庫", string.Join("", TutorialScript.Messages));
            StringAssert.Contains("利息", string.Join("", TutorialScript.Messages));
            StringAssert.Contains("履歴", string.Join("", TutorialScript.Messages));
        }
    }
}
