using BeyondTheLastStar.Core.Survey;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BeyondTheLastStar.Networking
{
    public sealed partial class SessionMenu
    {
        private RectTransform belt, pack;
        private readonly Image[] cells = new Image[PrintInventory.Capacity];
        private readonly Text[] labels = new Text[PrintInventory.Capacity];
        private readonly int[] cached = new int[PrintInventory.Capacity];
        private Text packHelp;
        private CrewPlayer wearer;
        private int source = -1;
        private Design moving;
        private static readonly Color Cyan = new(.37f,.92f,1);
        private static readonly Color Slate = new(.025f,.07f,.11f,.94f);

        private void BuildPack(Transform canvas)
        {
            pack = Box(canvas, "Personal inventory", 0, 668, 384);
            pack.GetComponent<Image>().color = new Color(.018f,.045f,.077f,.98f);
            Label(pack, "PERSONAL KIT    /    STORAGE", 165, 17).color = Cyan;
            packHelp = Label(pack, "", -153, 14);
            packHelp.rectTransform.sizeDelta = new Vector2(646, 50);
            belt = Box(canvas, "Quick slots", 79, 634, 54);
            belt.anchorMin = belt.anchorMax = new Vector2(.5f,0);
            belt.GetComponent<Image>().color = Slate;
            for (int i = 0; i < cells.Length; i++)
            {
                byte slot = (byte)i;
                bool quick = i < PrintInventory.BeltSize;
                var cell = Box(quick ? belt : pack, $"Kit slot {i+1}", 0, 66, 48);
                cell.anchoredPosition = new Vector2((i % 9 - 4)*70, quick ? 0 : 166 - (i/9)*54);
                cells[i] = cell.GetComponent<Image>();
                labels[i] = Label(cell, "", 0, 13);
                labels[i].rectTransform.sizeDelta = new Vector2(66,48);
                var click = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
                click.callback.AddListener(e => ClickSlot(slot, ((PointerEventData)e).button));
                cell.gameObject.AddComponent<EventTrigger>().triggers.Add(click);
            }
        }

        private void ClickSlot(byte slot, PointerEventData.InputButton button)
        {
            if (!wearer || !wearer.PackOpen || button == PointerEventData.InputButton.Middle) return;
            Design item = wearer.ItemAt(slot, out _);
            if (source < 0)
            {
                if (item == Design.None) return;
                source = slot;
                moving = item;
                return;
            }
            bool single = button == PointerEventData.InputButton.Right;
            if (slot != source && (!single || item == Design.None || item == moving))
                wearer.ArrangeRpc((byte)source, slot, moving, item, single);
            source = -1;
        }

        private void ShowPack(CrewPlayer crew)
        {
            bool open = crew && crew.PackOpen;
            if (!open || crew != wearer) source = -1;
            wearer = crew;
            belt.gameObject.SetActive(crew != null);
            pack.gameObject.SetActive(open);
            if (!crew) return;
            belt.anchoredPosition = new Vector2(0, open ? 183 : 79);
            if (source >= 0 && crew.ItemAt(source, out _) != moving) source = -1;
            if (open)
                packHelp.text = (source < 0 ? "Choose a stack, then click its destination" :
                    Blueprint.Get(moving).Label + "    /    Click to move or swap    /    Right-click to place one") +
                    "\n1-9 or wheel    Select in play      G    Drop one      Tab / Esc    Close";
            int limit = open ? cells.Length : PrintInventory.BeltSize;
            for (int i = 0; i < limit; i++)
            {
                var id = crew.ItemAt(i, out int count);
                bool active = crew.SelectedSlot == i;
                bool pending = source == i;
                bool lit = id == Design.Flashlight && crew.LampOn;
                int key = 1 + (int)id + count*256 + (active ? 65536 : 0) +
                    (pending ? 131072 : 0) + (lit ? 262144 : 0);
                if (cached[i] == key) continue;
                cached[i] = key;
                cells[i].color = pending ? new Color(1,.68f,.24f) : active ? Cyan :
                    count > 0 ? new Color(.08f,.25f,.33f) : new Color(.055f,.12f,.17f);
                labels[i].color = active || pending ? Slate : count > 0 ? Color.white : new Color(.5f,.65f,.72f);
                string title = id switch
                {
                    Design.Flashlight => lit ? "Light ON" : "Light",
                    Design.Sable => "Sable",
                    Design.Vesper => "Vesper",
                    Design.Seal => "Seal",
                    Design.Capsule => "Capsule",
                    Design.Mount => "Mount",
                    _ => ""
                };
                string header = i < PrintInventory.BeltSize ? (i+1).ToString() : "";
                if (count > 1) header += $"  x{count}";
                labels[i].text = header.Length > 0 && title.Length > 0 ? header + "\n" + title : header + title;
            }
        }
    }
}
