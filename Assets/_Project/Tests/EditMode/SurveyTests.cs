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

        private static SurveyState Ready()
        {
            var s = new SurveyState();
            s.Request(1, StationCommand.Enter, true, false);
            Assert.IsFalse(s.Request(1, StationCommand.Cut, true, false));
            s.Request(1, StationCommand.Scan, true, false);
            s.Step(Fix(), 6, 42);
            return s;
        }

        [Test]
        public void SealUsesBankedOreOnceWithoutRefillingRock()
        {
            var s = Ready();
            Assert.IsFalse(s.Install(7));
            s.Request(1, StationCommand.Cut, true, false);
            s.Step(Fix(), 2, 42);
            s.CheckPump();
            Assert.IsFalse(s.Print(Design.Seal, 7));
            s.Request(1, StationCommand.Bank, true, false);
            s.CheckPump();
            Assert.AreEqual(Cooling.Leaking, s.Pump);
            s.Step(Fix(), 1, 42);
            Assert.AreEqual(39, s.Heat);
            Assert.IsFalse(s.Install(7));
            Assert.IsTrue(s.Print(Design.Seal, 7));
            Assert.IsFalse(s.Print(Design.Seal, 7));
            Assert.AreEqual(0, s.Cargo);
            Assert.AreEqual(10, s.Remaining);
            Assert.AreEqual(5, s.CoolingRate);
            Assert.IsTrue(s.Install(7));
            Assert.IsFalse(s.Install(7));
            s.Step(Fix(), 1, 42);
            Assert.AreEqual(29, s.Heat);
            s.Request(1, StationCommand.Cut, true, false);
            s.Step(Fix(), 2, 42);
            s.Request(1, StationCommand.Bank, true, false);
            s.CheckPump();
            Assert.AreEqual(Cooling.Repaired, s.Pump);
            Assert.AreEqual(8, s.Remaining);
        }

        [Test]
        public void DeckItemCannotBeTakenThroughLockerOrClaimedTwice()
        {
            var s = new SurveyState();
            s.Restore(1, false, 1, Ore.Cobalt, 0, pump: Cooling.SealReady, carrier: 7);
            Assert.IsFalse(s.Inventory.Drop(0, UnityEngine.Vector3.zero));
            Assert.IsTrue(s.Inventory.Drop(7, UnityEngine.Vector3.one));
            Assert.IsFalse(s.Stored);
            Assert.IsFalse(s.Inventory.Move(Design.Seal, SurveyState.Vacant, 0));
            Assert.IsFalse(s.Install(7));
            Assert.IsTrue(s.Inventory.Pickup(0, 0));
            Assert.IsFalse(s.Inventory.Pickup(7, 0));
            Assert.IsTrue(s.Install(0));
            Assert.AreEqual(10, s.Remaining);
        }

        [Test]
        public void LibraryUnlocksAndPrintsReserveRepairStock()
        {
            var s = new SurveyState();
            Assert.IsTrue(s.Unlocked(Design.Seal));
            Assert.IsFalse(s.Unlocked(Design.Capsule));
            s.Restore(1, false, 1, Ore.Cobalt, 3, pump: Cooling.Leaking);
            Assert.IsFalse(s.Print((Design)255, 1));
            Assert.IsFalse(s.Print(Design.Mount, 1));
            Assert.IsTrue(s.Print(Design.Capsule, 1));
            Assert.IsFalse(s.Install(1));
            Assert.IsFalse(s.Print(Design.Capsule, 2));
            Assert.IsTrue(s.Print(Design.Seal, 2));
            Assert.IsTrue(s.Inventory.Drop(2, UnityEngine.Vector3.one));
            Assert.IsFalse(s.Inventory.Pickup(1, 1));
            Assert.IsTrue(s.Inventory.Pickup(3, 1));
            Assert.AreEqual(9, s.Remaining);
            Assert.AreEqual(0, s.Cargo);
        }

        [Test]
        public void SingleSlotCannotDuplicateOrStealPart()
        {
            var s = new SurveyState();
            s.Restore(1, false, 1, Ore.Cobalt, 5, pump: Cooling.Leaking);
            Assert.IsTrue(s.Print(Design.Seal, 0));
            Assert.IsFalse(s.Print(Design.Seal, 0));
            Assert.IsFalse(s.Inventory.Move(Design.Seal, 0, 0));
            Assert.IsFalse(s.Inventory.Move(Design.Seal, SurveyState.Vacant, 2));
            Assert.IsTrue(s.Inventory.Move(Design.Seal, 0, 2));
            Assert.IsFalse(s.Install(0));
            Assert.IsFalse(s.Inventory.Move(Design.Seal, 0, SurveyState.Vacant));
            Assert.IsTrue(s.Inventory.Move(Design.Seal, 2, SurveyState.Vacant));
            Assert.IsTrue(s.Stored);
            Assert.IsFalse(s.Install(SurveyState.Vacant));
            Assert.IsTrue(s.Inventory.Move(Design.Seal, SurveyState.Vacant, 0));
            Assert.IsTrue(s.Install(0));
            Assert.IsFalse(s.Carries(0));
            Assert.AreEqual(3, s.Cargo);
        }

        [Test]
        public void SealSnapshotAndSessionResetPreserveAccounting()
        {
            var s = new SurveyState();
            s.Restore(1, false, 1, Ore.Cobalt, 3, 1, pump: Cooling.SealReady, carrier: 7);
            Assert.AreEqual(6, s.Remaining);
            Assert.IsTrue(s.Install(7));
            Assert.AreEqual(6, s.Remaining);
            s.Restore(SurveyState.Vacant, false, 0, Ore.Unknown);
            Assert.AreEqual(Cooling.Normal, s.Pump);
            Assert.AreEqual(12, s.Remaining);
        }

        [Test]
        public void BankOnceAndPauseOutsideLock()
        {
            var s = Ready();
            Assert.IsFalse(s.Request(2, StationCommand.Cut, true, false));
            Assert.IsTrue(s.Request(1, StationCommand.Cut, true, false));
            Assert.IsFalse(s.Request(1, StationCommand.Cut, true, false));
            s.Step(Fix(150), 5, 42);
            Assert.AreEqual(0, s.Buffer);
            s.Step(Fix(), 3, 42);
            Assert.IsFalse(s.Request(2, StationCommand.Bank, true, false));
            Assert.IsTrue(s.Request(1, StationCommand.Bank, true, false));
            Assert.IsFalse(s.Request(1, StationCommand.Bank, true, false));
            Assert.AreEqual(3, s.Cargo);
            Assert.AreEqual(9, s.Remaining);
        }

        [Test]
        public void TripProtectsCargoAndRequiresCooldown()
        {
            var s = Ready();
            s.Request(1, StationCommand.Cut, true, false);
            s.Step(Fix(), 2, 42);
            s.Request(1, StationCommand.Bank, true, false);
            s.Request(1, StationCommand.Cut, true, false);
            s.Step(Fix(), 3, 42);
            Assert.IsTrue(s.Tripped);
            Assert.AreEqual(2, s.Cargo);
            Assert.AreEqual(10, s.Remaining);
            Assert.IsFalse(s.Request(1, StationCommand.Cut, true, false));
            s.Step(Fix(), 8, 42);
            Assert.IsTrue(s.Request(1, StationCommand.Cut, true, false));
        }

        [Test]
        public void ExitStopsCutterAndReplacementCanFinishDeposit()
        {
            var s = Ready();
            s.Request(1, StationCommand.Cut, true, false);
            s.Step(Fix(), 2, 42);
            s.Request(1, StationCommand.Exit, false, false);
            s.Step(Fix(), 10, 42);
            Assert.AreEqual(2, s.Buffer);
            s.Request(2, StationCommand.Enter, true, false);
            for (int i = 0; i < 3; i++)
            {
                s.Request(2, StationCommand.Cut, true, false);
                s.Step(Fix(), 4, 42);
                s.Request(2, StationCommand.Bank, true, false);
                s.Step(Fix(), 10, 42);
            }
            Assert.AreEqual(SurveyState.Deposit, s.Cargo);
            Assert.IsFalse(s.Request(2, StationCommand.Cut, true, false));
        }

        [Test]
        public void PowerCutStopsToolsWithoutLosingOrBankingOre()
        {
            var s = Ready();
            s.Request(1, StationCommand.Cut, true, false);
            s.Step(Fix(), 2, 42);
            s.StopTools();
            s.Step(Fix(), 6, 42);
            Assert.IsFalse(s.Cutting);
            Assert.AreEqual(2, s.Buffer);
            Assert.AreEqual(0, s.Cargo);
            Assert.AreEqual(10, s.Remaining);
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
