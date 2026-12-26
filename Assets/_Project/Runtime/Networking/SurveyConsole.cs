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
        private bool locked;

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
            string[] keys = { "help", "status", "scan", "abort", "report", "exit" };
            for (int i = 0; i < keys.Length; i++)
            {
                string key = keys[i];
                var button = Tile(screen, key, (i - 2.5f) * 110, -161, 100, 40,
                    key == "scan" ? new Color(.05f,.42f,.4f) : Slate);
                var action = button.gameObject.AddComponent<Button>();
                action.targetGraphic = button.GetComponent<Image>();
                action.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
                action.onClick.AddListener(() => Execute(key));
                Write(button, 0, 0, 96, 34, 15, Color.white, key.ToUpperInvariant());
            }
            screen.gameObject.SetActive(false);
            speaker = gameObject.AddComponent<AudioSource>();
            speaker.playOnAwake = false;
            acquired = Pulse(true);
            lost = Pulse(false);
            Show(null, false);
        }

        private static AudioClip Pulse(bool up)
        {
            const int rate = 24000;
            var samples = new float[4800];
            float phase = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)samples.Length;
                phase += 2 * Mathf.PI * Mathf.Lerp(360, 920, up ? t : 1-t) / rate;
                samples[i] = .15f * Mathf.Sin(phase) * Mathf.Sin(t * Mathf.PI);
            }
            var clip = AudioClip.Create(up ? "Survey lock" : "Survey lost", samples.Length, 1, rate, false);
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
            bool showTarget = playing && !open && (pilot || (player && player.transform.position.z > 5));
            marker.gameObject.SetActive(showTarget && vessel.Rock.gameObject.activeSelf);
            cross.gameObject.SetActive(playing && pilot);
            hud.gameObject.SetActive(playing && !open && (showTarget || survey.Armed || survey.Complete));
            if (!playing && !open) { locked = false; return; }

            var fix = vessel.Fix;
            bool signal = fix.Locked && !vessel.Automatic;
            if (locked != signal && !survey.Complete && (pilot || open))
                speaker.PlayOneShot(signal ? acquired : lost);
            locked = signal;
            string mode = survey.Complete ? "COMPLETE" : survey.Armed ?
                (signal ? "SCANNING" : "PAUSED") : signal ? "LOCKED" : "STANDBY";
            string guide = vessel.Automatic ? "TAKE HELM" : fix.Guidance;
            string reading = $"A-01    {fix.Range:F0} m    /    {guide}    /    AZ {fix.Azimuth:+0;-0;0}°    EL {fix.Elevation:+0;-0;0}°";
            string report = $"A-01    /    {survey.Result.ToString().ToUpperInvariant()}    /    SURVEY COMPLETE";
            hud.color = signal || survey.Complete ? Aqua : Amber;
            hud.text = survey.Complete ? report : reading + $"    /    {mode}  {survey.Progress:P0}";
            if (!open) return;
            state.color = signal || survey.Complete ? Aqua : Amber;
            state.text = $"{mode}    {survey.Progress:P0}";
            telemetry.text = $"{fix.Range:F1} m      /      {fix.Angle:F1}°      /      {fix.Speed:F1} m/s      /      QUALITY  {(vessel.Automatic ? 0 : fix.Quality)}%";
            fill.sizeDelta = new Vector2(596 * survey.Progress, 8);
            result.text = survey.Complete ? report : reading;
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
            switch (key)
            {
                case "help":
                    output.text = "scan starts or arms a survey. Hold alignment for 5 s. Loss pauses progress.\nstatus checks lock. abort clears progress. report reads ore. exit leaves the seat.";
                    break;
                case "status":
                    output.text = vessel.Automatic ? "Pilot needed. Leave the route using the left helm." :
                        $"Speed {vessel.Velocity.magnitude:F2} m/s   /   {vessel.Fix.Guidance}   /   Signal {vessel.Fix.Quality}%";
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
