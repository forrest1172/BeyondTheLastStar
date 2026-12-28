using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace BeyondTheLastStar.Networking
{
    public sealed partial class SessionMenu : MonoBehaviour
    {
        private RectTransform panel, roster;
        private Text rosterHint, classLabel, kitStatus, crosshair;
        private readonly Text[] dutyLabels = new Text[8];
        private readonly System.Collections.Generic.List<CrewPlayer> members = new(8);
        private CrewPlayer localCrew;

        private void BuildRoster()
        {
            roster = Box(panel, "Crew roster", 0, 320, 394);
            roster.anchoredPosition = new Vector2(354, 0);
            roster.GetComponent<Image>().color = panel.GetComponent<Image>().color;
            var cycle = Button(roster, "Uniform", 169, () => localCrew?.NextStyle());
            ((RectTransform)cycle.transform).sizeDelta = new Vector2(292,34);
            classLabel = cycle.GetComponentInChildren<Text>();
            rosterHint = Label(roster, "", 138, 14);
            for (int i = 0; i < dutyLabels.Length; i++)
            {
                int row = i;
                var button = Button(roster, "Duty " + i, 102 - 39 * i, () => CycleDuty(row));
                ((RectTransform)button.transform).sizeDelta = new Vector2(294, 34);
                dutyLabels[i] = button.GetComponentInChildren<Text>();
                dutyLabels[i].fontSize = 15;
            }
        }

        private void CycleDuty(int row)
        {
            if (!localCrew || row >= members.Count || !members[row]) return;
            var member = members[row];
            var next = member.Assignment == CrewPlayer.Duty.Security
                ? CrewPlayer.Duty.Unassigned : member.Assignment + 1;
            localCrew.AssignDuty(member, next);
        }

        private void ShowRoster(CrewPlayer crew)
        {
            localCrew = crew;
            roster.gameObject.SetActive(crew != null);
            panel.anchoredPosition = crew ? new Vector2(-168, 0) : Vector2.zero;
            if (!crew || !panel.gameObject.activeSelf) return;

            classLabel.text = crew.StyleLabel;
            members.Clear();
            foreach (var obj in crew.NetworkManager.SpawnManager.SpawnedObjectsList)
                if (obj.IsPlayerObject && obj.TryGetComponent<CrewPlayer>(out var member))
                    members.Add(member);
            members.Sort((a,b) => a.OwnerClientId.CompareTo(b.OwnerClientId));
            rosterHint.text = crew.Captain ? "Select a crew member to cycle duty" : "Captain assigns duties";
            for (int i = 0; i < dutyLabels.Length; i++)
            {
                var label = dutyLabels[i];
                var button = label.transform.parent.GetComponent<Button>();
                button.gameObject.SetActive(i < members.Count);
                if (i >= members.Count) continue;
                var member = members[i];
                button.interactable = crew.Captain;
                string title = member.Captain ? "Captain" : $"Crew {member.OwnerClientId}";
                label.text = $"{title}{(member == crew ? " (you)" : "")}    /    {member.Assignment}";
            }
        }

        private Text status;
        private Text gravityHint, faultHint;
        private GameObject connect, resume, stop, saveButton;
        private Text saveNotice;
        private Font font;
        private Keyboard keyboard;
        private GameObject codeBox;
        private Text codeLabel;
        private string code = "";
        private GameObject seedBox;
        private Text seedLabel, navigation;
        private string seedText;
        private Simulation.VesselFlight vessel;
        private SurveyConsole survey;
        private PowerConsole power;
        private DeckConsole deckConsole;
        private LiftConsole lift;
        private PrinterConsole printer;
        private NavigationConsole chart;
        private ConsoleLayout Terminal => lift?.Active == true ? lift : power?.Active == true ? power :
            deckConsole?.Active == true ? deckConsole : printer?.Active == true ? printer :
            chart?.Active == true ? chart : null;

        public int Seed => int.TryParse(seedText, out var seed) ? seed : Core.Astronomy.StarSystem.DefaultSeed;

        private void OnDisable()
        {
            if (keyboard != null) keyboard.onTextInput -= TypeCode;
            keyboard = null;
        }

        private void TypeCode(char c)
        {
            if (Terminal != null) { Terminal.Type(c); return; }
            if (seedBox && seedBox.activeInHierarchy && EventSystem.current.currentSelectedGameObject == seedBox)
            {
                if (c >= '0' && c <= '9' && seedText.Length < 9) seedText += c;
                return;
            }
            if (!codeBox.activeInHierarchy || EventSystem.current.currentSelectedGameObject != codeBox) return;
            c = char.ToUpperInvariant(c);
            if (code.Length < 12 && ((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9'))) code += c;
        }

        private void Update()
        {
            if (keyboard != Keyboard.current)
            {
                if (keyboard != null) keyboard.onTextInput -= TypeCode;
                keyboard = Keyboard.current;
                if (keyboard != null) keyboard.onTextInput += TypeCode;
            }
            Terminal?.Read(keyboard);
            if (vessel)
            {
                navigation.gameObject.SetActive(!panel.gameObject.activeSelf && !surveyOpen);
                if (navigation.gameObject.activeSelf && Camera.main)
                    navigation.text = vessel.Navigation(Camera.main.transform);
                seedBox.SetActive(connect.activeSelf);
                bool editing = EventSystem.current.currentSelectedGameObject == seedBox;
                if (editing && keyboard != null && keyboard.backspaceKey.wasPressedThisFrame && seedText.Length > 0)
                    seedText = seedText.Substring(0, seedText.Length - 1);
                seedLabel.text = "Host seed    " + (editing ? seedText + "|" : Seed.ToString());
            }
            if (!codeBox.activeInHierarchy) return;
            bool focused = EventSystem.current.currentSelectedGameObject == codeBox;
            if (focused && keyboard != null)
            {
                if (keyboard.backspaceKey.wasPressedThisFrame && code.Length > 0)
                    code = code.Substring(0, code.Length - 1);
                if (keyboard.ctrlKey.isPressed && keyboard.vKey.wasPressedThisFrame)
                {
                    code = "";
                    foreach (char c in GUIUtility.systemCopyBuffer) TypeCode(c);
                }
            }
            codeLabel.text = focused ? code + "|" : code.Length == 0 ? "Enter Relay join code" : code;
        }

        public void Create(Simulation.VesselFlight flight, Action<bool, bool, string, bool> start, Action disconnect, Func<string> save)
        {
            CrewPlayer.Capture(false);
            if (!EventSystem.current)
                new GameObject("UI Input", typeof(EventSystem), typeof(InputSystemUIInputModule));

            var canvas = new GameObject("Session UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(960, 540);
            scaler.matchWidthOrHeight = 1;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            gravityHint = Label(canvas.transform, "", -28, 15);
            gravityHint.rectTransform.anchorMin = gravityHint.rectTransform.anchorMax = new Vector2(0.5f, 1);
            gravityHint.rectTransform.sizeDelta = new Vector2(660, 40);
            gravityHint.gameObject.AddComponent<Shadow>();
            faultHint = Label(canvas.transform, "", -64, 15);
            faultHint.rectTransform.anchorMin = faultHint.rectTransform.anchorMax = new Vector2(.5f, 1);
            faultHint.rectTransform.sizeDelta = new Vector2(780, 32);
            faultHint.color = new Color(1, .68f, .3f);
            faultHint.gameObject.AddComponent<Shadow>();
            panel = Box(canvas.transform, "Session", 0, 372, 394);
            vessel = flight;
            if (vessel)
            {
                BuildPack(canvas.transform);
                crosshair = Label(canvas.transform, "+", 0, 16);
                crosshair.gameObject.AddComponent<Shadow>();
                kitStatus = Label(canvas.transform, "", 122, 14);
                kitStatus.rectTransform.anchorMin = kitStatus.rectTransform.anchorMax = new Vector2(.5f,0);
                kitStatus.rectTransform.sizeDelta = new Vector2(700,24);
                kitStatus.gameObject.AddComponent<Shadow>();
                seedText = vessel.SystemData.Seed.ToString();
                seedBox = Box(panel, "Host seed", -222, 312, 38).gameObject;
                seedBox.AddComponent<Selectable>().targetGraphic = seedBox.GetComponent<Image>();
                seedLabel = Label(seedBox.transform, "", 0, 16);
                navigation = Label(canvas.transform, "", 30, 15);
                navigation.rectTransform.anchorMin = navigation.rectTransform.anchorMax = new Vector2(.5f, 0);
                navigation.rectTransform.sizeDelta = new Vector2(740, 40);
                navigation.gameObject.AddComponent<Shadow>();
                survey = gameObject.AddComponent<SurveyConsole>();
                survey.Build(canvas.transform, font, vessel);
                if (vessel.Decks != null)
                {
                    deckConsole = new DeckConsole(canvas.transform, font);
                    if (vessel.Lift != null) lift = new LiftConsole(canvas.transform, font);
                    power = new PowerConsole(canvas.transform, font, vessel.FourDeck ? "D04" : "D03");
                    printer = new PrinterConsole(canvas.transform, font, vessel.FourDeck ? "D03" : "D02");
                    chart = new NavigationConsole(canvas.transform, font);
                }
            }
            panel.GetComponent<Image>().color = new Color(0.025f, 0.06f, 0.12f, 0.96f);
            if (vessel) BuildRoster();
            Label(panel, "BEYOND THE LAST STAR", 158, 21);
            status = Label(panel, "Ready", 112, 15);
            connect = Box(panel, "Connect", -44, 320, 254).gameObject;
            connect.GetComponent<Image>().enabled = false;
            var group = connect.transform;
            codeBox = Box(group, "Relay code", -49, 312, 40).gameObject;
            codeBox.AddComponent<Selectable>().targetGraphic = codeBox.GetComponent<Image>();
            codeLabel = Label(codeBox.transform, "Enter Relay join code", 0, 17);
            void HostOptions(bool relay, float y)
            {
                string kind = relay ? "Relay" : "local";
                var fresh = Button(group, relay ? "Host via Relay" : "Host locally", y,
                    () => start(true, relay, "", false));
                if (!vessel || !vessel.FourDeck) return;
                var load = Button(group, "Load + " + kind, y, () => start(true, relay, "", true));
                foreach (var item in new[] { fresh, load })
                {
                    var rect = (RectTransform)item.transform;
                    rect.sizeDelta = new Vector2(152, 42);
                    rect.anchoredPosition = new Vector2(item == fresh ? -80 : 80, y);
                    item.GetComponentInChildren<Text>().rectTransform.sizeDelta = new Vector2(148, 40);
                }
            }
            HostOptions(false, 101);
            Button(group, "Join locally", 51, () => start(false, false, "", false));
            HostOptions(true, 1);
            Button(group, "Join via Relay", -101, () => start(false, true, code, false));
            if (vessel && vessel.FourDeck)
            {
                saveNotice = Label(panel, "", -140, 14);
                saveButton = Button(panel, "Save mining progress", -84, () => saveNotice.text = save());
            }
            resume = Button(panel, "Resume", 26, () => CrewPlayer.Capture(true));
            stop = Button(panel, "Disconnect", -28, disconnect);
            Refresh("Ready", false, false, false);
        }

        private bool surveyOpen;

        public void Refresh(string message, bool listening, bool connected, bool busy)
        {
            var player = connected ? Unity.Netcode.NetworkManager.Singleton.LocalClient.PlayerObject : null;
            var crew = player ? player.GetComponent<CrewPlayer>() : null;
            power?.Show(crew);
            deckConsole?.Show(crew);
            lift?.Show(crew);
            printer?.Show(crew);
            chart?.Show(crew);
            bool wasOpen = surveyOpen;
            surveyOpen = crew && (crew.LiftOpen || crew.ChartOpen || crew.Surveying || crew.PowerOpen || crew.FabricatorOpen || crew.DeckPanel >= 0);
            if (!wasOpen && surveyOpen && vessel && vessel.Audio) vessel.Audio.PanelOpened();
            panel.gameObject.SetActive(!surveyOpen && !(crew && crew.PackOpen) && (!connected || Cursor.lockState != CursorLockMode.Locked));
            if (roster) ShowRoster(crew);
            bool aboard = !panel.gameObject.activeSelf && !surveyOpen;
            if (vessel) ShowPack(aboard ? crew : null);
            bool playing = aboard && !(crew && crew.PackOpen);
            if (crosshair) crosshair.gameObject.SetActive(playing && crew && crew.Aiming);
            if (kitStatus) kitStatus.text = playing && crew ? crew.KitStatus : "";
            gravityHint.gameObject.SetActive(playing);
            bool outside = playing && crew && crew.Phase != Simulation.EvaPhase.Cabin;
            bool alert = outside || (playing && crew && vessel && vessel.Fault && vessel.AtRegulator(player.transform.position));
            faultHint.gameObject.SetActive(alert);
            if (alert)
            {
                var p = player.transform.position;
                faultHint.text = outside ?
                    (vessel.BeaconOnline ? "NAV LIGHT ONLINE   /   beacon_mount.stl recovered" : crew.AtBeacon ? "F    /    Reset navigation light" :
                    $"NAV LIGHT   /   Follow blue guides toward bow   /   {Vector3.Distance(p, vessel.Airlock.Service):F1} m") :
                    "F    /    Reset gravity regulator";
            }
            if (survey) survey.Show(crew, playing);
            if (playing && crew)
            {
                    gravityHint.text = crew.Phase != Simulation.EvaPhase.Cabin ? crew.EvaHint :
                        crew.InventoryHint ?? (crew.SurveyInReach ? (crew.Vessel.Survey.Operator == Simulation.VesselFlight.Empty
                        ? "F    /    Open survey console" : "Survey console occupied")
                        : crew.Vessel ? crew.Vessel.ServiceHint(player.transform.position, crew.OwnerClientId) ?? crew.Vessel.Readout(player.transform.position, crew.HelmInReach)
                        : crew.Riding ? "MOVING DECK    /    Space   Jump off with deck velocity"
                        : Simulation.GravityChamber.Contains(player.transform.position)
                        ? $"GRAVITY BAY    /    {crew.ActiveField}       G   Cycle       R   Restore floor"
                        : "TRAINING DECK    /    Turntable left of ramp    •    Gravity bay behind spawn");
            }
            if (saveButton)
            {
                bool canSave = connected && Unity.Netcode.NetworkManager.Singleton.IsHost;
                saveButton.SetActive(canSave);
                if (!canSave || playing) saveNotice.text = "";
            }
            status.text = message;
            connect.SetActive(!listening && !busy);
            stop.SetActive(listening && !busy);
            resume.SetActive(connected && !busy);
        }

        private GameObject Button(Transform parent, string caption, float y, Action click)
        {
            var rect = Box(parent, caption, y, 312, 42);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            button.onClick.AddListener(() => click());
            Label(rect, caption, 0, 17);
            return rect.gameObject;
        }

        private static RectTransform Box(Transform parent, string title, float y, float width, float height)
        {
            var rect = new GameObject(title, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(0, y);
            rect.GetComponent<Image>().color = new Color(0.08f, 0.29f, 0.4f);
            return rect;
        }

        private Text Label(Transform parent, string caption, float y, int size)
        {
            var text = new GameObject("Label", typeof(Text)).GetComponent<Text>();
            text.transform.SetParent(parent, false);
            text.rectTransform.sizeDelta = new Vector2(300, 40);
            text.rectTransform.anchoredPosition = new Vector2(0, y);
            text.raycastTarget = false;
            text.font = font;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.text = caption;
            return text;
        }
    }
}
