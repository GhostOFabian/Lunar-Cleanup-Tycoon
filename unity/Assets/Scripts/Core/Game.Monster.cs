// Fabian 02.12.: Planetenmonster und Einsatz-Squad (Comic-Stil, Phase 1: Rostgolem auf Mars).
// Ein Monster aus Schrott und Dreck taucht ab Basisstufe 3 auf, stapft langsam auf die Basis zu, verschmutzt dabei Parzellen
// und bremst die Basis (−20 %), solange es nah ist. Dein Squad (Wasserwerfer-Panzer, Sprüh-Helikopter, Lösch-Jet) startet aus der
// Einsatzzentrale, löst es mit Wasser auf und kehrt zur Reparatur zurück. Besiegt zerfällt es zu einem Trümmerfeld (zum Putzen).
// Fair: Monster und Squad laufen nur, solange du auf diesem Planeten spielst – offline und auf anderen Planeten ruht alles.
// Nicht im Hard Mode und nicht im Tutorial. Unbesiegt zieht es nach 30 min weiter.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LunarCleanup.Core
{
    [Serializable] public class MonSave { public bool on; public string key = ""; public Vector3 d; public float hp, hp0, t, soilT, hitT, next = -1; public int wins, phase; }
    [Serializable] public class SquadSave { public int id; public string type = ""; public Vector3 d; public float hp, cool; public string mode = "home"; }

    public class MonDef { public string pid, key, name, desc; public float hp, dps, speed; public Color col; }
    public class UnitDef { public string key, name, desc; public float hp, dps, speed, range, alt, cost, heal, burst; public int stage; public bool fly; }

    public static partial class Game
    {
        /* ---------- Daten ---------- */
        public static readonly MonDef[] Monsters =
        {
            new MonDef { pid = "mars", key = "rostgolem", name = "Rostgolem", desc = "Ein wandelnder Schrotthaufen aus alten Marsrovern. Mag keinen Wasserstrahl.", hp = 2400, dps = 7, speed = .55f, col = new Color(.55f, .3f, .18f) },
        };
        public static readonly UnitDef[] SquadUnits =
        {
            new UnitDef { key = "panzer", name = "Wasserwerfer-Panzer", desc = "Fährt am Boden, hält viel aus, starker Wasserstrahl.", hp = 160, dps = 30, speed = 5, range = 9, alt = 0, cost = 6000, stage = 3 },
            new UnitDef { key = "heli", name = "Sprüh-Helikopter", desc = "Fliegt über alles, sprüht und repariert Einheiten in der Nähe.", hp = 110, dps = 16, speed = 9, range = 8, alt = 6, cost = 15000, stage = 4, fly = true, heal = 6 },
            new UnitDef { key = "jet", name = "Lösch-Jet", desc = "Sehr schnell, wirft alle 10 s eine große Wasserbombe.", hp = 90, dps = 0, speed = 24, range = 14, alt = 11, cost = 40000, stage = 5, fly = true, burst = 260 },
        };
        public const int SQUAD_MAX = 4; public const float MON_FIRST = 600, MON_EVERY = 3 * 3600, MON_STAY = 1800, MON_STOP = 22, MON_SLOW = 40;
        public static MonDef MonOf(string pid) => Monsters.FirstOrDefault(m => m.pid == pid);
        public static UnitDef UnitOf(string key) => SquadUnits.FirstOrDefault(u => u.key == key);
        public static bool MonOpen(PState ps) => !Hard && !Tut && MonOf(ps.pid) != null && Gs(ps) >= 3;
        public static bool MonActive(PState ps) => ps.sv.mon != null && ps.sv.mon.on;
        public static double HqCost(PState ps) => Math.Round(12000 * ps.P.diff);
        public static double UnitCost(PState ps, UnitDef u) => Math.Round(u.cost * ps.P.diff * Math.Pow(1.35, ps.sv.squad.Count(x => x.type == u.key)));
        public static float UnitHp(PState ps, UnitDef u) => u.hp * Uv("sqhp", ps);
        public static float UnitDps(PState ps, UnitDef u) => u.dps * Uv("sqdmg", ps);
        public static float UnitSpeed(PState ps, UnitDef u) => u.speed * Uv("sqspd", ps);
        /// <summary>Basis gebremst, solange ein Monster nah ist.</summary>
        public static float MonF(PState ps) => MonActive(ps) && MonDist(ps) < MON_SLOW ? .8f : 1f;
        public static float MonDist(PState ps) => ps.pd.Arc(ps.sv.mon.d, ps.pd.cells[ps.pd.baseCell].c);
        public static event Action<Vector3> OnMonHit, OnMonDown, OnMonSpawn;
        public static event Action<int, Vector3> OnBurst; // Einheit, Ziel – Wasserbombe des Jets

        /* ---------- Kaufen ---------- */
        public static bool BuyHq()
        {
            var ps = Cur; if (!MonOpen(ps)) return Fail(Hard ? "Im Hard Mode gibt es keine Monster" : "Erst ab Basisstufe 3");
            if (ps.sv.sqHq) return Fail("Steht schon"); double c = HqCost(ps); if (S.credits < c) return Fail(Lacks(c));
            S.credits -= c; ps.sv.sqHq = true; Toast("Einsatzzentrale gebaut – kauf jetzt dein erstes Fahrzeug fürs Squad", "good"); return true;
        }
        public static string UnitWhy(PState ps, UnitDef u)
        {
            if (!ps.sv.sqHq) return "Erst die Einsatzzentrale bauen";
            if (Gs(ps) < u.stage) return "Erst Basisstufe " + u.stage;
            if (ps.sv.squad.Count >= SQUAD_MAX) return "Squad voll (" + SQUAD_MAX + ")";
            double c = UnitCost(ps, u); return S.credits < c ? Lacks(c) : "";
        }
        public static bool BuyUnit(string key)
        {
            var ps = Cur; var u = UnitOf(key); if (u == null) return false; string w = UnitWhy(ps, u); if (w != "") return Fail(w);
            S.credits -= UnitCost(ps, u); int id = ps.sv.squad.Count == 0 ? 1 : ps.sv.squad.Max(x => x.id) + 1;
            ps.sv.squad.Add(new SquadSave { id = id, type = key, d = SquadHome(ps, ps.sv.squad.Count), hp = UnitHp(ps, u), mode = "home" });
            Toast(u.name + " steht bereit", "good"); return true;
        }
        /// <summary>Parkplatz je Einheit neben der Einsatzzentrale (die Ansicht meldet deren Platz über SetSquadHome).</summary>
        public static Vector3 SquadHome(PState ps, int slot)
        {
            Vector2 h = ps.sv.sqHomeSet ? ps.sv.sqHome : ps.lay.park + new Vector2(0, -6);
            return ps.pd.PlanDir(h + new Vector2(-2.4f + 3.2f * (slot % 2), -4.2f - 3.4f * (slot / 2)));
        }
        public static void SetSquadHome(PState ps, Vector2 p) { if (ps.sv.sqHomeSet && (ps.sv.sqHome - p).sqrMagnitude < .01f) return; ps.sv.sqHome = p; ps.sv.sqHomeSet = true; }

        /* ---------- Einsatz ---------- */
        public static bool SquadOut(PState ps) => ps.sv.squad.Any(x => x.mode == "go" || x.mode == "fight");
        public static bool StartMission()
        {
            var ps = Cur; if (!MonActive(ps)) return Fail("Gerade ist kein Monster da");
            var ready = ps.sv.squad.Where(x => x.mode == "home" || x.mode == "back").ToList(); if (ready.Count == 0) return Fail(ps.sv.squad.Count == 0 ? "Du hast noch keine Einheiten" : "Alle Einheiten sind in Reparatur");
            foreach (var x in ready) x.mode = "go"; Attend(); Toast("Einsatz! " + ready.Count + (ready.Count == 1 ? " Einheit rückt" : " Einheiten rücken") + " aus", "good"); return true;
        }
        public static void Recall() { var ps = Cur; foreach (var x in ps.sv.squad) if (x.mode == "go" || x.mode == "fight") x.mode = "back"; }

        /* ---------- Simulation (nur live auf dem aktiven Planeten) ---------- */
        static void MonStep(PState ps, float dt)
        {
            if (Offline || ps.pid != S.planet || !MonOpen(ps)) return;
            var m = ps.sv.mon ?? (ps.sv.mon = new MonSave()); var def = MonOf(ps.pid); var pd = ps.pd;
            if (!m.on)
            {
                if (m.next < 0) m.next = MON_FIRST; m.next -= dt;
                if (m.next <= 0) MonSpawn(ps, def);
            }
            else
            {
                m.t += dt; m.hitT = Mathf.Max(0, m.hitT - dt);
                var bc = pd.cells[pd.baseCell].c; float dist = MonDist(ps);
                if (dist > MON_STOP && !ps.sv.squad.Any(x => x.mode == "fight")) m.d = MoveOn(pd, m.d, bc, def.speed * dt); /* bleibt stehen, solange es kämpft */
                m.soilT -= dt; if (m.soilT <= 0) { m.soilT = m.phase > 0 ? 3f : 5f; SoilNear(ps, m.d, 1, 4); }
                /* Monster schlägt zurück: auf die nächste kämpfende Einheit */
                var tgt = ps.sv.squad.Where(x => x.mode == "fight").OrderBy(x => pd.Arc(x.d, m.d)).FirstOrDefault();
                if (tgt != null) { tgt.hp -= def.dps * (m.phase > 0 ? 1.6f : 1f) * dt; if (tgt.hp <= 0) { tgt.hp = 0; tgt.mode = "back"; Toast(UnitOf(tgt.type).name + " beschädigt – fährt zur Reparatur", "bad"); } }
                if (m.phase == 0 && m.hp < m.hp0 * .5f) { m.phase = 1; SoilNear(ps, m.d, 3, 6); Toast(def.name + " wird wütend und wirft Schrott!", "bad"); OnMonHit?.Invoke(m.d); }
                if (m.t > MON_STAY && !SquadOut(ps)) { m.on = false; m.next = MON_EVERY; Toast(def.name + " ist weitergezogen", ""); }
            }
            SquadStep(ps, def, dt);
            if (m.on && m.hp <= 0) MonDefeat(ps, def);
        }
        static void MonSpawn(PState ps, MonDef def)
        {
            var pd = ps.pd; var m = ps.sv.mon; int maxRing = 0; for (int i = 0; i < pd.N; i++) maxRing = Math.Max(maxRing, pd.cells[i].ring);
            int ring = Mathf.Clamp(maxRing / 2, 6, 16);
            var cand = Enumerable.Range(0, pd.N).Where(i => !pd.cells[i].IsBase && !pd.cells[i].Wet && Math.Abs(pd.cells[i].ring - ring) <= 1).ToList();
            if (cand.Count == 0) { m.next = 300; return; }
            m.on = true; m.key = def.key; m.d = pd.cells[cand[UnityEngine.Random.Range(0, cand.Count)]].c.normalized; m.hp0 = m.hp = def.hp; m.t = 0; m.soilT = 5; m.phase = 0; m.hitT = 0;
            Toast(def.name + " nähert sich deiner Basis! Tippe oben auf die Warnung", "bad"); OnMonSpawn?.Invoke(m.d);
        }
        static void MonDefeat(PState ps, MonDef def)
        {
            var m = ps.sv.mon; m.on = false; m.next = MON_EVERY; m.wins++; S.monWins++;
            double cr = Math.Round(20000 * ps.P.diff * (1 + .25 * Math.Min(m.wins - 1, 8))); S.credits += cr; S.lk += 3;
            SoilNear(ps, m.d, 10, 3); /* Trümmerfeld – das putzt du mit dem Flitzer weg */
            foreach (var x in ps.sv.squad) if (x.mode == "go" || x.mode == "fight") x.mode = "back";
            OnMonDown?.Invoke(m.d); Toast(def.name + " besiegt! +" + Fmt(cr) + " Cr · +3 Kristalle · Trümmer putzen nicht vergessen", "good");
        }
        static void SquadStep(PState ps, MonDef def, float dt)
        {
            var pd = ps.pd; var m = ps.sv.mon; int slot = 0;
            foreach (var x in ps.sv.squad)
            {
                var u = UnitOf(x.type); if (u == null) continue; var home = SquadHome(ps, slot++); float sp = UnitSpeed(ps, u), maxHp = UnitHp(ps, u);
                x.cool = Mathf.Max(0, x.cool - dt);
                if ((x.mode == "go" || x.mode == "fight") && (m == null || !m.on)) x.mode = "back";
                switch (x.mode)
                {
                    case "go":
                        if (pd.Arc(x.d, m.d) <= u.range) x.mode = "fight"; else x.d = MoveOn(pd, x.d, m.d, sp * dt, u.range * .9f);
                        break;
                    case "fight":
                        if (pd.Arc(x.d, m.d) > u.range * 1.3f) { x.mode = "go"; break; }
                        if (u.dps > 0) { m.hp -= UnitDps(ps, u) * dt; m.hitT = .25f; }
                        if (u.burst > 0 && x.cool <= 0) { x.cool = 10; m.hp -= u.burst * Uv("sqdmg", ps); m.hitT = .6f; OnBurst?.Invoke(x.id, m.d); }
                        if (u.heal > 0) foreach (var y in ps.sv.squad) if (y != x && y.mode == "fight" && pd.Arc(y.d, x.d) < 14) { var yu = UnitOf(y.type); y.hp = Mathf.Min(UnitHp(ps, yu), y.hp + u.heal * dt); }
                        if (u.fly) x.d = Orbit(pd, x.d, m.d, u.range * .8f, sp * .35f * dt); /* Flieger kreisen ums Monster */
                        break;
                    case "back":
                        if (pd.Arc(x.d, home) < .6f) { x.d = home; x.mode = x.hp < maxHp - .5f ? "repair" : "home"; }
                        else x.d = MoveOn(pd, x.d, home, sp * dt);
                        break;
                    case "repair":
                        x.hp = Mathf.Min(maxHp, x.hp + maxHp / 30f * dt); if (x.hp >= maxHp) x.mode = "home"; /* 30 s bis voll */
                        break;
                    default: x.mode = "home"; x.d = home; x.hp = Mathf.Min(maxHp, x.hp + maxHp / 30f * dt); break;
                }
            }
        }
        /// <summary>Auf dem Großkreis von a Richtung b gehen (m Meter), höchstens bis „keep“ Meter vor b.</summary>
        static Vector3 MoveOn(PlanetData pd, Vector3 a, Vector3 b, float m, float keep = 0)
        {
            float rest = pd.Arc(a, b) - keep; if (rest <= 0) return a; float step = Mathf.Min(m, rest) / pd.R;
            var axis = Vector3.Cross(a, b); if (axis.sqrMagnitude < 1e-10f) return a; return (Quaternion.AngleAxis(step * Mathf.Rad2Deg, axis.normalized) * a).normalized;
        }
        static Vector3 Orbit(PlanetData pd, Vector3 a, Vector3 center, float r, float m)
        {
            a = (Quaternion.AngleAxis(m / Mathf.Max(r, 1) * Mathf.Rad2Deg, center) * a).normalized; float cur = pd.Arc(a, center);
            return cur > r + .5f ? MoveOn(pd, a, center, cur - r) : a;
        }
        /// <summary>n saubere Parzellen nahe d wieder verschmutzen (wie beim Wrack-Ereignis). Nie Basis, Seen oder Bauplätze.</summary>
        static void SoilNear(PState ps, Vector3 d, int n, int within)
        {
            var pd = ps.pd; var near = Enumerable.Range(0, pd.N).Where(i => ps.clean[i] && !pd.cells[i].IsBase && !pd.cells[i].Wet && !ps.sv.rigs.Any(r => r.cell == i) && !ps.sv.outposts.Any(o => o.cell == i))
                .OrderBy(i => pd.Arc(d, pd.cells[i].c)).Take(n * within).OrderBy(_ => UnityEngine.Random.value).Take(n).ToList();
            foreach (int id in near) { ps.clean[id] = false; ps.nClean = Mathf.Max(0, ps.nClean - 1); ps.paid[id] = false; ps.act.Remove(id); ps.dirtyCells.Add(id); }
            foreach (int id in near) { if (IsFront(ps, id)) ps.front.Add(id); foreach (int b in pd.cells[id].nb) { ps.dirtyCells.Add(b); if (ps.front.Contains(b) && !IsFront(ps, b)) ps.front.Remove(b); } }
        }

        /* ---------- Editor-Tests ---------- */
        public static string DevMonster() { var ps = Cur; var def = MonOf(ps.pid); if (def == null) return "kein Monster auf " + ps.P.name; if (ps.sv.mon == null) ps.sv.mon = new MonSave(); MonSpawn(ps, def); return def.name + " erscheint"; }
        public static string DevSquad() { var ps = Cur; ps.sv.sqHq = true; foreach (var k in new[] { "panzer", "panzer", "heli", "jet" }) if (ps.sv.squad.Count < SQUAD_MAX) ps.sv.squad.Add(new SquadSave { id = ps.sv.squad.Count + 1, type = k, d = SquadHome(ps, ps.sv.squad.Count), hp = UnitHp(ps, UnitOf(k)) }); return ps.sv.squad.Count + " Einheiten"; }
        public static string DevMonInfo() { var ps = Cur; var m = ps.sv.mon; return m == null || !m.on ? "kein Monster · nächstes in " + (m == null ? "?" : Mathf.RoundToInt(m.next) + " s") : m.key + " " + Mathf.RoundToInt(m.hp) + "/" + m.hp0 + " · " + Mathf.RoundToInt(MonDist(ps)) + " m · " + string.Join(", ", ps.sv.squad.Select(x => x.type + ":" + x.mode + ":" + Mathf.RoundToInt(x.hp))); }
    }
}
