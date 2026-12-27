using System;
using BeyondTheLastStar.Core.Astronomy;
using UnityEngine;

namespace BeyondTheLastStar.Networking
{
    internal sealed class NavigationConsole : ConsoleLayout
    {
        private static readonly Color Mint = new(.35f,.94f,.83f);
        private static readonly Color Amber = new(1,.68f,.29f);
        private static readonly Color Slate = new(.06f,.13f,.18f);
        private readonly RectTransform root;
        private readonly OrbitPlot plot;
        private readonly UnityEngine.UI.Text header, destination, profile, orbit, range, bearing, estimate, action;
        private readonly UnityEngine.UI.Text[] rows = new UnityEngine.UI.Text[8];
        private CrewPlayer crew;
        private int selected, shown, page;
        private readonly UnityEngine.UI.Text pageLabel;
        private float refresh;
        private bool wide;
        private readonly UnityEngine.UI.Text toggle, legend;

        public NavigationConsole(Transform canvas, Font font) : base(font)
        {
            root = Box(canvas,"Bridge navigation",0,0,886,486,new Color(.017f,.04f,.066f));
            Box(root,"Rail",0,241,886,4,Mint);
            header = Write(root,"",-223,208,422,20,Color.white);
            destination = Write(root,"",208,208,410,17,Mint);
            Write(root,"CATALOG",-345,164,160,14,Mint);
            for (int i = 0; i < rows.Length; i++)
            {
                int id = i;
                var row = Box(root,"Body " + id,-345,128-39*i,160,34,Slate);
                Click(row,() => Select(page * rows.Length + id));
                rows[i] = Write(row,"",0,0,155,15,Color.white);
            }
            var more = Box(root,"Catalog page",-345,-184,160,34,Slate);
            pageLabel = Write(more,"",0,0,155,14,Mint);
            Click(more, () =>
            {
                page = (page + 1) % Pages;
                refresh = 0;
            });
            plot = new GameObject("Orbital map",typeof(RectTransform),typeof(CanvasRenderer)).AddComponent<OrbitPlot>();
            plot.transform.SetParent(root,false);
            plot.rectTransform.anchoredPosition = new Vector2(-74,4);
            plot.rectTransform.sizeDelta = new Vector2(356,356);
            plot.Select = Select;
            var switchView = Box(root,"Chart view",-74,177,320,28,Slate);
            Click(switchView, () => { wide = !wide; refresh = 0; });
            toggle = Write(switchView,"",0,0,310,14,Mint);
            legend = Write(root,"",-74,-197,361,13,Color.white);
            Box(root,"Data",268,30,315,300,Slate);
            profile = Write(root,"",268,156,326,20,Amber);
            orbit = Write(root,"",268,104,307,14,Color.white);
            orbit.rectTransform.sizeDelta = new Vector2(307,84);
            range = Write(root,"",268,42,310,18,Color.white);
            bearing = Write(root,"",268,3,309,15,Mint);
            estimate = Write(root,"",268,-44,310,19,Color.white);
            Write(root,"Flight planning",268,-90,308,14,Amber);
            var set = Box(root,"Set destination",268,-151,314,43,new Color(.055f,.34f,.33f));
            Click(set,() => Publish());
            action = Write(set,"",0,0,305,16,Color.white);
            var exit = Box(root,"Leave navigation",268,-203,314,35,Slate);
            Click(exit,() => crew.CloseChart());
            Write(exit,"ESC   /   LEAVE",0,0,307,15,Color.white);
            Terminal(root,"nav");
        }

        private int Pages => (crew.Vessel.SystemData.Count + rows.Length - 1) / rows.Length;

        private void Select(int id)
        {
            if ((uint)id >= crew.Vessel.SystemData.Count) return;
            page = id / rows.Length;
            wide = false;
            selected = id;
            refresh = 0;
        }

        private string Publish()
        {
            if (selected == 0) return "Star is reference only.";
            if (crew.Vessel.InTransit) return "Course locked during transit.";
            if (shown == selected) return "Already the crew destination.";
            crew.PlotRpc(selected,shown);
            return "Course requested. Confirm the crew destination above.";
        }

        protected override string Execute(string key)
        {
            if (key == "exit") { crew.CloseChart(); return ""; }
            if (key == "help") return $"inspect 0-{crew.Vessel.SystemData.Count - 1}    next    plot    scan    galaxy    system    status    exit";
            if (key == "galaxy" || key == "system")
            {
                wide = key == "galaxy";
                refresh = 0;
                return wide ? "Green ring marks our system." : "Local orbits.";
            }
            if (key == "scan")
            {
                var ship = crew.Vessel;
                if (ship.InTransit) return "Sensors offline in transit.";
                if (ship.Lift == null) return "Local scan unavailable.";
                if (!ship.AtHome) return ship.LocalReading;
                return "Planet 2 / A-01 mining site. Planet 3 / " + (ship.FieldIdentified ? ship.Field.Name : "unresolved cluster.");
            }
            if (key == "status") return header.text + "    /    " + destination.text;
            if (key == "plot") return Publish();
            if (key == "next") Select((selected+1)%crew.Vessel.SystemData.Count);
            else if (key.StartsWith("inspect ") && int.TryParse(key.Substring(8),out int id) &&
                (uint)id < crew.Vessel.SystemData.Count) Select(id);
            else return "Unknown selection. Type help.";
            return "Inspecting " + crew.Vessel.SystemData[selected].Name;
        }

        public void Show(CrewPlayer player)
        {
            crew = player;
            bool open = crew && crew.ChartOpen;
            if (open && !Active) Select(crew.Vessel.Destination);
            Visible(root,open);
            if (!open || Time.unscaledTime < refresh) return;
            refresh = Time.unscaledTime + .1f;
            var ship = crew.Vessel;
            var system = ship.SystemData;
            shown = ship.Destination;
            if (selected >= system.Count || page >= Pages) Select(shown);
            pageLabel.text = $"Page {page + 1}/{Pages}   >";
            bool fault = ship.Fault && ship.Decks.Kestrel;
            header.color = fault ? new Color(1,.68f,.29f) : Color.white;
            header.text = fault ? "NAV   /   REGULATOR FAULT   D03 > D22" : $"D01   /   NAVIGATION      K-{system.Seed}";
            destination.text = "CREW TARGET    /    " + system[shown].Name;
            for (int i = 0; i < rows.Length; i++)
            {
                int id = page * rows.Length + i;
                rows[i].transform.parent.gameObject.SetActive(id < system.Count);
                if (id >= system.Count) continue;
                var entry = system[id];
                string label = id == 0 ? system.SpectralClass + " star" :
                    entry.Label;
                rows[i].text = $"{id}   {label}" + (id == shown ? "   *" : "");
                rows[i].color = id == selected ? Amber : id == shown ? Mint : Color.white;
            }
            var body = system[selected];
            var course = ship.ReadCourse(selected);
            plot.Plot(ship,selected,wide);
            toggle.text = wide ? "GALAXY    /    Show local orbits" : "LOCAL ORBITS    /    Show galaxy";
            legend.text = wide ? $"Green ring   /   K-{system.Seed}   /   Schematic" : "White marker   /   Ship      Gold ring   /   Focus";
            profile.text = body.Name + "   /   " + body.Description;
            profile.fontSize = 16;
            orbit.fontSize = 12;
            string feature = body.Kind == StarSystem.World.Mixed ? $"Water index   {body.Water:P0}" : $"Axis   {body.TiltDegrees:F0} degrees";
            orbit.text = $"Radius   {body.Radius/1000:N0} km" + (selected == 0 ? "\nSystem star" :
                $"\nOrbit   {body.Orbit/1000:N0} km\nPeriod   {body.Period/86400:N2} days\nSpeed   {body.OrbitalKmPerSecond:N2} km/s   /   {feature}");
            if (selected == 0)
                orbit.text = $"Class {system.SpectralClass}   /   {system.Temperature:N0} K\nRadius {body.Radius/1000:N0} km\n" +
                    $"{system.PlanetCount} planets   /   {system.Count - system.PlanetCount - 1} moons\n{system.SkyReport}";
            range.text = $"{course.Km:N0} km   /   centre";
            bearing.text = $"SHIP   AZ {course.Bearing:+0.0;-0.0;0}   EL {course.Elevation:+0.0;-0.0;0}";
            var eta = TimeSpan.FromSeconds(course.Estimate);
            estimate.text = selected == 0 ? "Reference only" : $"ETA   {(int)eta.TotalHours:00}h {eta.Minutes:00}m {eta.Seconds:00}s";
            if (ship.Lift != null)
                estimate.text = ship.InTransit ? ship.DriveStatus : !PlanetTransfer.Supported(system, selected) ? "Reference only" :
                    selected == ship.LocalBody ? "Current location" : $"Drive   {PlanetTransfer.Duration(course.Km):F0}s   /   J at helm";
            if (ship.Lift != null && selected == PlanetTransfer.FieldPlanet)
                orbit.text += ship.FieldIdentified ? $"\n{ship.Field.Name}   /   {ship.Field.Count} fragments" : ship.AtField ? "\nLocal cluster   /   Type scan" : "\nUnresolved asteroid cluster";
            action.text = ship.InTransit ? "COURSE LOCKED" : selected == 0 ? "STAR   /   VIEW ONLY" : selected == shown ? "CREW DESTINATION" : "SET CREW DESTINATION";
        }
    }
}
