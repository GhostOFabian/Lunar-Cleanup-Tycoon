// Fabian 03.12.: alles, was in App Store Connect angelegt werden muss, als eine Liste (Shop-Produkte, Game-Center-Erfolge, Bestenlisten).
// Menü „Lunar Cleanup/App-Store-Einträge exportieren“ → docs-fertige Datei Temp/asc_eintraege.md (Bilder: docs/gamecenter_bilder).
using System.Text;
using LunarCleanup.Core;
using UnityEditor;

namespace LunarCleanup.EditorTools
{
    public static class AscExport
    {
        [MenuItem("Lunar Cleanup/App-Store-Einträge exportieren")]
        public static void Run()
        {
            var sb = new StringBuilder();
            sb.AppendLine("# App Store Connect – Einträge (automatisch aus dem Spiel erzeugt)\n");
            sb.AppendLine("## In-App-Käufe\nProdukt-ID = `" + AppleIds.Prefix + ".<id>`. Typ: V = Verbrauchsartikel, D = nicht verbrauchbar.\n");
            sb.AppendLine("| Stufe | Preis | ID | Typ | Anzeigename | Beschreibung |\n|---|---|---|---|---|---|");
            foreach (var o in Platform.Offers) sb.AppendLine("| " + o.tier + " | " + Platform.TierPrice[o.tier] + " | `" + o.id + "` | " + (o.consumable ? "V" : "D") + " | " + o.name + " | " + (o.descF != null ? "(Text mit aktueller Menge) " : "") + (o.desc ?? "").Replace("|", "/") + " |");
            sb.AppendLine("\n## Game Center – Erfolge (je Stufe Bronze/Silber/Gold: 5/10/15 Punkte)\n");
            sb.AppendLine("| ID | Name | Ziel | Punkte |\n|---|---|---|---|");
            foreach (var a in Game.Achievements)
                for (int t = 0; t < 3; t++)
                    sb.AppendLine("| `" + AppleIds.Ach(a.id, t) + "` | " + a.name + " – " + Game.TierName[t] + " | " + a.tiers[t] + " " + a.unit + " | " + AppleIds.TierPoints[t] + " |");
            foreach (var s in AppleIds.StoryAch) sb.AppendLine("| `" + AppleIds.Story(s.id) + "` | " + s.name + " | " + s.desc + " | 20 |");
            sb.AppendLine("\n## Game Center – Bestenlisten\n\n| ID | Name |\n|---|---|");
            foreach (var b in AppleIds.Boards) sb.AppendLine("| `" + AppleIds.Board(b.id) + "` | " + b.name + " |");
            System.IO.File.WriteAllText("Temp/asc_eintraege.md", sb.ToString()); UnityEngine.Debug.Log("Lunar Cleanup: Temp/asc_eintraege.md geschrieben");
        }
    }
}
