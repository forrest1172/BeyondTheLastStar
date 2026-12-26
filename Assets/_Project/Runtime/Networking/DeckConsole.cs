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
        private int first;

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
            Write(root,"Active senses crew. Soft requires E. Hard requires console override.",0,-157,700,16,Mint);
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

        public void Show(CrewPlayer player)
        {
            crew = player;
            Visible(root, crew && crew.DeckPanel >= 0);
            if (!root.gameObject.activeSelf) return;
            var decks = crew.Vessel.Decks;
            int deck = crew.DeckPanel;
            first = DeckSystems.Slots * deck;
            shown = decks.Settings;
            title.text = $"D0{deck+1}    /    DECK CONTROL";
            services.text = "LIGHTS  " + State(decks.Lights(deck), crew.Vessel.Grid.Lights)
                + "     /     VENT  " + State(decks.Vent(deck), crew.Vessel.Grid.Machinery);
            for (int row = 0; row < 6; row++)
            {
                int id = first + row;
                bool exists = DeckSystems.Rooms[id] != null;
                names[row].text = exists ? $"{row+1}  {DeckSystems.Rooms[id]}" + (decks.IsOpen(id) ? "   /   OPEN" : "   /   SHUT") : "";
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
            if (key == "help") return "status    lights on/off    vent on/off    door 1 active/soft/hard/override    exit";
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
            if (words.Length == 3 && words[0] == "door" && int.TryParse(words[1],out int number) &&
                number >= 1 && number <= DeckSystems.Slots && DeckSystems.Rooms[first+number-1] != null)
            {
                int mode = System.Array.IndexOf(new[] { "active","soft","hard","override" }, words[2]);
                if (mode >= 0)
                {
                    crew.DeckRpc(first+number-1,(DeckCommand)mode,shown);
                    return "Requested " + key;
                }
            }
            return "Unknown deck command. Type help.";
        }

        private static string State(bool local, bool bus) => !local ? "OFF" : bus ? "ON" : "NO POWER";
    }
}
