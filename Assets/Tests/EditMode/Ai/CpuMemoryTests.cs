using CardGame.Core;
using NUnit.Framework;

namespace CardGame.Ai.Tests
{
    public class CpuMemoryTests
    {
        [Test]
        public void Observe_WithCertainChance_Remembers()
        {
            var mem = new CpuMemory(1.0, new SeededRandom(1));
            Assert.IsTrue(mem.Observe(3, 5));
            Assert.IsTrue(mem.Knows(3));
            Assert.AreEqual(5, mem.Recall(3));
            Assert.AreEqual(1, mem.Count);
        }

        [Test]
        public void Observe_WithZeroChance_Forgets()
        {
            var mem = new CpuMemory(0.0, new SeededRandom(1));
            Assert.IsFalse(mem.Observe(3, 5));
            Assert.IsFalse(mem.Knows(3));
            Assert.IsNull(mem.Recall(3));
        }

        [Test]
        public void Observe_RemembersAtRoughlyTheGivenRate()
        {
            var mem = new CpuMemory(0.7, new SeededRandom(99));
            var remembered = 0;
            for (var i = 0; i < 2000; i++)
            {
                if (mem.Observe(i, i % 12))
                {
                    remembered++;
                }
            }
            Assert.That(remembered / 2000.0, Is.InRange(0.65, 0.75));
        }

        [Test]
        public void Observe_AlreadyKnown_StaysKnown()
        {
            var mem = new CpuMemory(1.0, new SeededRandom(1));
            mem.Observe(2, 4);
            var forgetful = new CpuMemory(0.0, new SeededRandom(1));
            Assert.IsTrue(mem.Observe(2, 4), "一度覚えた位置は再観測で忘れない");
            Assert.IsFalse(forgetful.Observe(2, 4));
        }

        [Test]
        public void Forget_RemovesTakenCards()
        {
            var mem = new CpuMemory(1.0, new SeededRandom(1));
            mem.Observe(1, 0);
            mem.Observe(2, 0);
            mem.Forget(1);
            Assert.IsFalse(mem.Knows(1));
            Assert.IsTrue(mem.Knows(2));
            mem.Forget(42); // 知らない位置を忘れても例外にならない
        }

        [Test]
        public void FindPartner_ReturnsOtherPositionWithSameSymbol()
        {
            var mem = new CpuMemory(1.0, new SeededRandom(1));
            mem.Observe(1, 7);
            mem.Observe(9, 7);
            mem.Observe(4, 2);
            Assert.AreEqual(9, mem.FindPartner(7, 1));
            Assert.AreEqual(1, mem.FindPartner(7, 9));
            Assert.IsNull(mem.FindPartner(2, 4));
            Assert.IsNull(mem.FindPartner(11, 0));
        }

        [Test]
        public void InvalidChance_Throws()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new CpuMemory(-0.1, new SeededRandom(1)));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new CpuMemory(1.1, new SeededRandom(1)));
            Assert.Throws<System.ArgumentNullException>(() => new CpuMemory(0.5, null));
        }
    }
}
