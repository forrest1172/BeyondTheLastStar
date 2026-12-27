using BeyondTheLastStar.Core.Astronomy;
using NUnit.Framework;
using Unity.Mathematics;

namespace BeyondTheLastStar.Tests
{
    public class StarSystemTests
    {
        private static readonly double3 Anchor = new(149597870700.125, -83700000000.25, 31000000000.5);

        [TestCase(0)]
        [TestCase(7307)]
        [TestCase(999999999)]
        public void ReverseOrderReproducesAllRecords(int seed)
        {
            var forward = new StarSystem(seed, Anchor);
            for (int i = StarSystem.Count - 1; i >= 0; --i)
            {
                StarSystem.Generate(seed + 1, i);
                Assert.AreEqual(forward[i], StarSystem.Generate(seed, i));
            }
        }

        [Test]
        public void WorldsAreDiverseAndRingsBelongOnlyToGiants()
        {
            bool rings = false, bare = false;
            for (int seed = 0; seed < 64; seed++)
            {
                var system = new StarSystem(seed, Anchor);
                var kinds = new System.Collections.Generic.HashSet<StarSystem.World>();
                for (int i = 1; i < StarSystem.Count; i++)
                {
                    var body = system[i];
                    kinds.Add(body.Kind);
                    if (body.Rings) Assert.AreEqual(StarSystem.World.Giant, body.Kind);
                    if (body.Kind == StarSystem.World.Mixed) Assert.That(body.Water, Is.InRange(.35, .7));
                }
                Assert.AreEqual(6, kinds.Count);
                rings |= system[StarSystem.Home].Rings;
                bare |= !system[StarSystem.Home].Rings;
            }
            Assert.IsTrue(rings && bare);
        }

        [Test]
        public void DifferentSeedChangesOrbit()
        {
            Assert.AreNotEqual(StarSystem.Generate(1, 2).Orbit, StarSystem.Generate(2, 2).Orbit);
        }

        [Test]
        public void OrbitsCloseRelativeToMovingParents()
        {
            var system = new StarSystem(7307, Anchor);
            for (int i = 1; i < StarSystem.Count; i++)
            {
                var body = system[i];
                double3 RelativeAt(double t) => system.Position(i, t) - system.Position(body.Parent, t);
                Assert.Less(math.distance(RelativeAt(0), RelativeAt(body.Period)), .001);
                Assert.AreEqual(body.Orbit, math.length(RelativeAt(12345678)), .001);
                Assert.Less(math.length(RelativeAt(0) + RelativeAt(body.Period / 2)), .001);
            }
        }

        [Test]
        public void RejoiningAtSameEpochReproducesPositions()
        {
            var first = new StarSystem(91, Anchor);
            var second = new StarSystem(91, Anchor);
            for (int i = 0; i < StarSystem.Count; i++)
            {
                first.Position(i, 99);
                Assert.AreEqual(first.Position(i, 120.25), second.Position(i, 120.25));
            }
        }
    }
}
