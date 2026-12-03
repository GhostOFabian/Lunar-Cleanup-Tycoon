// Plattform-Dienste: Konto-Speicherstand (Google Play Spiele auf Android, Game Center/iCloud auf iOS) und In-App-Käufe.
// Stand jetzt: Schnittstellen und Platzhalter. Die echten SDKs (Google Play Games Plugin, Apple GameKit, Unity IAP)
// werden beim Einrichten der Handy-Builds eingebunden – dann nur noch die markierten Stellen füllen.
// Regel: Ein Cloud-Stand wird nur übernommen, wenn er neuer ist; der lokale Stand bleibt immer als Sicherung erhalten.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace LunarCleanup.Core
{
    public interface ICloudSave
    {
        string Name { get; }          // „Google Play Spiele“, „Game Center“ …
        bool SignedIn { get; }
        void SignIn(Action<bool> done);
        void Upload(string json, long stamp);
        void Download(Action<string, long> done);   // json (oder null) + Zeitstempel
    }

    /// <summary>Im Editor und solange kein SDK eingebunden ist: nichts verbunden.</summary>
    public class NoCloud : ICloudSave
    {
        public string Name =>
#if UNITY_ANDROID
            "Google Play Spiele";
#elif UNITY_IOS
            "Game Center";
#else
            "Konto-Speicher";
#endif
        public bool SignedIn => false;
        public void SignIn(Action<bool> done) { done?.Invoke(false); }
        public void Upload(string json, long stamp) { }
        public void Download(Action<string, long> done) { done?.Invoke(null, 0); }
    }

    // TODO Android: class PlayGamesCloud : ICloudSave – PlayGamesPlatform.Activate(), SavedGame-API (OpenWithAutomaticConflictResolution, Snapshot "lunar-cleanup").
    // TODO iOS:     class GameCenterCloud : ICloudSave – GKLocalPlayer.Authenticate, GKSavedGame (fetchSavedGames / saveGameData).

    public class ShopOffer { public string id, name, desc, price; public bool consumable, live; /* live: Preis kommt aus dem App Store */
        public int tier; public Func<string> descF; public Func<bool> show; /* 03.12.: Preisstufe 1–5, Text mit aktuellen Zahlen, nur zeigen wenn sinnvoll */
        public string Desc => descF != null ? descF() : desc; public bool Visible => show == null || show(); }

    public static class Platform
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { cloud = null; lastUp = 0; }
        static ICloudSave cloud; static float lastUp;
        public static ICloudSave Cloud => cloud ??= AppleServices.Enabled ? new GameCenterCloud() : (ICloudSave)new NoCloud();
        /// <summary>09.11.: Beim Start bei Game Center anmelden (nur mit LC_STORE).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void StoreInit() { if (!AppleServices.Enabled) return; AppleServices.Authenticate(); AppleServices.CheckAppleId(); }

        /// <summary>Höchstens alle 2 Minuten hochladen (Akku, Datenvolumen).</summary>
        public static void MaybeUpload(string json, long stamp, bool force = false)
        {
            if (!Cloud.SignedIn) return; if (!force && Time.unscaledTime - lastUp < 120) return; lastUp = Time.unscaledTime; Cloud.Upload(json, stamp); AppleServices.ReportScores();
        }

        /// <summary>Fabian 03.11.: Angebote, die zum Spiel passen – Komfort, Zeit und Aussehen. Keine zusätzlichen Fahrzeuge, keine Geld-Pakete.
        /// Fabian 11.11.: Keine Werbung im Spiel. Meteor-Versicherung entfernt. Unterstützer-Paket ohne Spielvorteil (nur Aussehen + Dank).
        /// Kaffee-Spende ohne Gegenleistung. Dauerhafte Käufe gelten fürs ganze Gerät – also auch im Hard Mode (eigener Spielstand).
        /// Preise sind Beispiele; echte Preise kommen später aus dem Store (Unity IAP).</summary>
        /// <summary>Fabian 03.12.: 5 feste Preisstufen (App-Store-Preispunkte). Neu: Startkapital (einmal je Spielstand), Credit-Kiste und -Tresor
        /// (wachsen mit deinen Einnahmen, damit sie immer gleich viel wert sind) und das Gründer-Paket (spart ~30 %).</summary>
        public static readonly string[] TierPrice = { "", "0,99 €", "1,99 €", "3,99 €", "6,99 €", "9,99 €" };
        public static double CreditsPerHour() { double r = 0; if (Game.S != null) foreach (var q in Game.P.Values) r += Math.Max(0, q.sv.rateEma); return r * 3600; }
        public static double PackCredits(double hours, double floor) => Math.Round(Math.Max(CreditsPerHour() * hours, floor * (Game.S != null ? Game.Cur.P.diff : 1)) / 100) * 100;
        static bool StartUsed => Game.S != null && Game.S.owned != null && Game.S.owned.Contains("startpack_used");
        public static readonly List<ShopOffer> Offers = new List<ShopOffer>
        {
            new ShopOffer { id = "startpack", tier = 1, name = "Startkapital", descF = () => "Einmalig für diesen Spielstand: +25.000 Cr und +50 Kristalle – ideal für die ersten Fahrzeuge", consumable = true, show = () => !StartUsed && !Game.Hard },
            new ShopOffer { id = "timeskip", tier = 1, name = "Zeitsprung 4 h", desc = "Alle Planeten arbeiten sofort 4 Stunden weiter (wie offline)", consumable = true },
            new ShopOffer { id = "skin_gold", tier = 1, name = "Goldene Flotte", desc = "Goldene Lackierung für alle Fahrzeuge (nur Aussehen)" },
            new ShopOffer { id = "skin_chrom", tier = 2, name = "Chrom-Flotte", desc = "Spiegelnder Chrom für alle Fahrzeuge (nur Aussehen)" },
            new ShopOffer { id = "skin_neon", tier = 2, name = "Neon-Flotte", desc = "Mattschwarz mit leuchtenden Kanten für alle Fahrzeuge (nur Aussehen)" },
            new ShopOffer { id = "skin_lava", tier = 2, name = "Lava-Flotte", desc = "Basalt mit glühenden Adern für alle Fahrzeuge (nur Aussehen)" },
            new ShopOffer { id = "skin_aurora", tier = 2, name = "Polarlicht-Flotte", desc = "Farbwechsel durch den Regenbogen für alle Fahrzeuge (nur Aussehen)" },
            new ShopOffer { id = "skins_all", tier = 3, name = "Alle Skins", desc = "Alle 5 Flotten-Skins auf einmal – auch künftige", show = () => !Skins.Owned("skin_chrom") || !Skins.Owned("skin_neon") || !Skins.Owned("skin_lava") || !Skins.Owned("skin_aurora") },
            new ShopOffer { id = "credits_s", tier = 2, name = "Credit-Kiste", descF = () => "+" + Game.Fmt(PackCredits(4, 25000)) + " Cr – so viel, wie deine Basis in 4 Stunden verdient", consumable = true, show = () => !Game.Hard },
            new ShopOffer { id = "cargo2", tier = 2, name = "Großer Frachtraum", desc = "Jede Rakete fasst dauerhaft 50 % mehr – auch im Hard Mode" },
            new ShopOffer { id = "xlic", tier = 2, name = "Export-Lizenz", desc = "Der Export-Frachter zahlt 60 % statt 40 % des Werts – auf allen Planeten, auch im Hard Mode" },
            new ShopOffer { id = "coffee", tier = 2, name = "Kaffee für den Entwickler", desc = "Einfach nur nett sein: eine kleine Spende, keine Gegenleistung – danke!", consumable = true },
            new ShopOffer { id = "offline24", tier = 3, name = "Langschläfer", desc = "Deine Basis arbeitet offline bis zu 24 Stunden statt 8 – dauerhaft, auch im Hard Mode" },
            new ShopOffer { id = "hardmode", tier = 3, name = "Hard Mode sofort", desc = "Schaltet den Hard Mode sofort frei, ohne erst alle 18 Planeten zu säubern: eigener Spielstand, du putzt selbst, Perks zum Finden, Anzug-Energie" },
            new ShopOffer { id = "supporter", tier = 3, name = "Unterstützer-Paket", desc = "Goldene Flotte, goldene Anzüge für deine Crew, goldene Fahnenmasten und dein Unterstützer-Abzeichen – kein Spielvorteil, nur Danke" },
            new ShopOffer { id = "founder", tier = 4, name = "Gründer-Paket", desc = "Langschläfer, Großer Frachtraum, Export-Lizenz, Goldene Flotte und die exklusive Gründer-Flotte (Nachtblau mit leuchtendem Gold, Wimpel und Leuchtleisten) – dazu das Startkapital, falls noch nicht genutzt. Du sparst rund 30 %" },
            new ShopOffer { id = "credits_l", tier = 5, name = "Credit-Tresor", descF = () => "+" + Game.Fmt(PackCredits(30, 250000)) + " Cr und +200 Kristalle – so viel, wie deine Basis in 30 Stunden verdient", consumable = true, show = () => !Game.Hard },
        };
        static Platform() { foreach (var o in Offers) if (string.IsNullOrEmpty(o.price)) o.price = TierPrice[o.tier]; }
        const string AcctKey = "LunarCleanup.Owned"; static HashSet<string> acct;
        /// <summary>Zählt jeden neuen Kauf mit – die Welt baut Fahrzeuge/Crew neu, wenn sich das Aussehen ändert.</summary>
        public static int Version;
        static HashSet<string> Acct { get { if (acct == null) { acct = new HashSet<string>(); foreach (var x in PlayerPrefs.GetString(AcctKey, "").Split(',')) if (x != "") acct.Add(x); } return acct; } }
        static void AcctAdd(string id) { if (Acct.Add(id)) { PlayerPrefs.SetString(AcctKey, string.Join(",", acct)); PlayerPrefs.Save(); } Version++; }
        /// <summary>Gekauft? Gerätweit (PlayerPrefs) oder im Spielstand (ältere Käufe werden dabei gerätweit übernommen).
        /// Das Unterstützer-Paket enthält die Goldene Flotte.</summary>
        public static bool Owned(string id)
        {
            if (Acct.Contains(id)) return true;
            if (id == "hardmode" && Game.HardOpen) return true;
            if (id == "skin_gold" && Acct.Contains("supporter")) return true;
            if (id == "skin_founder" && Acct.Contains("founder")) return true; /* 03.12.: exklusiver Gründer-Skin */
            if ((id == "offline24" || id == "cargo2" || id == "xlic" || id == "skin_gold") && Acct.Contains("founder")) return true; /* 03.12.: Gründer-Paket */
            if (Game.S != null && Game.S.owned != null && Game.S.owned.Contains(id)) { AcctAdd(id); return true; }
            return false;
        }
        public static bool Supporter => Owned("supporter");
        /// <summary>03.12.: Fahrzeuge neu bauen (Skin/Farbe gewechselt).</summary>
        public static void Touch() => Version++;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetAcct() { acct = null; Version = 0; }
        /// <summary>Wirkung eines bestätigten Kaufs (wird erst nach echter Store-Bestätigung aufgerufen).</summary>
        public static void Grant(string id)
        {
            var S = Game.S;
            switch (id)
            {
                case "timeskip": Game.TimeSkip(4 * 3600); return;
                case "startpack": if (S != null && !StartUsed) { S.credits += 25000; S.lk += 50; S.owned.Add("startpack_used"); Game.Toast("Startkapital: +25.000 Cr und +50 Kristalle", "good"); } return;
                case "credits_s": { double c = PackCredits(4, 25000); if (S != null) S.credits += c; Game.Toast("Credit-Kiste: +" + Game.Fmt(c) + " Cr", "good"); return; }
                case "credits_l": { double c = PackCredits(30, 250000); if (S != null) { S.credits += c; S.lk += 200; } Game.Toast("Credit-Tresor: +" + Game.Fmt(c) + " Cr und +200 Kristalle", "good"); return; }
                case "founder": AcctAdd(id); foreach (var k in new[] { "offline24", "cargo2", "xlic", "skin_gold" }) AcctAdd(k); if (S != null && !StartUsed && !Game.Hard) { S.credits += 25000; S.lk += 50; S.owned.Add("startpack_used"); } Skins.Equip("skin_founder"); Game.Toast("Danke! Gründer-Paket aktiv – deine Flotte trägt jetzt Gründer-Farben", "good"); return;
                case "sd50": if (S != null) S.stardust += 50; return;
                case "coffee": Game.Toast("Danke für den Kaffee!", "good"); PlayerPrefs.SetInt("LunarCleanup.Coffee", PlayerPrefs.GetInt("LunarCleanup.Coffee", 0) + 1); PlayerPrefs.Save(); return;
                case "hardmode": AcctAdd(id); Game.UnlockHard(); return;
                case "supporter": AcctAdd(id); AcctAdd("skin_gold"); Game.Toast("Danke für deine Unterstützung!", "good"); return;
            }
            AcctAdd(id); if (S != null && !S.owned.Contains(id)) S.owned.Add(id);
            if (id.StartsWith("skin_")) Skins.Equip(id); /* 03.12.: gekaufter Skin wird gleich angelegt */
        }
        public static int Coffees => PlayerPrefs.GetInt("LunarCleanup.Coffee", 0);

        /// <summary>Kauf auslösen. Bis Unity IAP eingebunden ist, wird nichts berechnet und nichts vergeben.</summary>
        public static void Buy(ShopOffer o, Action<bool> done) => Store.Buy(o, done); /* 02.12.: StoreKit (Platform.Store.cs) */
    }
}
