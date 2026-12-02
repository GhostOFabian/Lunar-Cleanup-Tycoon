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
        public const float DRIVE_SPEED = 7.5f, DRIVE_TURN = 2.4f, DRIVE_RF = 1.6f, DRIVE_PF = 2.4f;
        public static float DriveRF = 1, DrivePF = 1;   /* gelten nur während der Fahrzeug-Pinsel wischt (Stroke) */
        public static float DriveV;                     /* aktuelle Geschwindigkeit (m/s, für Räder und Ton) */
        public static Vector2 DevStick; /* Editor-Test */
        public static string DevDriveTurn() { StartDrive(); DevStick = new Vector2(.5f, 1); return "fährt im Bogen"; }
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
            } var to = pd.cells[best].c; var nd = Vector3.Slerp(d, to, .8f).normalized; var nh = (to - nd * Vector3.Dot(to, nd)).normalized; SetCar(ps, nd, nh); StartDrive(); DevStick = new Vector2(.15f, 1); return "Zelle " + best;
        }
        public static string DevDriveOut() { DevStick = Vector2.zero; StopDrive(); return "ausgestiegen"; }
        public static bool DriveOpen => !Hard && !Tut;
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
        public static bool StartDrive() { if (!DriveOpen) return Fail(Hard ? "Im Hard Mode gibt es keine Fahrzeuge" : "Erst nach dem Tutorial"); Driving = true; DriveV = 0; BeginStroke(); Attend(); if (!S.drvSeen) { S.drvSeen = true; Toast("Dein Putzflitzer! Lenk mit dem Stick links – er putzt mit deinem Handgerät, nur breiter und stärker", "good"); } return true; }
        public static void StopDrive() { Driving = false; DriveV = 0; }
        /// <summary>Steht an dieser Stelle ein Gebäude im Weg? (Grundfläche + 0,8 m)</summary>
        static bool Blocked(PState ps, Vector3 d)
        {
            var p = ps.pd.PlanLocal(d);
            foreach (var kv in ps.lay.pos) { if (!GameData.Bld.ContainsKey(kv.Key) || !ps.bld.Contains(kv.Key)) continue; float r = GameData.Bld[kv.Key].fp + .8f; if ((kv.Value - p).sqrMagnitude < r * r) return true; }
            return false;
        }
        /// <summary>Ein Bild fahren: stick.x lenkt, stick.y gibt Gas (−1 rückwärts … 1 vorwärts). Liefert die aufgenommene Menge.</summary>
        public static float DriveStep(Vector2 stick, float dt)
        {
            if (!Driving || S == null) return 0; var ps = Cur; var pd = ps.pd; CarPose(ps, out var d, out var h);
            float want = Mathf.Clamp(stick.y, -.5f, 1f) * DRIVE_SPEED; DriveV = Mathf.MoveTowards(DriveV, want, (Mathf.Abs(want) > Mathf.Abs(DriveV) ? 9f : 14f) * dt);
            float steer = stick.x * DRIVE_TURN * Mathf.Clamp01(Mathf.Abs(DriveV) / 2f + .35f) * (DriveV < -.1f ? -1 : 1);
            h = Quaternion.AngleAxis(steer * Mathf.Rad2Deg * dt, d) * h;
            if (Mathf.Abs(DriveV) > .01f)
            {
                var axis = Vector3.Cross(d, h); var nd = (Quaternion.AngleAxis(DriveV * dt / pd.R * Mathf.Rad2Deg, axis) * d).normalized;
                if (Blocked(ps, nd) && !Blocked(ps, d)) DriveV = 0; /* an Gebäuden anhalten */
                else { var q = Quaternion.FromToRotation(d, nd); h = q * h; d = nd; }
            }
            h = (h - d * Vector3.Dot(h, d)).normalized; SetCar(ps, d, h); Attend();
            if (Mathf.Abs(DriveV) < .3f && stick.sqrMagnitude < .01f) return 0;
            /* Bürste vorne über die ganze Breite: drei Wischpunkte */
            var side = Vector3.Cross(d, h).normalized; float br = 1.1f / pd.R, ahead = 1.6f / pd.R, total = 0;
            DriveRF = DRIVE_RF; DrivePF = DRIVE_PF;
            try { for (int k = -1; k <= 1; k++) { var p = (d + h * ahead + side * br * k).normalized; total += Stroke(p, dt / 3f, out _); FindWipe(p, dt / 3f); } }
            finally { DriveRF = 1; DrivePF = 1; }
            return total;
        }
    }
}
