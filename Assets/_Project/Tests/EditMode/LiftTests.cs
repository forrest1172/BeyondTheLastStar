using BeyondTheLastStar.Core.Power;
using NUnit.Framework;

namespace BeyondTheLastStar.Tests
{
    public sealed class LiftTests
    {
        [Test]
        public void ObstructionReopensGatesBeforeDeparture()
        {
            var car = new LiftState();
            Assert.IsTrue(car.Request(3, true));
            car.Step(.25f, true, false);
            Assert.Less(car.Aperture, 1);
            car.Step(.3f, true, true);
            Assert.IsTrue(car.OpenAt(0));
            Assert.AreEqual(0, car.Height);
            car.Step(.2f, true, false);
            Assert.IsTrue(car.OpenAt(0));
        }

        [Test]
        public void QueuedTripsOnlyOpenAtDockAndHaveContinuousHeight()
        {
            var car = new LiftState();
            Assert.IsFalse(car.Request(4, true));
            Assert.IsFalse(car.Request(-1, true));
            car.Request(3, true);
            car.Request(2, true);
            car.Request(2, true);
            bool visited = false;
            for (int i = 0; i < 900; i++)
            {
                float previous = car.Height;
                car.Step(.02f, true, false);
                Assert.Less(System.Math.Abs(car.Height - previous), .09f);
                if (car.Moving) Assert.AreEqual(0, car.Aperture);
                if (car.Aperture > 0) Assert.AreEqual(-5 * car.Floor, car.Height);
                visited |= car.OpenAt(3);
            }
            Assert.IsTrue(visited);
            Assert.IsTrue(car.OpenAt(2));
        }

        [Test]
        public void PowerLossFinishesCommittedTripAndCancelsWaitingCalls()
        {
            var car = new LiftState();
            car.Request(1,true);
            car.Request(3,true);
            car.Step(.5f,true,false);
            Assert.IsTrue(car.Moving);
            Assert.IsFalse(car.Request(2,false));
            for (int i=0; i<500; i++) car.Step(.02f,false,false);
            for (int i=0; i<500; i++) car.Step(.02f,true,false);
            Assert.IsTrue(car.OpenAt(1));
        }
    }
}
