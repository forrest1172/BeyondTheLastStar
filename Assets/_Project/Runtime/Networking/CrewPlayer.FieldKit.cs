using BeyondTheLastStar.Core.Survey;
using BeyondTheLastStar.Crew;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BeyondTheLastStar.Networking
{
    public sealed partial class CrewPlayer
    {
        private NetworkTest refit;
        private InputAction reload;
        private readonly NetworkVariable<CrewStyle> style = new(CrewStyle.Crewmate);
        private readonly NetworkVariable<int> shield = new(100);
        private CrewUniform uniform;
        private float ready, recover, forgeUntil;
        private Animator forge;
        private LineRenderer tracer;
        private float hideShot;
        private AudioSource shotSound;
        private AudioClip reportClip;

        private void SetupFieldKit()
        {
            var session = FindAnyObjectByType<NetworkTest>();
            if (!session || !session.CrewModel) return;
            refit = session;
            crewModel = session.CrewModel.GetComponent<Animator>();
            vents = FindAnyObjectByType<Vents.VentNetwork>();
            if (vents && vents.Graph == null) vents.Load();
            if (IsServer && Captain) style.Value = CrewStyle.Captain;
            var machine = GameObject.Find("Forge");
            if (machine && machine.TryGetComponent(out forge)) forge.speed = 0;
            SetupDrone();
            if (IsOwner && Application.isBatchMode &&
                System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-testKit") >= 0)
                StartCoroutine(TestKit());
        }

        private System.Collections.IEnumerator TestKit()
        {
            float deadline = Time.realtimeSinceStartup + 35;
            float logAt = 0;
            bool sent = false;
            while (Time.realtimeSinceStartup < deadline)
            {
                yield return new WaitForSecondsRealtime(.2f);
                if (!IsSpawned) yield break;
                var stock = Vessel.Survey.Inventory;
                if (!sent && HasItem(Design.Sable))
                {
                    sent = true;
                    localSlot = 1;
                    SelectRpc(localSlot);
                    StyleRpc(CrewStyle.Engineer);
                    WeaponRpc(Design.Sable, false, 90, 0);
                }
                int readyCount = 0;
                bool report = Time.realtimeSinceStartup > logAt;
                if (report) logAt = Time.realtimeSinceStartup + 4;
                foreach (var obj in NetworkManager.SpawnManager.SpawnedObjectsList)
                {
                    if (!obj.IsPlayerObject || !obj.TryGetComponent<CrewPlayer>(out var peer)) continue;
                    int index = stock.Find(Design.Sable, peer.OwnerClientId);
                    if (report) Debug.Log($"KIT peer={peer.OwnerClientId} selected={peer.selected.Value} class={peer.style.Value} ammo={(index < 0 ? -1 : stock.Parts[index].Ammo)} inventory={stock.Parts.Count}");
                    if (index >= 0 && stock.Parts[index].Ammo == 11 && peer.selected.Value == 1 && peer.Selected == Design.Sable &&
                        peer.style.Value == CrewStyle.Engineer && peer.HasItem(Design.Vesper)) readyCount++;
                }
                if (readyCount < 2) continue;
                Debug.Log("KIT PASS two replicated uniforms, selections and magazines");
                yield return new WaitForSecondsRealtime(IsHost ? 4 : 2);
                Application.Quit(0);
                yield break;
            }
            Debug.LogError("KIT FAIL replication timeout");
            Application.Quit(1);
        }

        public bool Aiming => refit && CanUseDeck && PrintedPart.Magazine(Selected) > 0;
        public string StyleLabel => refit ? $"Class   /   {style.Value}    >" : "Crew duties";
        public string KitStatus
        {
            get
            {
                if (!refit) return "";
                string status = $"{style.Value}   /   Shield {shield.Value}";
                if (Captain) status += droneStatus.Value == 0 ? "   /   P   Call Pip" : "   /   P   Hold Pip";
                if (PrintedPart.Magazine(Selected) == 0) return status;
                var stock = Vessel.Survey.Inventory;
                int i = stock.Find(Selected, OwnerClientId);
                if (i < 0) return status;
                var gun = stock.Parts[i];
                return $"{status}    /    {gun.Id}  {gun.Ammo} + {gun.Reserve}    R Reload";
            }
        }

        public void NextStyle()
        {
            if (!refit) return;
            int next = ((int)style.Value + 1) % 5;
            StyleRpc((CrewStyle)(next == 0 && !Captain ? 1 : next));
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void StyleRpc(CrewStyle next)
        {
            if (refit && (uint)next <= 4 && (next != CrewStyle.Captain || Captain) && shield.Value == 100)
                style.Value = next;
        }

        private void PresentFieldKit()
        {
            if (!refit) return;
            if (avatar && !uniform) uniform = avatar.GetComponent<CrewUniform>();
            if (uniform && uniform.Style != style.Value) uniform.SetStyle(style.Value);
            if (avatar && avatar.gameObject.activeSelf != (duct.Value == 0)) avatar.gameObject.SetActive(duct.Value == 0);
            if (tracer && Time.time >= hideShot) tracer.enabled = false;
            if (forge && forge.speed > 0 && Time.time >= forgeUntil && IsOwner) forge.speed = 0;
            PresentDuct();
            PresentDrone();
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        private void PrintCycleRpc()
        {
            if (!forge) return;
            forge.Play("Forge_PrintCycle", 0, 0);
            forge.speed = 1;
            var local = NetworkManager.LocalClient?.PlayerObject;
            if (local) local.GetComponent<CrewPlayer>().forgeUntil = Time.time + 4;
        }

        private void StepFieldKit()
        {
            if (Captain) StepDrone();
            if (shield.Value >= 100 || Time.time < recover) return;
            shield.Value = Mathf.Min(100, shield.Value + (style.Value == CrewStyle.Medic ? 10 : 5));
            recover = Time.time + .5f;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void WeaponRpc(Design gun, bool loading, float heading, float tilt)
        {
            if (!refit || !CanUseDeck || Selected != gun || shield.Value == 0 || Time.time < ready ||
                !float.IsFinite(heading) || !float.IsFinite(tilt) || Mathf.Abs(tilt) > 85 ||
                !Vessel.Survey.Inventory.UseWeapon(OwnerClientId, gun, loading)) return;
            if (loading)
            {
                ready = Time.time + (style.Value == CrewStyle.Engineer ? .55f : 1.2f);
                return;
            }
            ready = Time.time + (gun == Design.Sable ? .32f : .14f);
            var eye = motor.Position + Vector3.up * .65f;
            var aim = Quaternion.Euler(tilt, heading, 0) * Vector3.forward;
            float range = Physics.Raycast(eye, aim, out var wall, 45, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) ? wall.distance : 45;
            CrewPlayer victim = null;
            foreach (var member in NetworkManager.ConnectedClientsList)
            {
                if (!member.PlayerObject || !member.PlayerObject.TryGetComponent<CrewPlayer>(out var other) ||
                    other == this || !other.CanUseDeck || other.shield.Value == 0) continue;
                var delta = other.motor.Position - eye;
                float along = Vector3.Dot(delta, aim);
                if (along <= 0 || along > range + .45f) continue;
                var gap = delta - along * aim;
                gap.y = Mathf.Max(0, Mathf.Abs(gap.y) - .55f);
                if (gap.sqrMagnitude > .45f * .45f || Physics.Linecast(eye, other.motor.Position,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                range = along;
                victim = other;
            }
            if (victim)
            {
                int damage = gun == Design.Sable ? 25 : 15;
                if (victim.style.Value == CrewStyle.Security) damage -= 5;
                victim.shield.Value = Mathf.Max(0, victim.shield.Value - damage);
                victim.recover = Time.time + (victim.style.Value == CrewStyle.Crewmate ? 3 : 5);
            }
            ShotRpc(eye + aim * range);
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        private void ShotRpc(Vector3 end)
        {
            if (Application.isBatchMode) return;
            if (!shotSound)
            {
                shotSound = gameObject.AddComponent<AudioSource>();
                shotSound.playOnAwake = false;
                shotSound.spatialBlend = IsOwner ? 0 : 1;
                shotSound.dopplerLevel = 0;
                shotSound.maxDistance = 22;
                shotSound.rolloffMode = AudioRolloffMode.Linear;
                // Brief synthetic discharge with a low mechanical tail.
                var samples = new float[6000];
                var random = new System.Random(82);
                for (int i = 0; i < samples.Length; i++)
                {
                    float t = i / 24000f;
                    samples[i] = (float)(random.NextDouble() - .5) * Mathf.Exp(-55*t) +
                        .42f*Mathf.Sin(2*Mathf.PI*(180-390*t)*t)*Mathf.Exp(-22*t);
                }
                reportClip = AudioClip.Create("Training discharge", samples.Length, 1, 24000, false);
                reportClip.SetData(samples,0);
            }
            shotSound.pitch = Selected == Design.Vesper ? .8f : 1;
            shotSound.PlayOneShot(reportClip,.32f);
            if (!tracer)
            {
                tracer = new GameObject("Training tracer").AddComponent<LineRenderer>();
                tracer.transform.SetParent(transform,false);
                tracer.sharedMaterial = GetComponent<Renderer>().sharedMaterial;
                tracer.startWidth = .025f;
                tracer.endWidth = .006f;
            }
            tracer.SetPosition(0, view ? view.transform.TransformPoint(.19f,-.10f,.55f) : transform.position + Vector3.up * .4f);
            tracer.SetPosition(1,end);
            tracer.enabled = true;
            hideShot = Time.time + .09f;
        }
    }
}
