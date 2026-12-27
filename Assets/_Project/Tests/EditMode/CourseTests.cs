using BeyondTheLastStar.Core.Astronomy;
using NUnit.Framework;
using Unity.Mathematics;

namespace BeyondTheLastStar.Tests
{
    public class CourseTests
    {
        [Test]
        public void FieldIsSeededAndLeavesRoomForTheApproach()
        {
            foreach (int seed in new[] { 81421, 17, StarSystem.DefaultSeed, int.MinValue })
            {
                var site = new AsteroidField(seed);
                var copy = new AsteroidField(seed);
                Assert.AreEqual(site.Center, copy.Center);
                Assert.AreNotEqual(site.Center, new AsteroidField(seed + 1).Center);
                Assert.Greater(math.length(site.Center), AsteroidField.DiscoveryRange);
                Assert.Less(math.length(site.Center.xy), AsteroidField.DiscoveryRange);
                for (int i = 0; i < site.Count; i++)
                {
                    Assert.AreEqual(site.Position(i), copy.Position(i));
                    Assert.Greater(math.distance(site.Position(i).xy, site.Center.xy), 110);
                    Assert.Greater(site.Position(i).z, 140);
                }
            }
        }

        [Test]
        public void TransferTracksMovingTargetsAndClearsBodies()
        {
            foreach (int seed in new[] { 81421, 17, StarSystem.DefaultSeed })
            {
                var start = new double3(1e11, 0, 0);
                var system = new StarSystem(seed, start);
                double begin = 60;
                int from = StarSystem.Home;
                foreach (int id in new[] { 3, 2 })
                {
                    double end = begin + PlanetTransfer.Duration(math.distance(start, system.Position(id, begin)) / 1000);
                    Assert.AreEqual(start, PlanetTransfer.Sample(system, from, id, start, begin, end, begin));
                    for (int i = 0; i <= 600; i++)
                    {
                        double t = math.lerp(begin, end, i / 600.0);
                        var p = PlanetTransfer.Sample(system, from, id, start, begin, end, t);
                        for (int b = 0; b < system.Count; b++)
                            Assert.Greater(math.distance(p, system.Position(b, t)), system[b].Radius);
                    }
                    start = PlanetTransfer.Sample(system, from, id, start, begin, end, end);
                    Assert.AreEqual(3.6, math.distance(start, system.Position(id, end)) / system[id].Radius, 1e-6);
                    begin = end;
                    from = id;
                }
            }
        }

        [Test]
        public void EveryPlanetAndMoonAcceptsTransfersAndTracksArrival()
        {
            foreach (int seed in new[] { 1, 5, 7307, 81421, 99 })
            {
                var system = new StarSystem(seed, new double3(1e11, -8e10, 3e10));
                Assert.IsFalse(PlanetTransfer.Supported(system, 0));
                Assert.IsFalse(PlanetTransfer.Supported(system, -1));
                Assert.IsFalse(PlanetTransfer.Supported(system, system.Count));
                for (int id = 1; id < system.Count; id++)
                {
                    Assert.IsTrue(PlanetTransfer.Supported(system, id));
                    int from = system[id].Parent > 0 ? system[id].Parent : id == 2 ? 3 : 2;
                    CheckTrip(system, from, id);
                    CheckTrip(system, id, from);
                    if (system[id].Satellite > 1) CheckTrip(system, system[id].Slot + 4 <= 8 ? system[id].Slot + 4 : id - 1, id);
                }
            }
        }

        private static void CheckTrip(StarSystem system, int from, int to)
        {
            double begin = 10000 + from * 771;
            var start = PlanetTransfer.Approach(system, from, begin);
            double end = begin + PlanetTransfer.Duration(math.distance(start, system.Position(to, begin)) / 1000);
            Assert.That(end - begin, Is.InRange(20.0, 60.0));
            Assert.AreEqual(start, PlanetTransfer.Sample(system, from, to, start, begin, end, begin));
            for (int step = 0; step <= 120; step++)
            {
                double t = math.lerp(begin, end, step / 120.0);
                var p = PlanetTransfer.Sample(system, from, to, start, begin, end, t);
                for (int b = 0; b < system.Count; b++)
                    if (math.distance(p, system.Position(b, t)) <= system[b].Radius)
                        Assert.Fail($"Seed {system.Seed} trip {from}-{to} intersects {b}");
            }
            var arrival = PlanetTransfer.Sample(system, from, to, start, begin, end, end);
            Assert.AreEqual(3.6, math.distance(arrival, system.Position(to, end)) / system[to].Radius, 1e-6);
        }

        [Test]
        public void BearingUsesShipAxesAndDoubleRange()
        {
            var offset = new double3(120000000000.125, 0, 0);
            var course = new Course(offset, quaternion.identity);
            Assert.AreEqual(90, course.Bearing, .001);
            Assert.AreEqual(120000000.000125, course.Km, .000001);
            Assert.AreEqual(1200, course.Estimate, .00001);
            Assert.AreEqual(0, new Course(offset, quaternion.RotateY(math.PI / 2)).Bearing, .001);
            Assert.AreEqual(-45, new Course(new double3(0,-1,1), quaternion.identity).Elevation, .001);
            Assert.AreEqual(0, new Course(double3.zero, quaternion.identity).Estimate);
        }

        [Test]
        public void CatalogSpeedsReferToParentOrbits()
        {
            var system = new StarSystem(7307, double3.zero);
            Assert.AreEqual(0, StarSystem.Generate(7307,0).OrbitalKmPerSecond);
            for (int i = 1; i < system.Count; i++)
            {
                var body = StarSystem.Generate(7307,i);
                double km = math.distance(body.Offset(0),body.Offset(1)) / 1000;
                Assert.AreEqual(km,body.OrbitalKmPerSecond,.00001);
            }
        }

        [Test]
        public void OnlyCurrentBridgeSelectionCanChangeTheCrewTarget()
        {
            var system = new StarSystem(7307, double3.zero);
            Assert.IsFalse(Course.CanPlot(3,2,2,false,system.Count));
            Assert.IsFalse(Course.CanPlot(3,2,4,true,system.Count));
            Assert.IsFalse(Course.CanPlot(0,2,2,true,system.Count));
            Assert.IsFalse(Course.CanPlot(-1,2,2,true,system.Count));
            Assert.IsFalse(Course.CanPlot(system.Count,2,2,true,system.Count));
            Assert.IsTrue(Course.CanPlot(1,2,2,true,system.Count));
            Assert.IsTrue(Course.CanPlot(8,2,2,true,system.Count));
        }
    }
}
