using Data.Mesh;
using NUnit.Framework;
using System;
using System.Linq;
using System.Numerics;

namespace Simulation.Tests
{
    [TestFixture]
    public class ScenarioTests
    {
        private static readonly Vector3 destination = new Vector3(0, 0, 50);

        private readonly Player player = new Player { Force = new Force() };
        private readonly Blueprint blueprint = new Blueprint
        {
            Name = "Test",
            Mesh = Mesh.NewFromPoints("Test", [Vector3.Zero, Vector3.UnitX, Vector3.UnitZ], [], [], new NoLighting()),
            Acceleration = 3,
            MaxSpeed = 100,
            TurnRate = 1,
        };

        private Scenario scenario = null!;
        private Unit moving = null!;
        private Unit idle = null!;
        private Volume before = null!;

        [SetUp]
        public void SetUp()
        {
            scenario = new Scenario();
            moving = new Unit(player, blueprint, Vector3.Zero, Quaternion.Identity);
            idle = new Unit(player, blueprint, new Vector3(10, 0, 0), Quaternion.Identity);
            before = scenario.AddVolume(null!, [moving, idle]);
        }

        private Unit Latest(Unit unit) => scenario.Volumes[before.Id].Find([unit.Id]).Single();

        private void Order(Vector3 to, bool keepExisting) => scenario.GiveOrder(before.Id, [moving.Id], new MoveOrder { Destination = to }, keepExisting);

        [Test]
        public void Update_MovesTheUnit_WithoutChangingEarlierState()
        {
            Order(destination, keepExisting: false);
            var ordered = Latest(moving);

            scenario.Update(TimeSpan.FromSeconds(1)).Wait();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Latest(moving).Position.Z, Is.GreaterThan(0));
                Assert.That(Latest(moving).WorldMatrix.Translation, Is.EqualTo(Latest(moving).Position));
                Assert.That(ordered.Position, Is.EqualTo(Vector3.Zero));
                Assert.That(before.Find([moving.Id]).Single(), Is.SameAs(moving));
                Assert.That(moving.Orders, Is.Empty);
            }
        }

        [Test]
        public void Update_LeavesIdleUnitsAlone()
        {
            Order(destination, keepExisting: false);
            scenario.Update(TimeSpan.FromSeconds(1)).Wait();

            Assert.That(Latest(idle), Is.SameAs(idle));
        }

        [Test]
        public void Update_FinishesTheOrder_NearTheDestination()
        {
            Order(destination, keepExisting: false);
            scenario.Update(TimeSpan.FromMinutes(2)).Wait();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Latest(moving).Orders, Is.Empty);
                Assert.That(Latest(moving).Velocity, Is.Zero);
                Assert.That(Vector3.Distance(Latest(moving).Position, destination), Is.LessThan(1));
            }
        }

        [Test]
        public void GiveOrder_ReplacesOrQueues([Values] bool keepExisting)
        {
            Order(destination, keepExisting: false);
            Order(Vector3.Zero, keepExisting);

            Vector3[] expected = keepExisting ? [destination, Vector3.Zero] : [Vector3.Zero];
            Assert.That(Latest(moving).Orders.Select(o => o.Destination), Is.EqualTo(expected));
        }
    }
}
