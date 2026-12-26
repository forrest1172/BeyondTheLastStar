using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace BeyondTheLastStar.Networking
{
    public sealed class SessionMenu : MonoBehaviour
    {
        private RectTransform panel;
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
        private RectTransform fabricator;
        private Text materials, machineStatus;
        private Button craft, storage;
        private CrewPlayer operatorPlayer;

        private void BuildFabricator(Transform canvas)
        {
            fabricator = Box(canvas, "D03 Fabricator", 0, 416, 408);
            fabricator.GetComponent<Image>().color = new Color(.025f, .065f, .10f, .99f);
            Label(fabricator, "D03   /   PROCESSING", 172, 15).color = Color.cyan;
            Label(fabricator, "FABRICATOR", 135, 26);
            var recipe = Box(fabricator, "Recipe", 64, 340, 78);
            recipe.GetComponent<Image>().color = new Color(.055f, .16f, .21f);
            Label(recipe, "Coolant seal   x1", 15, 19);
            materials = Label(recipe, "", -15, 15);
            machineStatus = Label(fabricator, "", 0, 15);
            craft = Button(fabricator, "Craft coolant seal", -49, () => operatorPlayer.CraftRpc()).GetComponent<Button>();
            storage = Button(fabricator, "Locker", -102, () => operatorPlayer.LockerRpc(operatorPlayer.Vessel.Survey.Stored)).GetComponent<Button>();
            Button(fabricator, "Close    /    E", -155, () => operatorPlayer.CloseFabricator());
            fabricator.gameObject.SetActive(false);
        }

        private void ShowFabricator(CrewPlayer crew)
        {
            if (!fabricator) return;
            operatorPlayer = crew;
            fabricator.gameObject.SetActive(crew && crew.FabricatorOpen);
            if (!fabricator.gameObject.activeSelf) return;
            var s = crew.Vessel.Survey;
            bool held = s.Carries(crew.OwnerClientId);
            bool online = crew.Vessel.Grid.Machinery;
            bool ready = s.Pump == Core.Survey.Cooling.Leaking && s.Cargo >= Core.Survey.SurveyState.SealCost;
            materials.text = $"Cost   {Core.Survey.SurveyState.SealCost} ore      /      Banked   {s.Cargo}";
            craft.interactable = online && ready;
            storage.interactable = held || s.Stored;
            storage.GetComponentInChildren<Text>().text = held ? "Store in locker" : s.Stored ? "Take from locker" : "Locker empty";
            machineStatus.color = craft.interactable || held ? Color.cyan : new Color(1, .73f, .37f);
            machineStatus.text = !online ? "Offline   /   Restore machinery power" :
                held ? "Seal in pack   /   Fit at D04 pump" : s.Stored ? "Seal in locker" :
                s.DropPosition.HasValue ? "Seal on deck   /   Tab for distance" :
                s.Pump == Core.Survey.Cooling.SealReady ? $"Seal with crew {s.Carrier}" :
                s.Pump == Core.Survey.Cooling.Repaired ? "Repair complete" :
                ready ? "Ready   /   Output to pack" : "Bank two ore at Survey";
        }

        public int Seed => int.TryParse(seedText, out var seed) ? seed : Core.Astronomy.StarSystem.DefaultSeed;

        private void OnDisable()
        {
            if (keyboard != null) keyboard.onTextInput -= TypeCode;
            keyboard = null;
        }

        private void TypeCode(char c)
        {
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
                if (vessel.FourDeck)
                {
                    power = new PowerConsole(canvas.transform, font);
                    deckConsole = new DeckConsole(canvas.transform, font);
                    BuildFabricator(canvas.transform);
                }
            }
            panel.GetComponent<Image>().color = new Color(0.025f, 0.06f, 0.12f, 0.96f);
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
            ShowFabricator(crew);
            surveyOpen = crew && (crew.Surveying || crew.PowerOpen || crew.FabricatorOpen || crew.DeckPanel >= 0);
            panel.gameObject.SetActive(!surveyOpen && (!connected || Cursor.lockState != CursorLockMode.Locked));
            bool playing = !panel.gameObject.activeSelf && !surveyOpen;
            gravityHint.gameObject.SetActive(playing);
            bool outside = playing && crew && crew.Phase != Simulation.EvaPhase.Cabin;
            bool alert = outside || (playing && crew && vessel && vessel.Fault && Simulation.VesselFlight.AtRegulator(player.transform.position));
            faultHint.gameObject.SetActive(alert);
            if (alert)
            {
                var p = player.transform.position;
                faultHint.text = outside ?
                    (vessel.BeaconOnline ? "NAV LIGHT ONLINE" : crew.AtBeacon ? "E    /    Reset navigation light" :
                    $"NAV LIGHT   /   Follow blue guides toward bow   /   {Vector3.Distance(p, Simulation.EvaMotion.Service):F1} m") :
                    "E    /    Reset gravity regulator";
            }
            if (survey) survey.Show(crew, playing);
            if (playing && crew)
            {
                    gravityHint.text = crew.Phase != Simulation.EvaPhase.Cabin ? crew.EvaHint :
                        crew.InventoryHint ?? (crew.SurveyInReach ? (crew.Vessel.Survey.Operator == Simulation.VesselFlight.Empty
                        ? "E    /    Open survey console" : "Survey console occupied")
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
