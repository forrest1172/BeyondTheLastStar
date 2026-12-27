using System.Collections.Generic;
using BeyondTheLastStar.Networking;
using UnityEngine;

namespace BeyondTheLastStar.Simulation
{
    public sealed class KestrelBridge : MonoBehaviour
    {
        [SerializeField] private Transform left, right;
        private readonly List<CrewPlayer> crew = new();
        private Vector3 leftOpen, rightOpen;
        private float opening;

        public static Vector3 Spawn(int slot) =>
            new(slot % 2 == 0 ? -.62f : .62f, 1.16f, 25f - 1.4f * (slot / 2));

        private void Awake()
        {
            leftOpen = left.GetComponent<Renderer>().bounds.center;
            rightOpen = right.GetComponent<Renderer>().bounds.center;
            MoveLeaves();
        }

        public void Register(CrewPlayer player) => crew.Add(player);
        public void Remove(CrewPlayer player) => crew.Remove(player);
        public bool Near(Vector3 position)
        {
            var delta = position - (leftOpen + rightOpen) * .5f;
            return Mathf.Abs(delta.x) < 2.3f && Mathf.Abs(delta.y) < 2 && Mathf.Abs(delta.z) < 4;
        }

        private void FixedUpdate()
        {
            bool occupied = false;
            foreach (var player in crew)
                if (player && player.AtBridgeDoor) occupied = true;
            opening = Mathf.MoveTowards(opening, occupied ? 1 : 0, Time.fixedDeltaTime * (occupied ? 2.5f : 1.2f));
            MoveLeaves();
        }

        private void MoveLeaves()
        {
            var offset = Vector3.right * (1.32f * (1 - Mathf.SmoothStep(0, 1, opening)));
            left.position += leftOpen + offset - left.GetComponent<Renderer>().bounds.center;
            right.position += rightOpen - offset - right.GetComponent<Renderer>().bounds.center;
        }
    }
}
