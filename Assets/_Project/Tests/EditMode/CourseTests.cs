using BeyondTheLastStar.Core.Astronomy;
using NUnit.Framework;
using Unity.Mathematics;

namespace BeyondTheLastStar.Tests
{
    public class CourseTests
    {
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
            Assert.AreEqual(0, StarSystem.Generate(7307,0).OrbitalKmPerSecond);
            for (int i = 1; i < StarSystem.Count; i++)
            {
                var body = StarSystem.Generate(7307,i);
                double km = math.distance(body.Offset(0),body.Offset(1)) / 1000;
                Assert.AreEqual(km,body.OrbitalKmPerSecond,.00001);
            }
        }

        [Test]
        public void OnlyCurrentBridgeSelectionCanChangeTheCrewTarget()
        {
            Assert.IsFalse(Course.CanPlot(3,2,2,false));
            Assert.IsFalse(Course.CanPlot(3,2,4,true));
            Assert.IsFalse(Course.CanPlot(0,2,2,true));
            Assert.IsFalse(Course.CanPlot(-1,2,2,true));
            Assert.IsFalse(Course.CanPlot(StarSystem.Count,2,2,true));
            Assert.IsTrue(Course.CanPlot(1,2,2,true));
            Assert.IsTrue(Course.CanPlot(8,2,2,true));
        }
    }
}
