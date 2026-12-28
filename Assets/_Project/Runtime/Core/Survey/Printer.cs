using System.Collections.Generic;
using UnityEngine;

namespace BeyondTheLastStar.Core.Survey
{
    // Stable IDs in mining saves and network messages. Asset paths never come from peers.
    public enum Design : byte { None, Seal, Capsule, Mount, Flashlight, Sable, Vesper }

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
            if (id == Design.Sable || id == Design.Vesper) return new Blueprint(id, "", id.ToString(), 0, "Crew equipment");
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
        public byte Slot, Ammo, Reserve;
        public bool Dropped;
        public Vector3 Point;
        public bool Stored => !Dropped && Carrier == SurveyState.Vacant;

        public static byte Magazine(Design id) => (byte)(id == Design.Sable ? 12 : id == Design.Vesper ? 24 : 0);
        public static bool Equipment(Design id) => id is Design.Flashlight or Design.Sable or Design.Vesper;

        public PrintedPart(Design id, ulong carrier)
        {
            Id = id;
            Carrier = carrier;
            Slot = byte.MaxValue;
            Ammo = Magazine(id);
            Reserve = (byte)(Ammo * 2);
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

        public const int BeltSize = 9;
        public const int Capacity = BeltSize * 4;

        public Design At(ulong owner, int slot, out int count)
        {
            count = 0;
            Design id = Design.None;
            if (owner == SurveyState.Vacant || (uint)slot >= Capacity) return id;
            foreach (var part in parts)
                if (part.Carrier == owner && part.Slot == slot)
                {
                    id = part.Id;
                    count++;
                }
            return id;
        }

        private byte Destination(ulong owner, Design id)
        {
            if (owner == SurveyState.Vacant) return byte.MaxValue;
            int stack = Find(id, owner);
            if (stack >= 0) return parts[stack].Slot;
            for (byte slot = 0; slot < Capacity; slot++)
                if (At(owner, slot, out _) == Design.None) return slot;
            throw new System.InvalidOperationException("Inventory exceeds the session item limit");
        }

        public void Add(PrintedPart part)
        {
            if (part.Slot >= Capacity) part.Slot = Destination(part.Carrier, part.Id);
            parts.Add(part);
        }

        // The source remains in the pack until the server commits both sides of the move.
        public bool Arrange(ulong owner, byte from, byte to, Design expected, Design target, bool single)
        {
            if (owner == SurveyState.Vacant || from >= Capacity || to >= Capacity || from == to ||
                expected == Design.None || At(owner, from, out _) != expected || At(owner, to, out _) != target ||
                (single && target != Design.None && target != expected)) return false;
            for (int i = 0; i < parts.Count; i++)
            {
                var part = parts[i];
                if (part.Carrier != owner) continue;
                if (part.Slot == from) part.Slot = to;
                else if (part.Slot == to && expected != target) part.Slot = from;
                else continue;
                parts[i] = part;
                if (single) break;
            }
            return true;
        }

        public int Find(Design id, ulong owner)
        {
            for (int i = 0; i < parts.Count; i++)
            {
                var part = parts[i];
                if ((id == Design.None || part.Id == id) && !part.Dropped && part.Carrier == owner) return i;
            }
            return -1;
        }

        public const int MaxItems = SurveyState.Deposit + 24;

        public bool Has(Design id, ulong owner) =>
            owner != SurveyState.Vacant && id != Design.None && Find(id, owner) >= 0;

        // Reissue a loose lamp after disconnects so repeated joins cannot grow the snapshot.
        public void IssueLamp(ulong owner) => Issue(owner, Design.Flashlight);

        public void Issue(ulong owner, Design id)
        {
            if (!PrintedPart.Equipment(id) || owner == SurveyState.Vacant || Has(id, owner)) return;
            int lamps = 0, loose = -1;
            for (int i = 0; i < parts.Count; i++)
            {
                if (parts[i].Id != id) continue;
                lamps++;
                if (parts[i].Dropped) loose = i;
            }
            var lamp = new PrintedPart(id, owner) { Slot = Destination(owner, id) };
            if (lamps < 8) parts.Add(lamp);
            else if (loose >= 0) parts[loose] = lamp;
        }

        public void Release(ulong owner)
        {
            if (owner == SurveyState.Vacant) return;
            for (int i = parts.Count - 1; i >= 0; i--)
            {
                if (parts[i].Carrier != owner) continue;
                if (PrintedPart.Equipment(parts[i].Id)) parts.RemoveAt(i);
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
            if (id == Design.None || index < 0 || PrintedPart.Equipment(id) || from == to) return false;
            parts[index] = new PrintedPart(id, to) { Slot = Destination(to, id) };
            return true;
        }

        public bool Drop(ulong owner, Vector3 point, Design id, int slot = -1)
        {
            int index = Find(id, owner);
            if (slot >= 0)
            {
                if ((uint)slot >= Capacity) return false;
                index = parts.FindIndex(p => p.Carrier == owner && p.Id == id && p.Slot == slot);
            }
            if (id == Design.None || owner == SurveyState.Vacant || index < 0) return false;
            var part = parts[index];
            part.Carrier = SurveyState.Vacant;
            part.Dropped = true;
            part.Point = point;
            parts[index] = part;
            return true;
        }

        public bool Pickup(ulong owner, int index)
        {
            if (owner == SurveyState.Vacant || (uint)index >= parts.Count ||
                !parts[index].Dropped || (PrintedPart.Equipment(parts[index].Id) && Has(parts[index].Id, owner))) return false;
            var id = parts[index].Id;
            var part = parts[index];
            part.Slot = Destination(owner, id);
            part.Carrier = owner;
            part.Dropped = false;
            parts[index] = part;
            return true;
        }

        public bool UseWeapon(ulong owner, Design id, bool reload)
        {
            int i = Find(id, owner);
            int capacity = PrintedPart.Magazine(id);
            if (owner == SurveyState.Vacant || i < 0 || capacity == 0) return false;
            var part = parts[i];
            if (reload)
            {
                int n = System.Math.Min(capacity - part.Ammo, (int)part.Reserve);
                if (n <= 0) return false;
                part.Ammo += (byte)n;
                part.Reserve -= (byte)n;
            }
            else if (part.Ammo > 0) part.Ammo--;
            else return false;
            parts[i] = part;
            return true;
        }

        internal void Consume(int index) => parts.RemoveAt(index);
    }
}
