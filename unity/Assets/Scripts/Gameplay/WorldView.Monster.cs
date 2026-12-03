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
        class UnitView { public Transform root, turret, rotor, tail, nozzle; public float wob; public List<Transform> wheels = new List<Transform>(); public LineRenderer jet; public Vector3 last, fwd; public float alt; }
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
            if (!on && monBody) { Destroy(monBody.gameObject); monBody = null; if (hpBar) Destroy(hpBar.gameObject); hpBar = null; }
            if (monBody) { AnimateMonster(m); UpdateHpBar(m); }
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
            var def = Game.MonOf(ps.pid); string path = "Monster/" + m.key; bool rig = LcKit.Has("Bosse/" + m.key); if (rig) path = "Bosse/" + m.key; /* 03.12.: Blender-Boss mit Skelett hat Vorrang */
            if (def == null || !LcKit.Has(path)) return;
            monBody = new GameObject(def.name).transform; monBody.SetParent(monRoot, false);
            var g = LcKit.Spawn(path, monBody, Vector3.zero, rig ? BossYaw : 180, def.col, null, 1f); /* Modell ist schon 10 m groß (bosse.py) */ hinge0.Clear();
            monAnim = rig && g ? g.GetComponentInChildren<Animation>() : null; monClip = "";
            if (monAnim) { foreach (AnimationState st in monAnim) st.wrapMode = WrapMode.Loop; foreach (var r in g.GetComponentsInChildren<SkinnedMeshRenderer>()) r.updateWhenOffscreen = true; PlayBoss("Idle", 0); }
            monHead = Hinge(monBody, "_Kopf", -1); monArm0 = Hinge(monBody, "_Arm_0", 1); monArm1 = Hinge(monBody, "_Arm_1", 1); monLeg0 = Hinge(monBody, "_Bein_0", 1); monLeg1 = Hinge(monBody, "_Bein_1", 1);
            monLast = pd.Surf(m.d); monBody.position = monLast; monPhase = 0;
            if (!monAnim) SetupDeform(); else deform.Clear(); SetupHpBar();
        }
        /* ---------- 03.12.: Blender-Bosse – Animationen Idle, Laufen, Angriff (Clip-Namen enden auf diese Wörter) ---------- */
        public static float BossYaw = 180; /* Blender-Vorderseite −Y landet wie bei den Fahrzeugen auf −Z */ Animation monAnim; string monClip = "";
        void PlayBoss(string want, float fade)
        {
            if (!monAnim || monClip == want) return; string hit = null;
            foreach (AnimationState st in monAnim) if (st.name == want || st.name.EndsWith("|" + want) || st.name.EndsWith(want)) { hit = st.name; break; }
            if (hit == null) return; monClip = want; if (fade > 0) monAnim.CrossFade(hit, fade); else monAnim.Play(hit);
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

        /* Fabian 03.12.: Bosse ohne Gelenke (alle außer dem Rostgolem) bewegen sich trotzdem: das Modell wiegt, windet und atmet (Verformung der Punkte, je höher desto stärker) */
        public static string DeformInfo = ""; readonly List<(Mesh mesh, Vector3[] v0, Vector3[] v, float y0, float h)> deform = new List<(Mesh, Vector3[], Vector3[], float, float)>();
        void SetupDeform()
        {
            deform.Clear(); if (monArm0 || monLeg0) return; DeformInfo = "";
            foreach (var mf in monBody.GetComponentsInChildren<MeshFilter>())
            {
                if (!mf.sharedMesh || !mf.sharedMesh.isReadable) { DeformInfo += "nicht lesbar:" + mf.sharedMesh?.name + " "; continue; } var mesh = Instantiate(mf.sharedMesh); mesh.MarkDynamic(); mf.sharedMesh = mesh;
                var v0 = mesh.vertices; float lo = float.MaxValue, hi = float.MinValue; foreach (var v in v0) { lo = Mathf.Min(lo, v.y); hi = Mathf.Max(hi, v.y); }
                deform.Add((mesh, v0, (Vector3[])v0.Clone(), lo, Mathf.Max(.5f, hi - lo))); DeformInfo += v0.Length + "P ";
            }
        }
        void Deform(float t, float fight)
        {
            foreach (var (mesh, v0, v, y0, h) in deform)
            {
                if (!mesh) continue; float amp = h * (.045f + .045f * fight), br = 1 + .018f * Mathf.Sin(t * 2.1f);
                for (int i = 0; i < v0.Length; i++)
                {
                    var p = v0[i]; float k = (p.y - y0) / h, k2 = k * k;
                    p.x = p.x * br + Mathf.Sin(t * 1.7f + k * 3.2f) * amp * k2; p.z = p.z * br + Mathf.Cos(t * 1.3f + k * 2.6f) * amp * .7f * k2; p.y += Mathf.Sin(t * 2.1f + k * 1.5f) * amp * .15f * k;
                    v[i] = p;
                }
                mesh.vertices = v; mesh.RecalculateBounds();
            }
        }
        /* Fabian 03.12.: Lebensbalken über dem Boss – schaut immer zur Kamera, Farbe von Orange nach Rot, Aura-Licht macht den Boss sichtbarer */
        Transform hpBar, hpFill; float hpTop; Light monLight;
        void SetupHpBar()
        {
            var b = new Bounds(monBody.position, Vector3.zero); foreach (var r in monBody.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
            hpTop = Mathf.Max(4f, Vector3.Dot(b.max - monBody.position, monBody.up)) + 1.6f;
            hpBar = new GameObject("Lebensbalken").transform; hpBar.SetParent(monRoot, false);
            var bg = MeshKit.Part(hpBar, MeshKit.Quad, MeshKit.Unlit(new Color(.05f, .03f, .04f, .75f), true), Vector3.zero, new Vector3(6.4f, .7f, 1)); NoShadow(bg);
            var fp = new GameObject("Füllung").transform; fp.SetParent(hpBar, false); fp.localPosition = new Vector3(-3.05f, 0, -.02f); hpFill = fp;
            var fill = MeshKit.Part(fp, MeshKit.Quad, new Material(MeshKit.Unlit(new Color(.95f, .4f, .2f, 1), false)), new Vector3(3.05f, 0, 0), new Vector3(6.1f, .45f, 1)); NoShadow(fill);
            var lg = new GameObject("Aura"); lg.transform.SetParent(monBody, false); lg.transform.localPosition = new Vector3(0, hpTop * .6f, 0); monLight = lg.AddComponent<Light>(); monLight.type = LightType.Point; monLight.range = hpTop * 2.2f; monLight.intensity = 1.6f; monLight.color = Color.Lerp(Color.white, Game.MonOf(ps.pid)?.col ?? Color.white, .35f); monLight.shadows = LightShadows.None;
        }
        void UpdateHpBar(MonSave m)
        {
            if (!hpBar) return; var cam = Camera.main; float v = Mathf.Clamp01(m.hp / Mathf.Max(1, m.hp0));
            hpBar.position = monBody.position + monBody.up * hpTop; if (cam) hpBar.rotation = Quaternion.LookRotation(hpBar.position - cam.transform.position, cam.transform.up);
            hpFill.localScale = new Vector3(Mathf.Max(.001f, v), 1, 1);
            var r = hpFill.GetComponentInChildren<MeshRenderer>(); if (r) { var c = Color.Lerp(new Color(.95f, .25f, .2f), new Color(.98f, .7f, .25f), v); if (m.phase > 0) c *= .8f + .2f * Mathf.Sin(Time.time * 8); r.sharedMaterial.color = c; r.sharedMaterial.SetColor("_BaseColor", c); }
            float s = cam ? Mathf.Clamp((cam.transform.position - hpBar.position).magnitude / 40f, .6f, 2.2f) : 1; hpBar.localScale = Vector3.one * s; /* aus der Ferne lesbar */
        }
        void AnimateMonster(MonSave m)
        {
            if (deform.Count > 0) Deform(Time.time + m.d.x * 10, monPunch);
            float dt = Time.deltaTime; var target = pd.Surf(m.d); float spd = (target - monLast).magnitude / Mathf.Max(dt, 1e-3f); monLast = target;
            var up = Vector3.Slerp(m.d, pd.SurfNormal(m.d), .5f).normalized;
            bool fight = ps.sv.squad.Any(x => x.mode == "fight");
            var foe = fight ? ps.sv.squad.Where(x => x.mode == "fight").OrderBy(x => pd.Arc(x.d, m.d)).First().d : (m.tgt.sqrMagnitude > .5f ? m.tgt : pd.cells[pd.baseCell].c); /* 03.12.: schaut beim Wandern in Laufrichtung */
            var look = pd.Surf(foe) - target; look -= up * Vector3.Dot(look, up);
            monPhase += dt * (spd > .05f ? 5f : 1.2f); monPunch = Mathf.MoveTowards(monPunch, fight ? 1 : 0, dt * 2);
            float bob = Mathf.Abs(Mathf.Sin(monPhase)) * .18f * Mathf.Clamp01(spd * 2) + .12f * Mathf.Sin(Time.time * 1.4f); /* 03.12.: auch im Stehen leicht auf und ab */
            var shake = m.hitT > 0 ? Random.insideUnitSphere * .12f : Vector3.zero;
            monBody.position = target + up * bob + shake;
            if (look.sqrMagnitude > 1e-4f) monBody.rotation = Quaternion.Slerp(monBody.rotation, Quaternion.LookRotation(look.normalized, up), 1 - Mathf.Exp(-3 * dt));
            if (monAnim) { PlayBoss(fight ? "Angriff" : spd > .05f ? "Laufen" : "Idle", .35f); if (m.phase > 0) foreach (AnimationState st in monAnim) st.speed = 1.35f; }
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
                if (v.rotor) v.rotor.Rotate(Vector3.up, (v.alt > .2f || air ? 1500 : 200) * dt, Space.Self); /* 03.12.: am Boden im Leerlauf langsam */
                if (v.tail) v.tail.Rotate(Vector3.right, (v.alt > .2f || air ? 2000 : 260) * dt, Space.Self);
                if (v.turret && monOn) { var t = monPos - v.turret.position; t -= up * Vector3.Dot(t, up); if (t.sqrMagnitude > 1e-4f) v.turret.rotation = Quaternion.Slerp(v.turret.rotation, Quaternion.LookRotation(t.normalized, up), 1 - Mathf.Exp(-5 * dt)); }
                /* Wasserstrahl als Bogen */
                bool spray = monOn && x.mode == "fight" && u.dps > 0;
                if (v.jet)
                {   /* Fabian 03.12.: Strahl kommt aus der Düse (Rohrspitze bzw. Düse unter dem Bug), fliegt als flacher Wurfbogen und fächert zum Ziel hin auf */
                    v.jet.enabled = spray;
                    if (spray)
                    {
                        var from = v.nozzle ? v.nozzle.position : pos + up * .8f + v.fwd * 1.2f; var to = monPos + Random.insideUnitSphere * .25f; float dist = (to - from).magnitude;
                        float h = u.fly ? dist * .03f : Mathf.Clamp(dist * .12f, .3f, 3f); v.wob += dt * 9f; var side = Vector3.Cross(to - from, up).normalized;
                        int n = v.jet.positionCount;
                        for (int k = 0; k < n; k++)
                        {
                            float s = k / (n - 1f); var p = Vector3.Lerp(from, to, s) + up * (4 * h * s * (1 - s)) + side * (Mathf.Sin(v.wob + s * 7f) * .06f * s) + up * (Mathf.Cos(v.wob * 1.3f + s * 5f) * .05f * s);
                            v.jet.SetPosition(k, p);
                        }
                        if (Random.value < dt * 6) EmitDust(to.normalized, WaterC, 2);
                    }
                }
            }
            foreach (var id in unitViews.Keys.ToList()) if (!alive.Contains(id)) { if (unitViews[id].root) Destroy(unitViews[id].root.gameObject); unitViews.Remove(id); }
        }
        /// <summary>Düse finden: beim Panzer die Rohrspitze (vorderster Punkt des Turms, obere Hälfte), beim Heli der vorderste Punkt unten am Rumpf.</summary>
        Transform FindNozzle(UnitView v, UnitDef u)
        {
            var basis = v.turret ? v.turret : v.root; float best = float.MinValue; Vector3 bp = Vector3.zero; float yMid = 0; int cnt = 0;
            var mfs = basis.GetComponentsInChildren<MeshFilter>(); var pts = new List<Vector3>();
            foreach (var mf in mfs) { if (!mf.sharedMesh || !mf.sharedMesh.isReadable) continue; foreach (var vv in mf.sharedMesh.vertices) { var p = basis.InverseTransformPoint(mf.transform.TransformPoint(vv)); pts.Add(p); yMid += p.y; cnt++; } }
            if (cnt == 0) return null; yMid /= cnt;
            foreach (var p in pts) { bool ok = v.turret ? p.y >= yMid : p.y <= yMid; if (!ok) continue; float sc = p.z - (v.turret ? 0 : .3f * p.y); if (sc > best) { best = sc; bp = p; } }
            var t = new GameObject("Düse").transform; t.SetParent(basis, false); t.localPosition = bp + Vector3.forward * .1f; return t;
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
                var lg = new GameObject("Wasserstrahl"); lg.transform.SetParent(v.root, false); var lr = lg.AddComponent<LineRenderer>(); lr.positionCount = 16; lr.useWorldSpace = true; lr.numCapVertices = 4;
                lr.widthCurve = new AnimationCurve(new Keyframe(0, .1f), new Keyframe(.12f, .16f), new Keyframe(.7f, .32f), new Keyframe(1, .7f)); lr.material = MeshKit.Unlit(new Color(.75f, .9f, 1f, 1f), true);
                var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(new Color(.9f, .97f, 1f), 0), new GradientColorKey(new Color(.55f, .8f, 1f), 1) }, new[] { new GradientAlphaKey(.9f, 0), new GradientAlphaKey(.6f, .6f), new GradientAlphaKey(.25f, 1) }); lr.colorGradient = gr;
                v.nozzle = FindNozzle(v, u); lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; lr.enabled = false; v.jet = lr;
            }
            v.last = pd.Surf(x.d); v.root.position = v.last; return v;
        }
    }
}
