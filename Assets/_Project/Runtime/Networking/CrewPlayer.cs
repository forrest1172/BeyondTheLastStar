using System;
using System.Collections.Generic;
using BeyondTheLastStar.Simulation;
using BeyondTheLastStar.Core.Power;
using BeyondTheLastStar.Core.Survey;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using Field = BeyondTheLastStar.Simulation.GravityChamber.Field;

namespace BeyondTheLastStar.Networking
{
    public sealed partial class CrewPlayer : NetworkBehaviour
    {
        public enum Duty : byte { Unassigned, Pilot, Engineer, Navigator, Miner, Medic, Security }

        private readonly NetworkVariable<Duty> assignment = new();
        public Duty Assignment => assignment.Value;
        public bool Captain => IsSpawned && OwnerClientId == Unity.Netcode.NetworkManager.ServerClientId;

        // Only the local host has this command path. No client-writable state or assignment RPC.
        public bool AssignDuty(CrewPlayer target, Duty duty)
        {
            if (!IsHost || !IsOwner || !Captain || !target || !target.IsSpawned ||
                (byte)duty > (byte)Duty.Security ||
                !NetworkManager.ConnectedClients.TryGetValue(target.OwnerClientId, out var member) ||
                member.PlayerObject != target.NetworkObject) return false;

            target.assignment.Value = duty;
            return true;
        }

        private struct Command
        {
            public int Sequence;
            public Vector2 Move;
            public float Yaw, Pitch;
            public bool Sprint, Jump, Brake;
        }

        private readonly Queue<Command> commands = new();
        private CrewMotor motor;
        private Quaternion basis = Quaternion.identity;
        private Quaternion cameraBasis = Quaternion.identity;
        private GravityChamber chamber;
        [SerializeField] private Animator crewModel;
        private Animator avatar;
        private Kestrel.Crew.EvaOutfit outfit;
        private Vector3 lastPosition;
        private float visualSpeed;
        private string pose;

        private void AnimateCrew()
        {
            if (!avatar || !avatar.gameObject.activeInHierarchy) return;
            var planar = Vector3.ProjectOnPlane(transform.position - lastPosition, transform.up);
            lastPosition = transform.position;
            visualSpeed = Mathf.Lerp(visualSpeed, planar.magnitude / Mathf.Max(.001f, Time.deltaTime),
                1 - Mathf.Exp(-9 * Time.deltaTime));
            bool outside = Phase != EvaPhase.Cabin;
            if (outfit && outfit.Equipped != outside) outfit.SetEquipped(outside);
            string next = Piloting ? "Pilot" : Surveying ? "Console" :
                outside || active == Field.Drift || (Vessel && !Vessel.Grid.Gravity) ? "ZeroG" :
                visualSpeed > 5.6f ? "Run" : visualSpeed > .25f ? "Walk" : "Idle";
            if (pose == next) return;
            pose = next;
            avatar.CrossFadeInFixedTime("Base Layer." + pose, .14f, 0, 0);
        }
        private MovingDeck deck;
        public VesselFlight Vessel { get; private set; }
        public bool HelmInReach => Vessel && Vessel.InHelmRange(motor.Position)
            && (IsServer || Vessel.InHelmRange(target));
        public bool SurveyInReach => Vessel && Vessel.AtSurvey(motor.Position)
            && (IsServer || Vessel.AtSurvey(target));
        public bool Surveying => Vessel && Vessel.Survey.Operator == OwnerClientId;
        private bool consoleOpen;
        public bool PowerOpen { get; private set; }
        public string PowerReply { get; private set; }

        public void ClosePower()
        {
            PowerOpen = false;
            Capture(true);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void PowerRpc(Switch control, byte expected)
        {
            if (!Vessel || Vessel.Decks == null) return;
            bool authorized = Phase == EvaPhase.Cabin && !Piloting && !Surveying && Vessel.NearPower(motor.Position);
            bool changed = Vessel.Grid.Request(control, expected, authorized);
            if (changed && !Vessel.Grid.Machinery) Vessel.Survey.StopTools();
            PowerReplyRpc(changed ? "" : !authorized ? "Access denied. Move closer to the panel." :
                "Command rejected. Check the current breaker state.");
        }

        [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
        private void PowerReplyRpc(string message) => PowerReply = message;
        private VesselTraversal traversal;
        private SurveyRun surveyRun;
        private SealRun sealRun;
        private bool reportMining;
        private RepairRun repairRun;
        private NavigationRun navigationRun;
        private EvaRun evaRun;
        private LiftRun liftRun;
        private EvaMotion eva = new();
        public EvaPhase Phase { get; private set; }
        private LineRenderer tether;
        private Vector3 PushAim => Quaternion.Euler(pitch, yaw, 0) * Vector3.forward;
        private float LineLength => Vector3.Distance(motor.Position, eva.Anchor);
        public bool AtBeacon => Phase == EvaPhase.Latched && eva.AtService(motor.Position);
        private string GripHint => !eva.CanPush(PushAim) ? "Turn away from hull" :
            LineLength < .1f && PushAim.z > .98f ? "SPACE   Push toward NAV" : "SPACE   Push off";
        public string EvaHint => Phase switch
        {
            EvaPhase.Latched when AtBeacon && !Vessel.BeaconOnline => "GRIPPED   /   F   Reset navigation light    /    R   To rail",
            EvaPhase.Latched => $"GRIPPED   /   {GripHint}    /    R   To rail    /    F   Inside",
            EvaPhase.Drift => $"{(LineLength >= EvaMotion.Length - .03f ? "LINE TAUT" : "DRIFT")}   {motor.Velocity.magnitude:F1} m/s   /   {LineLength:F1} of {EvaMotion.Length:F1} m   /   R   To rail   /   F   Inside",
            EvaPhase.Rewind => "EVA    /    Returning to launch rail",
            EvaPhase.Docking => "EVA    /    Grabbing service rail",
            EvaPhase.Venting => "AIRLOCK    /    Depressurizing",
            EvaPhase.Pressurizing => "AIRLOCK    /    Restoring pressure",
            EvaPhase.Rising => "AIRLOCK    /    Ascending to roof",
            EvaPhase.Reel => "EVA    /    Reeling in",
            _ => "AIRLOCK    /    Cycling"
        };
        private InputAction interact, rise, descend, rollLeft, rollRight, brake, navigate, drive;
        private Vector2 steering;
        private int controlSequence, lastControl;
        private bool Piloting => Vessel && Vessel.Pilot == OwnerClientId;
        private double frameTime;
        private float carriedYaw;
        private bool remoteRiding;
        public bool Riding => deck && new MovingDeck.Frame(frameTime).Supports(motor.Position, motor.Velocity);
        private Field mode, active;
        public Field ActiveField => active;
        private InputAction cycle, restore, inventory, dropItem;
        private Vector3 spawn, target;
        private Quaternion targetRotation;
        private int sequence, lastReceived, acknowledged, tick, testStep;
        private bool jump, testing, sawJump, passed;
        private float yaw, pitch;
        private Camera view;
        private AudioSource stepSource;
        private readonly List<Presentation.PrintView> printViews = new();

        private void ShowPrints()
        {
            var stock = Vessel.Survey.Inventory;
            int used = 0;
            bool shownHeld = false;
            for (int i = 0; i < stock.Parts.Count; i++)
            {
                var part = stock.Parts[i];
                // The local player presents all loose parts once. Other crew show their carried item.
                if (part.Dropped ? !IsOwner : part.Carrier != OwnerClientId || part.Slot != SelectedSlot || shownHeld ||
                    (IsOwner && (!PrintedPart.Equipment(part.Id) || !view || Piloting || Surveying ||
                    Cursor.lockState != CursorLockMode.Locked))) continue;
                if (!part.Dropped) shownHeld = true;
                if (used == printViews.Count)
                    printViews.Add(new Presentation.PrintView(transform, GetComponent<Renderer>().sharedMaterial));
                printViews[used++].Show(part.Id, part.Point, part.Dropped, view, LampOn, refit ? refit.Prop(part.Id) : null);
            }
            for (; used < printViews.Count; used++) printViews[used].Show(Design.None, default, false);
        }

        private float stride;
        private Pose lobbyView;
        private float lobbyFov;
        private static int captureFrame;
        private InputActionMap controls;
        private InputAction flashlight, scroll;
        private readonly InputAction[] slotKeys = new InputAction[PrintInventory.BeltSize];
        private readonly NetworkVariable<byte> selected = new();
        private byte localSlot;
        private bool issued;
        public byte SelectedSlot => IsOwner && !IsServer ? localSlot : selected.Value;
        public Design Selected => ItemAt(SelectedSlot, out _);
        public Design ItemAt(int slot, out int count) => Vessel.Survey.Inventory.At(OwnerClientId, slot, out count);
        public bool PackOpen => packOpen;
        public bool LampOn => lampPitch.Value != LampOff;
        public bool HasItem(Design id) => Vessel && Vessel.Survey.Inventory.Has(id, OwnerClientId);

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void SelectRpc(byte slot)
        {
            if (!Vessel || slot >= PrintInventory.BeltSize) return;
            selected.Value = slot;
            if (Selected != Design.Flashlight) lampPitch.Value = LampOff;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void ArrangeRpc(byte from, byte to, Design expected, Design target, bool single)
        {
            if (!Vessel || !Vessel.Survey.Inventory.Arrange(OwnerClientId, from, to, expected, target, single)) return;
            if (Selected != Design.Flashlight) lampPitch.Value = LampOff;
        }

        private void ReadPack()
        {
            // Accumulate from local input so fast wheel steps never wait for an RPC echo.
            int next = SelectedSlot;
            float wheel = scroll.ReadValue<float>();
            if (wheel != 0)
                next = (next + slotKeys.Length + (wheel > 0 ? -1 : 1)) % slotKeys.Length;
            for (int i = 0; i < slotKeys.Length; i++)
                if (slotKeys[i].WasPressedThisFrame()) next = i;
            if (next != SelectedSlot)
            {
                localSlot = (byte)next;
                SelectRpc(localSlot);
            }
            if (flashlight.WasPressedThisFrame())
            {
                if (Selected == Design.Flashlight) ToggleLampRpc(Mathf.RoundToInt(pitch));
                else if (PrintedPart.Magazine(Selected) > 0) WeaponRpc(Selected, false, yaw, pitch);
            }
            if (reload.WasPressedThisFrame() && PrintedPart.Magazine(Selected) > 0 && CanUseDeck)
                WeaponRpc(Selected, true, yaw, pitch);
            if (CanUseDeck && dropItem.WasPressedThisFrame() && Selected != Design.None) DropRpc(Selected);
        }

        private Light beam;
        private const int LampOff = -128;
        private readonly NetworkVariable<int> lampPitch = new(LampOff);
        private float nextAim;
        private int lastAim;

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void ToggleLampRpc(int angle)
        {
            if (Selected != Design.Flashlight || !HasItem(Design.Flashlight) || angle < -85 || angle > 85) return;
            lampPitch.Value = lampPitch.Value == LampOff ? angle : LampOff;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner, Delivery = RpcDelivery.Unreliable)]
        private void AimLampRpc(int angle)
        {
            if (lampPitch.Value != LampOff && angle >= -85 && angle <= 85)
                lampPitch.Value = angle;
        }

        private void UpdateLamp()
        {
            if (!IsSpawned || Application.isBatchMode) return;
            if (lampPitch.Value == LampOff)
            {
                if (beam) beam.enabled = false;
                return;
            }
            if (!beam)
            {
                beam = new GameObject("Crew flashlight").AddComponent<Light>();
                beam.transform.SetParent(transform, false);
                beam.type = LightType.Spot;
                beam.range = 20;
                beam.spotAngle = 48;
                beam.innerSpotAngle = 19;
                beam.intensity = 38;
                beam.color = new Color(.91f, .96f, 1);
                beam.shadows = LightShadows.Soft;
                beam.shadowNearPlane = .08f;
            }
            beam.enabled = true;
            var head = view ? view.transform : transform;
            var origin = view ? head.position : head.position + head.up * .65f;
            var rotation = view ? head.rotation : head.rotation * Quaternion.Euler(lampPitch.Value, 0, 0);
            beam.transform.SetPositionAndRotation(origin + rotation * new Vector3(.09f, -.08f, .08f), rotation);
            if (!view || Time.unscaledTime < nextAim) return;
            nextAim = Time.unscaledTime + .1f;
            int angle = Piloting || Surveying ? 0 : Mathf.RoundToInt(pitch);
            if (lastAim != angle || lampPitch.Value != angle) AimLampRpc(angle);
            lastAim = angle;
        }
        private InputAction move, look, sprint, leap;

        public override void OnNetworkSpawn()
        {
            motor.Position = target = spawn = transform.position;
            SetupFieldKit();
            targetRotation = transform.rotation;
            if (!IsOwner && !Application.isBatchMode && crewModel)
            {
                GetComponent<Renderer>().enabled = false;
                avatar = Instantiate(crewModel, transform);
                avatar.transform.localPosition = Vector3.down;
                avatar.applyRootMotion = false;
                outfit = avatar.GetComponent<Kestrel.Crew.EvaOutfit>();
                lastPosition = transform.position;
            }
            chamber = FindAnyObjectByType<GravityChamber>();
            deck = FindAnyObjectByType<MovingDeck>();
            Vessel = FindAnyObjectByType<VesselFlight>();
            eva = new EvaMotion(Vessel && Vessel.RoofLock != null);
            frameTime = Time.fixedTimeAsDouble;
            testing = deck && Array.IndexOf(Environment.GetCommandLineArgs(), "-testMovement") >= 0;
            if (Vessel && Array.IndexOf(Environment.GetCommandLineArgs(), "-testVessel") >= 0)
                traversal = new VesselTraversal();
            if (Vessel && IsOwner && Application.isBatchMode && Array.IndexOf(Environment.GetCommandLineArgs(), "-testSurvey") >= 0)
                surveyRun = new SurveyRun(Array.IndexOf(Environment.GetCommandLineArgs(), "-soloSurvey") >= 0);
            if (surveyRun != null && Vessel.Decks != null && Array.IndexOf(Environment.GetCommandLineArgs(), "-testSeal") >= 0)
                sealRun = new SealRun();
            if (IsOwner && Vessel && Vessel.Decks != null && Application.isBatchMode &&
                Array.IndexOf(Environment.GetCommandLineArgs(), "-testDrill") >= 0) repairRun = new RepairRun();
            if (IsOwner && Vessel && Vessel.Decks != null && Application.isBatchMode &&
                Array.IndexOf(Environment.GetCommandLineArgs(), "-testPower") >= 0) repairRun = new RepairRun(true);
            if (IsOwner && Vessel && Vessel.Decks != null && Application.isBatchMode &&
                Array.IndexOf(Environment.GetCommandLineArgs(), "-testEva") >= 0) evaRun = new EvaRun();
            if (IsOwner && Vessel && Vessel.Decks != null && Application.isBatchMode &&
                Array.IndexOf(Environment.GetCommandLineArgs(), "-testNavigation") >= 0) navigationRun = new NavigationRun();
            reportMining = Application.isBatchMode && IsOwner && !IsServer &&
                Array.IndexOf(Environment.GetCommandLineArgs(), "-testLoaded") >= 0;
            if (IsOwner && Vessel && Vessel.Lift != null && Application.isBatchMode &&
                Array.IndexOf(Environment.GetCommandLineArgs(), "-testLift") >= 0) liftRun = new LiftRun();
            if (!IsOwner || Application.isBatchMode) return;
            controls = InputSystem.actions.FindActionMap("Player", true).Clone();
            cycle = controls.AddAction("CycleGravity", binding: "<Keyboard>/g");
            restore = controls.AddAction("RestoreFloor", binding: "<Keyboard>/r");

            if (Vessel)
            {
                reload = controls.AddAction("ReloadMagazine", binding: "<Keyboard>/r");
                flashlight = controls.AddAction("Flashlight", binding: "<Mouse>/leftButton");
                scroll = controls.AddAction("HotbarScroll", binding: "<Mouse>/scroll/y");
                for (int i = 0; i < slotKeys.Length; i++)
                    slotKeys[i] = controls.AddAction($"Hotbar{i+1}", binding: $"<Keyboard>/{i+1}");
                inventory = controls.AddAction("Inventory", binding: "<Keyboard>/tab");
                dropItem = controls.AddAction("DropItem", binding: "<Keyboard>/g");
                interact = controls["Interact"];
                navigate = controls.AddAction("NextBody", binding: "<Keyboard>/n");
                rise = controls.AddAction("Ascend", binding: "<Keyboard>/space");
                descend = controls.AddAction("Descend", binding: "<Keyboard>/leftCtrl");
                rollLeft = controls.AddAction("BankLeft", binding: "<Keyboard>/q");
                rollRight = controls.AddAction("BankRight", binding: "<Keyboard>/e");
                drive = controls.AddAction("Drive", binding: "<Keyboard>/j");
                brake = controls.AddAction("Brake", binding: "<Keyboard>/x");
            }
            controls.Enable();
            move = controls["Move"];
            look = controls["Look"];
            sprint = controls["Sprint"];
            leap = controls["Jump"];
            GetComponent<Renderer>().enabled = false;
            view = Camera.main;
            lobbyView = new Pose(view.transform.position, view.transform.rotation);
            lobbyFov = view.fieldOfView;
            view.orthographic = false;
            view.nearClipPlane = 0.05f;
            view.fieldOfView = 78;
            Capture(true);
        }

        public override void OnNetworkDespawn()
        {
            SetPhase(EvaPhase.Cabin);
            if (Vessel && IsServer)
            {
                Vessel.Survey.Inventory.Release(OwnerClientId);
                Vessel.Release(OwnerClientId);
            }
            CleanupFieldKit();
            if (avatar) Destroy(avatar.gameObject);
            if (beam) Destroy(beam.gameObject);
            controls?.Disable();
            if (!view) return;
            view.transform.SetPositionAndRotation(lobbyView.position, lobbyView.rotation);
            view.fieldOfView = lobbyFov;
            Capture(false);
        }

        public static void Capture(bool active)
        {
            captureFrame = Time.frameCount;
            Cursor.lockState = active ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !active;
        }

        private void Update()
        {
            if (!IsSpawned) return;
            if (!IsOwner && !IsServer)
            {
                float blend = 1 - Mathf.Exp(-16 * Time.deltaTime);
                var position = target;
                var rotation = targetRotation;
                if (remoteRiding)
                {
                    var then = new MovingDeck.Frame(frameTime);
                    var now = new MovingDeck.Frame(deck.DisplayTime);
                    position = now.World(then.Local(target));
                    rotation = now.Rotation * Quaternion.Inverse(then.Rotation) * targetRotation;
                }
                transform.SetPositionAndRotation(Vector3.Lerp(transform.position, position, blend),
                    Quaternion.Slerp(transform.rotation, rotation, blend));
            }
            if (!view) return;
            if (LiftOpen)
            {
                if (!InCar || Keyboard.current?.escapeKey.wasPressedThisFrame == true) CloseLift();
                return;
            }
            if (ChartOpen)
            {
                if (!CanUseDeck || !Vessel.NearChart(motor.Position) || Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                    CloseChart();
                return;
            }
            if (DeckPanel >= 0)
            {
                if (!CanUseDeck || Vessel.Decks.PanelAt(motor.Position) != DeckPanel ||
                    Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                    CloseDeck();
                return;
            }
            if (FabricatorOpen)
            {
                if (!AtPress || Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                    CloseFabricator();
                return;
            }
            if (PowerOpen)
            {
                if (!Vessel.NearPower(motor.Position) || Keyboard.current?.escapeKey.wasPressedThisFrame == true) ClosePower();
                return;
            }
            if (consoleOpen != Surveying)
            {
                consoleOpen = Surveying;
                Capture(!consoleOpen);
                yaw = pitch = 0;
                jump = false;
            }
            if (consoleOpen) return;
            if (packOpen)
            {
                if (inventory.WasPressedThisFrame() || Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                {
                    packOpen = false;
                    Capture(true);
                }
                return;
            }
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) Capture(false);
            if (Cursor.lockState != CursorLockMode.Locked || Time.frameCount <= captureFrame + 1) return;
            if (Vessel && inventory.WasPressedThisFrame())
            {
                packOpen = true;
                jump = false;
                Capture(false);
                return;
            }
            if (Vessel) ReadPack();
            if (Vessel && navigate.WasPressedThisFrame()) Vessel.NextTarget();
            if (Vessel && interact.WasPressedThisFrame()) Interact();
            else if (Vessel && Phase != EvaPhase.Cabin)
            {
                if (restore.WasPressedThisFrame()) EvaRpc(EvaAction.Rewind, Vector3.zero);
                else if (Phase == EvaPhase.Latched && leap.WasPressedThisFrame())
                    EvaRpc(EvaAction.Push, PushAim);
            }
            if (LiftOpen || ChartOpen || PowerOpen || FabricatorOpen || DeckPanel >= 0) return;
            if (Piloting)
            {
                if (drive.WasPressedThisFrame()) TravelRpc(Vessel.Destination);
                steering = Vector2.ClampMagnitude(look.ReadValue<Vector2>() /
                    Mathf.Max(1, 640 * Time.unscaledDeltaTime), 1);
                yaw = pitch = 0;
                jump = false;
                return;
            }
            var delta = look.ReadValue<Vector2>() * 0.1f;
            yaw = Mathf.Repeat(yaw + delta.x, 360);
            pitch = Mathf.Clamp(pitch - delta.y, -85, 85);
            jump |= Phase == EvaPhase.Cabin && leap.WasPressedThisFrame();
            if (chamber && (cycle.WasPressedThisFrame() || restore.WasPressedThisFrame()))
                ChangeFieldRpc(restore.WasPressedThisFrame());
        }

        // Resolve exactly one interaction. A loose item takes priority over the station beside it.
        private void Interact()
        {
            if (duct.Value != 0 || (CanUseDeck && Port() >= 0)) { DuctRpc(); return; }
            int index = PickupIndex();
            if (Piloting) HelmRpc(false);
            else if (Phase != EvaPhase.Cabin)
            {
                if (AtBeacon && !Vessel.BeaconOnline) BeaconRpc();
                else EvaRpc(EvaAction.Return, Vector3.zero);
            }
            else if (InCar)
            {
                LiftOpen = true;
                jump = false;
                Capture(false);
            }
            else if (index >= 0) PickupRpc(index);
            else if (CanUseDeck && Vessel.Lift != null && KestrelLift.LandingAt(motor.Position) >= 0)
                LiftRpc(KestrelLift.LandingAt(motor.Position));
            else if (CanUseDeck && Vessel.NearChart(motor.Position))
            {
                ChartOpen = true;
                jump = false;
                Capture(false);
            }
            else if (AtPress || Vessel.NearPower(motor.Position))
            {
                FabricatorOpen = AtPress;
                PowerOpen = !FabricatorOpen;
                PowerReply = "";
                jump = false;
                Capture(false);
            }
            else if (CanUseDeck && eva.Near(motor.Position)) EvaRpc(EvaAction.Exit, Vector3.zero);
            else if (CanUseDeck && Vessel.NearPump(motor.Position)) ServiceRpc();
            else if (Vessel.Fault && Vessel.AtRegulator(motor.Position)) RepairRpc();
            else if (CanUseDeck && Vessel.Decks.PanelAt(motor.Position) >= 0)
            {
                DeckPanel = Vessel.Decks.PanelAt(motor.Position);
                jump = false;
                Capture(false);
            }
            else if (CanUseDeck && Vessel.Decks.ButtonAt(motor.Position) >= 0)
                ButtonRpc(Vessel.Decks.ButtonAt(motor.Position));
            else if (HelmInReach) HelmRpc(true);
            else if (SurveyInReach) StationRpc(StationCommand.Enter);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void ServiceRpc()
        {
            if (!CanUseDeck) return;
            if (Vessel.NearPump(motor.Position)) Vessel.Survey.Install(OwnerClientId);
        }

        public bool ChartOpen { get; private set; }
        public void CloseChart()
        {
            ChartOpen = false;
            Capture(true);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void PlotRpc(int id, int expected)
        {
            if (CanUseDeck) Vessel.Plot(id, expected, motor.Position);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void TravelRpc(int expected)
        {
            if (!Piloting || Phase != EvaPhase.Cabin) return;
            foreach (var client in NetworkManager.ConnectedClientsList)
                if (client.PlayerObject && client.PlayerObject.TryGetComponent<CrewPlayer>(out var crew)
                    && crew.Phase != EvaPhase.Cabin) return;
            Vessel.Launch(OwnerClientId, expected, NetworkManager.ServerTime.Time);
        }

        public int DeckPanel { get; private set; } = -1;

        public void CloseDeck()
        {
            DeckPanel = -1;
            Capture(true);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void ButtonRpc(int id)
        {
            if (CanUseDeck) Vessel.Decks.Press(motor.Position, id);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void DeckRpc(int id, DeckCommand command, ulong expected)
        {
            if (CanUseDeck) Vessel.Decks.Command(motor.Position, id, command, expected);
        }

        public bool AtLift => CanUseDeck && Vessel.Decks.Kestrel && KestrelBridge.LiftAt(motor.Position) >= 0;

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void LiftRpc(int destination)
        {
            if (CanUseDeck) Vessel.Lift?.Request(motor.Position, destination, Vessel.Grid.Machinery);
        }

        public bool LiftOpen { get; private set; }
        private bool InCar => CanUseDeck && Vessel.Lift != null && Vessel.Lift.Inside(motor.Position);

        public void CloseLift()
        {
            LiftOpen = false;
            Capture(true);
        }

        internal void CarryLift(float delta)
        {
            motor.Position.y += delta;
            transform.position = motor.Position;
        }

        public bool FabricatorOpen { get; private set; }
        private bool packOpen;
        private bool AtPress => CanUseDeck && Vessel.NearPrinter(motor.Position);

        public void CloseFabricator()
        {
            FabricatorOpen = false;
            Capture(true);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void CraftRpc(Design id)
        {
            if (AtPress && Vessel.Grid.Machinery && Vessel.Survey.Print(id, OwnerClientId)) PrintCycleRpc();
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void LockerRpc(Design id, bool take)
        {
            if (!CanUseDeck || !Vessel.NearPrinter(motor.Position)) return;
            var stock = Vessel.Survey.Inventory;
            if (take) stock.Move(id, SurveyState.Vacant, OwnerClientId);
            else stock.Move(id, OwnerClientId, SurveyState.Vacant);
        }

        private bool CanUseDeck => duct.Value == 0 && IsSpawned && Vessel && Vessel.Decks != null &&
            Phase == EvaPhase.Cabin && !Piloting && !Surveying;

        private static bool Reachable(Vector3 a, Vector3 b) =>
            Vector3.Distance(a, b) <= 2 && !Physics.Linecast(a, b, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void DropRpc(Design id)
        {
            if (!CanUseDeck || InCar || Selected != id || !HasItem(id)) return;
            // Prefer the deck ahead. Fall back to the player's feet at a wall.
            for (int i = 1; i >= 0; i--)
            {
                var start = motor.Position + transform.forward * (.8f * i);
                if (!Physics.Raycast(start, Vector3.down, out var hit, 1.6f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.normal.y < .7f) continue;
                var point = hit.point + Vector3.up * .13f;
                if (!Reachable(motor.Position, point) || Physics.CheckBox(point, new Vector3(.21f,.065f,.21f),
                    Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                if (Vessel.Survey.Inventory.Drop(OwnerClientId, point, id, SelectedSlot) && id == Design.Flashlight)
                    lampPitch.Value = LampOff;
                return;
            }
        }

        public int PickupIndex()
        {
            if (!CanUseDeck) return -1;
            var parts = Vessel.Survey.Inventory.Parts;
            float best = float.PositiveInfinity;
            int index = -1;
            for (int i = 0; i < parts.Count; i++)
            {
                var item = parts[i];
                if (!item.Dropped || (PrintedPart.Equipment(item.Id) && HasItem(item.Id)) || !Reachable(motor.Position, item.Point)) continue;
                float distance = (motor.Position - item.Point).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                index = i;
            }
            return index;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void PickupRpc(int index)
        {
            if (index < 0 || PickupIndex() != index) return;
            var stock = Vessel.Survey.Inventory;
            stock.Pickup(OwnerClientId, index);
        }

        public string InventoryHint
        {
            get
            {
                if (duct.Value != 0) return "VENT    /    W-S crawl    /    F at either end to exit";
                if (!CanUseDeck) return null;
                if (Port() >= 0) return "F    /    Enter service duct";
                var s = Vessel.Survey;
                int index = PickupIndex();
                if (index >= 0) return "F   /   Pick up " + Blueprint.Get(s.Inventory.Parts[index].Id).Label;
                return null;
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void StationRpc(StationCommand command)
        {
            if (Vessel && Vessel.InTransit) return;
            if (Vessel && (!Vessel.AtHome || !Vessel.Grid.Machinery) && (command == StationCommand.Cut || command == StationCommand.Scan)) return;
            if (!Vessel || !Vessel.Survey.Request(OwnerClientId, command,
                Vessel.AtSurvey(motor.Position), Piloting)) return;
            if (command == StationCommand.Bank && Vessel.Decks != null) Vessel.Survey.CheckPump();
            if (command != StationCommand.Enter && command != StationCommand.Exit) return;
            motor.Position = Surveying ? Vessel.SurveySeat : Vessel.SurveyExit;
            motor.Velocity = Vector3.zero;
            commands.Clear();
            yaw = pitch = 0;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void HelmRpc(bool claim)
        {
            if (!Vessel) return;
            if (claim)
            {
                if (!Vessel.Claim(OwnerClientId, motor.Position))
                {
                    Debug.Log($"Helm denied for {OwnerClientId} at {motor.Position}, occupied={Vessel.Pilot != VesselFlight.Empty}");
                    return;
                }
                Debug.Log($"Helm taken by {OwnerClientId}");
                motor.Position = Vessel.HelmSeat;
            }
            else
            {
                if (!Piloting) return;
                Vessel.Release(OwnerClientId);
                Debug.Log($"Helm released by {OwnerClientId}");
                motor.Position = Vessel.HelmExit;
            }
            motor.Velocity = Vector3.zero;
            commands.Clear();
            yaw = pitch = 0;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner, Delivery = RpcDelivery.Unreliable)]
        private void FlyRpc(int id, Vector3 translation, Vector3 rotation, bool braking)
        {
            if (!Piloting || id <= lastControl) return;
            lastControl = id;
            Vessel.Steer(OwnerClientId, translation, rotation, braking);
        }

        [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server, Delivery = RpcDelivery.Unreliable)]
        private void FlightStateRpc(int step, int seed, ulong pilot, bool automatic, double x, double y, double z,
            Quaternion rotation, Vector3 velocity, bool braking, ulong surveyor, bool armed, float progress, Ore ore,
            int cargo, int buffer, float heat, bool cutting, bool tripped, bool fault, bool beacon, Cooling pump, PrinterSnapshot prints, byte power, float recovery,
            ulong decks, ulong upper, ulong lower, ulong extra, byte destination, byte localBody, double arrival, double frameTime, bool identified)
        {
            Vessel.Receive(step, seed, pilot, automatic, new Unity.Mathematics.double3(x, y, z), rotation, velocity,
                braking, surveyor, armed, progress, ore, cargo, buffer, heat, cutting, tripped, fault, beacon, pump, prints, power, recovery, decks, upper, lower, extra, destination, localBody, arrival, frameTime, identified);
            if (reportMining && Vessel.Survey.Complete)
            {
                reportMining = false;
                var s = Vessel.Survey;
                Debug.Log($"LOADED seed={Vessel.SystemData.Seed} ore={s.Result} cargo={s.Cargo} remaining={s.Remaining} pump={s.Pump} heat={s.Heat} vacant={s.Operator == SurveyState.Vacant}");
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void ChangeFieldRpc(bool reset)
        {
            if (chamber) chamber.Request(motor.Position, reset);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void BeaconRpc()
        {
            if (Vessel && Vessel.Decks != null && AtBeacon) Vessel.RestoreBeacon();
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void EvaRpc(EvaAction action, Vector3 aim)
        {
            if (!Vessel || Vessel.InTransit || Vessel.Decks == null || Piloting || Surveying) return;
            if (Vessel.RoofLock != null && (action == EvaAction.Exit || action == EvaAction.Return) &&
                Vessel.RoofLock.Busy) return;
            if (eva.Request(action, motor.Position, aim)) SetPhase(eva.Phase);
        }

        private void SetPhase(EvaPhase next)
        {
            if (next == Phase) return;
            bool crossing = EvaMotion.Cycling(next);
            if (Vessel)
            {
                Vessel.RoofLock?.Change(Phase, next);
                if (EvaMotion.Cycling(Phase)) Vessel.Crossings--;
                if (crossing) Vessel.Crossings++;
            }
            if (next == EvaPhase.Latched && Phase == EvaPhase.Rising && IsOwner) yaw = pitch = 0;
            Phase = next;
            if (Application.isBatchMode) return;
            if (!tether && next != EvaPhase.Cabin)
            {
                tether = gameObject.AddComponent<LineRenderer>();
                tether.sharedMaterial = Vessel.TetherMaterial;
                tether.widthMultiplier = .035f;
                tether.positionCount = 2;
                tether.useWorldSpace = true;
            }
            if (tether) tether.enabled = !crossing && next != EvaPhase.Cabin;
        }

        private void LateUpdate()
        {
            UpdateView();
            PresentFieldKit();
            UpdateLamp();
            if (IsSpawned && Vessel && !Application.isBatchMode) ShowPrints();
            AnimateCrew();
        }

        private void UpdateView()
        {
            if (tether && tether.enabled)
            {
                tether.SetPosition(0, eva.Anchor + new Vector3(-.4f, -.3f, .85f));
                tether.SetPosition(1, transform.position - Vector3.up * .28f);
            }
            if (deck && IsSpawned && IsOwner) deck.DisplayTime = frameTime;
            if (!view || !IsSpawned) return;
            if (Piloting || Surveying)
            {
                var seat = Piloting ? Vessel.HelmSeat : Vessel.SurveySeat;
                view.transform.SetPositionAndRotation(seat + new Vector3(0, .69f, .12f), Quaternion.identity);
                return;
            }
            cameraBasis = Quaternion.RotateTowards(cameraBasis, basis, 210 * Time.deltaTime);
            // Tuck the view toward the capsule centre while rolling past a wall.
            float alignment = Mathf.Max(0, Vector3.Dot(cameraBasis * Vector3.up, basis * Vector3.up));
            view.transform.SetPositionAndRotation(motor.Position + cameraBasis * new Vector3(0, duct.Value == 0 ? .65f * alignment : 0, 0),
                cameraBasis * Quaternion.Euler(pitch, yaw + carriedYaw, 0));
        }

        private Command ReadCommand()
        {
            var input = new Command { Sequence = ++sequence, Yaw = yaw };
            if (liftRun != null)
            {
                input.Move = liftRun.Drive(this, motor.Position);
                return input;
            }
            if (evaRun != null)
            {
                input.Move = evaRun.Drive(this, motor.Position, IsServer ? motor.Position : target, out bool claim);
                if (claim) HelmRpc(true);
                if (Piloting) FlyRpc(++controlSequence, Vessel.Velocity.magnitude < 4 ? Vector3.forward : Vector3.zero, Vector3.zero, false);
                return input;
            }
            if (navigationRun != null)
            {
                if (Vessel.Lift != null)
                {
                    input.Move = navigationRun.RoundTrip(this, motor.Position, out bool claim);
                    if (Piloting && Vessel.AtField)
                        FlyRpc(++controlSequence, Vector3.forward, Vector3.zero, Vessel.FieldIdentified);
                    if (claim) HelmRpc(true);
                }
                else input.Move = navigationRun.Drive(this, motor.Position);
                return input;
            }
            if (repairRun != null)
            {
                input.Move = repairRun.Drive(this, motor.Position, IsServer ? motor.Position : target);
                input.Brake = repairRun.Grip;
                return input;
            }
            if (surveyRun != null)
            {
                if (!surveyRun.Solo && NetworkManager.SpawnManager.SpawnedObjectsList.Count < 2) return input;
                if (sealRun != null && Vessel.Survey.Pump != Cooling.Normal)
                {
                    if (Piloting) HelmRpc(false);
                    input.Move = sealRun.Drive(this, surveyRun.Solo, motor.Position, IsServer ? motor.Position : target);
                    return input;
                }
                input.Move = surveyRun.Drive(Vessel, OwnerClientId, motor.Position, IsServer ? motor.Position : target,
                    out var request, out var command, out var thrust, out var turn, out var slow);
                if (request.HasValue) HelmRpc(request.Value);
                if (command.HasValue) StationRpc(command.Value);
                if (Piloting) FlyRpc(++controlSequence, thrust, turn, slow);
                input.Sprint = true;
                return input;
            }
            if (Piloting && traversal == null)
            {
                bool activeInput = view && Cursor.lockState == CursorLockMode.Locked && Application.isFocused;
                var axis = activeInput ? move.ReadValue<Vector2>() : Vector2.zero;
                var translation = new Vector3(axis.x, activeInput ? rise.ReadValue<float>() - descend.ReadValue<float>() : 0, axis.y);
                var rotation = activeInput ? new Vector3(-steering.y, steering.x,
                    rollLeft.ReadValue<float>() - rollRight.ReadValue<float>()) : Vector3.zero;
                FlyRpc(++controlSequence, translation, rotation, !activeInput || brake.IsPressed());
                return input;
            }
            if (traversal != null && NetworkManager.SpawnManager.SpawnedObjectsList.Count >= 2)
            {
                input.Move = traversal.Drive(motor.Position, out input.Jump);
                if (traversal.AtHelm)
                {
                    input.Move = traversal.FlightTest(Vessel, OwnerClientId, motor.Position, IsServer ? motor.Position : target,
                        out var request, out var thrust, out var turn, out var slow);
                    if (request.HasValue) HelmRpc(request.Value);
                    if (Piloting) FlyRpc(++controlSequence, thrust, turn, slow);
                }
                input.Sprint = true;
            }
            else if (testing && NetworkManager.SpawnManager.SpawnedObjectsList.Count >= 2)
            {
                testStep++;
                if (testStep <= 60) input.Move = Vector2.up;
                input.Sprint = testStep > 25;
                input.Jump = testStep == 15;
                if (testStep > 85 && testStep <= 180) input.Move = Vector2.down;
                if (!IsServer && testStep is 215 or 240 or 266 or 350 or 440)
                    ChangeFieldRpc(testStep == 440);
                if (testStep > 500) DriveDeckTest(ref input);
            }
            else if (view && Cursor.lockState == CursorLockMode.Locked)
            {
                input.Move = Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1);
                input.Sprint = sprint.IsPressed();
                input.Jump = jump;
                input.Pitch = pitch;
                input.Brake = Vessel && brake.IsPressed();
            }
            jump = false;
            return input;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void RepairRpc()
        {
            if (CanUseDeck) Vessel.Repair(motor.Position);
        }

        // Sample only the authoritative simulation, never client prediction or replay.
        private void Footfall(Vector3 previous)
        {
            var delta = motor.Position - previous;
            delta.y = 0;
            if (!Vessel.Grid.Gravity || Phase != EvaPhase.Cabin || Piloting || Surveying || delta.sqrMagnitude > .25f) { stride = 0; return; }
            if (delta.sqrMagnitude < .000001f || !Physics.Raycast(motor.Position, Vector3.down,
                out var ground, 1.12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return;
            stride += delta.magnitude;
            if (stride < 1.55f) return;
            stride -= 1.55f;
            StepRpc(ground.collider.name == "Ramp");
        }

        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)]
        private void StepRpc(bool stairs)
        {
            if (!Application.isBatchMode && Vessel && Vessel.Audio)
                Vessel.Audio.Step(ref stepSource, transform, stairs);
        }

        private void FixedUpdate()
        {
            if (!IsSpawned || (!IsServer && !IsOwner)) return;
            if (IsServer && Vessel && !issued)
            {
                Vessel.Survey.Inventory.IssueLamp(OwnerClientId);
                if (refit)
                {
                    Vessel.Survey.Inventory.Issue(OwnerClientId, Design.Sable);
                    Vessel.Survey.Inventory.Issue(OwnerClientId, Design.Vesper);
                }
                issued = true;
            }
            var previous = motor.Position;
            if (IsServer && refit) StepFieldKit();
            if (IsServer) frameTime = Time.fixedTimeAsDouble - Time.fixedDeltaTime;
            if (IsOwner)
            {
                var input = ReadCommand();
                if (!IsServer)
                {
                    if (commands.Count >= 128) commands.Dequeue();
                    commands.Enqueue(input);
                    InputRpc(input.Sequence, input.Move, input.Yaw, input.Sprint, input.Jump, input.Pitch, input.Brake);
                }
                Simulate(input);
            }
            else
            {
                // Consume at most one input per server step, even under a burst of RPCs.
                var input = commands.Count > 0 ? commands.Dequeue() : new Command { Yaw = yaw };
                if (input.Sequence != 0) acknowledged = input.Sequence;
                Simulate(input);
            }

            if (!IsServer) return;
            if (Vessel && Vessel.Audio) Footfall(previous);
            SnapshotRpc(++tick, acknowledged, motor.Position, motor.Velocity, yaw, mode, active, frameTime, carriedYaw, Phase,
                Vessel ? Vessel.Lift?.Height ?? 0 : 0, Vessel ? Vessel.Lift?.Docked ?? 0 : 0,
                Vessel ? Vessel.Lift?.Target ?? 0 : 0, Vessel ? Vessel.Lift?.Aperture ?? 0 : 0);
            if (Vessel && !IsOwner)
                FlightStateRpc(tick, Vessel.SystemData.Seed, Vessel.Pilot, Vessel.Automatic,
                    Vessel.Ship.Position.x, Vessel.Ship.Position.y, Vessel.Ship.Position.z, Vessel.Ship.Rotation,
                    Vessel.Velocity, Vessel.Braking, Vessel.Survey.Operator, Vessel.Survey.Armed,
                    Vessel.Survey.Progress, Vessel.Survey.Result, Vessel.Survey.Cargo, Vessel.Survey.Buffer,
                    Vessel.Survey.Heat, Vessel.Survey.Cutting, Vessel.Survey.Tripped, Vessel.Fault, Vessel.BeaconOnline, Vessel.Survey.Pump,
                    new PrinterSnapshot(Vessel.Survey.Inventory),
                    Vessel.Grid.State, Vessel.Grid.Recovery, Vessel.Decks?.Settings ?? 0,
                    Vessel.Decks?.UpperMotion ?? 0, Vessel.Decks?.LowerMotion ?? 0, Vessel.Decks?.ExtraMotion ?? 0, (byte)Vessel.Destination, (byte)Vessel.LocalBody, Vessel.Arrival, Vessel.FrameTime, Vessel.FieldIdentified);
            traversal?.Observe(OwnerClientId, motor.Position, Vessel);
            CheckDeck(motor.Position, motor.Velocity);
            CheckMovement(motor.Position);
            CheckGravity(active, motor.Position, motor.Velocity);
        }

        private void Simulate(Command input)
        {
            if (!IsOwner) yaw = input.Yaw;
            if (Vessel)
            {
                if (duct.Value != 0)
                {
                    if (IsServer) Crawl(input.Move.y);
                    return;
                }
                if (Piloting || Surveying)
                {
                    motor.Position = Piloting ? Vessel.HelmSeat : Vessel.SurveySeat;
                    motor.Velocity = Vector3.zero;
                    transform.SetPositionAndRotation(motor.Position, Quaternion.identity);
                    return;
                }
                if (Phase != EvaPhase.Cabin)
                {
                    if (IsServer)
                    {
                        eva.Step(ref motor, Vessel.Ship, Time.fixedDeltaTime);
                        SetPhase(eva.Phase);
                        transform.SetPositionAndRotation(motor.Position, Quaternion.Euler(0, input.Yaw, 0));
                    }
                    return;
                }
                var facing = Quaternion.Euler(0, input.Yaw, 0);
                if (!Vessel.Grid.Gravity)
                    motor.CabinGrip(input.Move, Quaternion.Euler(input.Pitch, input.Yaw, 0), input.Jump, input.Brake, Time.fixedDeltaTime);
                motor.Step(input.Move, input.Sprint, input.Jump, facing,
                    Vessel.Grid.Gravity ? Vector3.down * 18 : Vector3.zero, Time.fixedDeltaTime);
                transform.SetPositionAndRotation(motor.Position, facing);
                return;
            }
            if (IsServer) mode = chamber.Mode;
            var next = GravityChamber.Contains(motor.Position) ? mode : Field.Floor;
            if (active != next)
            {
                active = next;
                basis = GravityChamber.Orientation(active);
                motor.Position = GravityChamber.Fit(motor.Position, basis * Vector3.up);
            }
            var acceleration = active == Field.Drift ? Vector3.zero : basis * Vector3.down * 18;
            MovingDeck.Step(ref motor, ref carriedYaw, frameTime, Time.fixedDeltaTime,
                input.Move, input.Sprint, input.Jump, basis, input.Yaw, acceleration);
            frameTime += Time.fixedDeltaTime;
            var heading = basis * Quaternion.Euler(0, input.Yaw + carriedYaw, 0);
            transform.SetPositionAndRotation(motor.Position, heading);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void InputRpc(int id, Vector2 axis, float angle, bool running, bool jumping, float tilt, bool braking)
        {
            if (!float.IsFinite(tilt) || Mathf.Abs(tilt) > 85 || id <= lastReceived || !float.IsFinite(angle) || !float.IsFinite(axis.x)
                || !float.IsFinite(axis.y) || axis.sqrMagnitude > 1.001f) return;
            lastReceived = id;
            if (commands.Count >= 10) commands.Dequeue();
            commands.Enqueue(new Command { Sequence = id, Move = axis, Yaw = Mathf.Repeat(angle, 360),
                Sprint = running, Jump = jumping, Pitch = tilt, Brake = braking });
        }

        [Rpc(SendTo.NotServer, Delivery = RpcDelivery.Unreliable, InvokePermission = RpcInvokePermission.Server)]
        private void SnapshotRpc(int step, int ack, Vector3 position, Vector3 velocity, float angle,
            Field shared, Field applied, double simulationTime, float deckYaw, EvaPhase phase,
            float liftHeight, int landing, int destination, float aperture)
        {
            if (step <= tick) return;
            tick = step;
            SetPhase(phase);
            frameTime = simulationTime;
            carriedYaw = deckYaw;
            remoteRiding = deck && new MovingDeck.Frame(frameTime).Supports(position, velocity);
            traversal?.Observe(OwnerClientId, position, Vessel);
            CheckDeck(position, velocity);
            mode = shared;
            active = applied;
            basis = GravityChamber.Orientation(active);
            target = position;
            targetRotation = basis * Quaternion.Euler(0, angle + carriedYaw, 0);
            CheckMovement(position);
            CheckGravity(active, position, velocity);
            if (!IsOwner) return;
            if (Vessel) Vessel.Lift?.Apply(liftHeight, landing, destination, aperture);
            motor.Position = position;
            motor.Velocity = velocity;
            transform.SetPositionAndRotation(position, targetRotation);
            while (commands.Count > 0 && commands.Peek().Sequence <= ack) commands.Dequeue();
            foreach (var input in commands) Simulate(input);
        }

        private void CheckMovement(Vector3 position)
        {
            if (!testing || passed) return;
            Vector3 offset = position - spawn;
            sawJump |= offset.y > 0.6f;
            if (!sawJump || offset.z < 6 || Mathf.Abs(offset.y) > 0.1f) return;
            passed = true;
            Debug.Log($"MOVE PASS owner={OwnerClientId} offset={offset}");
        }

        private int rideTicks;
        private double stableSince;
        private Vector3 anchor, lastMotion;
        private float startYaw;
        private bool stableRide, launchVerified, landed, deckPassed;
        private Vector3 launchMotion;

        private void DriveDeckTest(ref Command input)
        {
            if (testStep <= 508)
            {
                input.Move = Vector2.right;
                return;
            }
            var frame = new MovingDeck.Frame(frameTime);
            var offset = frame.Local(motor.Position);
            if (rideTicks == 0 && (!Riding || offset.x * offset.x + offset.z * offset.z > 1.85f))
            {
                input.Yaw = -carriedYaw;
                input.Move = Vector2.up;
                return;
            }
            input.Jump = ++rideTicks == 90;
            if (rideTicks > 145 && rideTicks <= 180)
            {
                input.Yaw = -carriedYaw;
                input.Move = Vector2.right;
            }
        }

        private void CheckDeck(Vector3 position, Vector3 velocity)
        {
            if (!testing || deckPassed || gravityStage != 6) return;
            var frame = new MovingDeck.Frame(frameTime);
            if (landed && position.x > frame.Centre.x + MovingDeck.Radius && position.y < 1.05f)
            {
                deckPassed = true;
                Debug.Log($"FRAME PASS owner={OwnerClientId} local={anchor} launch={launchMotion} exit={position}");
                return;
            }
            if (frame.Supports(position, velocity))
            {
                if (launchVerified)
                {
                    landed = true;
                    return;
                }
                var local = frame.Local(position);
                if (stableSince == 0 || Vector3.Distance(local, anchor) > 0.02f)
                {
                    stableSince = frameTime;
                    anchor = local;
                    startYaw = carriedYaw;
                }
                lastMotion = frame.PointVelocity(position);
                if (frameTime - stableSince >= 1 && Mathf.Abs(Mathf.DeltaAngle(startYaw, carriedYaw)) > 29
                    && Vector3.Distance(velocity, lastMotion) < 0.02f) stableRide = true;
            }
            else if (!launchVerified && stableRide && velocity.y > 4 && Vector3.Distance(
                Vector3.ProjectOnPlane(velocity, Vector3.up), lastMotion) < 0.12f)
            {
                launchMotion = lastMotion;
                launchVerified = true;
            }
        }

        private int gravityStage;
        private Vector3 driftStart, driftVelocity;

        private void CheckGravity(Field field, Vector3 position, Vector3 velocity)
        {
            if (!testing || !passed) return;
            switch (gravityStage)
            {
                case 0 when field == Field.RightWall && velocity.x > 3:
                    gravityStage++;
                    break;
                case 1 when field == Field.Drift && velocity.x > 3:
                    driftStart = position;
                    driftVelocity = velocity;
                    gravityStage++;
                    break;
                case 2 when field == Field.Drift && position.x > driftStart.x + 1 &&
                    (velocity - driftVelocity).sqrMagnitude < 0.001f:
                    gravityStage++;
                    break;
                case 3 when field == Field.Ceiling && position.y > 6.9f:
                    gravityStage++;
                    break;
                case 4 when field == Field.LeftWall && position.x < -10.7f:
                    gravityStage++;
                    break;
                case 5 when field == Field.Floor && position.y < 1.05f:
                    gravityStage++;
                    Debug.Log($"GRAVITY PASS owner={OwnerClientId} drift={driftVelocity} landed={position}");
                    break;
            }
        }
    }
}
