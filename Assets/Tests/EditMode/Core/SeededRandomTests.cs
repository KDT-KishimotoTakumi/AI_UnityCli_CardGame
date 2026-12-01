using System.Linq;
using NUnit.Framework;

namespace CardGame.Core.Tests
{
    public class SeededRandomTests
    {
        [Test]
        public void SameSeed_ProducesSameSequence()
        {
            var a = new SeededRandom(42);
            var b = new SeededRandom(42);
            var sa = Enumerable.Range(0, 50).Select(_ => a.Next(100)).ToArray();
            var sb = Enumerable.Range(0, 50).Select(_ => b.Next(100)).ToArray();
            CollectionAssert.AreEqual(sa, sb);
        }

        [Test]
        public void Next_StaysInRange()
        {
            var r = new SeededRandom(7);
            for (var i = 0; i < 1000; i++)
            {
                var v = r.Next(5);
                Assert.That(v, Is.InRange(0, 4));
            }
        }

        [Test]
        public void NextDouble_StaysInUnitInterval()
        {
            var r = new SeededRandom(3);
            for (var i = 0; i < 1000; i++)
            {
                var v = r.NextDouble();
                Assert.That(v, Is.GreaterThanOrEqualTo(0.0).And.LessThan(1.0));
            }
        }

        [Test]
        public void Next_WithNonPositiveMax_Throws()
        {
            var r = new SeededRandom(1);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => r.Next(0));
        }
    }
}
