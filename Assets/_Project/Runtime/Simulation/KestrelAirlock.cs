using UnityEngine;

namespace BeyondTheLastStar.Simulation
{
    // Only the authority admits a crossing. Peers reconstruct the doors from crew snapshots.
    public sealed class KestrelAirlock
    {
        private readonly Transform innerLeft, innerRight, outer;
        private readonly Vector3 leftClosed, rightClosed, outerClosed;
        private readonly Renderer beacon;
        private int innerUsers, outerUsers, cycling;
        private float inner, lid;
        private readonly HydraulicAudio innerAudio, outerAudio;
        private bool? lit;
        public bool Busy => cycling > 0;

        public KestrelAirlock(EvaMotion route, KestrelBridge bridge)
        {
            innerLeft = GameObject.Find("Command_D01_L").transform;
            innerRight = GameObject.Find("Command_D01_R").transform;
            outer = GameObject.Find("Hull_Roof_closed_outer_hatch").transform;
            leftClosed = innerLeft.position;
            rightClosed = innerRight.position;
            outerClosed = outer.position;
            innerAudio = new HydraulicAudio(bridge.transform,
                (innerLeft.GetComponent<Renderer>().bounds.center + innerRight.GetComponent<Renderer>().bounds.center) * .5f);
            outerAudio = new HydraulicAudio(bridge.transform, outer.GetComponent<Renderer>().bounds.center);

            // The carriage controls passage. Walking crew cannot follow into the shaft.
            var guard = new GameObject("D01 pressure boundary").AddComponent<BoxCollider>();
            guard.transform.SetParent(bridge.transform, false);
            guard.transform.position = new Vector3(route.Inside.x,1.65f,19.5f);
            guard.size = new Vector3(2.8f,3.3f,.24f);
            if (Application.isBatchMode) return;
            Renderer Marker(string name, Vector3 position, Vector3 scale, Color color)
            {
                var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
                part.name = name;
                part.transform.SetParent(bridge.transform, false);
                part.transform.position = position;
                part.transform.localScale = scale;
                part.GetComponent<Collider>().enabled = false;
                var surface = part.GetComponent<Renderer>();
                surface.sharedMaterial = bridge.Guide;
                DoorView.Tint(surface, color);
                return surface;
            }
            var blue = new Color(.1f,1,5);
            for (int i = 1; i <= 4; i++)
                Marker("Roof guide", route.Anchor + new Vector3(-.8f,-.44f,i),new Vector3(.11f,.12f,.45f),blue);
            Marker("EVA rail", route.Anchor + new Vector3(-.8f,-.55f,2.5f),new Vector3(.09f,.1f,4.6f),blue);
            foreach (float z in new[] { .85f, 4.2f })
                Marker("Rail support", route.Anchor + new Vector3(-.8f,-1.4f,z),new Vector3(.1f,1.8f,.1f),blue);
            beacon = Marker("Roof navigation light", route.Service + new Vector3(0,.12f,.86f),
                new Vector3(.34f,.42f,.34f),Color.red);
            Marker("Navigation mast",route.Service + new Vector3(0,-.95f,.86f),new Vector3(.12f,1.8f,.12f),blue);
        }

        private void Count(EvaPhase phase, int sign)
        {
            if (EvaMotion.Cycling(phase) || phase == EvaPhase.Reel) cycling += sign;
            if (phase is EvaPhase.Outbound or EvaPhase.Disembarking) innerUsers += sign;
            if (phase is EvaPhase.Inbound or EvaPhase.Rising) outerUsers += sign;
        }

        public void Change(EvaPhase previous, EvaPhase next)
        {
            Count(previous, -1);
            Count(next, 1);
        }

        public void Present(bool online)
        {
            float previousInner = inner, previousLid = lid;
            float step = 2.5f * Time.deltaTime;
            inner = Mathf.MoveTowards(inner, innerUsers > 0 && lid == 0 ? 1 : 0, step);
            lid = Mathf.MoveTowards(lid, outerUsers > 0 && inner == 0 ? 1 : 0, step);
            innerAudio.Travel(previousInner, inner);
            outerAudio.Travel(previousLid, lid);
            innerLeft.position = leftClosed - Vector3.right * (inner * 1.32f);
            innerRight.position = rightClosed + Vector3.right * (inner * 1.32f);
            outer.position = outerClosed + Vector3.right * (lid * 2.7f);
            if (!beacon || lit == online) return;
            lit = online;
            DoorView.Tint(beacon, online ? new Color(.1f,5,1) : new Color(6,.45f,.05f));
        }
    }
}
