// Fabian 03.12.: Tipp-Knopf „Was jetzt?“ – freiwilliger Hinweis, wenn man feststeckt. Schreibt nichts vor: Es wird nur auf Nachfrage
// der wichtigste Tipp gezeigt (danach auf Wunsch der nächste). Reihenfolge: akute Engpässe (Produktions-Ampel) → durch Forschung
// gesperrte Gebäude → bezahlbare Gebäude/Basisstufe → bessere Fahrzeuge → freie Fahrzeugplätze → Sparziel.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LunarCleanup.Core
{
    public static partial class Game
    {
        public class TipItem { public string title, text, sheet = "", arg = ""; }
        public static List<TipItem> Tips(PState ps)
        {
            var l = new List<TipItem>(); void T(string title, string text, string sheet, string arg = "") { if (!l.Any(x => x.title == title)) l.Add(new TipItem { title = title, text = text, sheet = sheet, arg = arg }); }
            if (Hard) { T("Weiter putzen", "Im Hard Mode putzt du selbst: Leere den Behälter am Sammelshuttle und suche die Perks auf den Parzellen.", ""); return l; }
            if (!CarOwned && !Tut && Gs(ps) >= CAR_STAGE) T("Putzflitzer freischalten", "Mit deinem eigenen Fahrzeug putzt du viel breiter als von Hand. Unter „Upgrades“ → „Hand & Flitzer“ (" + Fmt(UCost("car")) + " Cr).", "upgrades");
            foreach (var f in FlowReport(ps).Where(f => f.lvl >= 1).OrderByDescending(f => f.lvl)) T(f.name, f.why, "production");
            foreach (var id in GameData.BOrder)
            {
                var B = GameData.Bld[id]; if (ps.bld.Contains(id) || Gs(ps) < B.stage) continue;
                if (!string.IsNullOrEmpty(B.research) && !ResDone(B.research)) { var r = GameData.Res.Find(x => x.id == B.research); T("Forschung für " + B.name, "„" + B.name + "“ wird erst mit der Forschung „" + (r?.name ?? B.research) + "“ freigeschaltet." + (HasLab() ? "" : " Dafür brauchst du zuerst eine Forschungsstation."), "research"); }
                else if (BuildWhy(ps, id) == "" && S.credits >= BuildCost(ps, id)) T(B.name + " bauen", "Du kannst dir „" + B.name + "“ leisten (" + Fmt(BuildCost(ps, id)) + " Cr): " + B.desc, "base");
            }
            if (ps.sv.stage < GameData.Stages.Count)
            {
                double c = StageCost(ps); var st = GameData.Stages[ps.sv.stage];
                if (S.credits >= c) T("Nächste Basisstufe", "Stufe " + (ps.sv.stage + 1) + " „" + st.name + "“ ist bezahlbar: " + st.txt, "base");
            }
            /* Fahrzeuge: alte Kleine gegen die beste verfügbare Klasse tauschen */
            if (ps.sv.veh.Count > 0)
            {
                var avail = GameData.Veh.Values.Where(v => Gs(ps) >= v.stage && (string.IsNullOrEmpty(v.planet) || P.ContainsKey(v.planet))).ToList();
                if (avail.Count > 0)
                {
                    int best = avail.Max(v => v.tier); int old = ps.sv.veh.Count(v => GameData.Veh[v.type].tier < best - 1);
                    if (old > 0) { var bv = avail.Where(v => v.tier == best).OrderBy(v => v.cost).First(); T("Bessere Fahrzeuge", old + (old > 1 ? " deiner Fahrzeuge sind" : " deiner Fahrzeuge ist") + " noch aus einer frühen Klasse. Der „" + bv.name + "“ putzt viel mehr – verkauf ein altes und kauf ein neues.", "vehicles"); }
                }
            }
            if (ps.sv.veh.Count < VehSlots(ps)) T("Freier Fahrzeugplatz", "Du hast " + (VehSlots(ps) - ps.sv.veh.Count) + " freie Fahrzeugplätze – jedes Fahrzeug putzt und bringt Rohstoffe.", "vehicles");
            if (!ps.sv.endl && ps.sv.rigs.Count > 0) T("Erzkanonen", "Mit dem Fangtrichter schießen Erzkanonen die Rohstoffe deiner Bohrtürme zur Basis – ganz automatisch, auch offline.", "rig", ps.sv.rigs[0].cell.ToString());
            if (ps.sv.stage < GameData.Stages.Count) { double c = StageCost(ps); if (S.credits < c) T("Sparziel", "Spar auf Basisstufe " + (ps.sv.stage + 1) + ": " + Lacks(c) + ". Mehr Fahrzeuge, volle Raketen und Upgrades in „Wirtschaft“ bringen schneller Geld.", "upgrades"); }
            if (l.Count == 0) T("Alles läuft", IsDone(ps.pid) ? "Dieser Planet ist sauber – reise weiter oder bau Bohrtürme für den Tiefenabbau." : "Deine Basis läuft rund. Putz weiter, die nächsten Parzellen bringen neue Rohstoffe.", "planets");
            return l;
        }
        /// <summary>Fahrzeug-Hinweis einmal je Planet und Klasse, wenn eine viel bessere Fahrzeugklasse bezahlbar ist.</summary>
        static void CarHintStep(PState ps)
        {
            if (Hard || Tut || Offline || CarOwned || S.carHint || Gs(ps) < CAR_STAGE) return;
            S.carHint = true; Toast("Neu: Dein Putzflitzer kann jetzt freigeschaltet werden – unter „Upgrades“", "good");
        }
        static void VehHintStep(PState ps)
        {
            if (Hard || Offline || ps.pid != S.planet || ps.sv.veh.Count == 0) return;
            var avail = GameData.Veh.Values.Where(v => Gs(ps) >= v.stage && (string.IsNullOrEmpty(v.planet) || P.ContainsKey(v.planet))).ToList(); if (avail.Count == 0) return;
            int best = avail.Max(v => v.tier); if (best <= ps.sv.vehHint) return; var bv = avail.Where(v => v.tier == best).OrderBy(v => v.cost).First();
            if (!ps.sv.veh.Any(v => GameData.Veh[v.type].tier < best - 1) || S.credits < VehCost(ps, bv.key)) return;
            ps.sv.vehHint = best; Toast("Tipp: Der „" + bv.name + "“ ist jetzt bezahlbar und putzt viel mehr als deine alten Fahrzeuge", "good");
        }
    }
}
