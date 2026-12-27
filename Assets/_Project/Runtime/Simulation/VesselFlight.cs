using System;
using BeyondTheLastStar.Core;
using BeyondTheLastStar.Core.Power;
using BeyondTheLastStar.Core.Astronomy;
using BeyondTheLastStar.Core.Survey;
using BeyondTheLastStar.Presentation;
using Unity.Mathematics;
using Unity.Netcode;
using UnityEngine;

namespace BeyondTheLastStar.Simulation
{
    // Only exterior geometry lives below this transform. Aboard, the ship is the physics frame.
    public sealed class VesselFlight : MonoBehaviour
    {
        [SerializeField] private bool fourDeck;
        public bool FourDeck => fourDeck;
        public DeckSystems Decks { get; private set; }
        public PowerGrid Grid { get; } = new();
        private Transform chart;
        public bool NearChart(Vector3 p) => bridge ? KestrelBridge.AtStation(p, bridge.Navigation) : chart && p.z > chart.position.z + .12f && InReach(p, chart.position);
        public int Destination { get; private set; } = StarSystem.Home;
        public double OrbitTime => orbitTime;
        public double3 Observer => displayed.Position;
        public Course ReadCourse(int id) => new(SystemData.Position(id, orbitTime) - displayed.Position, displayed.Rotation);

        public bool Plot(int id, int expected, Vector3 position)
        {
            if (InTransit || !Course.CanPlot(id, expected, Destination, NearChart(position), SystemData.Count)) return false;
            Destination = selected = id;
            return true;
        }

        public int LocalBody { get; private set; } = StarSystem.Home;
        public double Arrival { get; private set; }
        public bool InTransit => Arrival > 0;
        private GalacticPose departure;
        private double launch, trackedTime;
        public double FrameTime => trackedTime;
        public AsteroidField Field { get; private set; }
        public bool FieldIdentified { get; private set; }
        public bool AtField => !InTransit && LocalBody == PlanetTransfer.FieldPlanet;
        public bool AtHome => !InTransit && LocalBody == StarSystem.Home;
        public string LocalReading => AtField ? FieldReading() :
            $"{SystemData[LocalBody].Name}   /   {SystemData[LocalBody].Description}   /   No mining signal";
        private GalacticPose localView = Initial;

        // Use the same snapshot time for the planet and ship, even on a delayed peer.
        private GalacticPose SitePose()
        {
            if (trackedTime == 0 || (!AtHome && !AtField)) return Ship;
            var anchor = PlanetTransfer.Approach(SystemData, LocalBody, trackedTime);
            var forward = SystemData.Position(LocalBody, 0) - PlanetTransfer.Approach(SystemData, LocalBody, 0);
            var inverse = Quaternion.Inverse(Quaternion.LookRotation((Vector3)(float3)math.normalize(forward)));
            var offset = inverse * GalacticPose.Relative(Ship.Position, anchor);
            return new GalacticPose(StartPoint + new double3(offset.x, offset.y, offset.z), inverse * Ship.Rotation);
        }

        public Course FieldCourse
        {
            get
            {
                var pose = SitePose();
                return new Course(Field.Center - (pose.Position - StartPoint), pose.Rotation);
            }
        }

        public string FieldReading()
        {
            var course = FieldCourse;
            double metres = course.Km * 1000;
            string contact = FieldIdentified ? $"{Field.Name}   /   {Field.Count} fragments" : "Unidentified cluster";
            return $"{contact}   /   {metres:N0} m   /   AZ {course.Bearing:+0;-0;0}   EL {course.Elevation:+0;-0;0}";
        }
        public string DriveStatus => InTransit ? $"{(Arrival - orbitTime > 6 ? "TRANSIT" : "BRAKING")}   {Math.Max(0, Arrival - orbitTime):F1}s" :
            !PlanetTransfer.Supported(SystemData, Destination) || Destination == LocalBody ? "Plot another body at NAV" :
            !Grid.Machinery ? "Restore machinery" : Survey.Operator != Empty ? "Release survey seat" :
            Crossings != 0 || RoofLock.Busy ? "Recall EVA crew" : "J   Engage drive";

        public bool Launch(ulong owner, int expected, double now)
        {
            if (!bridge || Pilot == Empty || Pilot != owner || InTransit || Destination != expected ||
                !PlanetTransfer.Supported(SystemData, expected) || LocalBody == expected || !Grid.Machinery ||
                Survey.Operator != Empty || Crossings != 0 || RoofLock.Busy) return false;
            departure = Ship;
            launch = now;
            Arrival = now + PlanetTransfer.Duration(math.distance(Ship.Position, SystemData.Position(expected, now)) / 1000);
            Velocity = thrust = turn = Vector3.zero;
            Braking = true;
            return true;
        }

        private void AdvanceDrive(double now)
        {
            var center = SystemData.Position(Destination, now);
            var point = PlanetTransfer.Sample(SystemData, LocalBody, Destination, departure.Position, launch, Arrival, now);
            var facing = Quaternion.LookRotation((Vector3)(float3)math.normalize(center - point));
            Ship = new GalacticPose(point, Quaternion.Slerp(departure.Rotation, facing, (float)((now - launch) / 3)));
            if (now < Arrival) return;
            LocalBody = Destination;
            trackedTime = now;
            Arrival = 0;
        }

        public Transform Switchboard { get; private set; }
        public bool NearPower(Vector3 p) => bridge ? KestrelBridge.AtStation(p, bridge.Power) : Switchboard && InReach(p, Switchboard.position) &&
            Vector3.Dot(p - Switchboard.position, Switchboard.forward) < -.1f;
        public bool NearPump(Vector3 p) => bridge ? KestrelBridge.AtStation(p, bridge.Pump) : InReach(p, CoolantPump);
        public bool NearPrinter(Vector3 p) => bridge ? KestrelBridge.AtStation(p, bridge.Printer) : InReach(p, Fabricator) && p.x > Fabricator.x;
        public KestrelLift Lift { get; private set; }
        public KestrelAirlock RoofLock { get; private set; }
        public EvaMotion Airlock { get; private set; } = new();
        public int Crossings { get; set; }
        private Transform hatch;
        private Renderer beacon;
        private Material offline, onlineLight;
        public bool BeaconOnline { get; private set; }
        public void RestoreBeacon()
        {
            BeaconOnline = true;
            Survey.Inventory.RecoverBeaconFile();
        }
        public Material TetherMaterial { get; private set; }
        public ShipAudio Audio { get; private set; }
        public static readonly Vector3 Fabricator = new(-5.6f, -6.55f, -9.5f);
        public static readonly Vector3 CoolantPump = new(5.25f, -10.55f, -12.5f);
        public static bool InReach(Vector3 position, Vector3 station) => Vector3.Distance(position, station) <= 1.8f;

        public string ServiceHint(Vector3 position, ulong viewer)
        {
            if (Decks == null) return null;
            if (Lift != null)
            {
                if (Lift.Inside(position)) return "F   /   Lift controls    /    " + Lift.Status;
                int landing = KestrelLift.LandingAt(position);
                if (landing >= 0)
                    return Lift.Open && Lift.Docked == landing ? "LIFT   /   Walk inside and press F" :
                        Grid.Machinery ? "F   /   Call lift    /    " + Lift.Status : "Lift offline    /    Restore machinery";
            }
            if (Airlock.Near(position)) return InTransit ? "Airlock secured during transit" : RoofLock?.Busy == true ? "AIRLOCK    /    Cycle in progress" :
                "F    /    Cycle airlock and attach tether";
            if (NearChart(position)) return "F   /   Navigation   /   System map";
            if (NearPower(position)) return "F    /    Engineering power console";
            if (NearPrinter(position)) return "F   /   3D printer and locker";
            if (!NearPump(position)) return Decks.Hint(position);
            return Survey.Pump switch
            {
                Cooling.Leaking => bridge ? "Seal needed   /   D02 Workshop printer" : "Seal needed   /   D03 Processing",
                Cooling.SealReady => Survey.Carries(viewer) ? "F   /   Install coolant seal" :
                    Survey.Seal.Dropped ? "Seal on deck   /   Tab to locate" : Survey.Stored ? (bridge ? "Seal in D02 Workshop locker" : "Seal in D03 Processing locker") : $"Seal carried by crew {Survey.Seal.Carrier}",
                _ => "Cutter cooling normal"
            };
        }

        public static readonly Vector3 Regulator = new(5, -10.5f, -3.5f);
        public bool Fault { get; private set; }
        private float drillTime;
        public bool AtRegulator(Vector3 position) => bridge ? KestrelBridge.AtStation(position, bridge.Regulator) :
            Vector3.Distance(position, Regulator) <= 1.85f;

        public bool Repair(Vector3 position)
        {
            if (Decks == null || !Fault || !AtRegulator(position)) return false;
            Fault = false;
            return true;
        }

        public const ulong Empty = ulong.MaxValue;
        public static readonly Vector3 Chair = new(-2.65f, 1.08f, 9.12f);
        public static readonly Vector3 Aisle = new(-1.36f, 1.01f, 9);
        public static readonly Vector3 SurveyChair = new(2.65f, 1.08f, 9.12f);
        public static readonly Vector3 SurveyAisle = new(1.36f, 1.01f, 9);
        public SurveyState Survey { get; } = new();
        public Transform Rock { get; private set; }
        private double3 rockPosition;
        public SurveyFix Fix
        {
            get
            {
                var pose = AtHome ? SitePose() : Ship;
                return new SurveyFix(Quaternion.Inverse(pose.Rotation) *
                    GalacticPose.Relative(rockPosition, pose.Position), Velocity.magnitude);
            }
        }
        private KestrelBridge bridge;
        public Vector3 HelmSeat => bridge ? new Vector3(-2.5f, 1.12f, 54.25f) : Chair;
        public Vector3 SurveySeat => bridge ? new Vector3(2.5f, 1.12f, 54.25f) : SurveyChair;
        public Vector3 HelmExit => bridge ? new Vector3(-2.5f, 1.15f, 52) : Aisle;
        public Vector3 SurveyExit => bridge ? new Vector3(2.5f, 1.15f, 52) : SurveyAisle;
        public bool InHelmRange(Vector3 position) => bridge ? Vector3.Distance(position, HelmSeat) < 2.65f : Near(position);
        public bool AtSurvey(Vector3 position) => Vector3.Distance(position, SurveySeat) < (bridge ? 2.65f : 1.85f);
        public ulong Pilot { get; private set; } = Empty;
        public bool Automatic { get; private set; } = true;
        // A nonzero system anchor exercises astronomical precision in every session.
        public static readonly double3 StartPoint = new(149597870700.125, -83700000000.25, 31000000000.5);
        private static readonly GalacticPose Initial = new(StartPoint, Quaternion.identity);
        public GalacticPose Ship { get; private set; } = Initial;
        public ExteriorOrigin Exterior { get; private set; }
        public Vector3 Velocity { get; private set; }
        public bool Braking { get; private set; }
        private Vector3 thrust, turn;
        private double lastInput;
        private GalacticPose displayed = Initial;
        private int latest;
        private bool snapPending;

        public StarSystem SystemData { get; private set; }
        private OrbitalSky sky;
        private BusLighting lighting;
        private int selected = StarSystem.Home;
        private double orbitTime, automaticTime;

        private void Awake()
        {
            bridge = FindAnyObjectByType<KestrelBridge>();
            if (bridge)
            {
                bridge.Initialize();
                Audio = bridge.GetComponent<ShipAudio>();
                Audio.BindRegulator(bridge.Regulator);
                Lift = new KestrelLift(bridge.transform);
                Airlock = new EvaMotion(true);
                RoofLock = new KestrelAirlock(Airlock, bridge);
                TetherMaterial = bridge.Guide;
                if (!Application.isBatchMode)
                {
                    lighting = bridge.gameObject.AddComponent<BusLighting>();
                    lighting.Initialize(this, bridge);
                }
                Decks = new DeckSystems(bridge);
            }
            if (fourDeck)
            {
                Audio = FindAnyObjectByType<ShipAudio>();
                chart = GameObject.Find("Navigation HMI").transform;
                Switchboard = GameObject.Find("Engineering HMI").transform;
                if (!Application.isBatchMode)
                {
                    lighting = Switchboard.gameObject.AddComponent<BusLighting>();
                    lighting.Initialize(this);
                }
                Decks = new DeckSystems(Switchboard.root, Switchboard.Find("Bus status").GetComponent<Renderer>().sharedMaterial,
                    lighting ? lighting.Indicator : null);
                beacon = GameObject.Find("EVA beacon").GetComponent<Renderer>();
                offline = beacon.sharedMaterial;
                onlineLight = GameObject.Find("EVA guide").GetComponent<Renderer>().sharedMaterial;
                hatch = GameObject.Find("EVA hatch").transform;
                TetherMaterial = GameObject.Find("EVA rail").GetComponent<Renderer>().sharedMaterial;
            }
            Rock = transform.Find("Survey A-01");
            var offset = Rock.localPosition;
            rockPosition = StartPoint + new double3(offset.x, offset.y, offset.z);
            Exterior = new ExteriorOrigin(transform, StartPoint);
            if (!Application.isBatchMode) sky = new OrbitalSky(transform);
            SetSeed(StarSystem.DefaultSeed);
        }

        public void SetSeed(int seed)
        {
            if (SystemData?.Seed == seed) return;
            SystemData = new StarSystem(seed, StartPoint);
            Field = new AsteroidField(seed);
            Destination = selected = StarSystem.Home;
        }

        public void NextTarget() => selected = (selected + 1) % SystemData.Count;

        public string Navigation(Transform camera)
        {
            if (InTransit) return $"{SystemData[Destination].Name}   /   {DriveStatus}";
            if (AtField && selected == LocalBody) return FieldReading() + "   /   N Inspect";
            var vector = SystemData.Position(selected, orbitTime) - displayed.Position;
            var local = Quaternion.Inverse(camera.rotation) * Quaternion.Inverse(displayed.Rotation)
                * (Vector3)(float3)math.normalizesafe(vector);
            float bearing = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            float elevation = Mathf.Asin(Mathf.Clamp(local.y, -1, 1)) * Mathf.Rad2Deg;
            string kind = selected == 0 ? "STAR" : SystemData[selected].Parent == 0 ? "PLANET" : "MOON";
            if (Decks != null && selected == Destination)
            {
                var course = ReadCourse(Destination);
                return $"CREW   /   {SystemData[Destination].Name}   /   {course.Km:N0} km   /   " +
                    $"SHIP AZ {course.Bearing:+0;-0;0}   EL {course.Elevation:+0;-0;0}   /   [N] Inspect";
            }
            return $"[N]   {kind}   {SystemData[selected].Name}     /     {math.length(vector) / 1000:N1} km" +
                $"     /     AZ {bearing:+0;-0;0}°     EL {elevation:+0;-0;0}°";
        }

        public void ResetFlight()
        {
            Destination = selected = StarSystem.Home;
            FieldIdentified = false;
            Arrival = trackedTime = 0;
            LocalBody = StarSystem.Home;
            Fault = false;
            BeaconOnline = false;
            Grid.Restart();
            Decks?.Reset();
            Lift?.Reset();
            drillTime = 25;
            Survey.Restore(Empty, false, 0, Ore.Unknown);
            Pilot = Empty;
            Ship = displayed = localView = Initial;
            Exterior.SetArea(false, Field, Rock);
            Exterior.Reset(StartPoint);
            automaticTime = 0;
            Automatic = true;
            Braking = false;
            Velocity = thrust = turn = Vector3.zero;
            latest = 0;
            snapPending = false;
        }

        public static bool Near(Vector3 position) => Vector3.Distance(position, Chair) < 1.85f;

        public bool Claim(ulong owner, Vector3 position)
        {
            if (Pilot != Empty || Survey.Operator == owner || !InHelmRange(position)) return false;
            Pilot = owner;
            Automatic = false;
            Braking = false;
            lastInput = Time.fixedTimeAsDouble;
            return true;
        }

        public void Release(ulong owner)
        {
            Survey.Request(owner, StationCommand.Exit, false, false);
            if (Pilot != owner) return;
            Pilot = Empty;
            thrust = turn = Vector3.zero;
            Braking = true;
        }

        public void Steer(ulong owner, Vector3 translation, Vector3 rotation, bool brake)
        {
            if (InTransit || Pilot != owner || Pilot == Empty || !float.IsFinite(translation.sqrMagnitude)
                || !float.IsFinite(rotation.sqrMagnitude)) return;
            lastInput = Time.fixedTimeAsDouble;
            thrust = Vector3.ClampMagnitude(translation, 1);
            turn = Vector3.ClampMagnitude(rotation, 1);
            Braking = brake;
        }

        private void FixedUpdate()
        {
            var manager = NetworkManager.Singleton;
            if (!manager || !manager.IsListening) return;
            if (snapPending)
            {
                displayed = Ship;
                localView = SitePose();
                Exterior.Reset(localView.Position);
                Exterior.Present(localView);
                snapPending = false;
            }
            Exterior.Rebase(localView);
            if (!manager.IsServer) return;
            Grid.Step(Time.fixedDeltaTime);
            Lift?.Step(manager, Time.fixedDeltaTime, Grid.Machinery);
            Decks?.Step(manager, Time.fixedDeltaTime, Grid.Tripped);
            if (Decks != null && drillTime > 0)
            {
                drillTime -= Time.fixedDeltaTime;
                if (drillTime <= 0) Fault = true;
            }
            double now = manager.ServerTime.Time;
            if (InTransit)
            {
                AdvanceDrive(now);
                return;
            }
            if (trackedTime > 0)
            {
                var drift = PlanetTransfer.Approach(SystemData, LocalBody, now) - PlanetTransfer.Approach(SystemData, LocalBody, trackedTime);
                Ship = new GalacticPose(Ship.Position + drift, Ship.Rotation);
                trackedTime = now;
            }
            if (Automatic)
            {
                // Network time may repeat during catch-up ticks. EVA needs one pose per physics step.
                automaticTime += Time.fixedDeltaTime;
                var previous = Ship;
                Ship = Sample(automaticTime);
                Velocity = GalacticPose.Relative(Ship.Position, previous.Position) / Time.fixedDeltaTime;
                return;
            }
            if (Grid.Machinery) Survey.Step(Fix, Time.fixedDeltaTime, SystemData.Seed);
            if (Time.fixedTimeAsDouble - lastInput > 0.25)
            {
                turn = thrust = Vector3.zero;
                Braking = true;
            }
            float dt = Time.fixedDeltaTime;
            var rotation = (Ship.Rotation * Quaternion.Euler(turn * (65 * dt))).normalized;
            Velocity = Braking ? Vector3.MoveTowards(Velocity, Vector3.zero, 14 * dt)
                : Vector3.ClampMagnitude(Velocity + rotation * thrust * (8 * dt), 12);
            Ship = Ship.Advance(Velocity, dt, rotation);
            if (AtField && !FieldIdentified && FieldCourse.Km * 1000 <= AsteroidField.DiscoveryRange)
                FieldIdentified = true;
        }

        public void Receive(int tick, int seed, ulong pilot, bool automatic, double3 position, Quaternion rotation,
            Vector3 velocity, bool braking, ulong surveyor, bool armed, float progress, Ore ore,
            int cargo, int buffer, float heat, bool cutting, bool tripped, bool fault, bool online, Cooling pump, PrinterSnapshot prints, byte power, float recovery,
            ulong decks, ulong upper, ulong lower, ulong extra, byte destination, byte localBody, double arrival, double frameTime, bool identified)
        {
            if (tick <= latest) return;
            SetSeed(seed);
            FieldIdentified = identified;
            trackedTime = frameTime;
            LocalBody = localBody;
            Arrival = arrival;
            snapPending |= latest == 0 || math.distancesq(displayed.Position, position) > 256 * 256;
            latest = tick;
            if (destination != Destination) selected = Destination = destination;
            Fault = fault;
            BeaconOnline = online;
            Grid.Restore(power, recovery);
            Decks?.Apply(decks, upper, lower, extra);
            Survey.Restore(surveyor, armed, progress, ore, cargo, buffer, heat, cutting, tripped, pump, restoreSeal: false);
            prints.Apply(Survey.Inventory);
            Pilot = pilot;
            Automatic = automatic;
            Ship = new GalacticPose(position, rotation);
            Velocity = velocity;
            Braking = braking;
        }

        public static GalacticPose Sample(double seconds)
        {
            double phase = seconds % 96 * (Math.PI / 48);
            var position = StartPoint + new double3(36 * Math.Sin(phase), 7 * Math.Sin(2 * phase),
                25 * Math.Sin(3 * phase));
            var attitude = Quaternion.Euler((float)(7 * Math.Sin(3 * phase)), (float)(22 * Math.Sin(phase)),
                (float)(12 * Math.Sin(2 * phase)));
            return new GalacticPose(position, attitude);
        }

        private void LateUpdate()
        {
            if (bridge) bridge.ShowFault(Fault);
            RoofLock?.Present(BeaconOnline);
            if (hatch)
            {
                beacon.sharedMaterial = BeaconOnline ? onlineLight : offline;
                var p = hatch.localPosition;
                p.z = Mathf.MoveTowards(p.z, Crossings > 0 ? 2.9f : 0, 7 * Time.deltaTime);
                hatch.localPosition = p;
            }
            var manager = NetworkManager.Singleton;
            if ((!manager || !manager.IsListening) && (latest != 0 || Survey.Operator != Empty || Survey.Complete || !Automatic || Exterior.Shifts > 0 ||
                !Ship.Position.Equals(StartPoint))) ResetFlight();
            if (snapPending) return;
            float blend = 1 - Mathf.Exp(-22 * Time.deltaTime);
            displayed = displayed.Blend(Ship, blend);
            var site = SitePose();
            localView = math.distancesq(localView.Position, site.Position) > 256 * 256 ? site : localView.Blend(site, blend);
            Exterior.SetArea(AtField, Field, Rock);
            Exterior.Rebase(localView);
            Exterior.Present(localView);
            Exterior.AlignSky(displayed.Rotation);
            orbitTime = manager && manager.IsListening ? manager.ServerTime.Time : 0;
            sky?.Draw(SystemData, orbitTime, displayed.Position);
            if (lighting) lighting.AimStar(SystemData.Position(0, orbitTime) - displayed.Position,
                displayed.Rotation, SystemData.Temperature);
        }

        public string Readout(Vector3 position, bool inReach)
        {
            string compartment = position.z > 5 ? "COCKPIT" : position.z < -5 ? "CARGO BAY" :
                position.x < -1.8f ? "ENGINEERING" : position.x > 1.8f ? "AIRLOCK   /   SEALED" : "CENTRAL CORRIDOR";
            if (Pilot == NetworkManager.Singleton.LocalClientId)
            {
                if (bridge && InTransit) return "Automatic flight    /    F  Leave helm";
                if (bridge) return $"{DriveStatus}   /   {Velocity.magnitude:F1} m/s   /   X Brake   /   F Leave helm\nWASD Thrust    Space/Ctrl Rise/Fall    Mouse Steer    Q/E Roll";
                string mode = Braking ? "BRAKE" : "MANUAL";
                double range = math.distance(Ship.Position, StartPoint);
                return $"{mode}   {Velocity.magnitude:F1} m/s   /   HOME {range:F0} m   /   F  Leave helm   /   X  Brake\nWASD  Thrust    Space/Ctrl  Rise/Fall    Mouse  Steer    Q/E  Roll";
            }
            if (!Grid.Gravity) return "ZERO G   /   Near surfaces   /   WASD Pull   /   Space Push toward aim   /   X Grip";
            string state = Automatic ? "AUTO" : Pilot == Empty ? "HOLD" : $"PILOT {Pilot}";
            if (inReach) return Pilot == Empty ? "F    /    Take helm" : "Helm occupied    /    " + state;
            if (bridge)
            {
                int level = Mathf.Clamp(Mathf.RoundToInt((1.13f - position.y) / 5), 0, 3);
                if (level == 0 && position.z > 31.5f && position.z < 45.5f && position.x < -9)
                    return "SECURITY    /    CCTV and equipment rack";
                if (level == 0) return position.z < 30 || Mathf.Abs(position.x) > 8 ? "COMMAND    /    D02 bridge    /    Tab Inventory" :
                    "BRIDGE    /    Forward seats    /    Left helm    /    Right survey";
                return $"D0{level+1}    /    {KestrelBridge.Groups[level]}    /    {state}";
            }
            if (position.z > 5) return "COCKPIT    /    F    Left: helm     Right: survey console";
            if (fourDeck)
            {
                int deck = Mathf.Clamp(Mathf.RoundToInt((1 - position.y) / 4), 0, 3);
                string section = deck switch { 0 => "COMMAND", 1 => "HABITATION", 2 => "OPERATIONS", _ => "ENGINEERING" };
                string route = position.z < -18 ? "STAIRWELL" : "STAIRS AFT";
                return $"D0{deck + 1}    /    {section}    /    {route}    /    {state}";
            }
            return $"KESTREL 07    /    {compartment}    /    {state}    {Velocity.magnitude:F1} m/s";
        }
    }
}
