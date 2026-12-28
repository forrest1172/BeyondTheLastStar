using System;
using System.Collections.Generic;
using BeyondTheLastStar.Core.Survey;
using BeyondTheLastStar.Core.Astronomy;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;

namespace BeyondTheLastStar.Networking
{
    public sealed class NetworkTest : MonoBehaviour
    {
        [SerializeField] private GameObject playerPrefab;
        [SerializeField] private GameObject kit, sable, vesper, beacon, pip;
        public GameObject CrewModel => kit;
        public GameObject Drone => pip;
        public GameObject Prop(Design id) => id == Design.Sable ? sable : id == Design.Vesper ? vesper :
            id == Design.Flashlight ? beacon : null;

        private const int Capacity = 8;
        private readonly Dictionary<ulong, int> slots = new();
        private NetworkManager manager;
        private UnityTransport transport;
        private string code = "";
        private string status = "Ready";
        private bool starting;
        private bool reported;
        private SessionMenu menu;
        private bool aboard;
        private Simulation.KestrelBridge bridge;
        private SurveyState pending;
        private static string SaveDirectory => System.IO.Path.Combine(Application.persistentDataPath, "FourDeck");

        private void Start()
        {
            Application.runInBackground = true;
            var vessel = FindAnyObjectByType<Simulation.VesselFlight>();
            aboard = vessel != null;
            bridge = FindAnyObjectByType<Simulation.KestrelBridge>();
            var root = new GameObject("Session");
            transport = root.AddComponent<UnityTransport>();
            // Leave room for bursts from seven crew while the host loads assets.
            if (kit) transport.MaxPacketQueueSize = 512;
            manager = root.AddComponent<NetworkManager>();
            manager.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = transport,
                ProtocolVersion = (ushort)(bridge ? (kit ? 82 : 81) : aboard ? (vessel.FourDeck ? 78 : 79) : 80),
                PlayerPrefab = playerPrefab,
                EnableSceneManagement = false,
                ConnectionApproval = true
            };
            manager.ConnectionApprovalCallback = Approve;
            if (aboard)
            {
                manager.OnServerStarted += () =>
                {
                    vessel.ResetFlight();
                    if (pending == null) return;
                    vessel.Survey.Restore(SurveyState.Vacant, false, 1, pending.Result, pending.Cargo,
                        heat: pending.Heat, tripped: pending.Tripped, pump: pending.Pump, restoreSeal: false);
                    vessel.Survey.Inventory.Reset(pending.Inventory.BeaconFile);
                    foreach (var part in pending.Inventory.Parts) vessel.Survey.Inventory.Add(part);
                    pending = null;
                };
                manager.OnClientDisconnectCallback += vessel.Release;
            }
            else if (!bridge)
            {
                var chamber = gameObject.AddComponent<Simulation.GravityChamber>();
                manager.OnServerStarted += chamber.ResetField;
            }
            manager.OnClientConnectedCallback += id => Debug.Log($"Connected {id}");
            manager.OnClientDisconnectCallback += id =>
            {
                slots.Remove(id);
                status = "Disconnected " + id + " " + manager.DisconnectReason;
                Debug.Log(status);
            };

            var args = Environment.GetCommandLineArgs();
            int seedIndex = Array.IndexOf(args, "-systemSeed");
            if (aboard && seedIndex >= 0 && seedIndex + 1 < args.Length &&
                int.TryParse(args[seedIndex + 1], out int seed) && seed >= 0)
                vessel.SetSeed(seed);
            if (!Application.isBatchMode)
            {
                menu = gameObject.AddComponent<SessionMenu>();
                menu.Create(vessel, (host, relay, entry, load) =>
                {
                    if (starting || manager.IsListening || manager.ShutdownInProgress) return;
                    code = entry;
                    pending = null;
                    if (host && aboard)
                    {
                        if (load && vessel.FourDeck)
                        {
                            try { pending = MiningSave.Read(SaveDirectory, menu.Seed, StarSystem.Version); }
                            catch (Exception error) { status = error.Message; return; }
                        }
                        vessel.SetSeed(menu.Seed);
                    }
                    Connect(host, relay);
                }, () => manager.Shutdown(), () =>
                {
                    if (!manager.IsHost || !vessel || !vessel.FourDeck) return "";
                    try
                    {
                        MiningSave.Write(SaveDirectory, vessel.SystemData.Seed, StarSystem.Version, vessel.Survey);
                        return $"Mining saved   /   Seed {vessel.SystemData.Seed}";
                    }
                    catch (Exception error) { return error.Message; }
                });
            }
            if (Array.IndexOf(args, "-testHost") >= 0) Connect(true, false);
            else if (Array.IndexOf(args, "-testClient") >= 0) Connect(false, false);
        }

        private void Approve(NetworkManager.ConnectionApprovalRequest request,
            NetworkManager.ConnectionApprovalResponse response)
        {
            int slot = 0;
            while (slots.ContainsValue(slot)) slot++;
            if (slot >= Capacity)
            {
                response.Approved = false;
                response.Reason = "Crew full";
                return;
            }

            slots[request.ClientNetworkId] = slot;
            response.Position = bridge ? Simulation.KestrelBridge.Spawn(slot) : aboard
                ? new Vector3(slot % 2 == 0 ? -0.63f : 0.63f, 1.01f, 1.8f - 1.5f * (slot / 2))
                : new Vector3((slot % 4 - 1.5f) * 2, 1.01f, -3 * (slot / 4));
            response.CreatePlayerObject = true;
            response.Approved = true;
        }

        private async void Connect(bool host, bool relay)
        {
            starting = true;
            reported = false;
            slots.Clear();
            status = "Connecting...";
            try
            {
                if (relay)
                {
                    await UnityServices.InitializeAsync();
                    if (!AuthenticationService.Instance.IsSignedIn)
                        await AuthenticationService.Instance.SignInAnonymouslyAsync();

                    if (host)
                    {
                        var allocation = await RelayService.Instance.CreateAllocationAsync(Capacity - 1);
                        code = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
                        if (!this) return;
                        transport.SetRelayServerData(allocation.ToRelayServerData("dtls"));
                    }
                    else
                    {
                        var allocation = await RelayService.Instance.JoinAllocationAsync(code.Trim().ToUpperInvariant());
                        if (!this) return;
                        transport.SetRelayServerData(allocation.ToRelayServerData("dtls"));
                    }
                }
                else
                {
                    code = "";
                    transport.SetConnectionData("127.0.0.1", 7777);
                }

                if (!(host ? manager.StartHost() : manager.StartClient()))
                    status = "Could not start session";
                else status = host ? "Hosting " + code : "Client";
                Debug.Log($"Session host={host} listening={manager.IsListening}");
            }
            catch (Exception error)
            {
                status = error.Message;
                Debug.LogException(error);
            }
            finally { starting = false; }
        }


        private void Update()
        {
            if (menu && manager)
                menu.Refresh(status, manager.IsListening, manager.IsConnectedClient,
                    starting || manager.ShutdownInProgress);
            if (reported || !manager || !manager.IsConnectedClient || manager.SpawnManager == null) return;
            int count = 0;
            bool local = false;
            NetworkObject first = null;
            NetworkObject second = null;
            foreach (var player in manager.SpawnManager.SpawnedObjectsList)
            {
                if (!player.IsPlayerObject || !player.IsSpawned) continue;
                count++;
                local |= player.IsOwner;
                if (!first) first = player;
                else second = player;
            }
            if (count == 2 && local && first.OwnerClientId != second.OwnerClientId)
            {
                reported = true;
                if (first.transform.position == second.transform.position)
                {
                    Debug.LogError($"Duplicate spawn position {first.transform.position}");
                    return;
                }
                Debug.Log($"SPAWN PASS local={manager.LocalClientId} owners={first.OwnerClientId},{second.OwnerClientId} positions={first.transform.position},{second.transform.position}");
            }
        }
    }
}
