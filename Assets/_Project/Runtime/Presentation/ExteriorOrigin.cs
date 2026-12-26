using System.Collections.Generic;
using BeyondTheLastStar.Core;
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
        public int Shifts { get; private set; }
        public float MaxShiftError { get; private set; }

        public ExteriorOrigin(Transform root, double3 start)
        {
            this.root = root;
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
            foreach (var (item, absolute) in anchors)
            {
                bool visible = math.distancesq(absolute, origin) <= Visibility * Visibility;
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
