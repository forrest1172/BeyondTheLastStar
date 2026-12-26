using BeyondTheLastStar.Core.Survey;
using Unity.Collections;
using Unity.Netcode;

namespace BeyondTheLastStar.Simulation
{
    // The 12-unit deposit bounds the inventory to 12 one-unit parts.
    public struct PrinterSnapshot : INetworkSerializable
    {
        private FixedList512Bytes<PrintedPart> parts;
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
            if (count > SurveyState.Deposit) throw new System.IO.InvalidDataException("Too many prints");
            if (serializer.IsReader) parts.Clear();
            for (int i = 0; i < count; i++)
            {
                var part = serializer.IsReader ? default : parts[i];
                serializer.SerializeValue(ref part.Id);
                serializer.SerializeValue(ref part.Dropped);
                if (part.Dropped)
                {
                    part.Carrier = SurveyState.Vacant;
                    serializer.SerializeValue(ref part.Point);
                }
                else serializer.SerializeValue(ref part.Carrier);
                if (serializer.IsReader) parts.Add(part);
            }
        }
    }
}
