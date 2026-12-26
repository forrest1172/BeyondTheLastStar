using System;
using System.Collections.Generic;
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
        private const int Capacity = 8;
        private readonly Dictionary<ulong, int> slots = new();
        private NetworkManager manager;
        private UnityTransport transport;
        private string code = "";
        private string status = "Ready";
        private bool starting;
        private bool reported;

        private void Start()
        {
            Application.runInBackground = true;
            var root = new GameObject("Session");
            transport = root.AddComponent<UnityTransport>();
            manager = root.AddComponent<NetworkManager>();
            manager.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = transport,
                PlayerPrefab = playerPrefab,
                EnableSceneManagement = false,
                ConnectionApproval = true
            };
            manager.ConnectionApprovalCallback = Approve;
            manager.OnClientConnectedCallback += id => Debug.Log($"Connected {id}");
            manager.OnClientDisconnectCallback += id =>
            {
                slots.Remove(id);
                status = "Disconnected " + id + " " + manager.DisconnectReason;
                Debug.Log(status);
            };

            var args = Environment.GetCommandLineArgs();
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
            response.Position = new Vector3((slot % 4 - 1.5f) * 2, slot < 4 ? 1.3f : -1.3f, 0);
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

        private void OnGUI()
        {
            if (!manager) return;
            GUILayout.BeginArea(new Rect(16, 16, 310, manager.IsListening ? 90 : 260), GUI.skin.box);
            GUILayout.Label("Beyond the Last Star   /   Network test");
            GUILayout.Label(status);
            if (!starting && !manager.ShutdownInProgress)
            {
                if (manager.IsListening)
                {
                    if (GUILayout.Button("Disconnect")) manager.Shutdown();
                }
                else
                {
                    if (GUILayout.Button("Host locally")) Connect(true, false);
                    if (GUILayout.Button("Join locally")) Connect(false, false);
                    if (GUILayout.Button("Host via Relay")) Connect(true, true);
                    GUILayout.Label("Relay join code");
                    code = GUILayout.TextField(code, 12);
                    if (GUILayout.Button("Join via Relay")) Connect(false, true);
                }
            }
            GUILayout.EndArea();

            if (!manager.IsConnectedClient || manager.SpawnManager == null) return;
            foreach (var player in manager.SpawnManager.SpawnedObjectsList)
            {
                if (!player.IsPlayerObject || !player.IsSpawned) continue;
                var point = Camera.main.WorldToScreenPoint(player.transform.position);
                GUI.Label(new Rect(point.x - 45, Screen.height - point.y + 20, 110, 24),
                    $"Crew {player.OwnerClientId}" + (player.IsOwner ? " (you)" : ""));
            }
        }

        private void Update()
        {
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
