using BeyondTheLastStar.Core.Power;
using UnityEngine;
using UnityEngine.UI;

namespace BeyondTheLastStar.Networking
{
    // Local battery-backed display. All switching goes through the operator's owner RPC.
    internal sealed class PowerConsole
    {
        private static readonly Color Ink = new(.022f,.054f,.085f);
        private static readonly Color Slate = new(.067f,.14f,.18f);
        private static readonly Color Mint = new(.35f,.94f,.83f);
        private static readonly Color Amber = new(1,.68f,.29f);
        private readonly RectTransform root, bar;
        private readonly Font font;
        private readonly Text meter, note, drill, mode;
        private readonly Text[] switches = new Text[4];
        private CrewPlayer crew;

        public PowerConsole(Transform canvas, Font font)
        {
            this.font = font;
            root = Box(canvas, "Engineering console", 0, 0, 710, 458, Ink);
            Box(root, "Battery strip", 0, 227, 710, 4, Mint);
            Write(root, "D04    /    POWER DISTRIBUTION", -113, 191, 430, 22, Color.white);
            mode = Write(root, "", 230, 191, 190, 15, Mint);
            meter = Write(root, "", 0, 146, 650, 18, Color.white);
            Box(root, "Capacity", 0, 119, 640, 7, Slate);
            bar = Box(root, "Load", -320, 119, 0, 7, Mint);
            bar.pivot = new Vector2(0,.5f);
            for (int i = 0; i < 4; i++)
                switches[i] = Control((Switch)i, (i % 2 == 0 ? -164 : 164), 75 - i / 2 * 59);
            note = Write(root, "", 0, -47, 660, 16, Amber);
            drill = Write(root, "", 0, -105, 660, 15, Mint);
            Control(Switch.Restart, -164, -175).text = "EMERGENCY RESTART";
            var exit = Box(root, "Leave panel", 164, -175, 312, 46, Slate);
            Click(exit, () => crew.ClosePower());
            Write(exit, "LEAVE    /    F", 0, 0, 300, 16, Color.white);
            root.gameObject.SetActive(false);
        }

        public void Show(CrewPlayer player)
        {
            crew = player;
            bool open = crew && crew.PowerOpen;
            root.gameObject.SetActive(open);
            if (!open) return;
            var ship = crew.Vessel;
            var grid = ship.Grid;
            mode.text = grid.Tripped ? "ON BATTERY" : grid.Economy ? "ECONOMY" : "MAIN BUS";
            mode.color = grid.Tripped ? Amber : Mint;
            meter.text = $"Output {grid.Supply} kW    /    Draw {grid.Draw} kW    /    Requested {grid.Demand} kW";
            bar.sizeDelta = new Vector2(640 * Mathf.Clamp01(grid.Demand / (float)Mathf.Max(1,grid.Supply)),7);
            bar.GetComponent<Image>().color = grid.Tripped ? Amber : Mint;
            Set(0, "Lighting    15 kW", grid.Lights);
            Set(1, "Machinery    35 kW", grid.Machinery);
            Set(2, "Gravity    30 kW", grid.Gravity);
            switches[3].text = grid.Tripped ? "REACTOR TRIPPED" : grid.Economy ? "Set output to 100 kW" : "Reduce output to 60 kW";
            string timer = $"Auto-restart in {Mathf.CeilToInt(grid.Recovery)} s";
            note.text = grid.Tripped ? "OVERLOAD    /    Press emergency restart.    " + timer :
                !grid.Gravity ? "ZERO G    /    " + timer :
                grid.Economy ? "Economy mode. Exceeding 60 kW trips the main bus." :
                grid.Demand > 60 ? "Before reducing output, switch off machinery to avoid a blackout." :
                "Safe to reduce output. Essential load is 10 kW.";
            drill.color = ship.Fault || !string.IsNullOrEmpty(crew.PowerReply) ? Amber : Mint;
            drill.text = !string.IsNullOrEmpty(crew.PowerReply) ? crew.PowerReply :
                ship.Fault ? "REGULATOR FAULT    /    Reset the amber panel in D04 Gravity." :
                "Regulator healthy    /    Emergency controls available";
        }

        private void Set(int i, string label, bool on)
        {
            switches[i].text = label + (on ? "    /    ON" : "    /    OFF");
            switches[i].color = on ? Mint : Amber;
        }

        private Text Control(Switch key, int x, int y)
        {
            var rect = Box(root, key.ToString(), x,y,312,46,key == Switch.Restart ? new Color(.48f,.20f,.075f) : Slate);
            Click(rect, () => crew.PowerRpc(key, crew.Vessel.Grid.State));
            return Write(rect, "", 0,0,305,16, Color.white);
        }

        private static void Click(RectTransform rect, UnityEngine.Events.UnityAction action)
        {
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            button.onClick.AddListener(action);
        }

        private static RectTransform Box(Transform parent, string name, float x,float y,float w,float h,Color color)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent,false);
            image.color = color;
            image.rectTransform.anchoredPosition = new Vector2(x,y);
            image.rectTransform.sizeDelta = new Vector2(w,h);
            return image.rectTransform;
        }

        private Text Write(Transform parent,string value,int x,int y,int width,int size,Color color)
        {
            var text = new GameObject("Readout",typeof(RectTransform),typeof(Text)).GetComponent<Text>();
            text.transform.SetParent(parent,false);
            text.rectTransform.anchoredPosition = new Vector2(x,y);
            text.rectTransform.sizeDelta = new Vector2(width,46);
            text.alignment = TextAnchor.MiddleCenter;
            text.font = font;
            text.fontSize = size;
            text.text = value;
            text.color = color;
            text.raycastTarget = false;
            return text;
        }
    }
}
