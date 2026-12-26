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
        private readonly Text title, lights, fans;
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
            lights = Control("Lights", 75,206,163,0,DeckCommand.Lights);
            fans = Control("Vent", 254,206,174,0,DeckCommand.Ventilation);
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
            Write(exit,"E   /   CLOSE",0,0,143,15,Color.white);
            root.gameObject.SetActive(false);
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
            root.gameObject.SetActive(crew && crew.DeckPanel >= 0);
            if (!root.gameObject.activeSelf) return;
            var decks = crew.Vessel.Decks;
            int deck = crew.DeckPanel;
            first = DeckSystems.Slots * deck;
            shown = decks.Settings;
            title.text = $"D0{deck+1}    /    DECK CONTROL";
            lights.text = "Lights   " + State(decks.Lights(deck), crew.Vessel.Grid.Lights);
            fans.text = "Vent   " + State(decks.Vent(deck), crew.Vessel.Grid.Machinery);
            for (int row = 0; row < 6; row++)
            {
                int id = first + row;
                bool exists = DeckSystems.Rooms[id] != null;
                names[row].text = exists ? DeckSystems.Rooms[id] + (decks.IsOpen(id) ? "   /   OPEN" : "   /   SHUT") : "";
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

        private static string State(bool local, bool bus) => !local ? "OFF" : bus ? "ON" : "NO POWER";
    }
}
