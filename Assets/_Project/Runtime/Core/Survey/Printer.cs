using System.Collections.Generic;
using UnityEngine;

namespace BeyondTheLastStar.Core.Survey
{
    // Stable IDs in mining saves and network messages. Asset paths never come from peers.
    public enum Design : byte { None, Seal, Capsule, Mount, Flashlight }

    public readonly struct Blueprint
    {
        public readonly Design Id;
        public readonly string File, Label, Source;
        public readonly int Cost;

        private Blueprint(Design id, string file, string label, int cost, string source)
        {
            Id = id;
            File = file;
            Label = label;
            Cost = cost;
            Source = source;
        }

        public static readonly IReadOnlyList<Blueprint> Library = new[]
        {
            new Blueprint(Design.Seal, "coolant_seal.stl", "Coolant seal", SurveyState.SealCost, "Ship standard"),
            new Blueprint(Design.Capsule, "sample_capsule.stl", "Sample capsule", 1, "Scan A-01 at Survey"),
            new Blueprint(Design.Mount, "beacon_mount.stl", "Beacon mount", 3, "Repair the EVA navigation light")
        };

        public static Blueprint Get(Design id)
        {
            if (id == Design.Flashlight) return new Blueprint(id, "", "Flashlight", 0, "Crew equipment");
            for (int i = 0; i < Library.Count; i++)
                if (Library[i].Id == id) return Library[i];
            return default;
        }
    }

    public struct PrintedPart
    {
        public Design Id;
        public ulong Carrier;
        public bool Dropped;
        public Vector3 Point;
        public bool Stored => !Dropped && Carrier == SurveyState.Vacant;

        public PrintedPart(Design id, ulong carrier)
        {
            Id = id;
            Carrier = carrier;
            Dropped = false;
            Point = default;
        }
    }

    public sealed class PrintInventory
    {
        private readonly List<PrintedPart> parts = new(SurveyState.Deposit);
        public IReadOnlyList<PrintedPart> Parts => parts;
        public bool BeaconFile { get; private set; }
        public void RecoverBeaconFile() => BeaconFile = true;

        public int Spent
        {
            get
            {
                int total = 0;
                foreach (var item in parts) total += Blueprint.Get(item.Id).Cost;
                return total;
            }
        }

        public void Reset(bool beaconFile)
        {
            BeaconFile = beaconFile;
            parts.Clear();
        }

        public void Add(PrintedPart part) => parts.Add(part);

        public int Find(Design id, ulong owner)
        {
            for (int i = 0; i < parts.Count; i++)
            {
                var part = parts[i];
                if ((id == Design.None || part.Id == id) && !part.Dropped && part.Carrier == owner) return i;
            }
            return -1;
        }

        public const int MaxItems = SurveyState.Deposit + 8;

        public bool Has(Design id, ulong owner) =>
            owner != SurveyState.Vacant && id != Design.None && Find(id, owner) >= 0;

        // Reissue a loose lamp after disconnects so repeated joins cannot grow the snapshot.
        public void IssueLamp(ulong owner)
        {
            if (owner == SurveyState.Vacant || Has(Design.Flashlight, owner)) return;
            int lamps = 0, loose = -1;
            for (int i = 0; i < parts.Count; i++)
            {
                if (parts[i].Id != Design.Flashlight) continue;
                lamps++;
                if (parts[i].Dropped) loose = i;
            }
            var lamp = new PrintedPart(Design.Flashlight, owner);
            if (lamps < 8) parts.Add(lamp);
            else if (loose >= 0) parts[loose] = lamp;
        }

        public void Release(ulong owner)
        {
            if (owner == SurveyState.Vacant) return;
            for (int i = parts.Count - 1; i >= 0; i--)
            {
                if (parts[i].Carrier != owner) continue;
                if (parts[i].Id == Design.Flashlight) parts.RemoveAt(i);
                else parts[i] = new PrintedPart(parts[i].Id, SurveyState.Vacant);
            }
        }

        public int Stored(Design id)
        {
            int count = 0;
            foreach (var part in parts)
                if (part.Id == id && part.Stored) count++;
            return count;
        }

        public bool Move(Design id, ulong from, ulong to)
        {
            int index = Find(id, from);
            if (id == Design.None || index < 0 || id == Design.Flashlight || from == to || Has(id, to)) return false;
            parts[index] = new PrintedPart(id, to);
            return true;
        }

        public bool Drop(ulong owner, Vector3 point, Design id)
        {
            int index = Find(id, owner);
            if (id == Design.None || owner == SurveyState.Vacant || index < 0) return false;
            parts[index] = new PrintedPart(parts[index].Id, SurveyState.Vacant) { Dropped = true, Point = point };
            return true;
        }

        public bool Pickup(ulong owner, int index)
        {
            if (owner == SurveyState.Vacant || (uint)index >= parts.Count ||
                !parts[index].Dropped || Has(parts[index].Id, owner)) return false;
            parts[index] = new PrintedPart(parts[index].Id, owner);
            return true;
        }

        internal void Consume(int index) => parts.RemoveAt(index);
    }
}
