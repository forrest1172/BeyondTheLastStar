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

        private readonly Vector2[] points = new Vector2[StarSystem.Capacity];
        private static readonly Color Mint = new(.26f,1,.83f);
        private static readonly Color Amber = new(1,.65f,.25f);
        private static readonly Color Track = new(.12f,.25f,.32f);
        private int selected, target;
        private Vector2 ship;
        private int chartSeed;
        private bool galaxy;
        private readonly bool[] rings = new bool[StarSystem.Capacity];
        internal Action<int> Select;

        private static Vector2 Direction(double3 v) => new Vector2((float)v.x,(float)v.z).normalized;
        private StarSystem catalog;
        private float Radius(int slot) => 16 + 130f * slot / catalog.PlanetCount;

        internal void Plot(VesselFlight vessel, int focus, bool wide)
        {
            var system = vessel.SystemData;
            catalog = system;
            if (wide && galaxy && chartSeed == system.Seed) return;
            galaxy = wide;
            chartSeed = system.Seed;
            if (wide) { SetVerticesDirty(); return; }
            double time = vessel.OrbitTime;
            selected = focus;
            target = vessel.Destination;
            for (int i = 1; i < catalog.Count; i++)
            {
                var body = system[i];
                rings[i] = body.Rings;
                points[i] = points[body.Parent] + Direction(body.Offset(time)) *
                    (body.Parent == 0 ? Radius(body.Slot) : 6 + 4 * body.Satellite);
            }
            var offset = vessel.Observer - system.Position(0,time);
            double distance = math.length(offset);
            float radius = Radius(catalog.PlanetCount);
            for (int i = 1; i <= catalog.PlanetCount; i++)
            {
                double orbit = system[system.PlanetId(i)].Orbit;
                if (distance > orbit) continue;
                double previous = system[system.PlanetId(i-1)].Orbit;
                float fraction = (float)((distance-previous)/(orbit-previous));
                radius = Mathf.Lerp(i == 1 ? 0 : Radius(i-1), Radius(i), fraction);
                break;
            }
            ship = Direction(offset) * radius;
            SetVerticesDirty();
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,e.position,e.pressEventCamera,out var p)) return;
            if (galaxy) return;
            if (catalog == null) return;
            float closest = 14;
            for (int i = 0; i < catalog.Count; i++)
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

        private static void Glow(VertexHelper vh, Vector2 p, float size, Color color)
        {
            int first = vh.currentVertCount;
            vh.AddVert(p, color, Vector2.zero);
            color.a = 0;
            for (int i = 0; i <= 6; i++)
            {
                float a = i * Mathf.PI / 3;
                vh.AddVert(p + size * new Vector2(Mathf.Cos(a), Mathf.Sin(a)), color, Vector2.zero);
                if (i != 0) vh.AddTriangle(first, first + i + 1, first + i);
            }
        }

        private static Vector2 Arm(int arm, float r)
        {
            float theta = arm * Mathf.PI * .5f + 5.4f * Mathf.Sqrt(r / 160);
            return new Vector2(Mathf.Cos(theta), Mathf.Sin(theta)) * r;
        }

        private void Galaxy(VertexHelper vh)
        {
            // Fixed spiral reference chart. Each seed selects a location along an arm.
            var random = new Unity.Mathematics.Random(0x47584131u);
            for (int i = 0; i < 5800; i++)
            {
                float r = random.NextFloat(4, 151);
                float spread = random.NextFloat(2, 20);
                Vector2 offset = random.NextFloat2(-1f, 1f);
                var point = Arm(i % 4, r) + offset * spread;
                var hue = .48f + .46f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.24f, .78f, Mathf.PerlinNoise(point.x*.027f,point.y*.027f)));
                var color = Color.HSVToRGB(hue, .76f, 1);
                if (i % 3 == 0)
                {
                    color.a = .16f;
                    Glow(vh, point, random.NextFloat(8, 23), color);
                }
                else Glow(vh, point, random.NextFloat(.65f, 2.4f), Color.Lerp(color,Color.white,random.NextFloat()));
            }
            for (int i = 0; i < 18; i++)
                Glow(vh, Vector2.zero, 60 - i*3, new Color(1,.56f,.24f,.18f));
            Glow(vh,Vector2.zero,22,Color.white);
            var key = math.hash(new uint2(unchecked((uint)chartSeed), 0x47584131u));
            var here = Arm((int)(key % 4), 66 + (key >> 2) % 68);
            Ring(vh,here,9,2,Mint);
            Disc(vh,here,3,Color.white);
            Line(vh,here + Vector2.up*10,here + Vector2.up*22,2,Mint);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (catalog == null) return;
            if (galaxy) { Galaxy(vh); return; }
            for (int i = 1; i <= catalog.PlanetCount; i++)
            {
                Ring(vh,Vector2.zero,Radius(i),1,Track);
                Ring(vh,points[catalog.PlanetId(i)],14,1,Track);
            }
            Line(vh,ship,points[target],1.5f,Mint);
            for (int i = 0; i < catalog.Count; i++)
            {
                float radius = i == 0 ? 10 : catalog[i].Parent == 0 ? 6 : 3;
                if (rings[i]) Ring(vh, points[i], 9, 1, Amber);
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
