// Fabian 03.12.: Schwebebahn statt Ringbahn. Der Bahnhof (Endlager) steht außerhalb der Basis, eine Pumpstation schickt alles
// unterirdisch ins Rohstofflager. Von jedem Bohrturm führt eine eigene gerade Hochbahn-Linie zum Bahnhof (Sternform) – jede Linie
// hat ihre eigene Kabine und ihren eigenen Bahnsteig, so kreuzt sich nichts und keine Kabine fährt in eine andere.
// Die Bahn hängt hoch genug, dass Fahrzeuge und Gebäude darunter passen. Takt und Ladung kommen aus der Simulation (RigSave.trT).
using System.Collections.Generic;
using System.Linq;
using LunarCleanup.Core;
using UnityEngine;

namespace LunarCleanup.Gameplay
{
    public partial class WorldView
    {
        class RigTrain { public RigSave r; public Vector2 a, b; public float len; public Transform cab; public GameObject load; }
        Transform endRoot; string endKey; readonly List<RigTrain> rigTrains = new List<RigTrain>(); Material endLamp;
        const float MONO_H = 11f;

        void UpdateEndlager()
        {
            if (ps == null) return; var sv = ps.sv;
            string key = ps.pid + "|" + sv.endl + "|" + string.Join(",", sv.rigs.Select(x => x.cell)) + "|" + ps.baseVersion;
            if (key != endKey) { endKey = key; BuildEndlager(); }
            if (!endRoot) return;
            foreach (var t in rigTrains) AnimateRigTrain(t);
            if (endLamp) endLamp.SetColor("_EmissionColor", GameData.Hex("#ffbf4d") * (Game.EndSum(ps) > 1 ? 1.2f + .8f * Mathf.Sin(Time.time * 3) : .3f));
        }

        /// <summary>Bahnhof-Position (Plan): außerhalb der Basis, in Richtung der meisten Bohrtürme.</summary>
        Vector2 StationAt(out Vector2 outD)
        {
            float rb = BaseRadius(); Vector2 avg = Vector2.zero;
            foreach (var r in ps.sv.rigs) { var p = (Vector2)pd.PlanLocal(pd.cells[r.cell].c); if (p.magnitude < 1e3f) avg += p.normalized; }
            outD = avg.sqrMagnitude > 1e-4f ? avg.normalized : Vector2.right; return outD * (rb + 9f);
        }

        void BuildEndlager()
        {
            if (endRoot) Destroy(endRoot.gameObject); endRoot = null; rigTrains.Clear(); endLamp = null;
            var sv = ps.sv; if (!sv.endl || sv.rigs.Count == 0 || Game.Hard) return;
            endRoot = new GameObject("Schwebebahn und Endlager").transform; endRoot.SetParent(baseRoot ? baseRoot.parent : transform, false);
            var S = StationAt(out var outD); var tanD = new Vector2(-outD.y, outD.x);
            var steel = MeshKit.Mat(GameData.Hex("#8a93a3"), .85f, .6f); var dark = MeshKit.Mat(GameData.Hex("#2b313c"), .3f, .4f); var white = MeshKit.Mat(GameData.Hex("#d9dee6"), .35f, .55f);
            var acc = MeshKit.Mat(ps.P.col0, .3f, .55f); var warn = MeshKit.Mat(GameData.Hex("#ffbf4d"), .3f, .5f); var concrete = MeshKit.Mat(GameData.Hex("#6b7280"), .05f, .25f);
            var glass = MeshKit.Glow(GameData.Hex("#7fd8ff"), .8f); var ore = MeshKit.Mat(Color.Lerp(GameData.Dirt[ps.P.start].lightC, ps.P.col0, .25f), 0, .15f);
            float rb = BaseRadius();
            /* Linien nach Richtung sortiert → jede bekommt ihren eigenen Bahnsteig nebeneinander, nichts kreuzt sich */
            var rigs = sv.rigs.Select(r => (r, p: (Vector2)pd.PlanLocal(pd.cells[r.cell].c))).Where(x => x.p.magnitude < 1e3f)
                .OrderBy(x => Vector2.SignedAngle(outD, (x.p - S).sqrMagnitude > 1e-3f ? (x.p - S).normalized : outD)).ToList();
            int n = rigs.Count; var beams = new List<CombineInstance>(); var posts = new List<CombineInstance>();
            Matrix4x4 At(Vector2 p, Vector2 fwd, float h, Vector3 size) { var d = pd.PlanDir(p); return Matrix4x4.TRS(pd.Surf(d, h), Quaternion.LookRotation(Tangent(p, fwd), d), size); }
            for (int i = 0; i < n; i++)
            {
                var (r, P) = rigs[i]; var dock = S + tanD * ((i - (n - 1) / 2f) * 3.2f) + outD * 1.5f; var start = P + (dock - P).normalized * 2.8f;
                var t = new RigTrain { r = r, a = start, b = dock }; t.len = (dock - start).magnitude; if (t.len < 2) continue; var dir = (dock - start) / t.len;
                /* Träger (Doppel-T) in Stücken, Stützen alle 7 m – nur außerhalb der Basis und nicht direkt an Gebäuden */
                for (float s = 0; s < t.len; s += 2f) { float l = Mathf.Min(2f, t.len - s); var p = start + dir * (s + l / 2); beams.Add(new CombineInstance { mesh = MeshKit.Cube, transform = At(p, dir, MONO_H, new Vector3(.5f, .35f, l + .02f)) }); }
                for (float s = 0; s <= t.len; s += 7f)
                {
                    var p = start + dir * s; if (p.magnitude < rb + 1.5f) continue;
                    posts.Add(new CombineInstance { mesh = MeshKit.Cube, transform = At(p, dir, MONO_H / 2, new Vector3(.35f, MONO_H, .35f)) });
                    posts.Add(new CombineInstance { mesh = MeshKit.Cube, transform = At(p, dir, MONO_H - .3f, new Vector3(1.6f, .3f, .4f)) });
                    posts.Add(new CombineInstance { mesh = MeshKit.Cube, transform = At(p, dir, .2f, new Vector3(1.0f, .4f, 1.0f)) });
                }
                /* Mast am Bohrturm */
                posts.Add(new CombineInstance { mesh = MeshKit.Cube, transform = At(start, dir, MONO_H / 2, new Vector3(.45f, MONO_H, .45f)) });
                /* Kabine: hängt unter dem Träger, Glasfront, Lampe, Schüttgutladung */
                var cab = new GameObject("Kabine").transform; cab.SetParent(endRoot, false); t.cab = cab;
                MeshKit.Box(cab, steel, new Vector3(0, -.45f, 0), new Vector3(.25f, .6f, .25f));
                MeshKit.Box(cab, acc, new Vector3(0, -1.6f, 0), new Vector3(1.5f, 1.4f, 3.2f)); MeshKit.Box(cab, white, new Vector3(0, -.85f, 0), new Vector3(1.55f, .14f, 3.3f));
                MeshKit.Box(cab, glass, new Vector3(0, -1.45f, 1.62f), new Vector3(1.2f, .7f, .05f)); MeshKit.Box(cab, glass, new Vector3(0, -1.45f, -1.62f), new Vector3(1.2f, .7f, .05f));
                MeshKit.Box(cab, warn, new Vector3(0, -2.32f, 0), new Vector3(1.55f, .06f, 3.25f)); MeshKit.Ball(cab, MeshKit.Glow(GameData.Hex("#fff0c8"), 3f), new Vector3(0, -1.9f, 1.66f), .16f);
                t.load = MeshKit.Box(cab, ore, new Vector3(0, -2.45f, 0), new Vector3(1.2f, .35f, 2.6f));
                rigTrains.Add(t);
            }
            void Merge(List<CombineInstance> l, Material m, string nm)
            {
                if (l.Count == 0) return; var me = new Mesh { name = nm, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; me.CombineMeshes(l.ToArray(), true, true);
                var g = new GameObject(nm); g.transform.SetParent(endRoot, false); g.AddComponent<MeshFilter>().sharedMesh = me; g.AddComponent<MeshRenderer>().sharedMaterial = m;
            }
            Merge(beams, steel, "Träger"); Merge(posts, dark, "Stützen");
            /* Bahnhof: erhöhte Plattform mit Bahnsteigen je Linie, drei Silos, Pumpstation mit Leitung in den Boden */
            var dep = new GameObject("Bahnhof Endlager").transform; dep.SetParent(endRoot, false); var dc = S + outD * 4.5f;
            dep.position = pd.Surf(pd.PlanDir(dc), 0); dep.rotation = Quaternion.LookRotation(Tangent(dc, outD), pd.PlanDir(dc));
            float w = Mathf.Max(6f, n * 3.2f + 2f);
            MeshKit.Box(dep, concrete, new Vector3(0, MONO_H - 2.9f, -3f), new Vector3(w, .4f, 3.2f)); MeshKit.Box(dep, warn, new Vector3(0, MONO_H - 2.68f, -4.55f), new Vector3(w, .04f, .1f));
            foreach (float x in new[] { -w / 2 + .3f, w / 2 - .3f }) MeshKit.Box(dep, dark, new Vector3(x, (MONO_H - 2.9f) / 2, -3f), new Vector3(.5f, MONO_H - 2.9f, .5f));
            for (int k = 0; k < 3; k++)
            {
                float x = (k - 1) * 3.0f; MeshKit.Cyl(dep, white, new Vector3(x, 3.0f, 1.8f), 1.3f, 1.3f, 5.2f, 24); MeshKit.Cyl(dep, acc, new Vector3(x, 5.9f, 1.8f), .35f, 1.35f, .6f, 24);
                MeshKit.Cyl(dep, dark, new Vector3(x, .5f, 1.8f), 1.4f, 1.45f, 1f, 24); MeshKit.Box(dep, steel, new Vector3(x, (MONO_H - 2.9f + 5.6f) / 2, -1.2f), new Vector3(.4f, MONO_H - 2.9f - 5.6f + .4f, .4f));
            }
            var pump = new GameObject("Pumpstation").transform; pump.SetParent(dep, false); pump.localPosition = new Vector3(0, 0, 5.2f);
            MeshKit.Box(pump, white, new Vector3(0, 1.2f, 0), new Vector3(3f, 2.4f, 2.2f)); MeshKit.Box(pump, acc, new Vector3(0, 2.5f, 0), new Vector3(3.2f, .25f, 2.4f));
            MeshKit.Cyl(pump, steel, new Vector3(0, .6f, -1.6f), .35f, .35f, 1.2f, 12, new Vector3(90, 0, 0)); MeshKit.Cyl(pump, dark, new Vector3(0, .05f, -2.4f), .7f, .7f, .1f, 16);
            endLamp = new Material(MeshKit.Glow(GameData.Hex("#ffbf4d"), 1.5f)); MeshKit.Ball(pump, endLamp, new Vector3(1.2f, 2.9f, 0), .3f); MeshKit.Ball(dep, endLamp, new Vector3(0, MONO_H - 1.9f, -4.4f), .3f);
            foreach (var t in rigTrains) AnimateRigTrain(t);
        }

        void AnimateRigTrain(RigTrain t)
        {
            if (!t.cab) return; float cyc = Game.TrainCycle(ps, t.r), u = Mathf.Repeat(t.r.trT / Mathf.Max(1, cyc), 1);
            /* Takt: 0–.12 laden am Turm, .12–.45 zum Bahnhof, .45–.57 abkippen, .57–.9 zurück, .9–1 am Turm */
            float f; bool full;
            if (u < .12f) { f = 0; full = u > .06f; }
            else if (u < .45f) { f = Mathf.SmoothStep(0, 1, (u - .12f) / .33f); full = true; }
            else if (u < .57f) { f = 1; full = u < .51f; }
            else if (u < .9f) { f = 1 - Mathf.SmoothStep(0, 1, (u - .57f) / .33f); full = false; }
            else { f = 0; full = false; }
            if (Game.Sum(t.r.buf) < 1 && u < .12f) full = false;
            float m = Mathf.Lerp(1.8f, t.len - 1.8f, f); var dir = (t.b - t.a) / t.len; var p = t.a + dir * m; var d = pd.PlanDir(p);
            float sway = Mathf.Sin(Time.time * 1.7f + t.r.cell) * (u > .12f && u < .9f ? 3f : 1f);
            t.cab.position = pd.Surf(d, MONO_H - .2f); t.cab.rotation = Quaternion.LookRotation(Tangent(p, dir), d) * Quaternion.Euler(0, 0, sway);
            if (t.load && t.load.activeSelf != full) t.load.SetActive(full);
        }
    }
}
