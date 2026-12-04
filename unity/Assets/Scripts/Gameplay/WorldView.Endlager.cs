// Fabian 04.12.: Erzkanone statt Schwebebahn. Am Basisrand steht der Fangtrichter (Blender-Modell Kanone/fangtrichter). Jeder Bohrturm
// (nach Kauf des Fangtrichters) und jedes Außenlager hat eine Erzkanone (Kanone/erzkanone), die auf den Trichter zielt und im Takt eine
// leuchtende Erzkapsel (Kanone/erzkapsel) im hohen Bogen hinüberschießt. Die Klappen des Trichters öffnen sich kurz vor dem Einschlag.
// Takt der Bohrturm-Kanonen = Simulation (RigSave.trT, Game.TrainCycle) – ein Schuss je geleerter Ladung. Außenlager-Kanonen schießen,
// solange das Außenlager pumpt (StSave.busy). Dazu: Markierungen für freie und gesperrte Bohrplätze.
using System.Collections.Generic;
using System.Linq;
using LunarCleanup.Core;
using UnityEngine;

namespace LunarCleanup.Gameplay
{
    public partial class WorldView
    {
        class Cannon { public RigSave r; public StSave o; public Transform turret, barrel; public Vector3 muzzle, dir; public Vector3 basePos; public float last, recoil, timer; }
        class OreShot { public Transform t; public Vector3 a, b, up; public float u, dur, h; }
        Transform endRoot, catcher; string endKey; Vector3 catchTop; readonly List<Cannon> cannons = new List<Cannon>(); readonly List<OreShot> oreShots = new List<OreShot>();
        readonly List<(Transform t, Quaternion rest, Vector3 axis)> flaps = new List<(Transform, Quaternion, Vector3)>(); float flapOpen, flapT;
        Vector2 catcherPlan; bool hasCatcher; public static Vector3 DevCatchDir; public static string DevCatchInfo = "-";

        /// <summary>Platz des Fangtrichters (Plan): am Basisrand, wo am meisten Platz ist. Auch die Trophäe weicht ihm aus.</summary>
        float PadClear(Vector2 p)
        {
            var P = ps.plan; var c = (Vector2)P.pad; float H = P.padH + .5f; var u = Game.RunwayDir(P, ps.pid, pd, true); var side = new Vector2(-u.y, u.x);
            float Box(Vector2 q, float hx, float hy) { var a = new Vector2(Mathf.Max(0, Mathf.Abs(q.x) - hx), Mathf.Max(0, Mathf.Abs(q.y) - hy)); return a.magnitude; }
            var d = p - c; float sq = Box(d, H, H);
            float along = Vector2.Dot(d, u) - H - 20f, across = Vector2.Dot(d, side); float lane = Box(new Vector2(along, across), 20f, 4f);
            return Mathf.Min(sq, lane);
        }
        Vector2 CatcherPlan()
        {
            float rb = BaseRadius() + 6.5f; Vector2 best = Vector2.right * rb; float bs = -1;
            for (int i = 0; i < 48; i++)
            {
                float a = i / 48f * Mathf.PI * 2; var p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rb; float md = float.MaxValue;
                foreach (var kv in ps.lay.pos) { float fp = GameData.Bld.ContainsKey(kv.Key) ? GameData.Bld[kv.Key].fp : 2; md = Mathf.Min(md, (kv.Value - p).magnitude - fp); }
                foreach (int c in Game.RigSites(ps.pid)) { var q = (Vector2)pd.PlanLocal(pd.cells[c].c); if (q.magnitude < 1e3f) md = Mathf.Min(md, (q - p).magnitude - 6); }
                /* 04.12. (Fabian: Trichter stand in der Landebahn): Abstand zur U-Bahn und zur An-/Abflugschneise (40 m lang, 4 m zu jeder Seite) */
                if (ps.plan != null && ps.plan.hasPad) md = Mathf.Min(md, PadClear(p) - 5.5f);
                if (md > bs) { bs = md; best = p; }
            }
            return best;
        }

        void UpdateEndlager()
        {
            if (ps == null) return; var sv = ps.sv;
            string key = ps.pid + "|" + sv.endl + "|" + string.Join(",", sv.rigs.Select(x => x.cell)) + "|" + string.Join(",", sv.outposts.Select(x => x.cell)) + "|" + ps.baseVersion + "|" + Game.IsDone(ps.pid) + "|" + sv.stage;
            if (key != endKey) { endKey = key; BuildEndlager(); }
            if (!endRoot) return; float dt = Time.deltaTime;
            foreach (var c in cannons)
            {
                bool fire = false;
                if (c.r != null) { if (c.r.trT < c.last - .5f) fire = true; c.last = c.r.trT; }
                else if (c.o != null) { c.timer += dt; if (c.o.busy && c.timer > 6f) { c.timer = 0; fire = true; } }
                if (fire && hasCatcher) Fire(c);
                if (c.barrel) { c.recoil = Mathf.MoveTowards(c.recoil, 0, dt * 1.5f); c.barrel.position = c.basePos - c.dir * (.5f * c.recoil); }
            }
            /* Kapseln im Flug */
            float soon = 99;
            for (int i = oreShots.Count - 1; i >= 0; i--)
            {
                var s = oreShots[i]; s.u += dt / s.dur; if (s.u >= 1) { if (s.t) Destroy(s.t.gameObject); oreShots.RemoveAt(i); EmitDust(catchTop.normalized, new Color(1f, .8f, .4f), 4); continue; }
                var p = Bez(s, s.u); var p2 = Bez(s, Mathf.Min(1, s.u + .01f)); s.t.position = p; if ((p2 - p).sqrMagnitude > 1e-6f) s.t.rotation = Quaternion.LookRotation(p2 - p, s.up);
                soon = Mathf.Min(soon, (1 - s.u) * s.dur);
            }
            /* Klappen: öffnen kurz vor dem Einschlag, schließen danach langsam */
            float want = soon < 1.4f ? 1 : 0; flapOpen = Mathf.MoveTowards(flapOpen, want, dt * (want > flapOpen ? 2.5f : .8f));
            foreach (var f in flaps) if (f.t) { f.t.localRotation = f.rest; f.t.Rotate(f.axis, -70f * Mathf.SmoothStep(0, 1, flapOpen), Space.World); }
        }

        Vector3 Bez(OreShot s, float u) => Vector3.Lerp(s.a, s.b, u) + s.up * (s.h * 4 * u * (1 - u));

        void Fire(Cannon c)
        {
            var g = LcKit.Has("Kanone/erzkapsel") ? LcKit.Spawn("Kanone/erzkapsel", endRoot, Vector3.zero, 0, ps.P.col0, null, 1f) : null; if (!g) return;
            var t = g.transform; foreach (var r in g.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var tr = g.AddComponent<TrailRenderer>(); tr.time = .9f; tr.minVertexDistance = .3f; tr.alignment = LineAlignment.View; tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tr.widthCurve = new AnimationCurve(new Keyframe(0, .55f), new Keyframe(1, 0)); tr.material = GlowMat(MeshKit.GlowTex(), Color.white);
            var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(new Color(1f, .85f, .45f), 0), new GradientColorKey(new Color(1f, .45f, .2f), 1) }, new[] { new GradientAlphaKey(.9f, 0), new GradientAlphaKey(0, 1) }); tr.colorGradient = gr;
            float dist = (catchTop - c.muzzle).magnitude; var up = ((c.muzzle + catchTop) * .5f).normalized;
            oreShots.Add(new OreShot { t = t, a = c.muzzle, b = catchTop, up = up, u = 0, dur = 2.6f + dist / 45f, h = Mathf.Clamp(dist * .38f, 8f, 140f) });
            c.recoil = 1; EmitDust(c.muzzle.normalized, new Color(1f, .85f, .5f), 3);
        }

        void BuildEndlager()
        {
            if (endRoot) Destroy(endRoot.gameObject); endRoot = null; cannons.Clear(); oreShots.Clear(); flaps.Clear(); catcher = null; hasCatcher = false;
            var sv = ps.sv; if (Game.Hard) return;
            endRoot = new GameObject("Erzkanonen und Fangtrichter").transform; endRoot.SetParent(baseRoot ? baseRoot.parent : transform, false);
            /* Bohrplatz-Markierungen: frei = leuchtender Ring mit Pfosten, gesperrt (höhere Basisstufe) = grauer Ring */
            if (Game.IsDone(ps.pid))
            {
                var open = Game.OpenRigSites(ps); var glow = MeshKit.Glow(GameData.Hex("#ffbf4d"), 1.4f); var grey = MeshKit.Mat(GameData.Hex("#6b7280"), .2f, .3f); var post = MeshKit.Mat(GameData.Hex("#2b313c"), .3f, .4f);
                foreach (int c in Game.RigSites(ps.pid))
                {
                    if (sv.rigs.Any(r => r.cell == c)) continue; var cl = pd.cells[c]; bool isOpen = open.Contains(c);
                    var mk = new GameObject(isOpen ? "Bohrplatz frei" : "Bohrplatz gesperrt").transform; mk.SetParent(endRoot, false); mk.position = pd.Surf(cl.c, .03f); mk.rotation = Quaternion.LookRotation(cl.e1, cl.c);
                    var ring = MeshKit.Part(mk, MeshKit.CylMesh(2.4f, 2.4f, .06f, 32), isOpen ? glow : grey, Vector3.zero, Vector3.one); NoShadow(ring);
                    MeshKit.Part(mk, MeshKit.CylMesh(2.25f, 2.25f, .08f, 32), MeshKit.Mat(GameData.Hex("#1e2228"), 0, .2f), new Vector3(0, .01f, 0), Vector3.one);
                    MeshKit.Box(mk, post, new Vector3(1.9f, .9f, 0), new Vector3(.12f, 1.8f, .12f)); MeshKit.Box(mk, isOpen ? glow : grey, new Vector3(1.9f, 1.9f, 0), new Vector3(.7f, .45f, .06f));
                }
            }
            bool rigCannons = sv.endl && sv.rigs.Count > 0; bool any = rigCannons || sv.outposts.Count > 0; if (!any || !LcKit.Has("Kanone/fangtrichter")) return;
            /* Fangtrichter */
            catcherPlan = CatcherPlan(); var cd = pd.PlanDir(catcherPlan); var cg = LcKit.Spawn("Kanone/fangtrichter", endRoot, Vector3.zero, 0, ps.P.col0, null, 1f);
            if (!cg) return; catcher = cg.transform; catcher.position = pd.Surf(cd, 0); catcher.rotation = Quaternion.LookRotation(Tangent(catcherPlan, -catcherPlan.normalized), cd); hasCatcher = true;
            catchTop = catcher.position + cd * 7.4f; DevCatchDir = cd; DevCatchInfo = ps.pid + " Abstand Landebahn/Schneise " + (ps.plan != null && ps.plan.hasPad ? PadClear(catcherPlan).ToString("0.0") : "-") + " m";
            foreach (var t in cg.GetComponentsInChildren<Transform>())
                if (t.name.StartsWith("Klappe_")) { var rad = Vector3.ProjectOnPlane(t.position - catcher.position, cd).normalized; flaps.Add((t, t.localRotation, Vector3.Cross(cd, rad).normalized)); }
            /* Kanonen */
            if (rigCannons) foreach (var r in sv.rigs) AddCannon(pd.cells[r.cell].c, r, null);
            foreach (var o in sv.outposts) if (o.cell >= 0 && o.cell < pd.N) AddCannon(pd.cells[o.cell].c, null, o);
        }

        void AddCannon(Vector3 site, RigSave r, StSave o)
        {
            if (!LcKit.Has("Kanone/erzkanone")) return;
            /* neben dem Bohrturm/Außenlager, auf der Seite zur Basis */
            var toBase = Vector3.ProjectOnPlane(catchTop.normalized - site.normalized, site).normalized; if (toBase.sqrMagnitude < .1f) toBase = Vector3.ProjectOnPlane(Vector3.up, site).normalized;
            var side = Vector3.Cross(site, toBase).normalized; var pos = (site.normalized * pd.R + toBase * (o != null ? 6.5f : 4.2f) + side * 2.5f).normalized; var up = pos;
            var g = LcKit.Spawn("Kanone/erzkanone", endRoot, Vector3.zero, 0, ps.P.col0, null, o != null ? 1.15f : 1f); if (!g) return;
            g.transform.position = pd.Surf(up, 0); g.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(toBase, up).normalized, up);
            var c = new Cannon { r = r, o = o, last = r != null ? r.trT : 0 };
            foreach (var t in g.GetComponentsInChildren<Transform>()) { if (t.name == "Drehkranz") c.turret = t; else if (t.name == "Lauf") c.barrel = t; }
            if (c.barrel)
            {
                var rend = c.barrel.GetComponentInChildren<Renderer>();
                Vector3 BarrelDir() => rend ? (rend.bounds.center - c.barrel.position).normalized : c.barrel.forward;
                var tgt = Vector3.ProjectOnPlane(catchTop - c.barrel.position, up).normalized;
                for (int k = 0; k < 4; k++)
                {
                    var bd = BarrelDir(); var bh = Vector3.ProjectOnPlane(bd, up).normalized; if (bh.sqrMagnitude < 1e-4f) break;
                    float yaw = Vector3.SignedAngle(bh, tgt, up); (c.turret ? c.turret : c.barrel).Rotate(up, yaw, Space.World);
                    bd = BarrelDir(); bh = Vector3.ProjectOnPlane(bd, up).normalized; float elev = 90 - Vector3.Angle(bd, up); var ax = Vector3.Cross(bh, up).normalized;
                    c.barrel.Rotate(ax, 42 - elev, Space.World);
                }
                c.dir = BarrelDir(); c.basePos = c.barrel.position; float len = rend ? (rend.bounds.center - c.barrel.position).magnitude * 2f : 5f; c.muzzle = c.barrel.position + c.dir * len;
            }
            else { c.dir = up; c.muzzle = g.transform.position + up * 4; }
            cannons.Add(c);
        }
    }
}
