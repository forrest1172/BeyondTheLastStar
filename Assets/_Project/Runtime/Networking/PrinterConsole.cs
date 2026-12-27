using BeyondTheLastStar.Core.Survey;
using UnityEngine;
using UnityEngine.UI;

namespace BeyondTheLastStar.Networking
{
    internal sealed class PrinterConsole : ConsoleLayout
    {
        private static readonly Color Ink = new(.018f,.045f,.075f);
        private static readonly Color Slate = new(.065f,.14f,.18f);
        private static readonly Color Mint = new(.35f,.94f,.83f);
        private static readonly Color Amber = new(1,.70f,.31f);
        private readonly RectTransform root;
        private readonly Text[] files, origins;
        private readonly Text status, name, cost, feed, pack, notice, lockerText, lamps;
        private readonly Button print, locker;
        private CrewPlayer crew;
        private Design selected = Design.Seal;
        private bool take;
        private int page;
        private const int Rows = 4;

        public PrinterConsole(Transform canvas, Font font, string deck) : base(font)
        {
            root = Box(canvas,deck + " Printer",0,0,780,462,Ink);
            Box(root,"Rail",0,228,780,5,Mint);
            Write(root,deck + "    /    3D PRINTER", -209,191,316,24,Color.white);
            lamps = Write(root,"",211,191,300,15,Mint);
            Box(root,"Divider",0,162,720,1,Slate);
            status = Write(root,"",-190,136,325,14,Mint);
            files = new Text[Rows];
            origins = new Text[Rows];
            for (int i = 0; i < Rows; i++)
            {
                int row = i;
                var rect = Box(root,"Design " + i,-190,83-i*61,330,55,Slate);
                Click(rect, () => selected = Blueprint.Library[page * Rows + row].Id);
                files[i] = Write(rect,"",0,10,320,18,Color.white);
                origins[i] = Write(rect,"",0,-12,320,13,Mint);
            }
            if (Blueprint.Library.Count > Rows)
            {
                var next = Box(root,"Next files",-190,-162,330,32,Slate);
                Click(next, () => page = (page + 1) % ((Blueprint.Library.Count+Rows-1)/Rows));
                Write(next,"NEXT FILES",0,0,295,14,Mint);
            }

            Write(root,"PRINT JOB",184,136,320,14,Mint);
            name = Write(root,"",184,91,350,23,Color.white);
            cost = Write(root,"",184,50,350,16,Color.white);
            feed = Write(root,"",184,22,350,15,Mint);
            notice = Write(root,"",184,-20,350,15,Amber);
            var go = Box(root,"Print selected STL",184,-67,324,42,new Color(.06f,.45f,.43f));
            Click(go, () => crew.CraftRpc(selected));
            print = go.GetComponent<Button>();
            Write(go,"PRINT TO PACK",0,0,310,16,Color.white);
            var store = Box(root,"Print locker",184,-119,324,40,Slate);
            Click(store, () => crew.LockerRpc(selected, take));
            locker = store.GetComponent<Button>();
            lockerText = Write(store,"",0,0,315,15,Color.white);
            Box(root,"Baseline",0,-174,720,1,Slate);
            pack = Write(root,"",-110,-202,500,15,Mint);
            var exit = Box(root,"Exit printer",269,-201,170,34,Slate);
            Click(exit, () => crew.CloseFabricator());
            Write(exit,"ESC   /   CLOSE",0,0,155,14,Color.white);
            Terminal(root,"printer");
        }

        protected override string Execute(string key)
        {
            if (key == "exit") { crew.CloseFabricator(); return ""; }
            if (key == "help") return "status    select <file.stl>    print    store    take    exit";
            if (key == "status") return name.text + "   /   " + notice.text;
            if (key.StartsWith("select "))
            {
                for (int i = 0; i < Blueprint.Library.Count; i++)
                {
                    var file = Blueprint.Library[i];
                    if (file.File != key.Substring(7).Trim()) continue;
                    page = i / Rows;
                    selected = file.Id;
                    return "Selected " + file.File;
                }
                return "File not found.";
            }
            if (key == "print")
            {
                if (!print.interactable) return notice.text;
                crew.CraftRpc(selected);
            }
            else if (key == "store" || key == "take")
            {
                if (!locker.interactable || take != (key == "take")) return "Check selected part, locker and pack.";
                crew.LockerRpc(selected, take);
            }
            else return "Unknown printer command. Type help.";
            return "Requested " + key + "   /   " + Blueprint.Get(selected).File;
        }

        public void Show(CrewPlayer player)
        {
            if (player != crew) { selected = Design.Seal; page = 0; }
            crew = player;
            bool open = crew && crew.FabricatorOpen;
            Visible(root, open);
            if (!open) return;
            var s = crew.Vessel.Survey;
            bool online = crew.Vessel.Grid.Machinery;
            int available = 0;
            for (int i = 0; i < Blueprint.Library.Count; i++)
                if (s.Unlocked(Blueprint.Library[i].Id)) available++;
            status.text = $"CREW FILES    /    {available} OF {Blueprint.Library.Count}";
            lamps.text = online ? "MATERIAL EXTRUSION    /    ONLINE" : "MACHINERY OFFLINE";
            lamps.color = online ? Mint : Amber;
            for (int i = 0; i < Rows; i++)
            {
                var row = files[i].transform.parent;
                int index = page*Rows + i;
                bool exists = index < Blueprint.Library.Count;
                row.gameObject.SetActive(exists);
                if (!exists) continue;
                var file = Blueprint.Library[index];
                bool active = file.Id == selected;
                bool known = s.Unlocked(file.Id);
                row.GetComponent<Image>().color = active ? new Color(.06f,.28f,.32f) : Slate;
                files[i].text = (active ? ">   " : "") + file.File;
                files[i].color = known ? Color.white : new Color(.7f,.76f,.8f);
                origins[i].text = known ? $"AVAILABLE     /     {s.Inventory.Stored(file.Id)} in locker" : "LOCKED    /    " + file.Source;
                origins[i].color = known ? Mint : Amber;
            }
            var recipe = Blueprint.Get(selected);
            var held = s.Inventory.Held(crew.OwnerClientId);
            name.text = recipe.Label;
            cost.text = $"Material cost    /    {recipe.Cost} ore";
            feed.text = s.Complete ? $"Feedstock    /    {s.Cargo} {s.Result} banked" : "No material scanned";
            string reason = !online ? "Restore machinery at the power panel" :
                !s.Unlocked(selected) ? recipe.Source : s.PrintBlock(selected, crew.OwnerClientId);
            notice.text = reason ?? "Ready to print";
            notice.color = reason == null ? Mint : Amber;
            print.interactable = reason == null;
            take = held == Design.None;
            int stored = s.Inventory.Stored(selected);
            locker.interactable = held == selected || (take && stored > 0);
            lockerText.text = held == selected ? "STORE IN LOCKER" : stored == 0 ? "LOCKER EMPTY" :
                take ? "TAKE FROM LOCKER" : "PACK FULL";
            pack.text = held == Design.None ? "PACK    0/1    /    Empty" : "PACK    1/1    /    " + Blueprint.Get(held).Label;
        }
    }
}
