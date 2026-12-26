using BeyondTheLastStar.Core.Power;
using NUnit.Framework;

namespace BeyondTheLastStar.Tests
{
    public class HydraulicDoorTests
    {
        [TestCase(DoorMode.Active)]
        [TestCase(DoorMode.SoftLock)]
        [TestCase(DoorMode.HardLock)]
        public void BlackoutOpensInteriorOnlyAndPreservesMode(DoorMode mode)
        {
            var door = new HydraulicDoor();
            door.SetMode(mode);
            door.Step(false, false, 1, blackout: true, airlock: true);
            Assert.AreEqual(0, door.Travel);
            door.Step(false, false, 1, blackout: true);
            Assert.AreEqual(1, door.Travel);
            door.Step(false, true, 1);
            Assert.AreEqual(1, door.Travel);
            door.Step(false, false, 1);
            Assert.AreEqual(0, door.Travel);
            Assert.AreEqual(mode, door.Mode);
        }

        [Test]
        public void ActiveOpensAndWaitsForClearance()
        {
            var door = new HydraulicDoor();
            door.Step(true, false, .5f);
            Assert.AreEqual(1, door.Travel);
            door.Step(false, true, 1);
            Assert.IsTrue(door.Opening);
            door.Step(false, false, 1);
            Assert.AreEqual(0, door.Travel);
        }

        [Test]
        public void SoftRequiresButtonAndClosesDespiteNearbyPlayer()
        {
            var door = new HydraulicDoor();
            door.SetMode(DoorMode.SoftLock);
            door.Step(true, true, 1);
            Assert.AreEqual(0, door.Travel);
            Assert.IsTrue(door.Request(false));
            door.Step(true, false, 3);
            Assert.AreEqual(1, door.Travel);
            door.Step(true, false, 1);
            Assert.AreEqual(0, door.Travel);
        }

        [Test]
        public void HardCancelsButtonAndOnlyConsoleCanPulseIt()
        {
            var door = new HydraulicDoor();
            door.Request(false);
            door.SetMode(DoorMode.HardLock);
            Assert.IsFalse(door.Request(false));
            door.Step(true, true, 1);
            Assert.AreEqual(0, door.Travel);
            Assert.IsTrue(door.Request(true));
            door.Step(false, false, 6);
            Assert.AreEqual(1, door.Travel);
            door.Step(true, false, 1);
            Assert.AreEqual(0, door.Travel);
            Assert.AreEqual(DoorMode.HardLock, door.Mode);
            door.Reset();
            Assert.AreEqual(DoorMode.Active, door.Mode);
        }
    }
}
