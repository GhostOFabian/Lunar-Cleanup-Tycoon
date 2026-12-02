// Fabian 02.12.: Güterbahn statt Pipeline. Jedes Außenlager (Bohrstation) bekommt ein Gleis zu einem kleinen Umschlaglager
// am Rand der Basis. Ein Zug (Lok + 2 Schüttgutwagen) pendelt, solange die Station fördert: beladen an der Bohrstation,
// entladen am Umschlaglager. Rein optisch – die Menge bleibt dieselbe wie vorher (Game.OutpostStep).
// Aufgeräumt: ein gerades Gleis je Station, das Umschlaglager steht außerhalb der Gebäude in Richtung der Station.
using System.Collections.Generic;
using System.Linq;
using LunarCleanup.Core;
using UnityEngine;

namespace LunarCleanup.Gameplay
{
    public partial class WorldView
    {
        class RailView { public StSave o; public Vector2 a, b; public float len, s, t; public int phase; public bool full; public Transform train; public List<Transform> cars = new List<Transform>(); public List<GameObject> loads = new List<GameObject>(); public List<Transform> wheels = new List<Transform>(); public Material lamp; }
        readonly List<RailView> rails = new List<RailView>();
        const float RAIL_GAUGE = .55f, LOCO_L = 3.2f, WAG_L = 3.0f, CAR_GAP = .35f;

        /// <summary>Basisradius in Plan-Koordinaten: äußerster Rand aller Gebäude.</summary>
        float BaseRadius()
        {
            float r = 8; foreach (var kv in ps.lay.pos) if (GameData.Bld.ContainsKey(kv.Key)) r = Mathf.Max(r, kv.Value.magnitude + GameData.Bld[kv.Key].fp);
            return r;
        }

        /// <summary>Gleis, Umschlaglager und Zug für ein gebautes Außenlager.</summary>
        void BuildRail(StSave o, Vector3 outDir)
        {
            var op = pd.PlanLocal(outDir); float od = op.magnitude; if (od < 1e-3f || od > 1e3f) return;
            var dir = op / od; float rb = BaseRadius() + 4.5f; if (od - 4.6f - rb < 8) return; /* zu nah – kein Platz für ein Gleis */
            var side = new Vector2(-dir.y, dir.x);
            var rv = new RailView { o = o, a = dir * (rb - 3.5f), b = dir * (od - 4.6f) }; rv.len = (rv.b - rv.a).magnitude; rv.s = 2.2f;
            var root = new GameObject("Güterbahn").transform; root.SetParent(baseRoot, false);
            var steel = MeshKit.Mat(GameData.Hex("#8a93a3"), .85f, .6f); var sleeper = MeshKit.Mat(GameData.Hex("#3b3530"), 0, .2f); var dark = MeshKit.Mat(GameData.Hex("#2b313c"), .3f, .4f);
            var white = MeshKit.Mat(GameData.Hex("#d9dee6"), .35f, .55f); var acc = MeshKit.Mat(ps.P.col0, .3f, .55f); var warn = MeshKit.Mat(GameData.Hex("#ffbf4d"), .3f, .5f);
            var concrete = MeshKit.Mat(GameData.Hex("#6b7280"), .05f, .25f);

            /* Gleis: Schwellen + zwei Schienen als ein Mesh */
            var ci = new List<CombineInstance>(); var rails2 = new List<CombineInstance>();
            Matrix4x4 Tr(Vector2 p, Vector2 fwd, float lift, Vector3 size, float sideOff = 0)
            {
                var q = p + side * sideOff; var d = pd.PlanDir(q); var ahead = pd.PlanDir(q + fwd * .5f); var tan = (ahead - d * Vector3.Dot(ahead, d)).normalized;
                return Matrix4x4.TRS(pd.Surf(d, lift), Quaternion.LookRotation(tan, d), size);
            }
            for (float s = 0; s <= rv.len; s += .7f) ci.Add(new CombineInstance { mesh = MeshKit.Cube, transform = Tr(Vector2.Lerp(rv.a, rv.b, s / rv.len), dir, .05f, new Vector3(1.6f, .1f, .26f)) });
            for (float s = 0; s < rv.len; s += 1f)
            {
                float l = Mathf.Min(1f, rv.len - s); var p = Vector2.Lerp(rv.a, rv.b, (s + l / 2) / rv.len);
                foreach (float so in new[] { -RAIL_GAUGE, RAIL_GAUGE }) rails2.Add(new CombineInstance { mesh = MeshKit.Cube, transform = Tr(p, dir, .16f, new Vector3(.09f, .12f, l + .02f), so) });
            }
            void Merge(List<CombineInstance> l, Material m, string n)
            {
                var me = new Mesh { name = n, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; me.CombineMeshes(l.ToArray(), true, true);
                var g = new GameObject(n); g.transform.SetParent(root, false); g.AddComponent<MeshFilter>().sharedMesh = me; g.AddComponent<MeshRenderer>().sharedMaterial = m;
            }
            Merge(ci, sleeper, "Schwellen"); Merge(rails2, steel, "Schienen");

            /* Prellböcke an beiden Enden */
            foreach (var (p, f) in new[] { (rv.a, -dir), (rv.b, dir) })
            {
                var pb = new GameObject("Prellbock").transform; pb.SetParent(root, false); pb.position = pd.Surf(pd.PlanDir(p + f * .4f), 0); pb.rotation = Quaternion.LookRotation(Tangent(p, f), pd.PlanDir(p));
                MeshKit.Box(pb, dark, new Vector3(0, .45f, 0), new Vector3(1.6f, .9f, .4f)); MeshKit.Box(pb, warn, new Vector3(0, .75f, -.22f), new Vector3(1.5f, .22f, .06f));
            }

            /* Umschlaglager: Bahnsteig, zwei Silos, Verladebrücke über dem Gleis, Lampe */
            var depot = new GameObject("Umschlaglager").transform; depot.SetParent(root, false); var dc = rv.a + dir * 4.2f;
            depot.position = pd.Surf(pd.PlanDir(dc), 0); depot.rotation = Quaternion.LookRotation(Tangent(dc, dir), pd.PlanDir(dc));
            MeshKit.Box(depot, concrete, new Vector3(2.1f, .3f, 0), new Vector3(2.0f, .7f, 7f)); MeshKit.Box(depot, warn, new Vector3(1.14f, .66f, 0), new Vector3(.08f, .02f, 7f));
            for (int k = 0; k < 2; k++)
            {
                float z = k == 0 ? -1.6f : 1.6f; MeshKit.Cyl(depot, white, new Vector3(3.9f, 2.1f, z), .95f, .95f, 3.4f, 24); MeshKit.Cyl(depot, acc, new Vector3(3.9f, 4.0f, z), .3f, 1.0f, .5f, 24);
                MeshKit.Cyl(depot, dark, new Vector3(3.9f, .35f, z), 1.05f, 1.1f, .7f, 24);
                for (int i = 0; i < 4; i++) MeshKit.Box(depot, dark, new Vector3(3.9f + (i % 2 == 0 ? -.8f : .8f), .5f, z + (i < 2 ? -.8f : .8f)), new Vector3(.12f, 1f, .12f));
            }
            /* Verladebrücke: zwei Stützen, Träger und Schüttrohr über dem Gleis */
            MeshKit.Box(depot, dark, new Vector3(-1.4f, 2.0f, 0), new Vector3(.22f, 4f, .22f)); MeshKit.Box(depot, dark, new Vector3(2.9f, 2.0f, 0), new Vector3(.22f, 4f, .22f));
            MeshKit.Box(depot, acc, new Vector3(.75f, 4.05f, 0), new Vector3(4.6f, .35f, .5f)); MeshKit.Box(depot, steel, new Vector3(0, 3.3f, 0), new Vector3(.9f, 1.1f, .9f)); MeshKit.Cyl(depot, steel, new Vector3(0, 2.55f, 0), .18f, .3f, .5f, 12);
            rv.lamp = new Material(MeshKit.Glow(GameData.Hex("#6ff2d2"), 1.5f)); MeshKit.Ball(depot, rv.lamp, new Vector3(2.9f, 4.15f, 0), .3f);

            /* Zug: Lok + 2 Schüttgutwagen (Lok vorn, Richtung Bohrstation) */
            rv.train = new GameObject("Zug").transform; rv.train.SetParent(root, false);
            var ore = MeshKit.Mat(Color.Lerp(GameData.Dirt[ps.P.start].lightC, ps.P.col0, .25f), 0, .15f);
            rv.cars.Add(Loco(rv, acc, white, dark, warn, steel));
            for (int k = 0; k < 2; k++) rv.cars.Add(Wagon(rv, acc, dark, steel, ore));
            rails.Add(rv); PlaceTrain(rv);
        }

        Vector3 Tangent(Vector2 p, Vector2 f) { var d = pd.PlanDir(p); var a = pd.PlanDir(p + f * .5f); return (a - d * Vector3.Dot(a, d)).normalized; }

        void Wheels(RailView rv, Transform car, Material steel, float[] zs)
        {
            foreach (float z in zs) foreach (float x in new[] { -RAIL_GAUGE, RAIL_GAUGE })
                {
                    var w = MeshKit.Cyl(car, steel, new Vector3(x, .3f, z), .27f, .27f, .12f, 14, new Vector3(0, 0, 90)).transform;
                    var piv = new GameObject("Rad").transform; piv.SetParent(car, false); piv.localPosition = w.localPosition; w.SetParent(piv, true); rv.wheels.Add(piv);
                }
        }
        Transform Loco(RailView rv, Material acc, Material white, Material dark, Material warn, Material steel)
        {
            var t = new GameObject("Lok").transform; t.SetParent(rv.train, false);
            MeshKit.Box(t, dark, new Vector3(0, .55f, 0), new Vector3(1.5f, .3f, LOCO_L));                 // Rahmen
            MeshKit.Box(t, acc, new Vector3(0, 1.15f, .45f), new Vector3(1.15f, .95f, 2.1f));              // Maschinenraum
            MeshKit.Box(t, white, new Vector3(0, 1.45f, -.95f), new Vector3(1.4f, 1.55f, 1.15f));          // Führerstand
            MeshKit.Box(t, dark, new Vector3(0, 2.27f, -.95f), new Vector3(1.5f, .1f, 1.25f));             // Dach
            var glass = MeshKit.Glow(GameData.Hex("#7fd8ff"), .6f);
            MeshKit.Box(t, glass, new Vector3(0, 1.75f, -.36f), new Vector3(1.15f, .5f, .04f)); MeshKit.Box(t, glass, new Vector3(.71f, 1.75f, -.95f), new Vector3(.04f, .5f, .8f)); MeshKit.Box(t, glass, new Vector3(-.71f, 1.75f, -.95f), new Vector3(.04f, .5f, .8f));
            MeshKit.Box(t, warn, new Vector3(0, .55f, LOCO_L / 2 + .02f), new Vector3(1.5f, .28f, .04f));   // Warnstreifen vorn
            MeshKit.Ball(t, MeshKit.Glow(GameData.Hex("#fff0c8"), 4f), new Vector3(0, 1.3f, 1.52f), .22f); // Scheinwerfer
            for (int i = 0; i < 3; i++) MeshKit.Box(t, dark, new Vector3(0, 1.64f, .0f + i * .45f), new Vector3(.9f, .04f, .25f)); // Lüftergitter
            MeshKit.Cyl(t, steel, new Vector3(.3f, 1.85f, .9f), .1f, .12f, .45f, 10);                      // Auspuff
            Wheels(rv, t, steel, new[] { -1.0f, 1.0f }); return t;
        }
        Transform Wagon(RailView rv, Material acc, Material dark, Material steel, Material ore)
        {
            var t = new GameObject("Wagen").transform; t.SetParent(rv.train, false);
            MeshKit.Box(t, dark, new Vector3(0, .55f, 0), new Vector3(1.45f, .25f, WAG_L));
            MeshKit.Box(t, steel, new Vector3(0, 1.0f, 0), new Vector3(1.4f, .7f, WAG_L - .3f));           // Trichter unten
            MeshKit.Box(t, acc, new Vector3(.72f, 1.45f, 0), new Vector3(.06f, .6f, WAG_L - .2f)); MeshKit.Box(t, acc, new Vector3(-.72f, 1.45f, 0), new Vector3(.06f, .6f, WAG_L - .2f));
            MeshKit.Box(t, acc, new Vector3(0, 1.45f, WAG_L / 2 - .12f), new Vector3(1.5f, .6f, .06f)); MeshKit.Box(t, acc, new Vector3(0, 1.45f, -WAG_L / 2 + .12f), new Vector3(1.5f, .6f, .06f));
            for (int i = -1; i <= 1; i++) MeshKit.Box(t, dark, new Vector3(.76f, 1.45f, i * .9f), new Vector3(.05f, .6f, .08f));
            var load = MeshKit.Box(t, ore, new Vector3(0, 1.62f, 0), new Vector3(1.38f, .3f, WAG_L - .35f)); rv.loads.Add(load);
            MeshKit.Ball(t, ore, new Vector3(0, 1.72f, 0), .9f).transform.SetParent(load.transform, true);
            Wheels(rv, t, steel, new[] { -.9f, .9f }); return t;
        }

        /// <summary>Zug auf das Gleis setzen: s = Position der Lok-Spitze vom Depot-Ende aus.</summary>
        void PlaceTrain(RailView rv)
        {
            float z = rv.s; var dir = (rv.b - rv.a).normalized;
            for (int i = 0; i < rv.cars.Count; i++)
            {
                float L = i == 0 ? LOCO_L : WAG_L; float mid = z - L / 2;
                var p = rv.a + dir * mid; var d = pd.PlanDir(p); var c = rv.cars[i];
                c.position = pd.Surf(d, .12f); c.rotation = Quaternion.LookRotation(Tangent(p, dir), d);
                z -= L + CAR_GAP;
            }
        }

        void AnimateRails()
        {
            foreach (var rv in rails)
            {
                if (!rv.train) continue; var o = rv.o;
                bool work = o.busy || (o.buf != null && o.buf.Any(x => x > .01f));
                float home = LOCO_L + 2 * (WAG_L + CAR_GAP) + .6f, far = rv.len - .6f, before = rv.s;
                float T = Mathf.Max(4f, (far - home) / 6.5f); rv.t += Time.deltaTime;
                switch (rv.phase)
                {
                    case 0: rv.s = home; if (rv.t > 3f && work) { rv.phase = 1; rv.t = 0; } break;                       // am Umschlaglager: entladen / warten
                    case 1: rv.s = Mathf.Lerp(home, far, Mathf.SmoothStep(0, 1, rv.t / T)); if (rv.t >= T) { rv.phase = 2; rv.t = 0; } break; // fährt leer zur Bohrstation
                    case 2: rv.s = far; if (rv.t > 3.5f) { rv.phase = 3; rv.t = 0; } break;                             // beladen
                    case 3: rv.s = Mathf.Lerp(far, home, Mathf.SmoothStep(0, 1, rv.t / T)); if (rv.t >= T) { rv.phase = 0; rv.t = 0; } break; // fährt voll zurück
                }
                if (rv.phase == 2 && rv.t > 1.2f) rv.full = true; if (rv.phase == 0 && rv.t > 1.5f) rv.full = false; bool full = rv.full;
                foreach (var l in rv.loads) if (l && l.activeSelf != full) l.SetActive(full);
                PlaceTrain(rv); float ds = rv.s - before;
                foreach (var w in rv.wheels) if (w) w.Rotate(Vector3.right, ds / .27f * Mathf.Rad2Deg, Space.Self);
                if (rv.lamp) rv.lamp.SetColor("_EmissionColor", GameData.Hex("#6ff2d2") * (rv.phase == 0 && rv.t < 3f && work ? 1.2f + 1.2f * Mathf.Sin(Time.time * 6) : work ? .8f : .25f));
            }
        }
    }
}
