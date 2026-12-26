using System;
using System.IO;
using BeyondTheLastStar.Core.Survey;
using NUnit.Framework;

namespace BeyondTheLastStar.Tests
{
    public class MiningSaveTests
    {
        private string directory;
        private const int Seed = 7307;
        private string Slot => Path.Combine(directory, "mining-7307.json");

        [SetUp]
        public void Start() => directory = Directory.CreateDirectory(
            Path.Combine(Path.GetTempPath(), "Btls-" + Guid.NewGuid().ToString("N"))).FullName;

        [TearDown]
        public void Finish()
        {
            foreach (var file in Directory.GetFiles(directory)) File.Delete(file);
            Directory.Delete(directory);
        }

        [TestCase(Cooling.Normal, 1, 11)]
        [TestCase(Cooling.Leaking, 4, 8)]
        [TestCase(Cooling.SealReady, 2, 8)]
        [TestCase(Cooling.Repaired, 10, 0)]
        public void RoundTrip(Cooling stage, int cargo, int remaining)
        {
            var s = new SurveyState();
            s.Restore(7, false, 1, SurveyState.Mineral(Seed), cargo, heat: 85, tripped: true, pump: stage, carrier: 7);
            for (int i = 0; i < 3; i++)
            {
                MiningSave.Write(directory, Seed, 1, s);
                s = MiningSave.Read(directory, Seed, 1);
                Assert.AreEqual(stage, s.Pump);
                Assert.AreEqual(stage == Cooling.SealReady, s.Stored);
                Assert.AreEqual(cargo, s.Cargo);
                Assert.AreEqual(remaining, s.Remaining);
                Assert.AreEqual(SurveyState.Vacant, s.Operator);
                Assert.IsTrue(s.Tripped);
                Assert.AreEqual(85, s.Heat);
                if (stage != Cooling.Leaking) Assert.IsFalse(s.Print(Design.Seal, 7));
            }
        }

        [Test]
        public void CrewFilesAndPrintsSurviveReloadWithoutSessionOwners()
        {
            var s = new SurveyState();
            s.Restore(7, false, 1, SurveyState.Mineral(Seed), 8, pump: Cooling.Leaking);
            Assert.IsFalse(s.Print(Design.Mount, 7));
            s.Inventory.RecoverBeaconFile();
            Assert.IsTrue(s.Print(Design.Mount, 7));
            Assert.IsTrue(s.Print(Design.Capsule, 8));
            Assert.IsFalse(s.Print(Design.Seal, 7));
            Assert.IsTrue(s.Inventory.Drop(7, UnityEngine.Vector3.one));
            Assert.IsTrue(s.Print(Design.Seal, 7));
            Assert.IsTrue(s.Install(7));
            Assert.AreEqual(4, s.Remaining);
            MiningSave.Write(directory, Seed, 1, s);
            var loaded = MiningSave.Read(directory, Seed, 1);
            Assert.IsTrue(loaded.Unlocked(Design.Mount));
            Assert.AreEqual(1, loaded.Inventory.Stored(Design.Mount));
            Assert.AreEqual(1, loaded.Inventory.Stored(Design.Capsule));
            Assert.AreEqual(0, loaded.Inventory.Stored(Design.Seal));
            Assert.AreEqual(2, loaded.Cargo);
            Assert.AreEqual(4, loaded.Remaining);
            Assert.IsTrue(loaded.Print(Design.Capsule, 0));
            Assert.AreEqual(4, loaded.Remaining);
        }

        [Test]
        public void OriginalCheckpointRestoresOneReadySeal()
        {
            var s = new SurveyState();
            s.Restore(1, false, 1, SurveyState.Mineral(Seed), pump: Cooling.SealReady);
            MiningSave.Write(directory, Seed, 1, s);
            File.WriteAllText(Slot, File.ReadAllText(Slot).Replace("\"schema\": 2", "\"schema\": 1"));
            var loaded = MiningSave.Read(directory, Seed, 1);
            Assert.AreEqual(1, loaded.Inventory.Stored(Design.Seal));
            Assert.IsTrue(loaded.Unlocked(Design.Capsule));
            Assert.IsFalse(loaded.Unlocked(Design.Mount));
        }

        [Test]
        public void RefusesUnsafeOrIncompatibleWrites()
        {
            var s = new SurveyState();
            Assert.Throws<InvalidOperationException>(() => MiningSave.Write(directory, Seed, 1, s));
            s.Restore(1, false, 1, SurveyState.Mineral(Seed), buffer: 2);
            Assert.Throws<InvalidOperationException>(() => MiningSave.Write(directory, Seed, 1, s));
            s.Restore(1, false, 1, SurveyState.Mineral(Seed), cutting: true);
            Assert.Throws<InvalidOperationException>(() => MiningSave.Write(directory, Seed, 1, s));
            s.Request(1, StationCommand.Bank, true, false);
            MiningSave.Write(directory, Seed, 1, s);
            Assert.Throws<FileNotFoundException>(() => MiningSave.Read(directory, Seed + 1, 1));
            Assert.Throws<InvalidDataException>(() => MiningSave.Read(directory, Seed, 2));
            string bad = File.ReadAllText(Slot).Replace("\"remaining\": 12", "\"remaining\": 13");
            File.WriteAllText(Slot, bad);
            Assert.Throws<InvalidDataException>(() => MiningSave.Read(directory, Seed, 1));
            Assert.Throws<InvalidDataException>(() => MiningSave.Write(directory, Seed, 1, s));
            Assert.AreEqual(bad, File.ReadAllText(Slot));
        }
    }
}
