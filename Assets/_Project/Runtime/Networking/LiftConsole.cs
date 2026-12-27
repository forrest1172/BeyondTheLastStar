using BeyondTheLastStar.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace BeyondTheLastStar.Networking
{
    internal sealed class LiftConsole : ConsoleLayout
    {
        private readonly RectTransform root;
        private readonly Text status;
        private CrewPlayer crew;

        public LiftConsole(Transform canvas, Font font) : base(font)
        {
            root = Box(canvas, "Car controls", 0,0,440,374,new Color(.025f,.055f,.08f));
            status = Write(root,"",0,148,410,18,Color.cyan);
            for (int i = 0; i < 4; i++)
            {
                int deck = i;
                var button = Box(root,"Stop " + i,0,87-57*i,360,47,new Color(.06f,.17f,.2f));
                Write(button,$"D0{i+1}    /    {KestrelBridge.Groups[i].ToUpperInvariant()}",0,0,350,17,Color.white);
                Click(button, () => Select(deck));
            }
            var exit = Box(root,"Exit lift controls",0,-147,360,40,new Color(.09f,.12f,.16f));
            Write(exit,"ESC    /    CLOSE",0,0,340,15,Color.white);
            Click(exit, () => crew.CloseLift());
            Terminal(root,"lift");
        }

        public void Show(CrewPlayer player)
        {
            crew = player;
            Visible(root, crew && crew.LiftOpen);
            if (Active) status.text = crew.Vessel.Grid.Machinery ?
                "LIFT    /    " + crew.Vessel.Lift.Status : "MACHINERY OFFLINE";
        }

        private void Select(int deck)
        {
            if (!crew.Vessel.Grid.Machinery) return;
            crew.LiftRpc(deck);
            crew.CloseLift();
        }

        protected override string Execute(string key)
        {
            if (key == "exit") { crew.CloseLift(); return ""; }
            if (key == "status") return status.text;
            if (key.StartsWith("lift ") && int.TryParse(key.Substring(5), out int stop) && stop >= 1 && stop <= 4)
            {
                Select(stop-1);
                return status.text;
            }
            return "lift 1-4    status    exit";
        }
    }
}
