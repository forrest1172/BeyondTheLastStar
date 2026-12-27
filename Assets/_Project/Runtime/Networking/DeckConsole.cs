using BeyondTheLastStar.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace BeyondTheLastStar.Networking
{
    internal sealed class DeckConsole : ConsoleLayout
    {
        private static readonly Color Mint = new(.35f,.94f,.83f);
        private static readonly Color Slate = new(.065f,.14f,.18f);
        private static readonly Color Amber = new(1,.68f,.29f);
        private readonly RectTransform root;
        private readonly Text title, services;
        private readonly Text[] names = new Text[6];
        private readonly Text[,] commands = new Text[6,4];
        private CrewPlayer crew;
        private ulong shown;
        private int first, page;
        private readonly RectTransform pages, destinations;
        private readonly Text pageLabel, guidance;

        public DeckConsole(Transform canvas, Font font) : base(font)
        {
            root = Box(canvas, "Deck controls", 0,0,750,482,new Color(.022f,.054f,.085f));
            Box(root,"Battery",0,239,750,4,Mint);
            title = Write(root,"", -185,206,325,21,Color.white);
            services = Write(root,"",160,206,375,15,Mint);
            Write(root,"ROOM    /    TARGET", -241,158,217,13,Mint);
            Write(root,"ACCESS MODE", 36,158,300,13,Mint);
            Write(root,"OPEN ONCE",273,158,150,13,Amber);
            for (int row = 0; row < 6; row++)
            {
                int y = 120 - 46 * row;
                names[row] = Write(root,"",-244,y,235,14,Color.white);
                for (int col = 0; col < 4; col++)
                    commands[row,col] = Control($"Door {row} {(DeckCommand)col}", col == 3 ? 273 : -75 + col*109,
                        y, col == 3 ? 140 : 103, row, (DeckCommand)col);
            }
            guidance = Write(root,"Active senses crew. Soft requires E. Hard requires console override.",0,-157,700,16,Mint);
            pages = Box(root,"Page",260,-157,170,32,Slate);
            pageLabel = Write(pages,"",0,0,165,14,Mint);
            Click(pages, () => page = (page + 1) % PageCount());
            destinations = Box(root,"Lift",-92,-157,488,32,Slate);
            for (int i = 0; i < 4; i++)
            {
                int deck = i;
                var stop = Box(destinations, "Lift " + i, -180 + 120*i,0,116,30,new Color(.025f,.065f,.09f));
                Click(stop, () => crew.LiftRpc(deck));
                Write(stop, (i+1) + " " + KestrelBridge.Groups[i],0,0,115,14,Mint);
            }
            Write(root,"Override opens for 6 s. Occupied thresholds stay clear.",-88,-204,520,15,Amber);
            var exit = Box(root,"Exit deck",268,-204,150,37,Slate);
            Click(exit, () => crew.CloseDeck());
            Write(exit,"ESC   /   CLOSE",0,0,143,15,Color.white);
            Terminal(root,"deck");
        }

        private Text Control(string name,int x,int y,int width,int row,DeckCommand command)
        {
            var rect = Box(root,name,x,y,width,37,Slate);
            Click(rect, () => crew.DeckRpc(first + row, command, shown));
            return Write(rect,"",0,0,width,15,Color.white);
        }

        private int PageCount() => (crew.Vessel.Decks.First(crew.DeckPanel+1) -
            crew.Vessel.Decks.First(crew.DeckPanel) + 5) / 6;

        public void Show(CrewPlayer player)
        {
            crew = player;
            Visible(root, crew && crew.DeckPanel >= 0);
            if (!root.gameObject.activeSelf) { page = 0; return; }
            var decks = crew.Vessel.Decks;
            int deck = crew.DeckPanel;
            int count = PageCount();
            page %= count;
            first = decks.First(deck) + 6 * page;
            pages.gameObject.SetActive(count > 1);
            pageLabel.text = $"PAGE {page+1} / {count}    NEXT";
            destinations.gameObject.SetActive(crew.AtLift);
            guidance.gameObject.SetActive(!crew.AtLift && count == 1);
            shown = decks.Settings;
            title.text = $"D0{deck+1}    /    DECK CONTROL";
            services.text = "LIGHTS  " + State(decks.Lights(deck), crew.Vessel.Grid.Lights)
                + "     /     VENT  " + State(decks.Vent(deck), crew.Vessel.Grid.Machinery);
            for (int row = 0; row < 6; row++)
            {
                int id = first + row;
                bool exists = id < decks.First(deck+1) && decks.Rooms[id] != null;
                names[row].text = exists ? $"{page*6+row+1}  {decks.Rooms[id]}" + (decks.IsOpen(id) ? "   /   OPEN" : "   /   SHUT") : "";
                for (int col = 0; col < 4; col++)
                {
                    var text = commands[row,col];
                    var box = text.transform.parent;
                    box.gameObject.SetActive(exists);
                    if (!exists) continue;
                    bool selected = (int)decks.Mode(id) == col;
                    text.text = col switch { 0 => "Active", 1 => "Soft lock", 2 => "Hard lock", _ => "Override" };
                    text.color = selected ? Color.black : col == 3 ? Amber : Color.white;
                    box.GetComponent<Image>().color = selected ? (col == 0 ? Mint : col == 1 ? Amber : new Color(1,.39f,.32f)) : Slate;
                }
            }
        }

        protected override string Execute(string key)
        {
            if (key == "exit") { crew.CloseDeck(); return ""; }
            if (key == "help") return (crew.AtLift ? "lift 1-4    " : "") + "status    lights on/off    vent on/off    door 1 active/soft/hard/override    exit";
            if (key == "status") return title.text + "    /    " + services.text;
            var words = key.Split(' ', System.StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 2 && (words[0] == "lights" || words[0] == "vent") &&
                (words[1] == "on" || words[1] == "off"))
            {
                var decks = crew.Vessel.Decks;
                bool lighting = words[0] == "lights";
                bool enabled = lighting ? decks.Lights(crew.DeckPanel) : decks.Vent(crew.DeckPanel);
                if (enabled == (words[1] == "on")) return "Local switch already " + words[1];
                crew.DeckRpc(first, lighting ? DeckCommand.Lights : DeckCommand.Ventilation, decks.Settings);
                return "Requested " + key + ". Check deck indicators.";
            }
            if (words.Length == 2 && words[0] == "lift" && crew.AtLift &&
                int.TryParse(words[1], out int stop) && stop >= 1 && stop <= 4)
            {
                crew.LiftRpc(stop-1);
                return "Requested landing " + stop;
            }
            int start = crew.Vessel.Decks.First(crew.DeckPanel);
            if (words.Length == 3 && words[0] == "door" && int.TryParse(words[1],out int number) &&
                number >= 1 && number <= crew.Vessel.Decks.First(crew.DeckPanel+1)-start && crew.Vessel.Decks.Rooms[start+number-1] != null)
            {
                int mode = System.Array.IndexOf(new[] { "active","soft","hard","override" }, words[2]);
                if (mode >= 0)
                {
                    crew.DeckRpc(start+number-1,(DeckCommand)mode,shown);
                    return "Requested " + key;
                }
            }
            return "Unknown deck command. Type help.";
        }

        private static string State(bool local, bool bus) => !local ? "OFF" : bus ? "ON" : "NO POWER";
    }
}
