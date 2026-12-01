using System;
using NUnit.Framework;

namespace CardGame.Core.Tests
{
    public class MatchConfigTests
    {
        [Test]
        public void EmptyName_FallsBackToDefault()
        {
            Assert.AreEqual("プレイヤー1", new SeatConfig(0, "", PlayerKind.Human).DisplayName);
            Assert.AreEqual("プレイヤー3", new SeatConfig(2, "   ", PlayerKind.Cpu, CpuDifficulty.Strong).DisplayName);
            Assert.AreEqual("プレイヤー2", new SeatConfig(1, null, PlayerKind.Human).DisplayName);
            Assert.AreEqual("たろう", new SeatConfig(0, " たろう ", PlayerKind.Human).DisplayName);
        }

        [Test]
        public void SeatConfig_KeepsKindAndDifficulty()
        {
            var s = new SeatConfig(3, "x", PlayerKind.Cpu, CpuDifficulty.Weak);
            Assert.AreEqual(3, s.Seat);
            Assert.AreEqual(PlayerKind.Cpu, s.Kind);
            Assert.AreEqual(CpuDifficulty.Weak, s.Difficulty);
            Assert.AreEqual(CpuDifficulty.Normal, new SeatConfig(0, "y", PlayerKind.Cpu).Difficulty);
        }

        [Test]
        public void SeatConfig_InvalidSeat_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SeatConfig(-1, "a", PlayerKind.Human));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SeatConfig(4, "a", PlayerKind.Human));
        }

        [Test]
        public void MatchConfig_DefaultsAndSeatCount()
        {
            var config = MatchConfig.Create(PlayerKind.Human, PlayerKind.Cpu);
            Assert.AreEqual(2, config.PlayerCount);
            Assert.AreEqual(10, config.InitialChips);
            Assert.AreEqual(10, config.PairPoint);
            Assert.AreEqual(0, config.Seats[0].Seat);
            Assert.AreEqual(1, config.Seats[1].Seat);
            Assert.AreEqual(1, config.HumanCount);
        }

        [Test]
        public void MatchConfig_InvalidSeats_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new MatchConfig(null));
            Assert.Throws<ArgumentException>(() => MatchConfig.Create(PlayerKind.Human));
            Assert.Throws<ArgumentException>(() => MatchConfig.Create(PlayerKind.Human, PlayerKind.Cpu, PlayerKind.Cpu, PlayerKind.Cpu, PlayerKind.Cpu));
            // 席番号が並び順と一致しない
            Assert.Throws<ArgumentException>(() => new MatchConfig(new[]
            {
                new SeatConfig(1, "a", PlayerKind.Human),
                new SeatConfig(0, "b", PlayerKind.Human),
            }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new MatchConfig(new[]
            {
                new SeatConfig(0, "a", PlayerKind.Human),
                new SeatConfig(1, "b", PlayerKind.Human),
            }, initialChips: -1));
        }
    }
}
