// Fabian 03.12.: zentrales Endlager mit Güterbahn. Eine Ringbahn läuft um die Basis, von jedem Bohrturm führt ein Gleis
// gerade auf den Ring zu. Jeder Turm hat seinen Zug (Lok + Schüttgutwagen), der im Takt der Simulation (RigSave.trT) fährt:
// laden am Turm → über Zubringer und Ring zum Endlager → abkippen → zurück. Das Endlager steht am Ring, Richtung der meisten Türme.
using System.Collections.Generic;
using System.Linq;
using LunarCleanup.Core;
using UnityEngine;

namespace LunarCleanup.Gameplay
{
    public partial class WorldView
    {
        class RigTrain { public RigSave r; public List<Vector2> path = new List<Vector2>(); public List<float> cum = new List<float>(); public RailView rv; public float lastS; }
        Transform endRoot; string endKey; readonly List<RigTrain> rigTrains = new List<RigTrain>(); Material endLamp;

        void UpdateEndlager()
        {
            if (ps == null) return; var sv = ps.sv;
            string key = ps.pid + "|" + sv.endl + "|" + string.Join(",", sv.rigs.Select(x => x.cell)) + "|" + ps.baseVersion;
            if (key != endKey) { endKey = key; BuildEndlager(); }
            if (!endRoot) return;
            foreach (var t in rigTrains) AnimateRigTrain(t);
            if (endLamp) endLamp.SetColor("_EmissionColor", GameData.Hex("#ffbf4d") * (Game.EndSum(ps) > 1 ? 1.2f + .8f * Mathf.Sin(Time.time * 3) : .3f));
        }

        void BuildEndlager()
        {
            if (endRoot) Destroy(endRoot.gameObject); endRoot = null; rigTrains.Clear(); endLamp = null;
            var sv = ps.sv; if (!sv.endl || sv.rigs.Count == 0 || Game.Hard) return;
            endRoot = new GameObject("Endlager und Ringbahn").transform; endRoot.SetParent(baseRoot ? baseRoot.parent : transform, false);
            float rb = BaseRadius() + 4.5f;
            var rigP = sv.rigs.Select(r => (Vector2)pd.PlanLocal(pd.cells[r.cell].c)).Where(p => p.magnitude < 1e3f).ToList();
            Vector2 avg = Vector2.zero; foreach (var p in rigP) avg += p.normalized; float aE = avg.sqrMagnitude > 1e-4f ? Mathf.Atan2(avg.y, avg.x) : 0;
            Vector2 OnRing(float a) => new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rb;
            var steel = MeshKit.Mat(GameData.Hex("#8a93a3"), .85f, .6f); var sleeper = MeshKit.Mat(GameData.Hex("#3b3530"), 0, .2f); var dark = MeshKit.Mat(GameData.Hex("#2b313c"), .3f, .4f);
            var white = MeshKit.Mat(GameData.Hex("#d9dee6"), .35f, .55f); var acc = MeshKit.Mat(ps.P.col0, .3f, .55f); var warn = MeshKit.Mat(GameData.Hex("#ffbf4d"), .3f, .5f); var concrete = MeshKit.Mat(GameData.Hex("#6b7280"), .05f, .25f);
            var ore = MeshKit.Mat(Color.Lerp(GameData.Dirt[ps.P.start].lightC, ps.P.col0, .25f), 0, .15f);
            var sl = new List<CombineInstance>(); var st = new List<CombineInstance>();
            void Track(Vector2 a, Vector2 b)
            {
                float len = (b - a).magnitude; if (len < .05f) return; var dir = (b - a) / len; var side = new Vector2(-dir.y, dir.x);
                Matrix4x4 Tr(Vector2 p, float lift, Vector3 size, float so = 0) { var q = p + side * so; var d = pd.PlanDir(q); return Matrix4x4.TRS(pd.Surf(d, lift), Quaternion.LookRotation(Tangent(q, dir), d), size); }
                for (float s = 0; s <= len; s += .7f) sl.Add(new CombineInstance { mesh = MeshKit.Cube, transform = Tr(Vector2.Lerp(a, b, s / len), .05f, new Vector3(1.6f, .1f, .26f)) });
                foreach (float so in new[] { -RAIL_GAUGE, RAIL_GAUGE }) st.Add(new CombineInstance { mesh = MeshKit.Cube, transform = Tr((a + b) / 2, .16f, new Vector3(.09f, .12f, len + .04f), so) });
            }
            /* Ringbahn um die Basis */
            int segs = Mathf.Max(24, Mathf.CeilToInt(2 * Mathf.PI * rb / 2.5f));
            for (int i = 0; i < segs; i++) Track(OnRing(i * 2 * Mathf.PI / segs), OnRing((i + 1) * 2 * Mathf.PI / segs));
            /* Zubringer je Bohrturm und Zugweg: Turm → Ring → am Ring entlang → Endlager */
            foreach (var r in sv.rigs)
            {
                var P = (Vector2)pd.PlanLocal(pd.cells[r.cell].c); if (P.magnitude > 1e3f) continue;
                float aR = Mathf.Atan2(P.y, P.x); var Q = OnRing(aR); var start = P.magnitude > rb + 6 ? P - P.normalized * 3.2f : Q;
                if ((start - Q).magnitude > .5f) for (float s = 0; s < (start - Q).magnitude; s += 2.5f) Track(Vector2.Lerp(start, Q, s / (start - Q).magnitude), Vector2.Lerp(start, Q, Mathf.Min(1, (s + 2.5f) / (start - Q).magnitude)));
                var t = new RigTrain { r = r }; t.path.Add(start); t.path.Add(Q);
                float da = Mathf.DeltaAngle(aR * Mathf.Rad2Deg, aE * Mathf.Rad2Deg) * Mathf.Deg2Rad; int n = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(da) * rb / 2f));
                for (int k = 1; k <= n; k++) t.path.Add(OnRing(aR + da * k / n));
                float acc0 = 0; t.cum.Add(0); for (int k = 1; k < t.path.Count; k++) { acc0 += (t.path[k] - t.path[k - 1]).magnitude; t.cum.Add(acc0); }
                t.rv = new RailView(); t.rv.train = new GameObject("Güterzug").transform; t.rv.train.SetParent(endRoot, false);
                t.rv.cars.Add(Loco(t.rv, acc, white, dark, warn, steel)); t.rv.cars.Add(Wagon(t.rv, acc, dark, steel, ore));
                rigTrains.Add(t);
            }
            void Merge(List<CombineInstance> l, Material m, string nm)
            {
                if (l.Count == 0) return; var me = new Mesh { name = nm, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; me.CombineMeshes(l.ToArray(), true, true);
                var g = new GameObject(nm); g.transform.SetParent(endRoot, false); g.AddComponent<MeshFilter>().sharedMesh = me; g.AddComponent<MeshRenderer>().sharedMaterial = m;
            }
            Merge(sl, sleeper, "Schwellen"); Merge(st, steel, "Schienen");
            /* Endlager: Bahnsteig, drei große Silos, Kippbrücke über dem Gleis, Warnlampe */
            var E = OnRing(aE); var outD = E.normalized; var tanD = new Vector2(-outD.y, outD.x);
            var dep = new GameObject("Endlager").transform; dep.SetParent(endRoot, false); var dc = E + outD * 4.2f;
            dep.position = pd.Surf(pd.PlanDir(dc), 0); dep.rotation = Quaternion.LookRotation(Tangent(dc, tanD), pd.PlanDir(dc));
            MeshKit.Box(dep, concrete, new Vector3(0, .3f, 0), new Vector3(5.5f, .7f, 9f)); MeshKit.Box(dep, warn, new Vector3(-2.7f, .66f, 0), new Vector3(.08f, .02f, 9f));
            for (int k = 0; k < 3; k++)
            {
                float z = (k - 1) * 2.9f; MeshKit.Cyl(dep, white, new Vector3(1.0f, 2.9f, z), 1.25f, 1.25f, 4.6f, 24); MeshKit.Cyl(dep, acc, new Vector3(1.0f, 5.45f, z), .35f, 1.3f, .6f, 24);
                MeshKit.Cyl(dep, dark, new Vector3(1.0f, .9f, z), 1.35f, 1.4f, .8f, 24); MeshKit.Box(dep, acc, new Vector3(1.0f, 3.4f, z), new Vector3(2.6f, .25f, .25f));
            }
            MeshKit.Box(dep, dark, new Vector3(-4.2f, 2.3f, -2f), new Vector3(.25f, 4.6f, .25f)); MeshKit.Box(dep, dark, new Vector3(-4.2f, 2.3f, 2f), new Vector3(.25f, 4.6f, .25f));
            MeshKit.Box(dep, acc, new Vector3(-2.4f, 4.6f, 0), new Vector3(4f, .4f, 4.6f)); MeshKit.Box(dep, steel, new Vector3(-4.2f, 3.6f, 0), new Vector3(1.2f, 1.2f, 1.2f));
            endLamp = new Material(MeshKit.Glow(GameData.Hex("#ffbf4d"), 1.5f)); MeshKit.Ball(dep, endLamp, new Vector3(-2.4f, 5.0f, 0), .35f);
            foreach (var t in rigTrains) AnimateRigTrain(t);
        }

        Vector2 PathAt(RigTrain t, float s, out Vector2 dir)
        {
            s = Mathf.Clamp(s, 0, t.cum[t.cum.Count - 1]); int i = 1; while (i < t.cum.Count - 1 && t.cum[i] < s) i++;
            var a = t.path[i - 1]; var b = t.path[i]; float seg = Mathf.Max(1e-3f, t.cum[i] - t.cum[i - 1]); dir = (b - a) / seg; return Vector2.Lerp(a, b, (s - t.cum[i - 1]) / seg);
        }

        void AnimateRigTrain(RigTrain t)
        {
            if (!t.rv.train) return; float L = t.cum[t.cum.Count - 1], cyc = Game.TrainCycle(ps, t.r), u = Mathf.Repeat(t.r.trT / Mathf.Max(1, cyc), 1);
            /* Takt: 0–.12 laden am Turm, .12–.45 zum Endlager, .45–.57 abkippen, .57–.9 zurück, .9–1 wieder am Turm */
            float trainLen = LOCO_L + WAG_L + CAR_GAP, s0 = trainLen + .3f, s1 = Mathf.Max(s0, L - .3f), s;
            bool full;
            if (u < .12f) { s = s0; full = u > .06f; }
            else if (u < .45f) { s = Mathf.Lerp(s0, s1, Mathf.SmoothStep(0, 1, (u - .12f) / .33f)); full = true; }
            else if (u < .57f) { s = s1; full = u < .51f; }
            else if (u < .9f) { s = Mathf.Lerp(s1, s0, Mathf.SmoothStep(0, 1, (u - .57f) / .33f)); full = false; }
            else { s = s0; full = false; }
            if (Game.Sum(t.r.buf) < 1 && u < .12f) full = false;
            /* Lok vorn: auf dem Weg zum Endlager zeigt sie nach vorn, auf dem Rückweg fährt der Zug rückwärts (Schubbetrieb) */
            float z = s;
            for (int i = 0; i < t.rv.cars.Count; i++)
            {
                float CL = i == 0 ? LOCO_L : WAG_L; var p = PathAt(t, z - CL / 2, out var dir); var d = pd.PlanDir(p); var c = t.rv.cars[i];
                c.position = pd.Surf(d, .12f); c.rotation = Quaternion.LookRotation(Tangent(p, dir), d); z -= CL + CAR_GAP;
            }
            foreach (var l in t.rv.loads) if (l && l.activeSelf != full) l.SetActive(full);
            float ds = s - t.lastS; t.lastS = s; foreach (var w in t.rv.wheels) if (w) w.Rotate(Vector3.right, ds / .27f * Mathf.Rad2Deg, Space.Self);
        }
    }
}
