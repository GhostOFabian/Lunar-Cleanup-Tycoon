// Fabian 02.12.: dein eigenes Fahrzeug („Putzflitzer“) zum Selbstfahren. Nur dieses eine Fahrzeug lässt sich steuern;
// es zählt nicht zum Fahrzeuglimit, braucht keine Station und keine Wartung. Weil beim Fahren das Wischen wegfällt,
// putzt es mit dem Handgerät (gleiche Upgrades, gleicher Behälter), nur breiter und kräftiger. Im Hard Mode gibt es keine Fahrzeuge.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LunarCleanup.Core
{
    public static partial class Game
    {
        public static bool Driving { get; private set; }
        public const float DRIVE_SPEED = 7f, /* 03.12.: etwas ruhiger */ DRIVE_TURN_DEG = 230f, DRIVE_RF = 1.6f, DRIVE_PF = 5f; /* 04.12.: Hand-Saugkraft zählt nicht mehr mit – eigene Grundstärke */ /* 02.12.: Selbstfahren lohnt sich mehr */
        public static float DriveRF = 1, DrivePF = 1, DriveR; /* 03.12. (Fabian): DriveR = fester Bürstenradius des Flitzers in m, unabhängig vom Handgerät */   /* gelten nur während der Fahrzeug-Pinsel wischt (Stroke) */
        public static float DriveV;                     /* aktuelle Geschwindigkeit (m/s, für Räder und Ton) */
        public static Vector2 DevStick; /* Editor-Test */
        public static string DevDriveTurn() { StartDrive(); DevStick = new Vector2(1, .3f); return "fährt nach rechts"; }
        public static string DevDriveStraight() { StartDrive(); DevStick = new Vector2(0, 1); return "fährt geradeaus"; }
        public static string DevDriveHalt() { DevStick = Vector2.zero; return "Halt · Behälter " + HandSum().ToString("0.0") + "/" + HandCap().ToString("0") + " · v " + DriveV.ToString("0.0"); }
        public static string DevDriveDirty()
        {
            var ps = Cur; var pd = ps.pd; CarPose(ps, out var d, out var h); int best = -1; float bd = 9;
            for (int i = 0; i < pd.N; i++) if (Workable(ps, i)) { float a = pd.Arc(d, pd.cells[i].c); if (a < bd) { bd = a; best = i; } }
            if (best < 0)
            {   /* Editor-Test auf fertigen Planeten: ein paar Felder vor dem Fahrzeug wieder verschmutzen (wie ein Wrack-Ereignis) */
                var near = Enumerable.Range(0, pd.N).Where(i => ps.clean[i] && !pd.cells[i].IsBase && !pd.cells[i].Wet).OrderBy(i => pd.Arc(d, pd.cells[i].c)).Take(8).ToList();
                foreach (int id in near) { ps.clean[id] = false; ps.nClean = Mathf.Max(0, ps.nClean - 1); ps.paid[id] = false; ps.act.Remove(id); ps.dirtyCells.Add(id); }
                foreach (int id in near) { if (IsFront(ps, id)) ps.front.Add(id); foreach (int b in pd.cells[id].nb) ps.dirtyCells.Add(b); }
                for (int i = 0; i < pd.N; i++) if (Workable(ps, i)) { float a = pd.Arc(d, pd.cells[i].c); if (a < bd) { bd = a; best = i; } }
                if (best < 0) return "nichts zu putzen (" + near.Count + " verschmutzt)";
            } var to = pd.cells[best].c; var nd = Vector3.Slerp(d, to, .8f).normalized; var nh = (to - nd * Vector3.Dot(to, nd)).normalized; SetCar(ps, nd, nh); StartDrive(); DevStick = new Vector2(0, 1); return "Zelle " + best;
        }
        public static void DevCarUnlock() { GUpg["car"] = 1; }
        public static string DevFly() { GUpg["cfly"] = Lvl("cfly") >= 1 ? 0 : 1; return XL ? "Putzmobil XL an" : "Putzmobil XL aus"; }
        public static string DevCarUp() { var u = GUpg; foreach (var k in new[] { "cspeed", "cpower", "cwidth", "csteer", "ctank" }) u[k] = Mathf.Min(GameData.Up[k].max, Lvl(k) + 4); u["ctrail"] = Mathf.Min(4, Lvl("ctrail") + 1); return "Stufe " + CarTier + " · Gespann +" + Trailers; }
        public static string DevCarReset() { var u = GUpg; foreach (var k in new[] { "cspeed", "cpower", "cwidth", "csteer", "ctank", "ctrail" }) u[k] = 0; return "zurückgesetzt"; }
        public static string DevDriveOut() { DevStick = Vector2.zero; StopDrive(); return "ausgestiegen"; }
        /// <summary>Putzgleiter freigeschaltet (letztes Flitzer-Upgrade auf diesem Planeten): fliegt über Gebäude, schneller und breiter.</summary>
        /// <summary>Fabian 03.12.: Beim Vorbeifahren sammelt der Flitzer alles ein – Beute-Kisten, reife Leuchtkristalle und Schatztruhen (freigeputzt).
        /// Reichweite wächst mit Größe und Begleitfahrzeugen.</summary>
        public static float CollectReach => 3.2f * CarScale + 1.5f * Trailers;
        static void DriveCollect(PState ps, Vector3 d)
        {
            float R = CollectReach; var pd = ps.pd; LootTouch(ps, d, R);
            var cs = ps.sv.crystals; if (cs != null) for (int i = cs.Count - 1; i >= 0; i--) { var c = cs[i]; if (c.g < .35f || pd.Arc(CrystalDir(ps, c), d) > R) continue; GiveCrystals(ps, c, true); cs.RemoveAt(i); }
            if (ps.sv.flags != null) foreach (var f in ps.sv.flags) if (!f.got && ps.clean[f.cell] && pd.Arc(FlagDir(ps, f), d) <= R) CollectFlag(ps, f);
        }
        public static bool Flying => false; /* 03.12. (Fabian): Gleiter war zu krass – die Endstufe fährt jetzt (Putzmobil XL), fliegen gibt es nicht mehr */
        /// <summary>Endstufe „Putzmobil XL“ (früher Putzgleiter, gleicher Spielstand-Schlüssel cfly): größer, Doppelwalze, mehr Druck.</summary>
        public static bool XL => Lvl("cfly") >= 1;
        /// <summary>Fabian 02.12.: Begleitfahrzeuge (0–4; der Gleiter fliegt ohne).</summary>
        public static int Trailers => 0; /* 03.12. (Fabian): keine Begleitfahrzeuge mehr – das Upgrade gibt jetzt Putzbreite (SideBrush) */
        public static float SideBrush => 1 + .1f * Mathf.Clamp(Lvl("ctrail"), 0, 4);
        /// <summary>Platz von Begleiter k (1–4) in Metern: x = zur Seite, y = nach hinten. 2 links, 2 rechts, leicht versetzt – so wird die Spur breiter.</summary>
        public static Vector2 TrailerSlot(int k) { int row = (k + 1) / 2; float side = k % 2 == 1 ? -1 : 1; float s = CarScale; return new Vector2(side * (2.3f * s + 2.1f * (row - 1)), .9f + 1.6f * (row - 1)); }
        /// <summary>Der Flitzer wächst mit seiner Ausbaustufe (bis +36 %) und putzt dadurch breiter.</summary>
        public static float CarScale => 1 + .06f * CarTier + (XL ? .12f : 0); /* 03.12.: war +12 % je Stufe – zu krass */
        /// <summary>Ausbaustufe fürs Aussehen (0–3) aus allen Flitzer-Upgrades.</summary>
        public static int CarTier { get { int n = Lvl("cspeed") + Lvl("cpower") + Lvl("cwidth") + Lvl("csteer") + Lvl("ctank"); return n >= 32 ? 3 : n >= 18 ? 2 : n >= 6 ? 1 : 0; } }
        public const int CAR_STAGE = 3;
        /// <summary>04.12. (Fabian): Flitzer wird ab Basisstufe 3 gekauft. Alte Spielstände, die schon gefahren sind oder Flitzer-Upgrades haben, behalten ihn.</summary>
        public static bool CarOwned => Lvl("car") >= 1 || (S != null && ((S.stats != null && S.stats.driveCells > 0) || (S.done != null && S.done.Count > 0))) || new[] { "cspeed", "cpower", "cwidth", "csteer", "ctank", "ctrail", "cfly" }.Any(k => Lvl(k) > 0);
        public static bool DriveOpen => !Hard && CarOwned;
        /// <summary>Position und Fahrtrichtung des Flitzers auf dem aktuellen Planeten (Einheitsvektoren). Startet neben dem Parkplatz.</summary>
        public static void CarPose(PState ps, out Vector3 d, out Vector3 h)
        {
            var c = ps.sv.car;
            if (c == null || c.Length < 6 || new Vector3(c[0], c[1], c[2]).sqrMagnitude < .5f)
            {
                var pd = ps.pd; Vector2 p = ps.lay.park; d = pd.PlanDir(p + new Vector2(0, -3f));
                var ahead = pd.PlanDir(p + new Vector2(0, -6f)); h = (ahead - d * Vector3.Dot(ahead, d)).normalized; if (h.sqrMagnitude < .5f) h = pd.cells[pd.baseCell].e2;
                ps.sv.car = new[] { d.x, d.y, d.z, h.x, h.y, h.z };
            }
            else { d = new Vector3(c[0], c[1], c[2]).normalized; h = new Vector3(c[3], c[4], c[5]); h = (h - d * Vector3.Dot(h, d)).normalized; }
        }
        static void SetCar(PState ps, Vector3 d, Vector3 h) { ps.sv.car = new[] { d.x, d.y, d.z, h.x, h.y, h.z }; }
        public static bool StartDrive() { if (!DriveOpen) return Fail(Hard ? "Im Hard Mode gibt es keine Fahrzeuge" : "Schalte den Putzflitzer ab Basisstufe " + CAR_STAGE + " unter „Upgrades“ frei"); Driving = true; DriveV = 0; BeginStroke(); Attend(); if (XL && !S.flySeen) { S.flySeen = true; Toast("Dein Putzmobil XL! Größer, mit Doppelwalze und mehr Druck – putzt deutlich schneller", "good"); } if (!S.drvSeen) { S.drvSeen = true; Toast("Dein Putzflitzer! Lenk mit dem Stick links – er putzt mit deinem Handgerät, nur breiter und stärker", "good"); } return true; }
        public static void StopDrive() { Driving = false; DriveV = 0; }
        /// <summary>Fabian 03.12.: Wie tief steckt der Flitzer an dieser Stelle in einem Hindernis (m, ≤ 0 = frei)?
        /// Gebäude (Grundfläche), Bohrtürme, Außenlager und die Einsatzzentrale – plus halbe Fahrzeuglänge.</summary>
        static float Pen(PState ps, Vector3 d)
        {
            var p = ps.pd.PlanLocal(d); float car = 1.3f * CarScale, worst = -999;
            void Chk(Vector2 c, float r) { float pen = r + car - (c - p).magnitude; if (pen > worst) worst = pen; }
            foreach (var kv in ps.lay.pos) { if (!GameData.Bld.ContainsKey(kv.Key) || !ps.bld.Contains(kv.Key)) continue; Chk(kv.Value, GameData.Bld[kv.Key].fp + .3f); }
            foreach (var r in ps.sv.rigs) if (r.cell >= 0 && r.cell < ps.pd.N) Chk(ps.pd.PlanLocal(ps.pd.cells[r.cell].c), 2.6f);
            foreach (var o in ps.sv.outposts) if (o.cell >= 0 && o.cell < ps.pd.N) Chk(ps.pd.PlanLocal(ps.pd.cells[o.cell].c), 4.2f);
            if (ps.sv.sqHq && ps.sv.sqHomeSet) Chk(ps.sv.sqHome, 2.6f);
            return worst;
        }
        static bool Blocked(PState ps, Vector3 d) => Pen(ps, d) > 0;
        /// <summary>Darf der Flitzer von d nach nd? Frei – oder er steckt schon drin und kommt dabei heraus (nie tiefer hinein).</summary>
        static bool CanGo(PState ps, Vector3 d, Vector3 nd) { float pn = Pen(ps, nd); return pn <= 0 || pn < Pen(ps, d) - 1e-4f; }
        static float tutDriveM;
        /// <summary>Ein Bild fahren (Fabian 02.12., 2. Fassung): der Stick zeigt die Richtung auf dem Bildschirm (want, Tangente am Fahrzeug),
        /// mag = wie weit gedrückt. Der Flitzer dreht sich zügig dorthin und fährt los, in engen Kurven etwas langsamer.
        /// An Gebäuden gleitet er seitlich vorbei statt stehen zu bleiben. Liefert die aufgenommene Menge.</summary>
        public static float DriveStep(Vector3 want, float mag, float dt)
        {
            if (!Driving || S == null) return 0; var ps = Cur; var pd = ps.pd; CarPose(ps, out var d, out var h);
            want -= d * Vector3.Dot(want, d); float target = 0;
            if (mag > .12f && want.sqrMagnitude > 1e-6f)
            {
                want.Normalize(); float ang = Vector3.SignedAngle(h, want, d);
                float rate = DRIVE_TURN_DEG * Uv("csteer") * (Flying ? 1.15f : 1) * (Mathf.Abs(DriveV) < 1.5f ? 1.25f : 1f), step = Mathf.Clamp(ang, -rate * dt, rate * dt);
                h = Quaternion.AngleAxis(step, d) * h;
                float align = Mathf.Clamp01((Mathf.Cos(Mathf.Abs(ang - step) * Mathf.Deg2Rad) + .35f) / 1.35f); /* schaut er schon grob hin, fährt er los */
                target = Mathf.Clamp01((mag - .12f) / .75f) * DRIVE_SPEED * Uv("cspeed") * (XL ? 1.08f : 1) * align;
            }
            DriveV = Mathf.MoveTowards(DriveV, target, (target > DriveV ? 11f : 18f) * dt);
            if (DriveV > .01f)
            {
                float stepM = DriveV * dt; Vector3 Move(Vector3 dir) => (Quaternion.AngleAxis(stepM / pd.R * Mathf.Rad2Deg, Vector3.Cross(d, dir)) * d).normalized;
                var nd = Move(h); bool moved = false;
                if (Flying || CanGo(ps, d, nd)) { /* 03.12.: kein Durchfahren mehr, wenn man schon halb drinsteckt */ h = Quaternion.FromToRotation(d, nd) * h; d = nd; moved = true; }
                else foreach (float a in new[] { 35f, -35f, 70f, -70f })   /* an der Gebäudekante entlanggleiten */
                {
                    var dir = Quaternion.AngleAxis(a, d) * h; var nd2 = Move(dir); if (!CanGo(ps, d, nd2)) continue;
                    var q = Quaternion.FromToRotation(d, nd2); h = q * h; d = nd2; DriveV *= Mathf.Pow(.15f, dt); moved = true; break;
                }
                if (!moved) DriveV = 0; else if (Tut) { tutDriveM += stepM; if (tutDriveM > 25) TutSaw("drove"); } /* 03.12.: Tutorial – 25 m fahren reicht, auch wenn nichts mehr schmutzig ist */
            }
            h = (h - d * Vector3.Dot(h, d)).normalized; SetCar(ps, d, h); Attend(); DriveCollect(ps, d);
            if (DriveV < .3f) return 0;
            /* Bürste vorne über die ganze Breite: drei Wischpunkte */
            float wk = Uv("cwidth") * CarScale * SideBrush; var side = Vector3.Cross(d, h).normalized; float br = .9f * wk / pd.R, ahead = (Flying ? 0 : 1.6f) / pd.R, total = 0;
            DriveR = .95f * wk; DrivePF = DRIVE_PF * Uv("cpower") * (XL ? 1.4f : 1); /* 03.12. (Fabian): Radius war mit großem Saugkopf viel zu breit */
            try
            {
                for (int k = -1; k <= 1; k++) { var p = (d + h * ahead + side * br * k).normalized; total += Stroke(p, dt / 3f, out _); FindWipe(p, dt / 3f); }
                for (int t = 1; t <= Trailers; t++) /* Begleiter putzen neben dem Flitzer mit (etwas schmaler) */
                {
                    var sl = TrailerSlot(t); var c = (d - h * (sl.y / pd.R) + side * (sl.x / pd.R)).normalized;
                    for (int k = -1; k <= 1; k += 2) { var p = (c + side * (.55f / pd.R) * k).normalized; total += Stroke(p, dt / 3f, out _); }
                }
            }
            finally { DriveRF = 1; DrivePF = 1; DriveR = 0; }
            if (total > 0) TutSaw("drove");
            return total;
        }
    }
}
