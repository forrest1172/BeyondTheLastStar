using BeyondTheLastStar.Core.Survey;
using NUnit.Framework;
using UnityEngine;

namespace BeyondTheLastStar.Tests
{
    public class SurveyTests
    {
        [Test]
        public void PackKeepsDistinctPartsAndReturnsAllPrintsOnDisconnect()
        {
            var stock = new PrintInventory();
            stock.IssueLamp(1);
            stock.IssueLamp(1);
            stock.Add(new PrintedPart(Design.Seal, 1));
            stock.Add(new PrintedPart(Design.Capsule, 1));
            stock.Add(new PrintedPart(Design.Mount, 1));
            Assert.AreEqual(4, stock.Parts.Count);
            Assert.IsFalse(stock.Move(Design.Flashlight, 1, SurveyState.Vacant));
            Assert.IsTrue(stock.Drop(1, Vector3.one, Design.Capsule));
            Assert.IsTrue(stock.Has(Design.Seal, 1));
            Assert.IsTrue(stock.Pickup(1, 2));
            stock.Add(new PrintedPart(Design.Capsule, SurveyState.Vacant));
            Assert.IsTrue(stock.Move(Design.Capsule, SurveyState.Vacant, 1));
            Assert.AreEqual(Design.Capsule, stock.At(1, 2, out int count));
            Assert.AreEqual(2, count);
            stock.Release(1);
            Assert.AreEqual(1, stock.Stored(Design.Seal));
            Assert.AreEqual(2, stock.Stored(Design.Capsule));
            Assert.AreEqual(1, stock.Stored(Design.Mount));
            Assert.AreEqual(4, stock.Parts.Count);
        }

        [Test]
        public void LampsCanChangeHandsWithoutDuplicatingOrGrowingPastCrewCapacity()
        {
            var stock = new PrintInventory();
            for (ulong i = 0; i < 8; i++) stock.IssueLamp(i);
            Assert.IsTrue(stock.Drop(0, Vector3.one, Design.Flashlight));
            Assert.IsFalse(stock.Pickup(1, 0));
            Assert.IsTrue(stock.Drop(1, Vector3.right, Design.Flashlight));
            Assert.IsTrue(stock.Pickup(1, 0));
            stock.Release(0);
            stock.IssueLamp(8);
            Assert.AreEqual(8, stock.Parts.Count);
            Assert.IsTrue(stock.Has(Design.Flashlight, 8));
            Assert.AreEqual(0, stock.Spent);
        }

        [Test]
        public void ArrangeStacksAcrossBeltAndBagRejectsInvalidAndStaleRequests()
        {
            var stock = new PrintInventory();
            stock.IssueLamp(0);
            stock.Add(new PrintedPart(Design.Mount, 0));
            stock.Add(new PrintedPart(Design.Mount, 0));
            Assert.IsFalse(stock.Arrange(1, 1, 9, Design.Mount, Design.None, false));
            Assert.IsFalse(stock.Arrange(0, 1, 36, Design.Mount, Design.None, false));
            Assert.IsTrue(stock.Arrange(0, 1, 35, Design.Mount, Design.None, true));
            Assert.AreEqual(Design.Mount, stock.At(0, 1, out int n));
            Assert.AreEqual(1, n);
            Assert.IsTrue(stock.Arrange(0, 0, 35, Design.Flashlight, Design.Mount, false));
            Assert.IsFalse(stock.Arrange(0, 0, 35, Design.Flashlight, Design.Mount, false));
            Assert.IsTrue(stock.Drop(0, Vector3.one, Design.Mount, 1));
            Assert.AreEqual(Design.None, stock.At(0, 1, out _));
            Assert.IsTrue(stock.Pickup(0, 2));
            Assert.AreEqual(Design.Mount, stock.At(0, 0, out n));
            Assert.AreEqual(2, n);
            Assert.AreEqual(Design.Flashlight, stock.At(0, 35, out _));
        }

        [Test]
        public void MagazineSurvivesDropAndTransfer()
        {
            var items = new PrintInventory();
            items.Issue(0, Design.Sable);
            items.Issue(0, Design.Sable);
            Assert.AreEqual(1, items.Parts.Count);
            Assert.IsFalse(items.UseWeapon(1, Design.Sable, false));
            for (int i = 0; i < 12; i++) Assert.IsTrue(items.UseWeapon(0, Design.Sable, false));
            Assert.IsFalse(items.UseWeapon(0, Design.Sable, false));
            Assert.IsTrue(items.Drop(0, Vector3.one, Design.Sable));
            Assert.IsTrue(items.Pickup(1, 0));
            Assert.IsFalse(items.UseWeapon(1, Design.Sable, false));
            Assert.IsTrue(items.UseWeapon(1, Design.Sable, true));
            Assert.AreEqual(12, items.Parts[0].Ammo);
            Assert.AreEqual(12, items.Parts[0].Reserve);
            Assert.AreEqual(0, items.Spent);
        }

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
            Assert.IsFalse(s.Inventory.Drop(0, UnityEngine.Vector3.zero, Design.Seal));
            Assert.IsTrue(s.Inventory.Drop(7, UnityEngine.Vector3.one, Design.Seal));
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
            Assert.IsTrue(s.Inventory.Drop(2, UnityEngine.Vector3.one, Design.Seal));
            Assert.IsTrue(s.Inventory.Pickup(1, 1));
            Assert.IsFalse(s.Inventory.Pickup(3, 1));
            Assert.AreEqual(9, s.Remaining);
            Assert.AreEqual(0, s.Cargo);
        }

        [Test]
        public void MatchingSlotCannotDuplicateOrStealPart()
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
