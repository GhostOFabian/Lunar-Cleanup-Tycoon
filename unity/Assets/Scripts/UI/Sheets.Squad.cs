// Fabian 02.12.: Fenster „Einsatzzentrale“ – Monster-Status, Squad kaufen, Einsatz starten/zurückrufen, Squad-Upgrades.
using System.Linq;
using LunarCleanup.Core;
using UnityEngine;

namespace LunarCleanup.UI
{
    public static partial class Sheets
    {
        static string UnitMode(SquadSave x) => x.mode switch { "go" => "rückt aus", "fight" => "im Einsatz", "back" => "kehrt zurück", "repair" => "wird repariert", _ => "bereit" };
        static void SquadSheet(Hud h)
        {
            var def = Game.MonOf(ps.pid);
            if (def == null) { h.Note("Auf " + ps.P.name + " lebt kein Monster. Hier musst du nur putzen."); return; }
            if (!Game.MonOpen(ps)) { h.Note(Game.Hard ? "Im Hard Mode gibt es keine Monster." : "Ab Basisstufe 3 taucht auf " + ps.P.name + " ein Boss auf: " + def.name + ". Dann brauchst du eine Einsatzzentrale."); return; }
            h.Section(def.name);
            h.Note(def.desc + " Kommt er nah an die Basis, läuft alles 20 % langsamer, und er verschmutzt Parzellen. Besiegt zerfällt er zu Schrott, den du wegputzen kannst.", () =>
            {
                var m = ps.sv.mon; if (!Game.MonActive(ps)) return "Gerade ist Ruhe. Nächster Besuch in etwa " + Mathf.CeilToInt(Mathf.Max(0, m.next) / 60f) + " min (nur während du hier spielst).";
                return def.name + ": " + Mathf.CeilToInt(Mathf.Max(0, m.hp) / m.hp0 * 100) + " % · " + Mathf.RoundToInt(Game.MonDist(ps)) + " m von der Basis" + (m.phase > 0 ? " · wütend" : "") + " · besiegt bisher: " + m.wins;
            });
            if (!ps.sv.sqHq)
            {
                h.Row("Einsatzzentrale bauen", () => "Hangar für dein Squad mit Wassertank und Landeplatz. Danach kaufst du Panzer, Helikopter und Jet.",
                    () => Cr(Game.HqCost(ps)), () => Game.S.credits >= Game.HqCost(ps), () => Game.BuyHq(), why: () => Game.Lacks(Game.HqCost(ps)));
                return;
            }
            h.Section("Einsatz");
            h.Row("Einsatz starten", () => !Game.MonActive(ps) ? "Kein Monster da" : ps.sv.squad.Count == 0 ? "Kauf zuerst eine Einheit" : ps.sv.squad.Count(x => x.mode == "home" || x.mode == "back") + " Einheiten bereit",
                () => Game.SquadOut(ps) ? "Rückzug" : "Los!", () => Game.SquadOut(ps) || (Game.MonActive(ps) && ps.sv.squad.Any(x => x.mode == "home" || x.mode == "back")),
                () => { if (Game.SquadOut(ps)) Game.Recall(); else if (Game.StartMission()) { h.CloseSheet(); LunarCleanup.Gameplay.GameRoot.FocusReq = ps.sv.mon.d; } }, false,
                why: () => !Game.MonActive(ps) ? "Gerade ist kein Monster da" : "Alle Einheiten werden noch repariert");
            h.Section("Squad " + ps.sv.squad.Count + "/" + Game.SQUAD_MAX);
            foreach (var x in ps.sv.squad.ToList())
            {
                var u = Game.UnitOf(x.type); if (u == null) continue; var xx = x;
                h.Note(u.name + " #" + x.id, () => u.name + " #" + xx.id + " · " + UnitMode(xx) + " · " + Mathf.RoundToInt(xx.hp / Game.UnitHp(ps, u) * 100) + " %");
            }
            foreach (var u in Game.SquadUnits)
            {
                var uu = u;
                h.Row(u.name, () => u.desc + " Ausdauer " + Mathf.RoundToInt(Game.UnitHp(ps, uu)) + (uu.dps > 0 ? " · Strahl " + Mathf.RoundToInt(Game.UnitDps(ps, uu)) + "/s" : " · Bombe " + Mathf.RoundToInt(uu.burst * Game.Uv("sqdmg")) + " je 10 s") + (uu.heal > 0 ? " · repariert " + uu.heal + "/s" : ""),
                    () => Gs() < uu.stage ? "Stufe " + uu.stage : Cr(Game.UnitCost(ps, uu)), () => Game.UnitWhy(ps, uu) == "", () => Game.BuyUnit(uu.key), why: () => Game.UnitWhy(ps, uu));
            }
            h.Section("Upgrades");
            foreach (var id in new[] { "sqdmg", "sqhp", "sqspd" }) UpRow(h, id);
        }
        static int Gs() => Game.Gs(ps);
    }
}
