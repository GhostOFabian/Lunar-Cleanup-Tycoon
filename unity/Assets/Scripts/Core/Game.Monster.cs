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
    [Serializable] public class MonSave { public bool on; public string key = ""; public Vector3 d; public float hp, hp0, t, soilT, hitT, next = -1; public int wins, phase; public List<LootSave> loot = new List<LootSave>(); public Vector3 tgt; /* 03.12.: Wanderziel */ }
    /// <summary>Fabian 02.12.: Beute des Bosses – liegt am Boden, bis du sie einsammelst (mit dem Flitzer drüberfahren oder drüberwischen).</summary>
    [Serializable] public class LootSave { public Vector3 d; public double cr; public float lk; }
    [Serializable] public class SquadSave { public int id; public string type = ""; public Vector3 d; public float hp, cool; public string mode = "home"; }

    public class MonDef { public string pid, key, name, desc; public float hp, dps, speed; public Color col; }
    public class UnitDef { public string key, name, desc; public float hp, dps, speed, range, alt, cost, heal, burst; public int stage; public bool fly; }

    public static partial class Game
    {
        /* ---------- Daten ---------- */
        public static readonly MonDef[] Monsters =
        {
            new MonDef { pid = "moon", key = "moon", name = "Staubdrache", desc = "Schlange aus Mondstaub und Geröll. Sie taucht aus dem Regolith auf, Staubfahnen hängen von den Rückenplatten.", hp = 6000, dps = 7.0f, speed = 0.55f, col = GameData.Hex("#8d8f96") },
            new MonDef { pid = "mars", key = "rostgolem", name = "Rostgolem", desc = "Riese aus verrosteten Rovern und Fels – sein Kern glüht wie ein Hochofen.", hp = 9000, dps = 7.6f, speed = 0.55f, col = GameData.Hex("#8c4d2e") },
            new MonDef { pid = "europa", key = "europa", name = "Eiskrake", desc = "Bricht durch das Eis. Acht Fangarme aus gefrorenem Ozeanwasser, Augen wie Polarlicht.", hp = 9900, dps = 8.1f, speed = 0.55f, col = GameData.Hex("#5d86b8") },
            new MonDef { pid = "titan", key = "titan", name = "Methanschleimer", desc = "Ein schwappender Schleimberg aus flüssigem Methan, Augen auf Stielen, Blasen platzen an der Oberfläche.", hp = 10800, dps = 8.7f, speed = 0.55f, col = GameData.Hex("#c27a28") },
            new MonDef { pid = "io", key = "io", name = "Lavawurm", desc = "Ein Riesenwurm bricht aus einem Lavasee. Zwischen seinen Panzerringen glüht flüssiges Gestein, im Rundmaul drehen sich Zahnreihen.", hp = 11700, dps = 9.2f, speed = 0.55f, col = GameData.Hex("#2a2422") },
            new MonDef { pid = "venus", key = "venus", name = "Schwefelkröte", desc = "Hockt im giftigen Dunst. Auf dem Rücken wachsen Schwefelkristalle, der Kehlsack leuchtet, bevor sie Säure spuckt.", hp = 12600, dps = 9.8f, speed = 0.55f, col = GameData.Hex("#6b7a2e") },
            new MonDef { pid = "ganymed", key = "ganymed", name = "Eispanzerkäfer", desc = "Ein Käfer so groß wie ein Haus, sein Panzer ist uraltes Gletschereis. Mit dem Horn bricht er Krater auf.", hp = 13500, dps = 10.4f, speed = 0.55f, col = GameData.Hex("#2d3446") },
            new MonDef { pid = "enceladus", key = "enceladus", name = "Geysirwal", desc = "Taucht aus dem Eisozean auf. Aus seinen Atemlöchern schießen Fontänen aus Eiskristallen hunderte Meter hoch.", hp = 14400, dps = 10.9f, speed = 0.55f, col = GameData.Hex("#4a6c8c") },
            new MonDef { pid = "triton", key = "triton", name = "Stickstoffspinne", desc = "Stelzt auf acht langen Beinen über die Stickstoffgeysire. Ihr Hinterleib ist mit gefrorenem Reif überzogen.", hp = 15300, dps = 11.5f, speed = 0.55f, col = GameData.Hex("#3a2e3e") },
            new MonDef { pid = "pluto", key = "pluto", name = "Frostmammut", desc = "Uraltes Eis-Mammut aus der Herzebene. Sein Fell ist zu Eisnadeln gefroren, die Stoßzähne sind aus Stickstoffeis.", hp = 16200, dps = 12.0f, speed = 0.55f, col = GameData.Hex("#7a6a5c") },
            new MonDef { pid = "eris", key = "eris", name = "Schattenmotte", desc = "Flattert lautlos durch die ewige Nacht. Die leuchtenden Augenflecken auf den Flügeln locken Fahrzeuge vom Weg ab.", hp = 17100, dps = 12.6f, speed = 0.55f, col = GameData.Hex("#2a2630") },
            new MonDef { pid = "sedna", key = "sedna", name = "Panzerkrabbe", desc = "Rot wie Sedna selbst. Mit ihren Scheren zerkneift sie Bohrtürme wie Strohhalme.", hp = 18000, dps = 13.2f, speed = 0.55f, col = GameData.Hex("#b8341f") },
            new MonDef { pid = "proxima", key = "proxima", name = "Flammenechse", desc = "Sonnt sich im roten Licht ihres Sterns. Die Rückenstacheln speichern Hitze und glühen, wenn sie wütend wird.", hp = 18900, dps = 13.7f, speed = 0.55f, col = GameData.Hex("#4a2e24") },
            new MonDef { pid = "trappist", key = "trappist", name = "Kristallhydra", desc = "Drei Köpfe, ein Körper aus lebendem Kristall. Wächst nach jedem Sieg ein Stück größer nach.", hp = 19800, dps = 14.3f, speed = 0.55f, col = GameData.Hex("#3a3050") },
            new MonDef { pid = "kepler", key = "kepler", name = "Sporentitan", desc = "Ein wandelnder Riesenpilz aus dem Dschungel. Bei jedem Schritt stäuben leuchtende Sporen aus seinem Hut.", hp = 20700, dps = 14.8f, speed = 0.55f, col = GameData.Hex("#8a2e4a") },
            new MonDef { pid = "cancri", key = "cancri", name = "Diamantskorpion", desc = "Lebt auf dem Diamantplaneten. Sein Stachel ist ein einziger, glühender Diamant.", hp = 21600, dps = 15.4f, speed = 0.55f, col = GameData.Hex("#1e2230") },
            new MonDef { pid = "gliese", key = "gliese", name = "Sturmrochen", desc = "Gleitet durch die Gewitterstürme. Über seine Flügel laufen Blitze, sein Schwanz peitscht Staub auf.", hp = 22500, dps = 16.0f, speed = 0.55f, col = GameData.Hex("#2e3a4a") },
            new MonDef { pid = "poltergeist", key = "poltergeist", name = "Geisterkoloss", desc = "Ein schwebender Koloss aus Pulsarlicht und Weltraumschrott. Ketten aus alten Satellitenringen schleifen hinter ihm her.", hp = 23400, dps = 16.5f, speed = 0.55f, col = GameData.Hex("#9fe8d0") },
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
        public static float MonF(PState ps) => MonActive(ps) && MonDist(ps) < MonStop(ps) + 18 ? .8f : 1f;
        /// <summary>02.12.: bleibt vor dem äußersten Gebäude stehen (vorher fest 22 m – stand mitten in großen Basen).</summary>
        public static float MonStop(PState ps) { float r = MON_STOP; foreach (var kv in ps.lay.pos) if (GameData.Bld.ContainsKey(kv.Key) && ps.bld.Contains(kv.Key)) r = Mathf.Max(r, kv.Value.magnitude + GameData.Bld[kv.Key].fp + 9); return r; }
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
        /// <summary>Fabian 03.12.: Zentrale gratis ab Basisstufe 3, und mit jeder Basisstufe kommt eine Einheit dazu (3: Panzer, 4: Helikopter, 5: Jet, Ausbaustufe: zweiter Panzer).</summary>
        static void SquadGrant(PState ps)
        {
            var sv = ps.sv; if (!sv.sqHq) { sv.sqHq = true; if (!Offline && ps.pid == S.planet) Toast("Einsatzzentrale steht bereit – mit jeder Basisstufe bekommst du eine Einheit dazu", "good"); }
            int gs = Gs(ps); string[] gift = { "panzer", "heli", "jet", "panzer" }; int want = Mathf.Clamp(gs - 2 + (sv.exp > 0 && gs >= 5 ? 1 : 0), 0, gift.Length);
            while (sv.sqFree < want && sv.squad.Count < SQUAD_MAX)
            {
                var key = gift[sv.sqFree]; var u = UnitOf(key); sv.sqFree++; int id = sv.squad.Count == 0 ? 1 : sv.squad.Max(x => x.id) + 1;
                sv.squad.Add(new SquadSave { id = id, type = key, d = SquadHome(ps, sv.squad.Count), hp = UnitHp(ps, u), mode = "home" });
                if (!Offline && ps.pid == S.planet) Toast("Neue Einheit fürs Squad: " + u.name, "good");
            }
            if (sv.sqFree < want) sv.sqFree = want; /* Squad schon voll gekauft */
        }
        static void MonStep(PState ps, float dt)
        {
            if (!Hard && !Tut && MonOf(ps.pid) != null && Gs(ps) >= 3) SquadGrant(ps); /* auch offline – die Zentrale ist dann schon da */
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
                bool fighting = ps.sv.squad.Any(x => x.mode == "fight");
                /* Fabian 03.12.: Bosse wandern über den ganzen Planeten – Ziel erreicht → neues Ziel, ab und zu Richtung Basis (nie hinein) */
                if (!fighting)
                {
                    if (m.tgt.sqrMagnitude < .5f || pd.Arc(m.d, m.tgt) < 4f) m.tgt = MonPickTarget(ps);
                    var nd = MoveOn(pd, m.d, m.tgt, def.speed * 2f * dt);
                    if (pd.Arc(nd, bc) < MonStop(ps)) m.tgt = MonPickTarget(ps); else m.d = nd;
                }
                /* 03.12.: Squad rückt von selbst aus, sobald ein Boss da ist und Einheiten bereitstehen */
                if (!SquadOut(ps) && ps.sv.squad.Any(x => x.mode == "home" && x.hp >= UnitHp(ps, UnitOf(x.type)) * .6f)) { foreach (var x in ps.sv.squad.Where(x => x.mode == "home")) x.mode = "go"; Toast("Dein Squad rückt automatisch gegen " + def.name + " aus", "good"); }
                m.soilT -= dt; if (m.soilT <= 0) { m.soilT = m.phase > 0 ? 3f : 5f; SoilNear(ps, m.d, 1, 4); }
                /* Monster schlägt zurück: auf die nächste kämpfende Einheit */
                var tgt = ps.sv.squad.Where(x => x.mode == "fight").OrderBy(x => pd.Arc(x.d, m.d)).FirstOrDefault();
                if (tgt != null) { tgt.hp -= def.dps * (m.phase > 0 ? 1.6f : 1f) * dt; if (tgt.hp <= 0) { tgt.hp = 0; tgt.mode = "back"; Toast(UnitOf(tgt.type).name + " beschädigt – fährt zur Reparatur", "bad"); } }
                if (m.phase == 0 && m.hp < m.hp0 * .5f) { m.phase = 1; SoilNear(ps, m.d, 3, 6); Toast(def.name + " wird wütend und schleudert Dreck!", "bad"); OnMonHit?.Invoke(m.d); }
                if (m.t > MON_STAY && !SquadOut(ps)) { m.on = false; m.next = MON_EVERY; Toast(def.name + " ist weitergezogen", ""); }
            }
            SquadStep(ps, def, dt); LootStep(ps); CarFight(ps, m, dt);
            if (m.on && m.hp <= 0) MonDefeat(ps, def);
        }
        /// <summary>Nächstes Wanderziel: meist irgendwo auf dem Planeten, jedes dritte Mal knapp vor der Basis.</summary>
        static Vector3 MonPickTarget(PState ps)
        {
            var pd = ps.pd; var bc = pd.cells[pd.baseCell].c; float stop = MonStop(ps);
            for (int t = 0; t < 40; t++)
            {
                var c = pd.cells[UnityEngine.Random.Range(0, pd.N)]; if (c.IsBase || c.Wet) continue; float a = pd.Arc(c.c, bc);
                if (a < stop + 2) continue; if (UnityEngine.Random.value < .33f && a > stop + 14) continue; /* öfter in Basisnähe */
                return c.c.normalized;
            }
            return ps.sv.mon.d;
        }
        static void MonSpawn(PState ps, MonDef def)
        {
            var pd = ps.pd; var m = ps.sv.mon; int maxRing = 0; for (int i = 0; i < pd.N; i++) maxRing = Math.Max(maxRing, pd.cells[i].ring);
            int ring = Mathf.Clamp(maxRing / 2, 6, 16);
            var cand = Enumerable.Range(0, pd.N).Where(i => !pd.cells[i].IsBase && !pd.cells[i].Wet && Math.Abs(pd.cells[i].ring - ring) <= 1).ToList();
            if (cand.Count == 0) { m.next = 300; return; }
            m.on = true; m.tgt = Vector3.zero; m.key = def.key; m.d = pd.cells[cand[UnityEngine.Random.Range(0, cand.Count)]].c.normalized; m.hp0 = m.hp = def.hp; m.t = 0; m.soilT = 5; m.phase = 0; m.hitT = 0;
            Toast(def.name + " nähert sich deiner Basis! Tippe oben auf die Warnung", "bad"); OnMonSpawn?.Invoke(m.d);
        }
        static void MonDefeat(PState ps, MonDef def)
        {
            var m = ps.sv.mon; m.on = false; m.next = MON_EVERY; m.wins++; S.monWins++;
            if (m.wins == 1) /* 03.12. (Fabian): besondere Belohnung für den ersten Sieg – Trophäe in der Basis und dauerhaft +10 % Verkaufswert hier */
            {
                Toast("Trophäe: " + def.name + " steht jetzt als Statue in deiner Basis · dauerhaft +10 % Verkaufswert auf " + ps.P.name, "good");
                if (BossesBeaten() == BOSS_SKIN_AT) Toast("Neuer Skin freigeschaltet: Trophäenjäger-Flotte – leg ihn im Shop unter „Skins & Farben“ an", "good");
            }
            double cr = Math.Round(20000 * ps.P.diff * (1 + .25 * Math.Min(m.wins - 1, 8)));
            /* Fabian 02.12.: Beute fällt in Kisten um den Boss herum – 4 × Credits, 2 × Kristalle (3 + 1 je weiterem Sieg, höchstens 8) */
            if (m.loot == null) m.loot = new List<LootSave>(); float lk = Mathf.Min(8, 3 + (m.wins - 1));
            var side = Vector3.Cross(m.d, Vector3.up); if (side.sqrMagnitude < .01f) side = Vector3.Cross(m.d, Vector3.right); side.Normalize(); var fw = Vector3.Cross(side, m.d);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3 + .4f, r = 4.5f + (i % 2) * 2.2f; var dd = (m.d + (side * Mathf.Cos(a) + fw * Mathf.Sin(a)) * (r / ps.pd.R)).normalized;
                m.loot.Add(new LootSave { d = dd, cr = i < 4 ? Math.Round(cr / 4) : 0, lk = i >= 4 ? lk / 2 : 0 });
            }
            SoilNear(ps, m.d, 10, 3); /* Trümmerfeld – das putzt du mit dem Flitzer weg */
            foreach (var x in ps.sv.squad) if (x.mode == "go" || x.mode == "fight") x.mode = "back";
            OnMonDown?.Invoke(m.d); Toast(def.name + " besiegt! Die Beute liegt in 6 Kisten am Boden – fahr mit dem Flitzer drüber oder wisch sie ein", "good");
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
        /* ---------- Beute einsammeln ---------- */
        public static event Action<Vector3> OnLoot;
        /* 03.12. (Fabian): der selbst gesteuerte Flitzer kämpft mit – fährst du nah genug an den Boss, spritzt sein Wasserwerfer automatisch */
        public const float CAR_REACH = 17f; public static bool CarFiring; public static float CarFireT;
        public static float CarDps(PState ps) => 22f * (1 + .12f * Lvl("cpower")) * (XL ? 1.5f : 1f);
        static void CarFight(PState ps, MonSave m, float dt)
        {
            CarFiring = false; if (!Driving || !m.on || ps.pid != S.planet || Hard) return;
            CarPose(ps, out var d, out _); if (ps.pd.Arc(d, m.d) > CAR_REACH) return;
            CarFiring = true; m.hp -= CarDps(ps) * dt; m.hitT = Mathf.Max(m.hitT, .2f); CarFireT += dt;
            if (CarFireT > 0 && CarFireT < dt * 1.5f) Toast("Dein Flitzer spritzt mit – " + Mathf.RoundToInt(CarDps(ps)) + " Schaden pro Sekunde", "good");
        }
        /* 03.12. (Fabian): Boss-Belohnungen */
        public const int BOSS_SKIN_AT = 3;
        public static double BossBonus(PState ps) => ps.sv.mon != null && ps.sv.mon.wins > 0 ? .10 : 0;
        public static int BossesBeaten() => S == null ? 0 : P.Values.Count(p => p.sv.mon != null && p.sv.mon.wins > 0);
        public static int LootLeft(PState ps) => ps.sv.mon?.loot?.Count ?? 0;
        static void LootStep(PState ps) { if (Driving && LootLeft(ps) > 0) { CarPose(ps, out var d, out _); LootTouch(ps, d, 4f + 1.5f * Trailers); } }
        /// <summary>Kisten im Umkreis (m) einsammeln – vom Flitzer und beim Wischen.</summary>
        public static void LootTouch(PState ps, Vector3 d, float radius)
        {
            GiftTouch(ps, d, radius + 1.5f); /* 03.12.: Weihnachtsgeschenk */
            var l = ps.sv.mon?.loot; if (l == null || l.Count == 0) return;
            for (int i = l.Count - 1; i >= 0; i--)
            {
                if (ps.pd.Arc(l[i].d, d) > radius) continue; var x = l[i]; l.RemoveAt(i);
                if (x.cr > 0) Earn(x.cr); if (x.lk > 0) S.lk += x.lk;
                Toast(x.cr > 0 ? "Beute: +" + Fmt(x.cr) + " Cr" : "Beute: +" + Mathf.RoundToInt(x.lk) + " Kristalle", "good"); OnLoot?.Invoke(x.d);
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
        /// <summary>04.12.: Selbsttest – Basisstufe des aktuellen Planeten mindestens n (Bosse ab Stufe 3), Gebäude der Stufen dazu.</summary>
        public static string DevStageAtLeast(int n) { var ps = Cur; if (ps.sv.stage < n) { ps.sv.stage = n; foreach (var id in BuildOrder()) if (GameData.Bld[id].stage <= n && ps.lay.pos.ContainsKey(id) && !ps.bld.Contains(id)) ps.bld.Add(id); ps.baseVersion++; } return ps.pid + " Stufe " + ps.sv.stage; }
        public static string DevMonKill() { var ps = Cur; if (!MonActive(ps)) return "kein Monster"; ps.sv.mon.hp = 0; return "besiegt"; }
        public static string DevLootHere() { var ps = Cur; CarPose(ps, out var d, out _); LootTouch(ps, d, 999); return "eingesammelt"; }
        public static string DevCarToMon() { var ps = Cur; var m = ps.sv.mon; var t = m != null && m.loot != null && m.loot.Count > 0 ? m.loot[0].d : m?.d ?? Vector3.up; var b = ps.pd.cells[ps.pd.baseCell].c; var dd = (t + (b - t).normalized * (10f / ps.pd.R)).normalized; var h = (t - dd * Vector3.Dot(t, dd)).normalized; SetCar(ps, dd, h); StartDrive(); return "Flitzer beim Monster"; }
        public static string DevCarOnLoot() { var ps = Cur; var l = ps.sv.mon?.loot; if (l == null || l.Count == 0) return "keine Beute"; CarPose(ps, out _, out var h); SetCar(ps, l[0].d, h); return "Flitzer auf Kiste · Cr " + Fmt(S.credits); }
        public static string DevRailInfo() { return string.Join(", ", P.Values.Where(x => x.sv.outposts.Count > 0).Select(x => x.pid + ":" + x.sv.outposts.Count)); }
        /// <summary>Flitzer neben das erste Umschlaglager stellen (Gleis von der Basis zur Station).</summary>
        public static string DevCarToRail()
        {
            var ps = Cur; if (ps.sv.outposts.Count == 0) return "kein Außenlager"; var od = ps.pd.cells[ps.sv.outposts[0].cell].c.normalized; var op = ps.pd.PlanLocal(od);
            float rb = 8; foreach (var kv in ps.lay.pos) if (GameData.Bld.ContainsKey(kv.Key)) rb = Mathf.Max(rb, kv.Value.magnitude + GameData.Bld[kv.Key].fp);
            var p = op.normalized * (rb + 14) + new Vector2(-op.normalized.y, op.normalized.x) * 7; var d = ps.pd.PlanDir(p); var t = ps.pd.PlanDir(op.normalized * (rb + 4)); SetCar(ps, d, (t - d * Vector3.Dot(t, d)).normalized); StartDrive(); return "beim Gleis";
        }
        public static string DevMonInfo() { var ps = Cur; var m = ps.sv.mon; return m == null || !m.on ? "kein Monster · nächstes in " + (m == null ? "?" : Mathf.RoundToInt(m.next) + " s") : m.key + " " + Mathf.RoundToInt(m.hp) + "/" + m.hp0 + " · " + Mathf.RoundToInt(MonDist(ps)) + " m · " + string.Join(", ", ps.sv.squad.Select(x => x.type + ":" + x.mode + ":" + Mathf.RoundToInt(x.hp))); }
    }
}
