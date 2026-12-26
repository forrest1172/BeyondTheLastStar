using BeyondTheLastStar.Core.Survey;
using NUnit.Framework;
using UnityEngine;

namespace BeyondTheLastStar.Tests
{
    public class SurveyTests
    {
        private static SurveyFix Fix(float range = 65, float angle = 0, float speed = 0) =>
            new(Quaternion.Euler(0, angle, 0) * Vector3.forward * range, speed);

        [Test]
        public void OnlyOneNearbyNonPilotCanControlStation()
        {
            var s = new SurveyState();
            Assert.IsFalse(s.Request(1, StationCommand.Enter, false, false));
            Assert.IsFalse(s.Request(1, StationCommand.Enter, true, true));
            Assert.IsTrue(s.Request(1, StationCommand.Enter, true, false));
            Assert.IsFalse(s.Request(2, StationCommand.Enter, true, false));
            Assert.IsFalse(s.Request(2, StationCommand.Scan, true, false));
            Assert.IsFalse(s.Request(1, (StationCommand)99, true, false));
            Assert.IsTrue(s.Request(1, StationCommand.Exit, false, false));
            Assert.IsTrue(s.Request(2, StationCommand.Enter, true, false));
        }

        [Test]
        public void ScanPausesAndResumesWithoutLosingSample()
        {
            var s = new SurveyState();
            s.Request(0, StationCommand.Enter, true, false);
            s.Request(0, StationCommand.Scan, true, false);
            s.Step(Fix(), 2, 7307);
            foreach (var invalid in new[] { Fix(34), Fix(96), Fix(65, 11), Fix(65, 0, 2.1f) })
                s.Step(invalid, 10, 7307);
            Assert.AreEqual(.4f, s.Progress);
            Assert.AreEqual(Ore.Unknown, s.Result);
            s.Step(Fix(), 3, 7307);
            Assert.IsTrue(s.Complete);
            var ore = s.Result;
            s.Request(0, StationCommand.Exit, true, false);
            Assert.AreEqual(ore, s.Result);
        }

        [Test]
        public void AbortAndDisconnectClearPartialScan()
        {
            var s = new SurveyState();
            s.Request(1, StationCommand.Enter, true, false);
            foreach (var cmd in new[] { StationCommand.Abort, StationCommand.Exit })
            {
                s.Request(1, StationCommand.Scan, true, false);
                s.Step(Fix(), 3, 42);
                s.Request(1, cmd, true, false);
                s.Step(Fix(), 9, 42);
                Assert.AreEqual(0, s.Progress);
                Assert.IsFalse(s.Armed);
            }
        }

        [Test]
        public void QualityRewardsAlignmentAndStillness()
        {
            Assert.AreEqual(100, Fix().Quality);
            Assert.Greater(Fix().Quality, Fix(65, 5, 1).Quality);
            Assert.AreEqual(0, Fix(65, 180).Quality);
        }
    }
}
