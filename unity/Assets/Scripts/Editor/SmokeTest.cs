// Fabian 03.12.: Selbsttest im Play-Modus – geht alle Planeten, Fenster und Reiter durch, testet Fahren, Boss + Beute,
// Bonus-Aufträge, Shop, Speichern/Laden und den Hard Mode. Fehler/Exceptions landen in Temp/smoke.txt.
// Aufruf: Menü „Lunar Cleanup/Selbsttest (Play-Modus)“ (RemoteCommands: menu …). Vorher den Spielstand sichern (savebak).
using System.Collections.Generic;
using System.Linq;
using System.Text;
using LunarCleanup.Core;
using UnityEditor;
using UnityEngine;

namespace LunarCleanup.EditorTools
{
    public static class SmokeTest
    {
        static readonly string[] Kinds = { "production", "base", "upgrades", "planets", "goals", "energy", "research", "hazard", "squad", "settings", "news", "crystals", "secret", "logbook", "allstories", "perks" };
        static IEnumerator<float> run; static float waitUntil; static readonly List<string> errs = new List<string>(); static readonly StringBuilder log = new StringBuilder(); static string where = "";

        [MenuItem("Lunar Cleanup/Selbsttest (Play-Modus)")]
        public static void Start()
        {
            if (!Application.isPlaying) { Debug.LogError("Selbsttest: erst Play drücken"); return; }
            errs.Clear(); log.Clear(); Application.logMessageReceived -= OnLog; Application.logMessageReceived += OnLog;
            run = Steps(); waitUntil = 0; EditorApplication.update -= Tick; EditorApplication.update += Tick; Write("läuft");
        }
        static void OnLog(string msg, string st, LogType t)
        {
            if (t != LogType.Error && t != LogType.Exception && t != LogType.Assert) return; if (msg.Contains("graphicsApiMask")) return;
            if (errs.Count < 60) errs.Add("[" + where + "] " + msg.Split('\n')[0] + (t == LogType.Exception ? " @ " + (st ?? "").Split('\n').FirstOrDefault() : ""));
        }
        static void Tick()
        {
            if (!Application.isPlaying) { Finish("abgebrochen (Play beendet)"); return; }
            if (Time.realtimeSinceStartup < waitUntil) return;
            try { if (!run.MoveNext()) { Finish("fertig"); return; } waitUntil = Time.realtimeSinceStartup + run.Current; }
            catch (System.Exception e) { errs.Add("[" + where + "] TEST-ABBRUCH " + e.GetType().Name + ": " + e.Message + " @ " + e.StackTrace?.Split('\n').FirstOrDefault()); Finish("abgebrochen"); }
        }
        static void Finish(string state)
        {
            EditorApplication.update -= Tick; Application.logMessageReceived -= OnLog;
            Write(state + " · Fehler: " + errs.Count + "\n" + string.Join("\n", errs) + "\n--- Protokoll ---\n" + log);
        }
        static void Write(string s) { System.IO.File.WriteAllText("Temp/smoke.txt", s); }
        static void L(string s) { log.AppendLine(s); }
        static UI.Hud H => UI.Hud.I;

        static IEnumerator<float> Sheets(string tag)
        {
            foreach (var k in Kinds)
                for (int t = 0; t < 5; t++)
                {
                    where = tag + "/" + k + ":" + t; if (k == "squad" && Game.MonOf(Game.Cur.pid) == null) break;
                    H.OpenSheet(k, t.ToString()); yield return .05f; H.Rebuild(); yield return .05f;
                }
            H.CloseSheet();
        }

        static IEnumerator<float> Steps()
        {
            var S0 = Game.S; L("Start: " + Game.P.Count + " Planeten, Hard=" + Game.Hard);
            /* 1. alle Planeten: reisen, alle Fenster/Reiter, kurz laufen lassen */
            foreach (var pid in GameData.POrder.Where(p => Game.P.ContainsKey(p)).ToList())
            {
                where = pid + "/reise"; Game.Travel(pid); yield return 2.5f;
                var e = Sheets(pid); while (e.MoveNext()) yield return e.Current;
                L(pid + ": Fenster ok, sauber " + Mathf.RoundToInt(Game.CleanPct(Game.Cur) * 100) + " %, Sterne " + Game.StarText(Game.Cur) + " (Limit " + Game.DurTxt(Game.StarTime(Game.Cur)) + ")");
            }
            /* 2. Fahren + Begleitflotte */
            Game.DevCarUnlock(); H.HideMenu(); where = "fahren"; Game.Travel("mars"); yield return 2.5f;
            Game.DevDriveTurn(); yield return 2f; Game.DevDriveStraight(); yield return 2f;
            L("Fahren: " + Game.DevDriveHalt() + " · Begleiter " + Game.Trailers + " · Stufe " + Game.CarTier + " · UI aus=" + UI.Hud.DriveClean);
            Game.DevDriveOut(); yield return 1f;
            /* 3. Boss: Squad, Kampf, Sieg, Beute */
            where = "boss"; L("Basis: " + Game.DevStageAtLeast(3)); yield return 1f; L("Boss: " + Game.DevSquad() + " · " + Game.DevMonster()); yield return 1f; Game.StartMission(); yield return 6f;
            L("Kampf: " + Game.DevMonInfo()); Game.DevMonKill(); yield return 1.5f; double cr = Game.S.credits; int loot = Game.LootLeft(Game.Cur);
            Game.StartDrive(); for (int i = 0; i < 20 && Game.LootLeft(Game.Cur) > 0; i++) { Game.DevCarOnLoot(); yield return .6f; } /* Beute sammelt der fahrende Flitzer */
            L("Beute: " + loot + " Kisten → übrig " + Game.LootLeft(Game.Cur) + ", +" + Game.Fmt(Game.S.credits - cr) + " Cr"); if (loot < 6 || Game.LootLeft(Game.Cur) != 0) errs.Add("[boss] Beute nicht vollständig eingesammelt");
            Game.StopDrive();
            /* 4. Bonus-Aufträge: Ziele sinnvoll */
            where = "auftraege";
            foreach (var c in Game.Challenges) { double t = c.target(); L("Auftrag " + c.id + ": Ziel " + t + (c.ok != null ? " ok=" + c.ok() : "")); if (double.IsNaN(t) || t <= 0) errs.Add("[auftraege] " + c.id + " Ziel " + t); }
            /* 5. Shop: Texte und Preise */
            where = "shop"; foreach (var o in Platform.Offers) { var d = o.Desc; if (string.IsNullOrEmpty(o.price) || string.IsNullOrEmpty(d)) errs.Add("[shop] " + o.id + " ohne Preis/Text"); L("Shop " + o.tier + " " + o.id + " " + o.price + " sichtbar=" + o.Visible); }
            /* 6. Speichern und Laden */
            where = "speichern"; Game.Save(); yield return .5f; var j = JsonUtility.ToJson(Game.S); var back = JsonUtility.FromJson<SaveData>(j);
            if (back == null || back.planets.Count != Game.S.planets.Count || System.Math.Abs(back.credits - Game.S.credits) > 1) errs.Add("[speichern] Rundreise unterschiedlich"); else L("Speichern/Laden: ok (" + j.Length / 1024 + " KB)");
            /* 7. Hard Mode */
            if (Game.HardOpen)
            {
                where = "hard/wechsel"; Game.SwitchHard(true); yield return 3f; L("Hard Mode: " + Game.P.Count + " Planeten, Fahren=" + Game.DriveOpen + ", Monster=" + Game.MonOpen(Game.Cur) + ", Startpaket sichtbar=" + Platform.Offers.First(o => o.id == "startpack").Visible);
                var bad = GameData.Upg.Where(u => Game.HardUpgOk(u) && (u.cat == "Putzflitzer" || u.cat == "Einsatz")).Select(u => u.id).ToList(); if (bad.Count > 0) errs.Add("[hard] Upgrades sichtbar: " + string.Join(",", bad));
                if (Game.DriveOpen) errs.Add("[hard] Fahren ist offen");
                var e = Sheets("hard"); while (e.MoveNext()) yield return e.Current;
                where = "hard/zurueck"; Game.SwitchHard(false); yield return 3f;
            }
            else L("Hard Mode gesperrt – übersprungen");
            where = "ende"; Game.Travel("moon"); yield return 2f; L("Ende: Credits " + Game.Fmt(Game.S.credits));
        }
    }
}
