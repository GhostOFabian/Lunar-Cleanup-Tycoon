// Fabian 02.12.: Planetenmonster und Einsatz-Squad in der Welt (Comic-Stil).
// Monster stapft (Beine/Arme schwingen, Kopf wackelt), schlägt im Kampf um sich, spritzt beim Treffer Wasser und Schrott.
// Squad: Panzer drehen den Turm zum Monster, Helikopter und Jet fliegen (Rotoren drehen), Wasserstrahlen als Bogen.
// Einsatzzentrale steht frei neben der Basis (wie Schild und Raketenbatterie) und meldet ihren Platz an die Spiellogik.
using System.Collections.Generic;
using System.Linq;
using LunarCleanup.Core;
using UnityEngine;

namespace LunarCleanup.Gameplay
{
    public partial class WorldView
    {
        Transform monRoot; string monFor; GameObject hqGo; bool monHooked;
        Transform monBody, monHead, monArm0, monArm1, monLeg0, monLeg1; float monPhase, monPunch; Vector3 monLast;
        readonly Dictionary<Transform, Quaternion> hinge0 = new Dictionary<Transform, Quaternion>();
        class UnitView { public Transform root, turret, rotor, tail; public List<Transform> wheels = new List<Transform>(); public LineRenderer jet; public Vector3 last, fwd; public float alt; }
        readonly Dictionary<int, UnitView> unitViews = new Dictionary<int, UnitView>();
        static readonly Color WaterC = new Color(.62f, .86f, 1f), JunkC = new Color(.55f, .34f, .2f);

        void UpdateMonster()
        {
            if (ps == null) return;
            if (!monHooked)
            {
                monHooked = true;
                Game.OnMonDown += d => { if (!this || ps == null) return; EmitDust(d, JunkC, 70); EmitDust(d, WaterC, 40); Shake = Mathf.Max(Shake, .7f); };
                Game.OnMonHit += d => { if (!this || ps == null) return; EmitDust(d, JunkC, 30); Shake = Mathf.Max(Shake, .35f); };
                Game.OnMonSpawn += d => { if (!this || ps == null) return; EmitDust(d, JunkC, 50); };
                Game.OnLoot += d => { if (!this || ps == null) return; EmitDust(d, new Color(1f, .85f, .4f), 30); };
                Game.OnBurst += (id, d) => { if (!this || ps == null) return; EmitDust(d, WaterC, 45); Shake = Mathf.Max(Shake, .25f); };
            }
            if (!monRoot || monFor != ps.pid) { if (monRoot) Destroy(monRoot.gameObject); monRoot = New("Monster und Squad"); monFor = ps.pid; hqGo = null; monBody = null; unitViews.Clear(); hinge0.Clear(); }
            bool open = Game.MonOpen(ps);
            /* Einsatzzentrale */
            if (open && ps.sv.sqHq && !hqGo && LcKit.Has("Einsatz/zentrale"))
            {
                var avoid = new List<Vector2>(); if (shieldGo) avoid.Add(shieldAt); if (flakGo) avoid.Add(flakAt);
                var sp = FreeSpot(ps.lay.park + new Vector2(0, -10), avoid.ToArray());
                if (sp.HasValue) { hqGo = LcKit.Spawn("Einsatz/zentrale", monRoot, Vector3.zero, 0, ps.P.col0); var d = pd.PlanDir(sp.Value); hqGo.transform.position = pd.Surf(d, 0); hqGo.transform.rotation = PlanRot(d, 0) * hqGo.transform.localRotation; Game.SetSquadHome(ps, sp.Value); }
            }
            if (!open || !ps.sv.sqHq) { if (hqGo) { Destroy(hqGo); hqGo = null; } }
            /* Monster */
            var m = ps.sv.mon; bool on = open && m != null && m.on;
            if (on && !monBody) SpawnMonster(m);
            if (!on && monBody) { Destroy(monBody.gameObject); monBody = null; }
            if (monBody) AnimateMonster(m);
            SyncSquad(m, on); SyncLoot(m);
        }
        /* Fabian 02.12.: Beutekisten – golden, leuchtend, drehen und wippen */
        readonly List<GameObject> lootGos = new List<GameObject>(); int lootSeen = -1;
        void SyncLoot(MonSave m)
        {
            int n = m?.loot?.Count ?? 0;
            if (n != lootSeen || lootGos.Count != n)
            {
                foreach (var g in lootGos) if (g) Destroy(g); lootGos.Clear(); lootSeen = n;
                var gold = MeshKit.Mat(GameData.Hex("#e3b341"), .85f, .7f, GameData.Hex("#e3b341") * .35f); var mint = MeshKit.Mat(GameData.Hex("#6ff2d2"), .2f, .8f, GameData.Hex("#6ff2d2") * 1.2f); var dark = MeshKit.Mat(new Color(.15f, .16f, .2f), .6f, .5f);
                for (int i = 0; i < n; i++)
                {
                    var l = m.loot[i]; var root = new GameObject("Beute").transform; root.SetParent(monRoot, false); root.position = pd.Surf(l.d, .1f); root.rotation = PlanRot(l.d, i * 40);
                    var box = new GameObject("Kiste").transform; box.SetParent(root, false); box.localPosition = new Vector3(0, .9f, 0);
                    MeshKit.Part(box, MeshKit.Cube, l.lk > 0 ? mint : gold, Vector3.zero, new Vector3(1.1f, .8f, .8f)); MeshKit.Part(box, MeshKit.Cube, dark, new Vector3(0, .42f, 0), new Vector3(1.15f, .1f, .85f));
                    MeshKit.Part(box, MeshKit.Cube, dark, Vector3.zero, new Vector3(.12f, .82f, .82f));
                    var beam = MeshKit.Part(root, MeshKit.CylMesh(.35f, .35f, 6f, 12), MeshKit.Unlit(new Color(l.lk > 0 ? .43f : .9f, l.lk > 0 ? .95f : .75f, l.lk > 0 ? .82f : .3f, .18f), true), new Vector3(0, 3f, 0), Vector3.one); NoShadow(beam);
                    lootGos.Add(root.gameObject);
                }
            }
            for (int i = 0; i < lootGos.Count; i++) { var b = lootGos[i] ? lootGos[i].transform.Find("Kiste") : null; if (b) { b.localPosition = new Vector3(0, .9f + .25f * Mathf.Sin(Time.time * 2 + i), 0); b.localRotation = Quaternion.Euler(0, Time.time * 40 + i * 60, 0); } }
        }

        void SpawnMonster(MonSave m)
        {
            var def = Game.MonOf(ps.pid); string path = "Monster/" + m.key; if (def == null || !LcKit.Has(path)) return;
            monBody = new GameObject(def.name).transform; monBody.SetParent(monRoot, false);
            var g = LcKit.Spawn(path, monBody, Vector3.zero, 180, def.col, null, 1f); /* Modell ist schon 10 m groß (bosse.py) */ hinge0.Clear();
            monHead = Hinge(monBody, "_Kopf", -1); monArm0 = Hinge(monBody, "_Arm_0", 1); monArm1 = Hinge(monBody, "_Arm_1", 1); monLeg0 = Hinge(monBody, "_Bein_0", 1); monLeg1 = Hinge(monBody, "_Bein_1", 1);
            monLast = pd.Surf(m.d); monBody.position = monLast; monPhase = 0;
        }
        /// <summary>Gelenk für ein Modellteil (OBJ hat keine Drehpunkte): mode 1 = oben (Schulter/Hüfte), −1 = unten (Hals), 0 = Mitte, 2 = Drehkranz (Turm).</summary>
        Transform Hinge(Transform root, string suffix, int mode)
        {
            var p = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.EndsWith(suffix)); if (!p) return null;
            var r = p.GetComponentInChildren<Renderer>(); var b = r ? r.bounds : new Bounds(p.position, Vector3.zero);
            var piv = mode == 1 ? new Vector3(b.center.x, b.max.y - b.size.y * .1f, b.center.z) : mode == -1 ? new Vector3(b.center.x, b.min.y, b.center.z) : b.center;
            if (mode == 2) /* Turm: Mitte des Drehkranzes (unterste Punkte), nicht die Mitte mit Kanone */
            {
                var mf = p.GetComponentInChildren<MeshFilter>();
                if (mf && mf.sharedMesh)
                {
                    var vs = mf.sharedMesh.vertices; var tf = mf.transform; float lo = float.MaxValue; foreach (var v in vs) lo = Mathf.Min(lo, Vector3.Dot(tf.TransformPoint(v), root.up));
                    Vector3 sum = Vector3.zero; int n = 0; foreach (var v in vs) { var w = tf.TransformPoint(v); if (Vector3.Dot(w, root.up) < lo + .06f) { sum += w; n++; } }
                    if (n > 0) piv = sum / n;
                }
            }
            var h = new GameObject(p.name + "_Gelenk").transform; h.SetParent(p.parent, false); h.position = piv; h.rotation = root.rotation; p.SetParent(h, true); hinge0[h] = h.localRotation; return h;
        }
        void Swing(Transform h, float x, float z = 0, float y = 0) { if (h && hinge0.TryGetValue(h, out var q)) h.localRotation = q * Quaternion.Euler(x, y, z); }

        void AnimateMonster(MonSave m)
        {
            float dt = Time.deltaTime; var target = pd.Surf(m.d); float spd = (target - monLast).magnitude / Mathf.Max(dt, 1e-3f); monLast = target;
            var up = Vector3.Slerp(m.d, pd.SurfNormal(m.d), .5f).normalized;
            bool fight = ps.sv.squad.Any(x => x.mode == "fight");
            var foe = fight ? ps.sv.squad.Where(x => x.mode == "fight").OrderBy(x => pd.Arc(x.d, m.d)).First().d : pd.cells[pd.baseCell].c;
            var look = pd.Surf(foe) - target; look -= up * Vector3.Dot(look, up);
            monPhase += dt * (spd > .05f ? 5f : 1.2f); monPunch = Mathf.MoveTowards(monPunch, fight ? 1 : 0, dt * 2);
            float bob = Mathf.Abs(Mathf.Sin(monPhase)) * .18f * Mathf.Clamp01(spd * 2);
            var shake = m.hitT > 0 ? Random.insideUnitSphere * .12f : Vector3.zero;
            monBody.position = target + up * bob + shake;
            if (look.sqrMagnitude > 1e-4f) monBody.rotation = Quaternion.Slerp(monBody.rotation, Quaternion.LookRotation(look.normalized, up), 1 - Mathf.Exp(-3 * dt));
            float walk = Mathf.Sin(monPhase) * 22 * Mathf.Clamp01(spd * 2), punch = Mathf.Sin(Time.time * 7) * 55 * monPunch;
            Swing(monLeg0, walk); Swing(monLeg1, -walk);
            Swing(monArm0, -walk * .8f - Mathf.Max(0, punch) - 10 * monPunch, -8); Swing(monArm1, walk * .8f - Mathf.Max(0, -punch) - 10 * monPunch, 8);
            Swing(monHead, Mathf.Sin(Time.time * 1.7f) * 6 + (m.phase > 0 ? Mathf.Sin(Time.time * 9) * 5 : 0), Mathf.Sin(Time.time * 1.1f) * 8);
            if (m.hitT > 0 && Random.value < dt * 10) EmitDust(m.d, Random.value < .6f ? WaterC : JunkC, 3);
            if (spd > .05f && Random.value < dt * 3) EmitDust(m.d, JunkC, 2);
        }

        void SyncSquad(MonSave m, bool monOn)
        {
            var alive = new HashSet<int>(); float dt = Time.deltaTime;
            Vector3 monPos = monOn && monBody ? monBody.position + monBody.up * 3f : Vector3.zero;
            foreach (var x in ps.sv.squad)
            {
                var u = Game.UnitOf(x.type); if (u == null) continue; alive.Add(x.id);
                if (!unitViews.TryGetValue(x.id, out var v)) { v = SpawnUnit(x); if (v == null) continue; unitViews[x.id] = v; }
                bool air = u.fly && x.mode != "home" && x.mode != "repair";
                v.alt = Mathf.MoveTowards(v.alt, air ? u.alt : 0, dt * 3);
                var pos = pd.Surf(x.d, v.alt); var up = u.fly ? x.d : Vector3.Slerp(x.d, pd.SurfNormal(x.d), .85f).normalized;
                var mv = pos - v.last; mv -= up * Vector3.Dot(mv, up); v.last = pos;
                if (x.mode == "fight" && monOn) { var t = monPos - pos; t -= up * Vector3.Dot(t, up); if (!u.fly && t.sqrMagnitude > 1e-4f) v.fwd = t.normalized; }
                if (mv.sqrMagnitude > 1e-6f && (u.fly || x.mode != "fight")) v.fwd = mv.normalized;
                if (v.fwd.sqrMagnitude < .5f) v.fwd = Vector3.ProjectOnPlane(pd.cells[pd.baseCell].e2, up).normalized;
                v.root.position = pos; var rot = Quaternion.LookRotation(v.fwd, up); if (u.fly && air) rot *= Quaternion.Euler(Mathf.Clamp(mv.magnitude / Mathf.Max(dt, 1e-3f) * 1.2f, 0, 18), 0, 0);
                v.root.rotation = Quaternion.Slerp(v.root.rotation, rot, 1 - Mathf.Exp(-6 * dt));
                foreach (var w in v.wheels) w.Rotate(Vector3.right, mv.magnitude / .2f * Mathf.Rad2Deg, Space.Self);
                if (v.rotor) v.rotor.Rotate(Vector3.up, (v.alt > .2f || air ? 1500 : 0) * dt, Space.Self);
                if (v.tail) v.tail.Rotate(Vector3.right, (v.alt > .2f || air ? 2000 : 0) * dt, Space.Self);
                if (v.turret && monOn) { var t = monPos - v.turret.position; t -= up * Vector3.Dot(t, up); if (t.sqrMagnitude > 1e-4f) v.turret.rotation = Quaternion.Slerp(v.turret.rotation, Quaternion.LookRotation(t.normalized, up), 1 - Mathf.Exp(-5 * dt)); }
                /* Wasserstrahl als Bogen */
                bool spray = monOn && x.mode == "fight" && u.dps > 0;
                if (v.jet) { v.jet.enabled = spray; if (spray) { var from = (v.turret ? v.turret.position + v.turret.forward * 2.3f + up * .5f : pos - up * .4f + v.fwd * .6f); var to = monPos + Random.insideUnitSphere * .4f; var mid = (from + to) / 2 + up * (u.fly ? -.5f : 2.2f); for (int k = 0; k < 8; k++) { float s = k / 7f; v.jet.SetPosition(k, Vector3.Lerp(Vector3.Lerp(from, mid, s), Vector3.Lerp(mid, to, s), s)); } } }
            }
            foreach (var id in unitViews.Keys.ToList()) if (!alive.Contains(id)) { if (unitViews[id].root) Destroy(unitViews[id].root.gameObject); unitViews.Remove(id); }
        }
        UnitView SpawnUnit(SquadSave x)
        {
            string path = "Einsatz/" + x.type; if (!LcKit.Has(path)) return null;
            var v = new UnitView(); v.root = new GameObject(x.type + " #" + x.id).transform; v.root.SetParent(monRoot, false);
            LcKit.Spawn(path, v.root, Vector3.zero, 180, ps.P.col0, null, x.type == "jet" ? 1.1f : 1f);
            v.turret = Hinge(v.root, "_Turm", 2); v.rotor = Hinge(v.root, "_Rotor_0", 0); v.tail = Hinge(v.root, "_Heckrotor", 0);
            foreach (var w in v.root.GetComponentsInChildren<Transform>(true).Where(t => t.name.Contains("_Rad_") && !t.name.EndsWith("_Gelenk")).ToList()) { var h = Hinge(v.root, w.name.Substring(w.name.IndexOf("_Rad_")), 0); if (h) v.wheels.Add(h); }
            var u = Game.UnitOf(x.type);
            if (u != null && u.dps > 0)
            {
                var lg = new GameObject("Wasserstrahl"); lg.transform.SetParent(v.root, false); var lr = lg.AddComponent<LineRenderer>(); lr.positionCount = 8; lr.useWorldSpace = true;
                lr.widthCurve = new AnimationCurve(new Keyframe(0, .22f), new Keyframe(1, .55f)); lr.material = MeshKit.Unlit(new Color(.62f, .86f, 1f, .75f), true); lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; lr.enabled = false; v.jet = lr;
            }
            v.last = pd.Surf(x.d); v.root.position = v.last; return v;
        }
    }
}
