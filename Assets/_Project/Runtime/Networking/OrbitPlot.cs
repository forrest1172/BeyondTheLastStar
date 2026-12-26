using System;
using BeyondTheLastStar.Core.Astronomy;
using BeyondTheLastStar.Simulation;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BeyondTheLastStar.Networking
{
    // Top-down orbital phases with compressed orbital spacing and enlarged moon offsets.
    public sealed class OrbitPlot : MaskableGraphic, IPointerClickHandler
    {
        protected override void Awake()
        {
            base.Awake();
            useLegacyMeshGeneration = false;
        }

        private readonly Vector2[] points = new Vector2[StarSystem.Count];
        private static readonly Color Mint = new(.26f,1,.83f);
        private static readonly Color Amber = new(1,.65f,.25f);
        private static readonly Color Track = new(.12f,.25f,.32f);
        private int selected, target;
        private Vector2 ship;
        internal Action<int> Select;

        private static Vector2 Direction(double3 v) => new Vector2((float)v.x,(float)v.z).normalized;
        private static float Radius(int slot) => 8 + 35 * slot;

        internal void Plot(VesselFlight vessel, int focus)
        {
            var system = vessel.SystemData;
            double time = vessel.OrbitTime;
            selected = focus;
            target = vessel.Destination;
            for (int i = 1; i < points.Length; i++)
            {
                var body = system[i];
                points[i] = points[body.Parent] + Direction(body.Offset(time)) *
                    (body.Parent == 0 ? Radius(i) : 14);
            }
            var offset = vessel.Observer - system.Position(0,time);
            double distance = math.length(offset);
            float radius = Radius(StarSystem.Planets);
            for (int i = 1; i <= StarSystem.Planets; i++)
            {
                if (distance > system[i].Orbit) continue;
                float fraction = (float)((distance-system[i-1].Orbit)/(system[i].Orbit-system[i-1].Orbit));
                radius = Mathf.Lerp(i == 1 ? 0 : Radius(i-1), Radius(i), fraction);
                break;
            }
            ship = Direction(offset) * radius;
            SetVerticesDirty();
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,e.position,e.pressEventCamera,out var p)) return;
            float closest = 14;
            for (int i = 0; i < points.Length; i++)
            {
                float range = (points[i]-p).magnitude;
                if (range >= closest) continue;
                closest = range;
                Select(i);
            }
        }

        private static void Line(VertexHelper vh, Vector2 a, Vector2 b, float width, Color color)
        {
            int start = vh.currentVertCount;
            var n = Vector2.Perpendicular(b-a).normalized * (.5f*width);
            vh.AddVert(a-n,color,Vector2.zero);
            vh.AddVert(a+n,color,Vector2.zero);
            vh.AddVert(b+n,color,Vector2.zero);
            vh.AddVert(b-n,color,Vector2.zero);
            vh.AddTriangle(start,start+1,start+2);
            vh.AddTriangle(start,start+2,start+3);
        }

        private static void Ring(VertexHelper vh, Vector2 center, float radius, float width, Color color)
        {
            int steps = radius > 20 ? 96 : 28;
            var last = center + Vector2.right * radius;
            for (int i = 1; i <= steps; i++)
            {
                float angle = i*2*Mathf.PI/steps;
                var next = center + radius * new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                Line(vh,last,next,width,color);
                last = next;
            }
        }

        private static void Disc(VertexHelper vh, Vector2 center, float radius, Color color)
        {
            int start = vh.currentVertCount;
            vh.AddVert(center,color,Vector2.zero);
            for (int i = 0; i <= 28; i++)
            {
                float angle = i * 2 * Mathf.PI / 28;
                vh.AddVert(center + radius * new Vector2(Mathf.Cos(angle),Mathf.Sin(angle)),color,Vector2.zero);
                if (i > 0) vh.AddTriangle(start,start+i+1,start+i);
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            for (int i = 1; i <= StarSystem.Planets; i++)
            {
                Ring(vh,Vector2.zero,Radius(i),1,Track);
                Ring(vh,points[i],14,1,Track);
            }
            Line(vh,ship,points[target],1.5f,Mint);
            for (int i = 0; i < points.Length; i++)
            {
                float radius = i == 0 ? 10 : i <= StarSystem.Planets ? 6 : 3;
                Disc(vh,points[i],radius,i == 0 ? Amber : i == target ? Mint : new Color(.65f,.8f,.94f));
            }
            Ring(vh,points[selected],11,1.6f,Amber);
            Ring(vh,points[target],8,1.2f,Mint);
            var tip = ship + new Vector2(-12,14);
            Line(vh,tip,ship,2,Color.white);
            Line(vh,tip,tip+Vector2.right*7,2,Color.white);
            Line(vh,tip,tip+Vector2.down*7,2,Color.white);
        }
    }
}
