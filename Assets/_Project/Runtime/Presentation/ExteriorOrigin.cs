using System.Collections.Generic;
using BeyondTheLastStar.Core;
using BeyondTheLastStar.Core.Astronomy;
using Unity.Mathematics;
using UnityEngine;

namespace BeyondTheLastStar.Presentation
{
    // The exterior is the only world-space layer. Physics, camera and crew stay in the hull frame.
    public sealed class ExteriorOrigin
    {
        private const double Threshold = 32;
        private const double Visibility = 1500;
        private readonly Transform root, sky;
        private readonly List<(Transform item, double3 absolute)> anchors = new();
        private readonly Vector3[] before;
        private double3 origin;
        private readonly double3 start;
        private Transform field;
        private bool outer;

        public void SetArea(bool atField, AsteroidField site, Transform rock)
        {
            if (outer == atField) return;
            outer = atField;
            if (field)
            {
                field.gameObject.SetActive(false);
                Object.Destroy(field.gameObject);
                field = null;
            }
            if (outer && !Application.isBatchMode)
            {
                field = new GameObject(site.Name).transform;
                field.SetParent(root, false);
                for (int i = 0; i < site.Count; i++)
                {
                    var item = Object.Instantiate(rock, field);
                    item.name = site.Name + " fragment " + i;
                    item.localPosition = (float3)site.Position(i);
                    item.localRotation = Quaternion.Euler(i * 39, i * 83, i * 17);
                    item.localScale = rock.localScale * site.Scale(i);
                    item.gameObject.SetActive(true);
                }
            }
            PlaceAnchors();
        }

        public void AlignSky(Quaternion attitude) => sky.rotation = Quaternion.Inverse(attitude);
        public int Shifts { get; private set; }
        public float MaxShiftError { get; private set; }

        public ExteriorOrigin(Transform root, double3 start)
        {
            this.root = root;
            this.start = start;
            sky = root.Find("Sky");
            foreach (Transform child in root)
            {
                if (child == sky) continue;
                Vector3 p = child.localPosition;
                anchors.Add((child, start + new double3(p.x, p.y, p.z)));
            }
            before = new Vector3[anchors.Count];
            Reset(start);
        }

        public void Reset(double3 start)
        {
            origin = start;
            Shifts = 0;
            MaxShiftError = 0;
            PlaceAnchors();
        }

        private void PlaceAnchors()
        {
            if (field)
            {
                bool nearby = math.distancesq(start, origin) < Visibility * Visibility;
                field.gameObject.SetActive(nearby);
                if (nearby) field.localPosition = GalacticPose.Relative(start, origin);
            }
            foreach (var (item, absolute) in anchors)
            {
                bool visible = !outer && math.distancesq(absolute, origin) <= Visibility * Visibility;
                item.gameObject.SetActive(visible);
                if (visible) item.localPosition = GalacticPose.Relative(absolute, origin);
            }
        }

        public void Rebase(GalacticPose pose)
        {
            if (math.distancesq(pose.Position, origin) < Threshold * Threshold) return;
            for (int i = 0; i < anchors.Count; i++)
                before[i] = anchors[i].item.gameObject.activeSelf ? anchors[i].item.position : Vector3.positiveInfinity;
            origin = pose.Position;
            Shifts++;
            PlaceAnchors();
            Present(pose);
            // Capture continuity across the shift, excluding objects returning from out of range.
            for (int i = 0; i < anchors.Count; i++)
            {
                var item = anchors[i].item;
                if (item.gameObject.activeSelf && float.IsFinite(before[i].x))
                    MaxShiftError = Mathf.Max(MaxShiftError, Vector3.Distance(item.position, before[i]));
            }
        }

        public void Present(GalacticPose pose)
        {
            var local = GalacticPose.Relative(pose.Position, origin);
            var inverse = Quaternion.Inverse(pose.Rotation);
            root.SetPositionAndRotation(inverse * -local, inverse);
            // The sky is a distant backdrop, while nearby debris keeps its parallax.
            sky.localPosition = local;
        }
    }
}
