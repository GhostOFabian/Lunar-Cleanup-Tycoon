// Fabian 03.12.: Güterzüge bringen die Rohstoffe der Bohrtürme zu einem zentralen Endlager am Rand der Basis.
// Kauf einmal je Planet (ab dem ersten Bohrturm). Danach fährt zu jedem Bohrturm ein Zug: Er pendelt im Takt (länger bei weiter
// entfernten Türmen), nimmt je Fahrt eine Zugladung mit und kippt sie ins Endlager. Das Endlager füllt das Rohstofflager nach.
// Teil der Simulation (simStep) – läuft live und offline gleich. Fahrzeuge und Drohnen holen bei Bohrtürmen dann nichts mehr ab.
using System;
using UnityEngine;

namespace LunarCleanup.Core
{
    public static partial class Game
    {
        public const float TRAIN_LOAD = 80, END_FEED = 30;
        public static double EndlagerCost(PState ps) => Math.Round(25000 * ps.P.diff);
        public static float EndCap(PState ps) => 2500 + 1500 * Gs(ps);
        public static bool EndlagerOpen(PState ps) => !Hard && ps.sv.rigs.Count > 0;
        public static float EndSum(PState ps) => ps.sv.endBuf == null ? 0 : Sum(ps.sv.endBuf);
        public static bool BuildEndlager()
        {
            var ps = Cur; if (ps.sv.endl) return false; if (Hard) return Fail("Im Hard Mode nicht nötig");
            if (ps.sv.rigs.Count == 0) return Fail("Erst einen Bohrturm bauen"); double c = EndlagerCost(ps); if (S.credits < c) return Fail(Lacks(c));
            S.credits -= c; ps.sv.endl = true; ps.sv.endBuf = new float[NM]; foreach (var r in ps.sv.rigs) r.trT = 0; ps.baseVersion++;
            Toast("Fangtrichter steht – die Erzkanonen schießen jetzt die Rohstoffe aller Bohrtürme zur Basis", "good"); return true;
        }
        /// <summary>Dauer einer Zugrunde (hin, laden, zurück, kippen) in Sekunden – wächst mit der Entfernung zur Basis.</summary>
        public static float TrainCycle(PState ps, RigSave r) => 12f + ps.pd.Arc(ps.pd.cells[r.cell].c, ps.pd.cells[ps.pd.baseCell].c) / 8f; /* 04.12.: Erzkanone – Takt eines Schusses */
        public static float TrainLoad(RigSave r) => TRAIN_LOAD * (1 + .35f * r.lv) * (r.bag ? 1.5f : 1);
        static void EndlagerStep(PState ps, float dt)
        {
            var sv = ps.sv; if (!sv.endl) return; sv.endBuf = Arr(sv.endBuf);
            foreach (var r in sv.rigs)
            {
                float cyc = TrainCycle(ps, r); r.trT += dt; if (r.trT < cyc) continue; r.trT = Mathf.Min(r.trT - cyc, cyc * .5f);
                float b = Sum(r.buf), room = EndCap(ps) - Sum(sv.endBuf), amt = Mathf.Min(b, Mathf.Min(TrainLoad(r), room)); if (amt <= .01f) continue;
                float k = amt / b; for (int m = 0; m < NM; m++) { float x = r.buf[m] * k; r.buf[m] -= x; sv.endBuf[m] += x; }
            }
            float free = RohCap(ps) - RohSum(ps), e = Sum(sv.endBuf);
            if (free > .01f && e > .01f) { float amt = Mathf.Min(free, Mathf.Min(e, END_FEED * dt)), k = amt / e; for (int m = 0; m < NM; m++) { float x = sv.endBuf[m] * k; sv.endBuf[m] -= x; sv.roh[m] += x; } }
        }
    }
}
