using BeyondTheLastStar.Core.Survey;
using BeyondTheLastStar.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BeyondTheLastStar.Networking
{
    // Local station display. Only explicit station requests cross the network.
    public sealed class SurveyConsole : MonoBehaviour
    {
        private static readonly Color Aqua = new(.32f, .93f, .86f);
        private static readonly Color Amber = new(1, .68f, .3f);
        private static readonly Color Dark = new(.025f, .07f, .11f, .98f);
        private static readonly Color Slate = new(.065f, .145f, .19f);
        private RectTransform canvas, screen, fill;
        private Text telemetry, state, output, line, result, hud, marker, cross;
        private Font font;
        private CrewPlayer user;
        private VesselFlight vessel;
        private Keyboard keyboard;
        private string command = "";
        private AudioSource speaker;
        private AudioClip acquired, lost;
        private bool locked, warned, tripped;
        private AudioClip alarm;

        public void Build(Transform parent, Font face, VesselFlight ship)
        {
            vessel = ship;
            font = face;
            canvas = (RectTransform)parent;
            hud = Write(canvas, 0, -182, 740, 50, 15, Aqua, "");
            marker = Write(canvas, 0, 0, 108, 56, 17, Amber, "[   A-01   ]");
            cross = Write(canvas, 0, 0, 28, 30, 20, Aqua, "+");
            screen = Tile(canvas, "Prospector HMI", 0, 0, 708, 430, Dark);
            Tile(screen, "Accent", 0, 213, 708, 4, Aqua);
            Write(screen, -128, 179, 394, 32, 20, Color.white, "KESTREL 07     /     SURVEY", true);
            state = Write(screen, 214, 179, 214, 32, 16, Amber, "");
            Tile(screen, "Instrument panel", 0, 87, 650, 122, Slate);
            Write(screen, 0, 125, 590, 20, 13, Aqua, "A-01    /    ROCK SAMPLE           35 - 95 m      |      10° cone      |      max 2 m/s", true);
            telemetry = Write(screen, 0, 91, 604, 32, 18, Color.white, "");
            Tile(screen, "Track", 0, 56, 596, 8, Dark);
            fill = Tile(screen, "Integration", -298, 56, 0, 8, Aqua);
            fill.pivot = new Vector2(0, .5f);
            result = Write(screen, 0, 1, 642, 34, 16, Amber, "");
            Tile(screen, "Terminal", 0, -71, 650, 100, new Color(.01f,.03f,.05f));
            output = Write(screen, 0, -49, 604, 48, 14, Color.white, "", true);
            line = Write(screen, 0, -96, 604, 30, 16, Aqua, "", true);
            string[] keys = { "help", "status", "scan", "abort", "report", "cut", "bank", "exit" };
            for (int i = 0; i < keys.Length; i++)
            {
                string key = keys[i];
                var button = Tile(screen, key, (i - 3.5f) * 82, -161, 76, 40,
                    key == "scan" ? new Color(.05f,.42f,.4f) : Slate);
                var action = button.gameObject.AddComponent<Button>();
                action.targetGraphic = button.GetComponent<Image>();
                action.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
                action.onClick.AddListener(() =>
                {
                    UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
                    Execute(key);
                });
                Write(button, 0, 0, 74, 34, 14, Color.white, key.ToUpperInvariant());
            }
            screen.gameObject.SetActive(false);
            speaker = gameObject.AddComponent<AudioSource>();
            speaker.playOnAwake = false;
            acquired = Pulse(true);
            lost = Pulse(false);
            alarm = Pulse(false, true);
            Show(null, false);
        }

        private static AudioClip Pulse(bool up, bool warning = false)
        {
            const int rate = 24000;
            var samples = new float[warning ? 12000 : 4800];
            float phase = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)samples.Length;
                phase += 2 * Mathf.PI * (warning ? 210 : Mathf.Lerp(360, 920, up ? t : 1-t)) / rate;
                samples[i] = .15f * Mathf.Sin(phase) * Mathf.Sin(t * Mathf.PI);
                if (warning) samples[i] *= Mathf.Abs(Mathf.Sin(3 * Mathf.PI * t));
            }
            var clip = AudioClip.Create(warning ? "Thermal warning" : up ? "Survey lock" : "Survey lost", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void OnDisable()
        {
            if (keyboard != null) keyboard.onTextInput -= Type;
            keyboard = null;
        }

        private void OnDestroy()
        {
            if (acquired) Destroy(acquired);
            if (lost) Destroy(lost);
            if (alarm) Destroy(alarm);
        }

        public void Show(CrewPlayer player, bool playing)
        {
            user = player;
            bool open = player && player.Surveying;
            if (open && !screen.gameObject.activeSelf)
            {
                command = "";
                output.text = "Station ready. Type help and press Enter, or choose a command below.";
            }
            screen.gameObject.SetActive(open);
            var survey = vessel.Survey;
            bool pilot = player && vessel.Pilot == player.OwnerClientId;
            bool showTarget = playing && vessel.AtHome && !open && (pilot || (player && (vessel.Decks?.Kestrel == true ? player.transform.position.y > -1 && player.transform.position.z > 31 && Mathf.Abs(player.transform.position.x) < 8 : player.transform.position.z > 5)));
            marker.gameObject.SetActive(showTarget && vessel.Rock.gameObject.activeSelf);
            cross.gameObject.SetActive(playing && pilot);
            hud.gameObject.SetActive(playing && !open && (showTarget));
            if (!playing && !open) { locked = warned = tripped = false; return; }

            var fix = vessel.Fix;
            bool signal = fix.Locked && !vessel.Automatic;
            if (locked != signal && (pilot || open))
                speaker.PlayOneShot(signal ? acquired : lost);
            locked = signal;
            string mode = survey.Complete ? "COMPLETE" : survey.Armed ?
                (signal ? "SCANNING" : "PAUSED") : signal ? "LOCKED" : "STANDBY";
            string guide = vessel.Automatic ? "TAKE HELM" : fix.Guidance;
            string reading = $"A-01    {fix.Range:F0} m    /    {guide}    /    AZ {fix.Azimuth:+0;-0;0}°    EL {fix.Elevation:+0;-0;0}°";
            if (!vessel.Grid.Machinery)
            {
                hud.gameObject.SetActive(false);
                if (!open) return;
                state.text = "OFFLINE";
                state.color = Amber;
                telemetry.text = "Auxiliary machinery isolated";
                result.text = vessel.Decks?.Kestrel == true ? "Restore power at D03 Reactor. Buffered ore is retained." : "Restore power at D04 Monitoring. Buffered ore is retained.";
                fill.sizeDelta = new Vector2(0, 8);
                return;
            }
            if (!vessel.AtHome)
            {
                if (!open) return;
                state.text = "RECON";
                state.color = Aqua;
                telemetry.text = vessel.LocalReading;
                result.text = !vessel.AtField || vessel.FieldIdentified ? "Survey only   /   Mining available at planet 2" :
                    "Approach within 150 m to identify the cluster";
                fill.sizeDelta = new Vector2(0, 8);
                return;
            }
            if (survey.Complete)
            {
                ShowCutter(survey, open, pilot, signal, reading);
                return;
            }
            warned = tripped = false;
            fill.GetComponent<Image>().color = Aqua;
            hud.color = signal ? Aqua : Amber;
            hud.text = reading + $"    /    {mode}  {survey.Progress:P0}";
            if (!open) return;
            state.color = signal ? Aqua : Amber;
            state.text = $"{mode}    {survey.Progress:P0}";
            telemetry.text = $"{fix.Range:F1} m      /      {fix.Angle:F1}°      /      {fix.Speed:F1} m/s      /      QUALITY  {(vessel.Automatic ? 0 : fix.Quality)}%";
            fill.sizeDelta = new Vector2(596 * survey.Progress, 8);
            result.text = reading;
        }

        private void ShowCutter(SurveyState s, bool open, bool pilot, bool signal, string reading)
        {
            bool warning = s.Heat >= 66;
            if ((pilot || open) && ((warning && !warned) || (s.Tripped && !tripped)))
                speaker.PlayOneShot(alarm);
            warned = warning;
            tripped = s.Tripped;
            string mode = s.Tripped ? "TRIPPED" : s.Remaining == 0 ? (s.Buffer > 0 ? "BANK ORE" : "DEPLETED") :
                s.Cutting ? (!signal ? "PAUSED" : warning ? "BANK NOW" : "CUTTING") : "IDLE";
            var color = warning || s.Tripped ? new Color(1, .36f, .24f) : signal ? Aqua : Amber;
            string totals = $"{s.Result}   /   Rock {s.Remaining}    Buffer {s.Buffer}    Cargo {s.Cargo}/{SurveyState.Deposit}";
            string service = s.Pump switch
            {
                Cooling.Leaking => vessel.Decks?.Kestrel == true ? "COOLANT LEAK   /   D02 Workshop   /   Print coolant_seal.stl" : "COOLANT LEAK   /   D03 Processing   /   Print coolant_seal.stl",
                Cooling.SealReady => vessel.Decks?.Kestrel == true ? "SEAL READY   /   D03 Systems   /   Coolant panel" : "SEAL READY   /   Tab on foot for location",
                Cooling.Repaired => "COOLING RESTORED",
                _ => vessel.Decks != null ? "FILE RECOVERED   /   sample_capsule.stl" : ""
            };
            hud.color = color;
            hud.text = $"{reading}\n{mode}   {s.Heat:F0}% heat    /    {totals}";
            if (!open) return;
            state.color = color;
            state.text = $"{mode}    {s.Heat:F0}% heat";
            telemetry.text = totals;
            fill.GetComponent<Image>().color = color;
            fill.sizeDelta = new Vector2(5.96f * s.Heat, 8);
            result.text = s.Tripped ? "Buffer lost. Cutter resets at 25% heat." :
                s.Cutting && warning ? "BANK before 100% or lose buffered ore." :
                service.Length > 0 && !s.Cutting ? service :
                !signal ? reading : s.Remaining == 0 && s.Buffer == 0 ? "A-01 depleted. Cargo secured." :
                "CUT extracts ore. BANK stops the cutter and secures the buffer.";
        }

        private void LateUpdate()
        {
            if (!marker || !marker.gameObject.activeSelf || !Camera.main) return;
            var p = Camera.main.WorldToViewportPoint(vessel.Rock.position);
            marker.enabled = p.z > 0 && p.x > 0 && p.x < 1 && p.y > 0 && p.y < 1;
            marker.rectTransform.anchoredPosition = Vector2.Scale(new Vector2(p.x-.5f,p.y-.5f),canvas.rect.size);
            marker.color = locked ? Aqua : Amber;
        }

        private void Type(char c)
        {
            if (!user || !user.Surveying || !screen.gameObject.activeSelf) return;
            if (command.Length < 32 && (char.IsLetterOrDigit(c) || c == ' ')) command += char.ToLowerInvariant(c);
        }

        private void Update()
        {
            if (keyboard != Keyboard.current)
            {
                if (keyboard != null) keyboard.onTextInput -= Type;
                keyboard = Keyboard.current;
                if (keyboard != null) keyboard.onTextInput += Type;
            }
            if (!user || !user.Surveying || keyboard == null) return;
            if (keyboard.escapeKey.wasPressedThisFrame) Execute("exit");
            else if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
                Execute(command.Trim());
            else if (keyboard.backspaceKey.wasPressedThisFrame && command.Length > 0)
                command = command.Substring(0, command.Length - 1);
            line.text = "crew@survey  >  " + command + "_";
        }

        private void Execute(string key)
        {
            if (!user || !user.Surveying) return;
            command = "";
            var survey = vessel.Survey;
            if (!vessel.Grid.Machinery && (key == "cut" || key == "scan"))
            {
                output.text = "Command rejected. Machinery has no power.";
                return;
            }
            if (!vessel.AtHome && vessel.Grid.Machinery && key != "exit")
            {
                output.text = key == "cut" || key == "bank" ? "Cutter unavailable here. Return to A-01." :
                    vessel.LocalReading + (vessel.AtField ? "\nIdentification is automatic within 150 m." : "\nType exit to leave.");
                return;
            }
            switch (key)
            {
                case "help":
                    output.text = survey.Complete ? "cut extracts while locked. bank stops and stores ore. Cool below 78% before cutting.\nAt 100% the buffer is lost. Banked cargo stays safe." : "scan starts or arms a survey. Hold alignment for 5 s. Loss pauses progress.\nstatus checks lock. abort clears progress. report reads ore. exit leaves the seat.";
                    break;
                case "status":
                    output.text = vessel.Automatic ? "Pilot needed. Leave the route using the left helm." :
                        $"Speed {vessel.Velocity.magnitude:F2} m/s   /   {vessel.Fix.Guidance}   /   Signal {vessel.Fix.Quality}%";
                    break;
                case "cut":
                    if (!survey.Complete) output.text = "Scan A-01 first.";
                    else if (survey.Tripped) output.text = "Wait for 25% heat.";
                    else if (survey.Remaining == 0) output.text = "No ore left. Bank any remaining buffer.";
                    else
                    {
                        user.StationRpc(StationCommand.Cut);
                        output.text = "Cut requested. Each second of lock adds 22% heat. BANK before 100%.";
                    }
                    break;
                case "bank":
                    if (survey.Complete) user.StationRpc(StationCommand.Bank);
                    output.text = survey.Complete ? "Stop and bank requested. Watch cargo for confirmation." : "Scan A-01 first.";
                    break;
                case "scan":
                    if (!survey.Complete) user.StationRpc(StationCommand.Scan);
                    output.text = survey.Complete ? "Sample already recorded. Type report." :
                        "Scan requested. Hold lock for 5 s. The scan resumes automatically on reacquisition.";
                    break;
                case "abort":
                    user.StationRpc(StationCommand.Abort);
                    output.text = survey.Complete ? "Final report retained." : "Abort requested.";
                    break;
                case "report":
                    output.text = survey.Complete ? $"A-01   /   {survey.Result} detected. Report shared with crew." :
                        "No ore result yet. Run scan and maintain lock.";
                    break;
                case "exit": user.StationRpc(StationCommand.Exit); break;
                default: output.text = "Unknown command. Type help for local controls."; break;
            }
        }

        private static RectTransform Tile(Transform parent, string name, float x, float y, float w, float h, Color tint)
        {
            var rect = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.sizeDelta = new Vector2(w,h);
            rect.anchoredPosition = new Vector2(x,y);
            rect.GetComponent<Image>().color = tint;
            return rect;
        }

        private Text Write(Transform parent, float x, float y, float width, float height, int size,
            Color colour, string value, bool left = false)
        {
            var text = new GameObject("Survey readout", typeof(Text)).GetComponent<Text>();
            text.transform.SetParent(parent, false);
            text.rectTransform.sizeDelta = new Vector2(width,height);
            text.rectTransform.anchoredPosition = new Vector2(x,y);
            text.alignment = left ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
            text.font = font;
            text.fontSize = size;
            text.color = colour;
            text.raycastTarget = false;
            text.text = value;
            text.gameObject.AddComponent<Shadow>();
            return text;
        }
    }
}
