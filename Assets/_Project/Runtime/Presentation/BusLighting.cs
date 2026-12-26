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
            if (grid.State == lastState && fault == ship.Fault) return;
            fault = ship.Fault;
            lastState = grid.State;
            foreach (var item in fixtures) item.enabled = grid.Lights;
            foreach (var item in machines) item.enabled = grid.Machinery;
            foreach (var item in surfaces)
            {
                if (!grid.Lights)
                {
                    dim.SetColor("_BaseColor", item.sharedMaterial.GetColor("_BaseColor") * .28f);
                    dim.SetColor("_EmissionColor", Color.black);
                }
                item.SetPropertyBlock(grid.Lights ? null : dim);
            }
            status.text = grid.Tripped ? "BATTERY   /   RESTART" :
                !grid.Gravity ? "GRAVITY OFF" : fault ? "CHECK REGULATOR" : $"{grid.Draw} / {grid.Supply} kW";
        }
    }
}
