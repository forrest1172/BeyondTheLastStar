using BeyondTheLastStar.Core.Survey;
using Unity.Collections;
using Unity.Netcode;

namespace BeyondTheLastStar.Simulation
{
    // At most twelve prints and eight sets of equipment. Only occupied entries go over the wire.
    public struct PrinterSnapshot : INetworkSerializable
    {
        private FixedList4096Bytes<PrintedPart> parts;
        private bool beaconFile;

        public PrinterSnapshot(PrintInventory inventory)
        {
            beaconFile = inventory.BeaconFile;
            parts = default;
            for (int i = 0; i < inventory.Parts.Count; i++) parts.Add(inventory.Parts[i]);
        }

        public void Apply(PrintInventory inventory)
        {
            inventory.Reset(beaconFile);
            for (int i = 0; i < parts.Length; i++) inventory.Add(parts[i]);
        }

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref beaconFile);
            byte count = (byte)parts.Length;
            serializer.SerializeValue(ref count);
            if (count > PrintInventory.MaxItems) throw new System.IO.InvalidDataException("Too many prints");
            if (serializer.IsReader) parts.Clear();
            for (int i = 0; i < count; i++)
            {
                var part = serializer.IsReader ? default : parts[i];
                serializer.SerializeValue(ref part.Id);
                if (PrintedPart.Magazine(part.Id) > 0)
                {
                    serializer.SerializeValue(ref part.Ammo);
                    serializer.SerializeValue(ref part.Reserve);
                }
                serializer.SerializeValue(ref part.Dropped);
                if (part.Dropped)
                {
                    part.Carrier = SurveyState.Vacant;
                    serializer.SerializeValue(ref part.Point);
                }
                else
                {
                    serializer.SerializeValue(ref part.Carrier);
                    if (part.Carrier != SurveyState.Vacant) serializer.SerializeValue(ref part.Slot);
                }
                if (serializer.IsReader) parts.Add(part);
            }
        }
    }
}
