using System;
using System.IO;
using UnityEngine;

namespace BeyondTheLastStar.Core.Survey
{
    // One host-owned FourDeckTest mining checkpoint per seed.
    public static class MiningSave
    {
        public const int Schema = 2;
        private const int DepositVersion = 1;

        [Serializable]
        private sealed class Record
        {
            public int schema, generator, deposit, seed, cargo, remaining;
            public Ore ore;
            public Cooling pump;
            public float heat;
            public bool tripped, beaconFile;
            public Design[] prints;
        }

        private static string FileName(string directory, int seed) =>
            Path.Combine(directory, $"mining-{seed}.json");

        public static SurveyState Read(string directory, int seed, int generator)
        {
            string path = FileName(directory, seed);
            if (!File.Exists(path)) throw new FileNotFoundException("No mining save for this seed.");
            if (new FileInfo(path).Length > 4096) throw new InvalidDataException("Oversized mining save.");
            var r = JsonUtility.FromJson<Record>(File.ReadAllText(path));
            return Validate(r, seed, generator);
        }

        private static SurveyState Validate(Record r, int seed, int generator)
        {
            if (r == null || (r.schema != 1 && r.schema != Schema) || r.generator != generator ||
                r.deposit != DepositVersion || r.seed != seed)
                throw new InvalidDataException("Incompatible mining save.");

            if (r.ore != SurveyState.Mineral(seed) || !Enum.IsDefined(typeof(Cooling), r.pump) ||
                r.cargo < 0 || r.cargo > SurveyState.Deposit || r.remaining < 0 ||
                !float.IsFinite(r.heat) || r.heat < 0 || r.heat > 100 ||
                (r.tripped ? r.heat <= 25 : r.heat >= 100) ||
                (r.pump == Cooling.Normal && r.cargo >= SurveyState.SealCost) ||
                (r.pump == Cooling.Leaking && r.cargo < SurveyState.SealCost))
                throw new InvalidDataException("Invalid mining save.");

            var result = new SurveyState();
            result.Restore(SurveyState.Vacant, false, 1, r.ore, r.cargo, heat: r.heat,
                tripped: r.tripped, pump: r.pump);
            if (r.schema == Schema)
            {
                if (r.prints == null || r.prints.Length > SurveyState.Deposit)
                    throw new InvalidDataException("Invalid print inventory.");
                result.Inventory.Reset(r.beaconFile);
                foreach (var id in r.prints)
                {
                    if (!result.Unlocked(id)) throw new InvalidDataException("Unknown or locked design.");
                    result.Inventory.Add(new PrintedPart(id, SurveyState.Vacant));
                }
                if (result.Inventory.Stored(Design.Seal) != (r.pump == Cooling.SealReady ? 1 : 0))
                    throw new InvalidDataException("Seal count does not match pump.");
            }
            if (result.Remaining != r.remaining) throw new InvalidDataException("Ore totals do not match.");
            return result;
        }

        public static void Write(string directory, int seed, int generator, SurveyState state)
        {
            if (!state.Complete) throw new InvalidOperationException("Scan A-01 before saving.");
            if (state.Cutting || state.Buffer != 0)
                throw new InvalidOperationException("Stop and bank ore before saving.");

            Directory.CreateDirectory(directory);
            string path = FileName(directory, seed);
            if (File.Exists(path)) Read(directory, seed, generator);
            var prints = new System.Collections.Generic.List<Design>();
            foreach (var part in state.Inventory.Parts)
                if (!PrintedPart.Equipment(part.Id)) prints.Add(part.Id);
            var record = new Record
            {
                schema = Schema, generator = generator, deposit = DepositVersion, seed = seed,
                ore = state.Result, cargo = state.Cargo, remaining = state.Remaining,
                prints = prints.ToArray(), beaconFile = state.Inventory.BeaconFile,
                pump = state.Pump, heat = state.Heat, tripped = state.Tripped
            };
            Validate(record, seed, generator);
            string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(temporary, JsonUtility.ToJson(record, true));
                if (File.Exists(path)) File.Replace(temporary, path, path + ".bak");
                else File.Move(temporary, path);
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }
    }
}
