// Fabian 03.12.: Skins und Farben im Shop. Kostenlos: Farbe deines Putzflitzers. Kostenpflichtig: Lackierungen für ALLE Fahrzeuge
// (Flotte, Flitzer, Begleiter). Jeder Skin lässt sich 15 Sekunden lang vorher ansehen. Auswahl gilt fürs Gerät (wie die Käufe).
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LunarCleanup.Core
{
    public class SkinDef { public string id, name, desc; public Color body, trim; public float metal = .3f, smooth = .55f, emit; public Color glow; public bool aurora, founder; } /* body: Karosserie (akzent/weiß/hell), trim: Zierteile (akzent2/mint), leuchten bei emit > 0 */
    public static class Skins
    {
        public static readonly List<SkinDef> All = new List<SkinDef>
        {
            new SkinDef { id = "skin_gold", name = "Goldene Flotte", desc = "Glänzendes Gold für alle Fahrzeuge", body = GameData.Hex("#e3b341"), trim = GameData.Hex("#7a5a14"), metal = .85f, smooth = .75f },
            new SkinDef { id = "skin_chrom", name = "Chrom-Flotte", desc = "Spiegelnder Chrom – jedes Fahrzeug glänzt im Sonnenlicht", body = new Color(.86f, .88f, .92f), trim = GameData.Hex("#2b313c"), metal = .95f, smooth = .9f },
            new SkinDef { id = "skin_neon", name = "Neon-Flotte", desc = "Mattschwarz mit leuchtenden Kanten – nachts ein Hingucker", body = new Color(.08f, .09f, .12f), trim = GameData.Hex("#6ff2d2"), metal = .2f, smooth = .35f, emit = .8f, glow = GameData.Hex("#6ff2d2") },
            new SkinDef { id = "skin_lava", name = "Lava-Flotte", desc = "Dunkles Basaltgestein mit glühenden Adern", body = new Color(.16f, .12f, .11f), trim = GameData.Hex("#ff7a1a"), metal = .1f, smooth = .3f, emit = .7f, glow = GameData.Hex("#ff7a1a") },
            /* Fabian 03.12.: exklusiv im Gründer-Paket – Nachtblau mit goldenen, leuchtenden Kanten, Goldglanz läuft über die Zierteile,
               dazu Gründer-Wimpel am Heck und goldene Leuchtleisten an den Seiten jedes Fahrzeugs */
            new SkinDef { id = "skin_founder", name = "Gründer-Flotte", desc = "Exklusiv im Gründer-Paket: Nachtblau mit leuchtenden Goldkanten, Goldglanz, Gründer-Wimpel und Leuchtleisten", body = GameData.Hex("#17213d"), trim = GameData.Hex("#ffcf5a"), metal = .8f, smooth = .85f, emit = .35f, glow = GameData.Hex("#ffcf5a"), founder = true },
            /* 03.12. (Fabian): Belohnung – nach 3 verschiedenen besiegten Bossen */
            new SkinDef { id = "skin_boss", name = "Trophäenjäger-Flotte", desc = "Belohnung: besiege 3 verschiedene Bosse – Kampfstahl mit glühenden Kanten", body = GameData.Hex("#3a3f48"), trim = GameData.Hex("#ff6a3a"), metal = .75f, smooth = .5f, emit = .45f, glow = GameData.Hex("#ff6a3a") },
            new SkinDef { id = "skin_xmas", name = "Weihnachts-Flotte", desc = "Event-Belohnung: sammel 5 Weihnachtsgeschenke – Rot mit Schneeweiß und goldenen Lichtern", body = GameData.Hex("#c8202a"), trim = GameData.Hex("#ffd27a"), metal = .4f, smooth = .7f, emit = .4f, glow = GameData.Hex("#ffd27a") },
            new SkinDef { id = "skin_aurora", name = "Polarlicht-Flotte", desc = "Die Farbe wandert langsam durch den Regenbogen", body = GameData.Hex("#7fd8ff"), trim = new Color(.92f, .95f, 1f), metal = .5f, smooth = .8f, aurora = true },
        };
        /// <summary>Kostenlose Farben für deinen Putzflitzer (−1 = je nach Ausbaustufe).</summary>
        public static readonly (string name, string hex)[] CarColors = { ("Mint", "#6ff2d2"), ("Himmelblau", "#7fd8ff"), ("Lila", "#b98cff"), ("Gold", "#e3b341"), ("Feuerrot", "#e2553a"), ("Sonnengelb", "#ffbf4d"), ("Schneeweiß", "#e8ecf2"), ("Graphit", "#3a414d") };
        const string SkinKey = "LunarCleanup.Skin", ColKey = "LunarCleanup.CarColor";
        static string previewId; static float previewUntil;
        public static int Version;
        public static bool Owned(string id) => id == "skin_xmas" ? Game.S != null && Game.S.gifts >= Game.XMAS_SKIN_AT : id == "skin_boss" ? Game.BossesBeaten() >= Game.BOSS_SKIN_AT : id == "skin_founder" ? Platform.Owned(id) : Platform.Owned(id) || Platform.Owned("skins_all"); /* Gründer-Skin nur mit dem Gründer-Paket */
        public static bool Exclusive(string id) => id == "skin_founder" || id == "skin_boss" || id == "skin_xmas";
        public static string Equipped { get { var s = PlayerPrefs.GetString(SkinKey, Platform.Owned("skin_founder") ? "skin_founder" : Platform.Owned("skin_gold") ? "skin_gold" : ""); return s != "" && Owned(s) ? s : ""; } }
        public static void Equip(string id) { PlayerPrefs.SetString(SkinKey, id ?? ""); PlayerPrefs.Save(); Version++; Platform.Touch(); }
        /// <summary>Aktiver Skin: Vorschau hat Vorrang, sonst der angelegte (null = Standardfarben).</summary>
        public static SkinDef Active { get { if (previewId != null && Time.realtimeSinceStartup < previewUntil) return All.FirstOrDefault(s => s.id == previewId); var e = Equipped; return e == "" ? null : All.FirstOrDefault(s => s.id == e); } }
        public static bool Previewing => previewId != null && Time.realtimeSinceStartup < previewUntil;
        public static void Preview(string id) { previewId = id; previewUntil = Time.realtimeSinceStartup + 15; Version++; Platform.Touch(); Game.Toast("Vorschau: " + All.First(s => s.id == id).name + " – 15 Sekunden", "good"); }
        /// <summary>Jedes Bild: endet eine Vorschau, werden die Fahrzeuge zurückgefärbt.</summary>
        public static void Tick() { if (previewId != null && Time.realtimeSinceStartup >= previewUntil) { previewId = null; Version++; Platform.Touch(); } }
        public static int CarColor { get => PlayerPrefs.GetInt(ColKey, -1); set { PlayerPrefs.SetInt(ColKey, value); PlayerPrefs.Save(); Version++; Platform.Touch(); } }
        public static string CarColorName => CarColor < 0 ? "Automatisch (je Ausbaustufe)" : CarColors[Mathf.Clamp(CarColor, 0, CarColors.Length - 1)].name;
        public static void NextCarColor() { int c = CarColor + 1; CarColor = c >= CarColors.Length ? -1 : c; }
    }
}
