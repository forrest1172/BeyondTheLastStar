using BeyondTheLastStar.Core.Survey;
using UnityEngine;
using UnityEngine.UI;

namespace BeyondTheLastStar.Networking
{
    public sealed partial class SessionMenu
    {
        private RectTransform belt, pack;
        private readonly Text[] slots = new Text[4];
        private readonly Text[] rows = new Text[4];
        private Text packHelp, packCount;
        private int lastKit = -1;
        private static readonly Color Cyan = new(.37f,.92f,1);
        private static readonly Color Slate = new(.025f,.07f,.11f,.92f);

        private void BuildPack(Transform canvas)
        {
            belt = Box(canvas, "Quick slots", 72, 460, 34);
            belt.anchorMin = belt.anchorMax = new Vector2(.5f,0);
            belt.GetComponent<Image>().color = Slate;
            pack = Box(canvas, "Personal inventory", 14, 428, 248);
            pack.GetComponent<Image>().color = new Color(.018f,.045f,.077f,.98f);
            packCount = Label(pack, "", 99, 17);
            packCount.color = Cyan;
            packHelp = Label(pack, "", -91, 14);
            packHelp.rectTransform.sizeDelta = new Vector2(415, 48);
            for (int i = 0; i < slots.Length; i++)
            {
                var cell = Box(belt, "Slot", 0, 111, 28);
                cell.anchoredPosition = new Vector2((i - 1.5f)*114,0);
                slots[i] = Label(cell, "", 0, 13);
                slots[i].rectTransform.sizeDelta = new Vector2(111,28);
                var row = Box(pack, "Equipment", 60 - i*35, 396, 32);
                rows[i] = Label(row, "", 0, 15);
                rows[i].rectTransform.sizeDelta = new Vector2(360,32);
                rows[i].alignment = TextAnchor.MiddleLeft;
            }
        }

        private void ShowPack(CrewPlayer crew)
        {
            belt.gameObject.SetActive(crew != null);
            pack.gameObject.SetActive(crew && crew.PackOpen);
            if (!crew) return;
            int kit = (int)crew.Selected << 6;
            if (crew.PackOpen) kit |= 32;
            if (crew.LampOn) kit |= 16;
            for (int i = 0; i < slots.Length; i++)
                if (crew.HasItem(CrewPlayer.Slot(i))) kit |= 1 << i;
            if (lastKit == kit) return;
            lastKit = kit;
            int count = 0;
            for (int i = 0; i < slots.Length; i++)
            {
                var id = CrewPlayer.Slot(i);
                bool present = (kit & (1 << i)) != 0;
                bool selected = crew.Selected == id;
                if (present) count++;
                string label = Blueprint.Get(id).Label;
                string state = !present ? "Empty" : i == 0 ? (crew.LampOn ? "ON" : "OFF") : "Ready";
                var background = selected ? Cyan : Slate;
                var ink = selected ? Slate : present ? Color.white : new Color(.56f,.67f,.74f);
                slots[i].transform.parent.GetComponent<Image>().color = background;
                slots[i].color = ink;
                string shortName = i == 0 ? (crew.LampOn ? "Light ON" : "Light OFF") :
                    i == 1 ? "Seal" : i == 2 ? "Capsule" : "Mount";
                slots[i].text = $"{i+1}   {(present ? shortName : "-")}";
                if (!crew.PackOpen) continue;
                rows[i].transform.parent.GetComponent<Image>().color = background;
                rows[i].color = ink;
                rows[i].text = $"{i+1}      {label}     /     {state}";
            }
            if (!crew.PackOpen) return;
            packCount.text = $"PERSONAL KIT      /      {count} OF 4";
            string action = crew.Selected switch
            {
                Design.Flashlight => "Left click    Toggle light",
                Design.Seal => "F    Fit at coolant pump",
                Design.Capsule => "Sample container",
                _ => "Beacon hardware"
            };
            packHelp.text = (crew.HasItem(crew.Selected) ? action : "Slot empty") +
                "\n1-4 / Wheel   Select     G   Drop     F   Pick up     Tab   Close";
        }
    }
}
