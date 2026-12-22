using NUnit.Framework;
using System.Numerics;

namespace Simulation.Physics.Tests
{
    [TestFixture]
    public class Vector3ExtensionsTests
    {
        private static readonly Vector3 first = new Vector3(1, -5, 3);
        private static readonly Vector3 second = new Vector3(-2, 4, 3);

        [Test]
        public void Min_IsPerComponent()
        {
            Assert.That(first.Min(second), Is.EqualTo(new Vector3(-2, -5, 3)));
        }

        [Test]
        public void Max_IsPerComponent()
        {
            Assert.That(first.Max(second), Is.EqualTo(new Vector3(1, 4, 3)));
        }

        [Test]
        public void Abs_IsPerComponent()
        {
            Assert.That(first.Abs(), Is.EqualTo(new Vector3(1, 5, 3)));
        }
    }
}
