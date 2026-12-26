using System.Collections.Generic;
using BeyondTheLastStar.Simulation;
using UnityEngine;

namespace BeyondTheLastStar.Presentation
{
    public sealed class BusLighting : MonoBehaviour
    {
        private readonly List<Renderer> fixtures = new();
        private readonly List<Renderer> surfaces = new();
        private readonly List<Renderer> machines = new();
        private VesselFlight ship;
        private TextMesh status;
        private int lastState = -1;
        private readonly Dictionary<Renderer, int> decks = new();

        private bool Lit(Renderer item) => ship.Grid.Lights && ship.Decks.Lights(decks[item]);
        private bool fault;
        private MaterialPropertyBlock dim;

        public void Initialize(VesselFlight vessel)
        {
            ship = vessel;
            dim = new MaterialPropertyBlock();
            status = transform.Find("Bus status").GetComponent<TextMesh>();
            foreach (var part in transform.root.GetComponentsInChildren<MeshRenderer>())
            {
                if (!part.sharedMaterial || part.transform.IsChildOf(transform)) continue;
                var group = part.transform;
                while (group.parent && group.parent != transform.root) group = group.parent;
                decks[part] = DeckSystems.DeckIndex(group);
                string material = part.sharedMaterial.name;
                if (material == "Lamp") fixtures.Add(part);
                else if (material == "Deck" || material == "Graphite" || material == "Bulkhead" ||
                         material == "Alloy" || material == "Ceramic") surfaces.Add(part);
                else if (part.transform.parent && (part.transform.parent.name == "ENGINE ROOM" ||
                         part.transform.parent.name == "PROCESSING")) machines.Add(part);
            }
        }

        private void LateUpdate()
        {
            var grid = ship.Grid;
            int state = grid.State | (ship.Decks.Breakers << 8);
            if (state == lastState && fault == ship.Fault) return;
            fault = ship.Fault;
            lastState = state;
            foreach (var item in fixtures) item.enabled = Lit(item);
            foreach (var item in machines) item.enabled = grid.Machinery;
            foreach (var item in surfaces)
            {
                if (!Lit(item))
                {
                    dim.SetColor("_BaseColor", item.sharedMaterial.GetColor("_BaseColor") * .28f);
                    dim.SetColor("_EmissionColor", Color.black);
                }
                item.SetPropertyBlock(Lit(item) ? null : dim);
            }
            status.text = grid.Tripped ? "BATTERY   /   RESTART" :
                !grid.Gravity ? "GRAVITY OFF" : fault ? "CHECK REGULATOR" : $"{grid.Draw} / {grid.Supply} kW";
        }
    }
}
