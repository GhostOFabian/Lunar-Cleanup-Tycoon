// Alles auf und um den Planeten außer den Parzellen: Basisgebäude, Bänder mit Ware, Fahrzeuge, Sammelwagen,
// Rakete, Himmel (Sterne, Sonne, Atmosphäre, Nachbarplanet) und Staubpartikel beim Reinigen.
using System.Collections.Generic;
using System.Linq;
using LunarCleanup.Core;
using UnityEngine;

namespace LunarCleanup.Gameplay
{
    public partial class WorldView : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { beltTex = null; NightF = 0; MapMode = false; }
        PState ps; PlanetData pd;
        Transform baseRoot, beltRoot, vehRoot, skyRoot;
        readonly Dictionary<string, Models.BuildingParts> blds = new Dictionary<string, Models.BuildingParts>();
        readonly Dictionary<int, Models.VehicleParts> vehs = new Dictionary<int, Models.VehicleParts>();
        readonly Dictionary<int, Models.DroneParts> drones = new Dictionary<int, Models.DroneParts>(); readonly Dictionary<int, float> droneAlt = new Dictionary<int, float>();
        readonly Dictionary<int, Models.DroneParts> lifters = new Dictionary<int, Models.DroneParts>(); readonly Dictionary<int, float> liftAlt = new Dictionary<int, float>();
        readonly Dictionary<string, float[]> beltCum = new Dictionary<string, float[]>();
        readonly List<Material> beltMats = new List<Material>();
        GameObject cartGo; int builtVersion = -1; string builtFor;
        public static float NightF; public static bool MapMode; ParticleSystem stormPs; ParticleSystem.Particle[] stormP; Vector3[] stormSt; float stormI, flash; readonly List<Light> lamps = new List<Light>(); readonly List<MeshRenderer> glowRends = new List<MeshRenderer>(); Material lampHead, poolMat, beamMat; ParticleSystem dust; Light sun, starLight; Color amb0, amb1, amb2; float sunI0;
        float rocketT = -1, landT = -1;
        Mesh itemMesh;
        readonly Dictionary<int, Material> itemMat = new Dictionary<int, Material>();
        readonly Dictionary<int, List<Matrix4x4>> itemMx = new Dictionary<int, List<Matrix4x4>>();

        public void Build(PState state)
        {
            ps = state; pd = ps.pd; builtFor = ps.pid;
            foreach (Transform c in transform) Destroy(c.gameObject);
            blds.Clear(); vehs.Clear(); drones.Clear(); droneAlt.Clear(); lifters.Clear(); liftAlt.Clear(); beltCum.Clear(); beltMats.Clear(); cartGo = null; crys.Clear(); crysFor = null; crew.Clear(); mets.Clear(); metRocks.Clear(); flashes.Clear(); /* Kristalle und Astronauten hingen sonst an gelöschten Objekten */
            Game.FootprintHook = FootprintDump; baseRoot = New("Basis"); beltRoot = New("Bänder"); vehRoot = New("Fahrzeuge"); skyRoot = New("Himmel");
            BuildSky(); BuildBase(); MakeDust(); MakeStorm(); debFor = null; crewFor = null; wonderFor = null; geyFor = null; flagFor = null; /* Bodenteile und Astronauten beim nächsten Bild neu */
            { var deco = New("Deko"); int dseed = ps.pid.Aggregate(17, (h, ch) => h * 31 + ch) & 0x7fffffff; if (!LcKit.Decorate(deco, pd, dseed, Mathf.Clamp(pd.N / 3, 40, 400))) Kit.Decorate(deco, pd, ps.pid.Aggregate(17, (h, ch) => h * 31 + ch) & 0x7fffffff, Mathf.Clamp(pd.N / 3, 40, 400), Color.gray); }
            itemMesh = MeshKit.Cube;
        }
        Transform New(string n) { var g = new GameObject(n); g.transform.SetParent(transform, false); return g.transform; }

        // ---------- Platzierung auf der Kugel ----------
        public Quaternion PlanRot(Vector3 dir, float yaw)
        {
            var c = pd.cells[pd.baseCell]; var fwd = c.e1 * Mathf.Sin(yaw) - c.e2 * Mathf.Cos(yaw);
            fwd = (fwd - dir * Vector3.Dot(fwd, dir)).normalized; return Quaternion.LookRotation(fwd, dir);
        }
        /// <summary>Gebäudestufe: das Gebäude wächst in die Höhe (Grundfläche bleibt, damit Bänder und Andockplätze passen).</summary>
        static void Grow(Transform t, int lvl) { if (lvl > 0) t.localScale = new Vector3(t.localScale.x, t.localScale.y * (1 + .15f * lvl), t.localScale.z); }
        void Place(Transform t, Vector2 plan, float yaw, float lift = 0) { var d = pd.PlanDir(plan); t.position = d * (pd.R + lift); t.rotation = PlanRot(d, yaw); }

        // ---------- Basis ----------
        void BuildBase()
        {
            var swB = System.Diagnostics.Stopwatch.StartNew(); long tm0 = 0; string Tm(string n) { long e = swB.ElapsedMilliseconds; string r = n + " " + (e - tm0) + " · "; tm0 = e; return r; }
            foreach (Transform c in baseRoot) Destroy(c.gameObject); foreach (Transform c in beltRoot) Destroy(c.gameObject);
            blds.Clear(); beltCum.Clear(); beltTrim.Clear(); beltWall.Clear(); beltMats.Clear(); bTris.Clear(); tGrid.Clear(); beltInfo.Clear(); pipeMiss = 0;
            Color acc = ps.P.col0, acc2 = ps.P.col1; if (acc.grayscale > .8f) acc = GameData.Hex("#ffbf4d");
            foreach (var id in GameData.BOrder)
            {
                var B = GameData.Bld[id]; if (!ps.lay.pos.ContainsKey(id)) continue; float yaw = ps.lay.yaw.TryGetValue(id, out var y) ? y : 0;
                if (Game.IsUnit(id))
                {
                    // Eine Entladeanlage: ein Modell am Platz der Stufe 1, Größe nach höchster gebauter Stufe; Gruben an allen Andockplätzen
                    if (id != "u1") continue; string top = ps.bld.Contains("u3") ? "u3" : ps.bld.Contains("u2") ? "u2" : ps.bld.Contains("u1") ? "u1" : null;
                    if (top == null) { if (Game.Gs(ps) >= B.stage && Game.BuildWhy(ps, id) == "") { var s0 = Models.Site(B.fp); s0.transform.SetParent(baseRoot, false); Place(s0.transform, ps.lay.pos[id], yaw); } continue; }
                    var ub = Models.Building(top, B.fp, acc, acc2); ub.root.name = "Entladeanlage"; ub.root.transform.SetParent(baseRoot, false); Place(ub.root.transform, ps.lay.pos[id], yaw); blds["u1"] = ub; Grow(ub.root.transform, Mathf.Max(Game.Blvl(ps, "u1"), Mathf.Max(Game.Blvl(ps, "u2"), Game.Blvl(ps, "u3"))));
                    foreach (var u in Game.Units) if (ps.bld.Contains(u) && GameData.Bld[u].st != null) for (int k = 0; k < GameData.Bld[u].st.docks; k++) { var dp = Game.DockPos(ps, u, k); var cp = ps.lay.pos[u]; var dir2 = (dp - cp); var pp = cp + dir2.normalized * (dir2.magnitude - 1.3f); var lp = ub.root.transform.InverseTransformPoint(pd.PlanDir(pp) * pd.R); lp.y = .14f; var toC = ub.root.transform.InverseTransformPoint(pd.PlanDir(cp + (dp - cp).normalized * 0f) * pd.R); PitAt(ub.root.transform, lp, new Vector3(-lp.x, 0, -lp.z), Kit.HouseW(top, B.fp)); }
                    continue;
                }
                if (ps.bld.Contains(id))
                {
                    var bp = Models.Building(id, B.fp, acc, acc2); bp.root.transform.SetParent(baseRoot, false); Place(bp.root.transform, ps.lay.pos[id], Mathf.Round(yaw / (Mathf.PI / 2)) * (Mathf.PI / 2)); blds[id] = bp; Grow(bp.root.transform, Game.Blvl(ps, id)); // Modelle achsparallel: Bänder treffen gerade Flächen
                    if (B.st != null && (id == "u1" || id == "u2" || id == "u3")) for (int k = 0; k < B.st.docks; k++) { var dp = Game.DockPos(ps, id, k); var cp = ps.lay.pos[id]; var pp = cp + (dp - cp) * .72f; var lp = bp.root.transform.InverseTransformPoint(pd.PlanDir(pp) * pd.R); lp.y = .14f; PitAt(bp.root.transform, lp, -new Vector3(lp.x, 0, lp.z), Kit.HouseW(id, B.fp)); }
                }
                else if (Game.Gs(ps) >= B.stage && Game.BuildWhy(ps, id) == "")
                {
                    var s = Models.Site(B.fp); s.transform.SetParent(baseRoot, false); Place(s.transform, ps.lay.pos[id], yaw);
                }
            }
            string tmLog = Tm("Gebäude");
            RouteBelts(); tmLog += Tm("Wege"); PlanBridges(); tmLog += Tm("Y-Stücke"); ChooseRotations(); tmLog += Tm("Drehen"); foreach (var b in ps.lay.belts) if (Game.BeltLive(ps, b)) BuildBelt(b); tmLog += Tm("Bänder"); BuildLamps(acc); tmLog += Tm("Laternen"); ps.visBelt.Clear(); foreach (var b in ps.lay.belts) if (Game.BeltLive(ps, b) && !Game.HiddenBelt(b)) ps.visBelt[b.id] = Vis(b).rp; ps.visVer++; /* Fahrzeuge weichen den sichtbaren Bändern aus */
            BuildOutposts(); BuildRigs(); tmLog += Tm("Außenlager"); Debug.Log("Lunar Cleanup: Basis-Zeiten (ms) " + tmLog);
            builtVersion = ps.baseVersion;
        }

        readonly List<(Models.BuildingParts bp, RigSave r)> rigViews = new List<(Models.BuildingParts, RigSave)>();
        readonly List<Vector2> lampSpots = new List<Vector2>();
        /// <summary>Laternen: warmes Licht an den wichtigsten Gebäuden, leuchtet nur nachts (nach den Bändern gebaut, damit sie nie im Band stehen).</summary>
        void BuildLamps(Color acc)
        {
            lampSpots.Clear();
            lamps.Clear(); if (!lampHead) lampHead = MeshKit.Mat(new Color(.2f, .18f, .12f), 0, .3f, new Color(1f, .78f, .45f));
            foreach (var id in new[] { "hq", "roh", "u1", "prod", "presse", "sell", "werkstatt", "schmelze", "raff", "energy", "research", "hangar" })
            {
                if (!ps.bld.Contains(id) || !ps.lay.pos.ContainsKey(id) || lamps.Count >= 10) continue;
                float lo = GameData.Bld[id].fp * .7f + .8f; Vector2? offQ = null; /* Fabian 01.11.: freie Ecke ohne Band, Gebäude oder Ampel */
                foreach (float push in new[] { 1f, 1.35f, 1.75f }) { foreach (var dv in new[] { new Vector2(1, 1), new Vector2(-1, 1), new Vector2(1, -1), new Vector2(-1, -1) }) { var q = ps.lay.pos[id] + dv * lo * push; if (SpotFree(pd.PlanDir(q) * pd.R, null)) { offQ = q; break; } } if (offQ.HasValue) break; }
                if (!offQ.HasValue) continue; var off = offQ.Value; lampSpots.Add(off);
                var post = new GameObject("Laterne"); post.transform.SetParent(baseRoot, false); Place(post.transform, off, 0);
                bool lcLamp = LcKit.Spawn("Welt/laterne", post.transform, Vector3.zero, -45 + lamps.Count * 90, acc, null, 1.3f) != null; /* eigenes Modell, etwas größer als 1:1 (Basis wirkt sonst zu dunkel) */
                if (!lcLamp) { MeshKit.Cyl(post.transform, MeshKit.Mat(new Color(.25f, .27f, .3f), .6f, .4f), new Vector3(0, 2.2f, 0), .07f, .09f, 4.4f, 8); MeshKit.Ball(post.transform, lampHead, new Vector3(0, 4.5f, 0), .38f); }
                var lg = new GameObject("Licht"); lg.transform.SetParent(post.transform, false); lg.transform.localPosition = new Vector3(0, lcLamp ? 3.9f : 4.3f, 0);
                var L = lg.AddComponent<Light>(); L.type = LightType.Point; L.range = 26; L.color = new Color(.93f, .96f, 1f); /* kaltweißes LED-Licht statt gelblich */ L.intensity = 0; L.shadows = LightShadows.None; lamps.Add(L);
                var pool = MeshKit.Part(post.transform, MeshKit.Quad, PoolMat(), new Vector3(0, .07f, 0), new Vector3(19, 19, 1), new Vector3(90, 0, 0)); pool.name = "Lichtkegel"; NoShadow(pool); glowRends.Add(pool.GetComponent<MeshRenderer>());
            }
        }
        /// <summary>Fabian 01.11.: Gebäude so drehen (0/90/180/270°), dass möglichst viele Bänder auf eine gerade, breite Wandfläche treffen.
        /// Schnell: jedes Modell wird einmal auf Bandhöhe in 2D-Linien geschnitten, gedreht wird nur der Prüfstrahl.</summary>
        void ChooseRotations()
        {
            var swR = System.Diagnostics.Stopwatch.StartNew(); slices.Clear(); rotK.Clear();
            foreach (var kv in blds.ToList())
            {
                string id = kv.Key; var bp = kv.Value; if (!bp.root || Game.IsUnit(id) || id == "sell" || id == "port" || !ps.lay.pos.ContainsKey(id)) continue;
                var ends = new List<(BeltDef b, bool atEnd)>();
                foreach (var b in ps.lay.belts) { if (!Game.BeltLive(ps, b) || Game.HiddenBelt(b) || b.rp.Length < 2) continue; if (b.to == id) ends.Add((b, true)); if (b.from == id) ends.Add((b, false)); }
                if (ends.Count == 0) continue;
                int bestK = 0; float bestS = -1;
                for (int k = 0; k < 4; k++) { float sc = 0; foreach (var (b, atEnd) in ends) sc += FaceScore(id, b, atEnd, k); if (sc > bestS + .01f) { bestS = sc; bestK = k; } }
                if (bestK != 0) { var tr = bp.root.transform; tr.rotation = Quaternion.AngleAxis(90 * bestK, tr.position.normalized) * tr.rotation; bTris.Remove(id); tGrid.Remove(id); }
                rotK[id] = bestK;
            }
            if (swR.ElapsedMilliseconds > 40) Debug.Log("Lunar Cleanup: Drehungen gewählt in " + swR.ElapsedMilliseconds + " ms (" + ps.pid + ")");
        }
        readonly Dictionary<string, (Matrix4x4 L, List<Vector4> seg)> slices = new Dictionary<string, (Matrix4x4, List<Vector4>)>();
        readonly Dictionary<string, int> rotK = new Dictionary<string, int>();
        const float SliceH = .65f; // Bandhöhe über dem Boden
        /// <summary>Schnitt des Gebäudemodells auf Bandhöhe: 2D-Liniensegmente im Gebäuderaum (Meter, ungedreht).</summary>
        (Matrix4x4 L, List<Vector4> seg) Slice(string id)
        {
            if (slices.TryGetValue(id, out var c)) return c; var tr = blds[id].root.transform; var L = Matrix4x4.TRS(tr.position, tr.rotation, Vector3.one).inverse; var seg = new List<Vector4>();
            foreach (var mf in blds[id].root.GetComponentsInChildren<MeshFilter>())
            {
                var m = mf.sharedMesh; if (!m || mf.name == "Sockel" || mf.name == "Lampe" || !m.isReadable) continue; Vector3[] v; int[] t;
                try { v = m.vertices; t = m.triangles; } catch (System.Exception) { continue; }
                var M = L * mf.transform.localToWorldMatrix; var w = new Vector3[v.Length]; float ymin = 1e9f, ymax = -1e9f;
                for (int i = 0; i < v.Length; i++) { w[i] = M.MultiplyPoint3x4(v[i]); ymin = Mathf.Min(ymin, w[i].y); ymax = Mathf.Max(ymax, w[i].y); }
                if (ymin > SliceH || ymax < SliceH) continue;
                for (int i = 0; i + 2 < t.Length; i += 3)
                {
                    Vector3 a = w[t[i]], b = w[t[i + 1]], cc = w[t[i + 2]]; int n = 0; Vector2 p0 = default, p1 = default;
                    void Edge(Vector3 x, Vector3 y) { if ((x.y - SliceH) * (y.y - SliceH) > 0 || Mathf.Abs(x.y - y.y) < 1e-6f) return; float u = (SliceH - x.y) / (y.y - x.y); var q = new Vector2(x.x + (y.x - x.x) * u, x.z + (y.z - x.z) * u); if (n == 0) p0 = q; else p1 = q; n++; }
                    Edge(a, b); Edge(b, cc); if (n < 2) Edge(cc, a); if (n >= 2) seg.Add(new Vector4(p0.x, p0.y, p1.x, p1.y));
                }
            }
            c = (L, seg); slices[id] = c; return c;
        }
        /// <summary>Wie gut trifft ein Bandende die Wand (Gebäude um k·90° gedreht gedacht): 3 = gerade Fläche so breit wie der Anschlussrahmen, 1–1,5 = nur teilweise, 0 = keine Wand.</summary>
        float FaceScore(string id, BeltDef b, bool atEnd, int k = -1)
        {
            if (k < 0) k = 0; // nach der Wahl ist das Modell schon gedreht – Schnitt wurde vorher genommen, deshalb die gewählte Drehung mitrechnen
            int kk = k + (rotK.TryGetValue(id, out var rk) && k == 0 && slices.ContainsKey(id) ? rk : 0);
            var V = Vis(b); var rp = V.rp; var cum = V.cum; if (rp.Length < 2) return 0; float L = cum[cum.Length - 1]; var c = ps.lay.pos[id]; float fp = GameData.Bld[id].fp; float sOut = atEnd ? L : 0;
            for (float q = 0; q < L * .5f; q += .2f) { float ss = atEnd ? L - q : q; if ((PointAt(rp, cum, ss, out _) - c).magnitude >= fp * 1.35f) { sOut = ss; break; } }
            var p = PointAt(rp, cum, sOut, out var tan); if (!atEnd) tan = -tan; var nrm = new Vector2(-tan.y, tan.x); var (Lm, seg) = Slice(id); var rot = Quaternion.AngleAxis(-90 * kk, Vector3.up);
            float D(float side)
            {
                var A = rot * Lm.MultiplyPoint3x4(pd.PlanDir(p + nrm * side) * (pd.R + SliceH)); var B = rot * Lm.MultiplyPoint3x4(pd.PlanDir(p + nrm * side + tan * fp * 1.4f) * (pd.R + SliceH));
                Vector2 o = new Vector2(A.x, A.z), d = new Vector2(B.x - A.x, B.z - A.z); float best = 1e9f;
                foreach (var s4 in seg) { Vector2 a = new Vector2(s4.x, s4.y), e = new Vector2(s4.z - s4.x, s4.w - s4.y); float den = d.x * e.y - d.y * e.x; if (Mathf.Abs(den) < 1e-9f) continue; var ao = a - o; float t = (ao.x * e.y - ao.y * e.x) / den, u = (ao.x * d.y - ao.y * d.x) / den; if (t >= 0 && t <= 1 && u >= 0 && u <= 1) best = Mathf.Min(best, t * d.magnitude); }
                return best;
            }
            float dc = D(0); if (dc > 1e8f) return 0; float dl = D(-.62f), dr = D(.62f); if (dl > 1e8f || dr > 1e8f) return 1;
            return Mathf.Max(dc, Mathf.Max(dl, dr)) - Mathf.Min(dc, Mathf.Min(dl, dr)) < .25f ? 3 : 1.5f;
        }
        void BuildRigs()
        {
            rigViews.Clear();
            foreach (var r in ps.sv.rigs)
            {
                var cl = pd.cells[r.cell]; var bp = Models.Rig(r.bag, ps.P.col0); bp.root.transform.SetParent(baseRoot, false);
                // Fundament: steht auf dem höchsten Geländepunkt unter dem Bohrturm und reicht bis unter den tiefsten – keine Hügel ragen durch die Plattform
                float hmax = pd.Height(cl.c), hmin = hmax; for (int k = 0; k < 16; k++) foreach (float rr in new[] { 1.8f, 3.5f }) { float a = k * Mathf.PI / 8; float h = pd.Height(pd.ToDir(cl, Mathf.Cos(a) * rr, Mathf.Sin(a) * rr)); hmax = Mathf.Max(hmax, h); hmin = Mathf.Min(hmin, h); }
                bp.root.transform.position = cl.c * (pd.R + hmax);
                /* Fabian 01.11.: kein großer grauer Teller mehr – nur ein schmaler, schräger Sockel aus Gestein in der Bodenfarbe, gerade so groß wie das Modell */
                if (hmax - hmin > .02f) { /* Fabian 02.11.: Sockel als flacher Felshügel statt glatter Scheibe */ float dep = hmax - hmin + .3f; var fm = RockKit.Mat(RockKit.Tint(GameData.Dirt[ps.P.start].lightC)); var frn = new System.Random(r.cell * 31 + 7); float sy = dep * .5f + .15f;
                    var mg = new GameObject("Sockel"); mg.transform.SetParent(bp.root.transform, false); mg.transform.localPosition = new Vector3(0, .02f - sy, 0); mg.transform.localScale = new Vector3(2.3f, sy, 2.3f); mg.transform.localRotation = Quaternion.Euler(0, (float)frn.NextDouble() * 360, 0); mg.AddComponent<MeshFilter>().sharedMesh = RockKit.Mesh(frn.Next(RockKit.Variants), true); var mr = mg.AddComponent<MeshRenderer>(); mr.sharedMaterial = fm; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    for (int q = 0; q < 7; q++) { float qa = q * 6.283f / 7 + (float)frn.NextDouble() * .5f, qs = .45f + (float)frn.NextDouble() * .35f; var sg = RockKit.Spawn(bp.root.transform, frn.Next(RockKit.Variants), RockKit.Tint(GameData.Dirt[ps.P.start].lightC), qs); sg.transform.localPosition = new Vector3(Mathf.Cos(qa) * 2.1f, -dep * .7f, Mathf.Sin(qa) * 2.1f); sg.transform.localScale = new Vector3(qs * 1.3f, qs * .8f + dep * .4f, qs * 1.3f); sg.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; } } bp.root.transform.rotation = Quaternion.LookRotation(cl.e1, cl.c);
                { /* Fabian 01.11.: Erzader als kleine Gruppe Felsbrocken mit leuchtenden Adern statt der braunen Achteck-Platte */
                  var ore = RockKit.OreMat(ps.P.col0); var orng = new System.Random(r.cell); float ox = r.bag ? 3.4f : -3.6f;
                  for (int q = 0; q < 4; q++) { float qs = q == 0 ? .9f : .35f + (float)orng.NextDouble() * .35f; float qa = (float)orng.NextDouble() * 6.283f, qd = q == 0 ? 0 : .7f + (float)orng.NextDouble() * .6f;
                    var go = new GameObject("Erzader"); go.transform.SetParent(bp.root.transform, false); go.transform.localPosition = new Vector3(ox + Mathf.Cos(qa) * qd, -.08f * qs, 1.2f + Mathf.Sin(qa) * qd); go.transform.localScale = Vector3.one * qs * 1.4f; go.transform.localRotation = Quaternion.Euler(0, (float)orng.NextDouble() * 360, 0);
                    go.AddComponent<MeshFilter>().sharedMesh = RockKit.Mesh(orng.Next(RockKit.Variants), q == 0); go.AddComponent<MeshRenderer>().sharedMaterial = ore; } }
                rigViews.Add((bp, r));
            }
        }
        void AnimateRigs()
        {
            foreach (var (bp, r) in rigViews)
            {
                if (!bp.root) continue; bool fault = r.faultK != "";
                if (bp.piston) bp.piston.localPosition = new Vector3(0, bp.pistonY + (r.busy ? Mathf.Sin(Time.time * 3 + r.cell) * .9f : 0), 0);
                if (bp.spin && r.busy) bp.spin.Rotate(Vector3.forward, 60 * Time.deltaTime, Space.Self);
                if (bp.piston && bp.pistonY == 0) bp.piston.localPosition = new Vector3(0, r.busy ? -.75f + .75f * Mathf.Cos(Time.time * .8f + r.cell) : 0, 0); // Bohrgestänge fährt langsam auf und ab
                if (bp.spinUp && r.busy) bp.spinUp.Rotate(Vector3.up, 140 * Time.deltaTime, Space.Self);
                if (bp.swing)
                {
                    // Bagger: schwenkt zum Graben, Ausleger und Stiel heben/senken die Schaufel
                    float ph = Time.time * (r.busy ? 1.1f : .25f) + r.cell, dig = r.busy ? 1 : .15f;
                    bp.swing.localRotation = Quaternion.Euler(0, Mathf.Sin(ph * .5f) * 40 * dig, 0);
                    if (bp.boom) bp.boom.localRotation = Quaternion.Euler(-42 + 14 * Mathf.Sin(ph) * dig, 0, 0);
                    if (bp.stick) bp.stick.localRotation = Quaternion.Euler(105 + 20 * Mathf.Sin(ph + 1.2f) * dig, 0, 0);
                }
                if (bp.lamp) bp.lamp.SetColor("_EmissionColor", fault ? (Mathf.Sin(Time.time * 10) > 0 ? new Color(1, .16f, .16f) * 3 : Color.black) : r.busy ? new Color(.25f, .9f, .54f) * 2.5f : new Color(1, .75f, .3f) * 1.5f);
            }
        }
        readonly List<(LineRenderer l, StSave o)> pipes = new List<(LineRenderer, StSave)>(); readonly List<(Material m, StSave o)> pipeLamps = new List<(Material, StSave)>();
        /// <summary>Senkrechtes Rohrstück aus dem Boden mit Bogen, das seitlich in die Gebäudewand führt.</summary>
        /// <summary>Revisionsdeckel am Boden, wo die unterirdische Leitung unter einem Gebäude verschwindet.</summary>
        void Inlet(Vector3 at, Material steel)
        {
            var c = MeshKit.Cyl(baseRoot, steel, Vector3.zero, .42f, .46f, .07f, 18); c.transform.position = pd.Surf(at, .03f); c.transform.rotation = Quaternion.FromToRotation(Vector3.up, at);
            var g = MeshKit.Cyl(baseRoot, MeshKit.Mat(GameData.Hex("#ffbf4d"), .3f, .5f), Vector3.zero, .5f, .5f, .03f, 18); g.transform.position = pd.Surf(at, .015f); g.transform.rotation = Quaternion.FromToRotation(Vector3.up, at);
        }
        void Riser(Vector3 at, Vector3 wallAt, Material steel)
        {
            float h = 1.1f; var up = at; var p0 = at * (pd.R - .2f); var p1 = at * (pd.R + h);
            var r = MeshKit.Cyl(baseRoot, steel, Vector3.zero, .17f, .17f, h + .2f, 12); r.transform.position = (p0 + p1) / 2; r.transform.rotation = Quaternion.FromToRotation(Vector3.up, up);
            var w = wallAt * (pd.R + h); var dir = w - p1; float len = dir.magnitude;
            if (len > .05f) { var hz = MeshKit.Cyl(baseRoot, steel, Vector3.zero, .17f, .17f, len, 12); hz.transform.position = (p1 + w) / 2; hz.transform.rotation = Quaternion.FromToRotation(Vector3.up, dir.normalized); }
            var elbow = MeshKit.Ball(baseRoot, steel, Vector3.zero, .36f); elbow.transform.position = p1;
            var flange = MeshKit.Cyl(baseRoot, MeshKit.Mat(GameData.Hex("#ffbf4d"), .3f, .5f), Vector3.zero, .26f, .26f, .08f, 14); flange.transform.position = at * (pd.R + .05f); flange.transform.rotation = Quaternion.FromToRotation(Vector3.up, up);
        }
        /// <summary>Unterirdische Trasse: dunkler Streifen auf dem Boden und alle ~9 m ein Schachtdeckel mit Leuchte.</summary>
        void Trench(Vector3 a, Vector3 b, Material dark, Material steel, Material lamp)
        {
            float arc = pd.Arc(a, b); int n = Mathf.Max(6, Mathf.CeilToInt(arc / 1.2f)); var v = new List<Vector3>(); var nm = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i <= n; i++)
            {
                var p = Vector3.Slerp(a, b, i / (float)n).normalized; var q = Vector3.Slerp(a, b, Mathf.Min(1, (i + .5f) / n)).normalized; var tan = (q - p); if (i == n) tan = p - Vector3.Slerp(a, b, (i - .5f) / n).normalized;
                var side = Vector3.Cross(p, tan.normalized).normalized * .32f; v.Add(pd.Surf(p, .035f) - side); v.Add(pd.Surf(p, .035f) + side); nm.Add(p); nm.Add(p);
                if (i < n) { int k = i * 2; t.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 }); }
            }
            if (v.Count >= 3 && Vector3.Dot(Vector3.Cross(v[2] - v[0], v[1] - v[0]), v[0]) < 0) for (int j = 0; j < t.Count; j += 3) { int tmp = t[j + 1]; t[j + 1] = t[j + 2]; t[j + 2] = tmp; }
            var mesh = new Mesh { name = "Trasse" }; mesh.SetVertices(v); mesh.SetTriangles(t, 0); mesh.SetNormals(nm); mesh.RecalculateBounds(); // Normalen zeigen nach außen (doppelseitige Dreiecke hätten Null-Normalen → Lichtfehler)
            var g = new GameObject("Pipeline-Trasse"); g.transform.SetParent(baseRoot, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterial = dark; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            for (float s = 4; s < arc - 3; s += 9)
            {
                var p = Vector3.Slerp(a, b, s / arc).normalized;
                var cap = MeshKit.Cyl(baseRoot, steel, Vector3.zero, .38f, .42f, .08f, 16); cap.transform.position = pd.Surf(p, .04f); cap.transform.rotation = Quaternion.FromToRotation(Vector3.up, p);
                var l = MeshKit.Ball(baseRoot, lamp, Vector3.zero, .14f); l.transform.position = pd.Surf(p, .1f);
            }
        }
        /* Abkippgrube: Trichter mit Rutsche zur Anlage (Fabians grube-Modell ist ein Ring auf flachem Boden – wirkte wie ein Reifen, Fabian 01.11.) */
        /* Fabian 01.11.: Andockstationen (Abkippgruben) an der Entladeanlage sehen nicht gut aus – keine Modelle mehr, die Fahrzeuge halten einfach an der Anlage */
        static void PitAt(Transform t, Vector3 pos, Vector3 toCenter, float houseW) { }
        void BuildOutposts()
        {
            pipes.Clear(); pipeLamps.Clear(); rails.Clear(); var sites = Game.OutpostSites(ps.pid);
            foreach (int cid in sites)
            {
                if (cid < 0 || cid >= pd.N) continue; // andere Planetengröße
                var cl = pd.cells[cid]; var o = ps.sv.outposts.Find(x => x.cell == cid); var d = cl.c;
                if (o != null)
                {
                    var bp = Models.Outpost(ps.P.col0); bp.root.transform.SetParent(baseRoot, false); bp.root.transform.position = pd.Surf(d); bp.root.transform.rotation = Quaternion.LookRotation(cl.e1, d);
                    // Pipeline unterirdisch: kommt seitlich aus dem Pumpenhaus, läuft unter der Oberfläche (sichtbar als Trasse mit Schachtdeckeln)
                    // und steigt erst neben dem Rohstofflager wieder auf, wo sie seitlich in den Silo-Sockel führt.
                    var otr = bp.root.transform; var pump = otr.TransformPoint(new Vector3(-2.2f, 0, 2.5f)).normalized; var pumpWall = otr.TransformPoint(new Vector3(-2.2f, 0, 1.6f)).normalized; /* Pumpenhaus-Vorderwand im Modell */ var roh = ps.lay.pos.ContainsKey("roh") ? ps.lay.pos["roh"] : Vector2.zero;
                    var pl = pd.PlanLocal(pump); var toOut = (pl.magnitude > 1e3f ? Vector2.right : pl - roh); if (toOut.sqrMagnitude < 1e-4f) toOut = Vector2.right; toOut.Normalize();
                    float rfp = GameData.Bld["roh"].fp; var inlet = pd.PlanDir(roh + toOut * (rfp + .9f)); var wall = pd.PlanDir(roh + toOut * (rfp * .8f)); { var A = pd.PlanDir(roh + toOut * (rfp + .9f)) * (pd.R + .22f); var B = pd.PlanDir(roh) * (pd.R + .22f); var D = B - A; float len = D.magnitude, best = 2; D /= len; var T = TrisOf("roh"); for (int i = 0; i + 2 < T.Count; i += 3) if (RayTri(A, D, T[i], T[i + 1], T[i + 2], out float tt) && tt <= len) best = Mathf.Min(best, tt / len); if (best <= 1) wall = (A + (B - A) * best).normalized; else pipeMiss++; } // Rohr endet genau an der Wand des Rohstofflagers
                    var steel = MeshKit.Mat(GameData.Hex("#8a93a3"), .75f, .55f); var dark = MeshKit.Mat(GameData.Hex("#2b2f36"), .1f, .2f);
                    var lampM = new Material(MeshKit.Glow(GameData.Hex("#6ff2d2"), 1.5f));
                    // Pipeline unsichtbar: läuft unter der Erde bis direkt an Pumpenhaus und Lagersockel und taucht dort von unten ein (nur Revisionsdeckel sichtbar)
                    /* Fabian 01.11.: Pipeline ganz im Boden – keine Trasse, keine Deckel, keine Steigrohre sichtbar */
                    pipeLamps.Add((lampM, o)); /* 04.12. (Fabian): kein Zug mehr – das Außenlager schießt per Erzkanone (WorldView.Endlager) */
                }
                else if (Game.ResDone("outpost") || Game.ResDone("drones"))
                {
                    var site = Models.Site(3.2f); site.transform.SetParent(baseRoot, false); site.transform.position = pd.Surf(d, .02f); site.transform.rotation = Quaternion.LookRotation(cl.e1, d);
                }
            }
        }

        static Texture2D beltTex;
        static Texture2D BeltTex()
        {
            if (beltTex) return beltTex; int W = 32, H = 64; beltTex = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat };
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                {
                    float u = Mathf.Abs(x - W / 2f + .5f) / (W / 2f); bool chev = Mathf.Abs(Mathf.Repeat(y + u * 14, 32) - 16) < 3 && u < .8f;
                    /* Fabians Bandfarben: Gurt LC_band, Mitnehmer-Pfeile LC_platte, helle Kante */
                    var c = chev ? new Color(.29f, .314f, .376f) : new Color(.137f, .153f, .18f) * (1 + (x + y) % 3 * .04f); if (u > .9f) c = new Color(.42f, .45f, .5f);
                    px[y * W + x] = (Color32)c;
                }
            beltTex.SetPixels32(px); beltTex.Apply(true); return beltTex;
        }

        /// <summary>Bandhöhe über dem Boden: so hoch, dass Rahmen und Stützen komplett unter dem Band liegen.</summary>
        public static float BeltDeck(BeltDef b) => Mathf.Min(b.h, .5f) + .55f; /* Fabian 01.11.: alle Bänder am Boden (im Prototyp lagen b_rs/b_rap 1,6–2,7 m hoch und schwebten an den Raketen) – Kreuzungen lösen die Brücken */
        const float BW = .42f; // halbe Bandbreite

        /// <summary>Förderband als durchgehendes Profil entlang der Kurve: Lauffläche, Seitenbanden, Rahmen – alles folgt exakt derselben Linie.</summary>
        void BuildBelt(BeltDef b)
        {
            if (b.rp.Length < 2 || Game.HiddenBelt(b)) return; var V = Vis(b); var rp0 = V.rp; int n0 = rp0.Length; var cum0 = V.cum; beltCum[b.id] = cum0; // Bänder laufen auf der geglätteten Linie
            // Band endet genau an der Gebäudewand: Strahlen (Bandmitte + beide Banden, zwei Höhen) gegen die echte Modelloberfläche
            float L0 = cum0[n0 - 1], s0 = 0, s1 = L0, H0 = BeltDeck(b);
            float Edge(string id) => ps.lay.pos.ContainsKey(id) && GameData.Bld.ContainsKey(id) ? (LcKit.HasBelt ? ModelEdge(id) : GameData.Bld[id].fp * .92f) : 0;
            System.Func<float, float> LF = q => Lift(b.id, q);
            bool w0 = WallHit(b.from, rp0, cum0, q => H0 + LF(q), false, out float h0), w1 = WallHit(b.to, rp0, cum0, q => H0 + LF(q), true, out float h1);
            if (w0) s0 = h0 + .02f; else for (float q = 0; q < L0 * .5f; q += .1f) { var pq = PointAt(rp0, cum0, q, out _); if ((pq - ps.lay.pos[b.from]).magnitude >= Edge(b.from)) { s0 = q; break; } }
            if (w1) s1 = h1 - .02f; else for (float q = L0; q > L0 * .5f; q -= .1f) { var pq = PointAt(rp0, cum0, q, out _); if ((pq - ps.lay.pos[b.to]).magnitude >= Edge(b.to)) { s1 = q; break; } }
            /* Fabian 01.11.: Anschlussrahmen nie in die Wand schneiden – an runden Tanks und Kuppeln rückt er so weit vor, dass er nur an der vordersten Stelle anliegt */
            if (w0 && LcKit.HasBelt) s0 += FlushShift(b.from, rp0, cum0, s0, false, H0) + .36f;
            if (w1 && LcKit.HasBelt) s1 -= FlushShift(b.to, rp0, cum0, s1, true, H0) + .36f;
            /* Fabian 11.11.: Anfang und Ende (Anschlussrahmen/Übergabesäule, ragen 0,45 m nach außen) stehen immer ganz auf der Plattform –
               liegt die Wand am Plattformrand (Tanks, Rakete), rückt der Rahmen nach innen und steckt dafür tiefer im Gebäude */
            float sw0 = s0, sw1 = s1; s0 = OnPlat(b.from, rp0, cum0, s0, false); s1 = OnPlat(b.to, rp0, cum0, s1, true); beltWall[b.id] = new Vector2(sw0, sw1); /* sw = Lage an der Wand (für die Prüfung) */
            if (s1 - s0 < 1f) { s0 = 0; s1 = L0; w0 = w1 = false; }
            bool m1 = mergeEnd.TryGetValue(b.id, out float mE), m0 = mergeStart.TryGetValue(b.id, out float mS);
            if (m1) { s1 = Mathf.Min(s1, mE + .45f); w1 = true; } if (m0) { s0 = Mathf.Max(s0, mS - .45f); w0 = true; } // Weiche: mündet seitlich auf das andere Band
            // Kein Wandtreffer (Lücke im Modell oder zu niedrig): überdachter Zulauf bis in die Gebäudemitte, vorne ein Anschlussrahmen
            /* Ohne Wand auf Bandhöhe (Gebäude auf Stelzen, offene Halle): mit Fabians Modellen steht am Modellrand seine Übergabesäule, sonst ein überdachter Zulauf bis in die Mitte */
            bool lcEnd = LcKit.HasBelt;
            if (!w0 && !m0 && !lcEnd) Tunnel(rp0, cum0, Mathf.Max(0, s0 - GameData.Bld[b.from].fp), s0 + .25f, H0 + LF(s0));
            if (!w1 && !m1 && !lcEnd) Tunnel(rp0, cum0, s1 - .25f, Mathf.Min(L0, s1 + GameData.Bld[b.to].fp), H0 + LF(s1));
            if (!m0) Port(rp0, cum0, s0, H0 + LF(s0), false, w0 || !lcEnd); if (!m1) Port(rp0, cum0, s1, H0 + LF(s1), true, w1 || !lcEnd); beltInfo[b.id] = (b, w0, w1, s0, s1, H0, rp0, cum0);
            if (!w0 || !w1) Debug.Log("Lunar Cleanup: Band " + b.id + " ohne Wandtreffer bei " + (!w0 ? b.from + " (" + TrisOf(b.from).Count / 3 + " Dreiecke) " : "") + (!w1 ? b.to + " (" + TrisOf(b.to).Count / 3 + " Dreiecke)" : ""));
            beltTrim[b.id] = new Vector2(s0, s1);
            var rp = Densify(SubPath(rp0, cum0, s0, s1), .4f); int n = rp.Length; /* dichte Punkte: die Lauffläche folgt jeder Brückenrampe genau wie Stützen und Waren */ if (n < 2) return; var cum = new float[n]; for (int i = 1; i < n; i++) cum[i] = cum[i - 1] + (rp[i] - rp[i - 1]).magnitude;
            float H = BeltDeck(b);
            // Lauffläche (Textur läuft mit)
            float yLift = mergeEnd.ContainsKey(b.id) ? .006f : 0; /* Zweig liegt am Y minimal über dem Hauptband – kein Flimmern */
            var deck = Extrude(rp, cum, new[] { new Vector2(-BW, H + yLift), new Vector2(BW, H + yLift) }, false, true, LF, s0);
            var go = new GameObject(b.id); go.transform.SetParent(beltRoot, false); go.AddComponent<MeshFilter>().sharedMesh = deck;
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")); m.SetTexture("_BaseMap", BeltTex()); m.SetFloat("_Smoothness", .3f); m.SetFloat("_Metallic", .2f);
            go.AddComponent<MeshRenderer>().sharedMaterial = m; beltMats.Add(m); bool lc = LcKit.HasBelt;
            var rail = lc ? LcKit.PalMat("LC_stahl", Color.white) : MeshKit.Mat(GameData.Hex("#59606c"), .7f, .5f); var gold = lc ? LcKit.PalMat("LC_akzent", GameData.Hex("#ffbf4d")) : MeshKit.Mat(GameData.Hex("#ffbf4d"), .25f, .45f); var frame = lc ? LcKit.PalMat("LC_dunkel", Color.white) : MeshKit.Mat(GameData.Hex("#2f3540"), .6f, .45f);
            // Seitenbanden: liegen genau an den Bandkanten und folgen jeder Kurve
            /* 10.11.: an Y-Stücken nur Banden außen – wo eine Bande auf der Lauffläche eines verbundenen Bandes liegt, hat sie eine Lücke */
            foreach (var (a0, a1) in RailRuns(b, rp, cum, -1)) AddPart(Extrude(Sub(rp, a0, a1), SubCum(cum, a0, a1), Box2(-BW - .09f, -BW, H - .06f, H + .2f), true, false, LF, s0 + cum[a0]), gold, "Bande links");
            foreach (var (a0, a1) in RailRuns(b, rp, cum, 1)) AddPart(Extrude(Sub(rp, a0, a1), SubCum(cum, a0, a1), Box2(BW, BW + .09f, H - .06f, H + .2f), true, false, LF, s0 + cum[a0]), gold, "Bande rechts");
            // Rahmen unter dem Band
            AddPart(Extrude(rp, cum, Box2(-BW - .06f, BW + .06f, H - .32f, H - .02f), true, false, LF, s0), frame, "Rahmen");
            // Stützen: enden unter dem Rahmen, nie im Band
            var post = MeshKit.Mat(GameData.Hex("#3a4150"), .6f, .45f); float L = cum[n - 1];
            foreach (var (p, tan, top) in SupportSpots(b, rp, cum, s0, H))
            {
                if (lc) /* Fabians Bandstütze, in der Höhe auf diese Stelle gestreckt (normal 0,24 m, hoch 1,24 m) */
                {
                    bool hi = top > .7f; var dc0 = pd.PlanDir(p); var sg = LcKit.Spawn(hi ? "Foerderband/band_stuetze_hoch" : "Foerderband/band_stuetze", beltRoot, Vector3.zero, 0, GameData.Hex("#ffbf4d"));
                    sg.transform.position = dc0 * pd.R; sg.transform.rotation = Quaternion.LookRotation(Tangent(dc0, tan), dc0) * sg.transform.localRotation; var ls = sg.transform.localScale; ls.y *= top / (hi ? 1.23f : .23f); sg.transform.localScale = ls; continue;
                }
                var nrm = new Vector2(-tan.y, tan.x);
                foreach (float sd in new[] { -1f, 1f })
                {
                    var d = pd.PlanDir(p + nrm * (BW - .1f) * sd); var g = MeshKit.Cyl(beltRoot, post, Vector3.zero, .06f, .07f, top, 8); g.transform.position = d * (pd.R + top / 2); g.transform.rotation = Quaternion.FromToRotation(Vector3.up, d);
                    var f = MeshKit.Cyl(beltRoot, rail, Vector3.zero, .14f, .16f, .06f, 10); f.transform.position = d * (pd.R + .03f); f.transform.rotation = Quaternion.FromToRotation(Vector3.up, d);
                }
                var cross = MeshKit.Box(beltRoot, rail, Vector3.zero, new Vector3((BW - .1f) * 2 + .12f, .08f, .1f)); var dc = pd.PlanDir(p); cross.transform.position = dc * (pd.R + top * .45f); cross.transform.rotation = Quaternion.LookRotation(Tangent(dc, tan), dc);
            }
            // Umlenkrollen an den Enden
            foreach (int e in new[] { 0, n - 1 })
            {
                if (e == n - 1 && mergeEnd.ContainsKey(b.id)) continue; /* Y-Ende: keine Rolle quer auf dem Hauptband */
                var tan = (e == 0 ? rp[1] - rp[0] : rp[n - 1] - rp[n - 2]).normalized; var d = pd.PlanDir(rp[e]);
                var r = MeshKit.Cyl(beltRoot, rail, Vector3.zero, .16f, .16f, BW * 2 + .04f, 14); r.transform.position = d * (pd.R + H + LF(e == 0 ? s0 : s1) - .14f); r.transform.rotation = Quaternion.LookRotation(Tangent(d, tan), d) * Quaternion.Euler(0, 0, 90);
            }
        }
        readonly Dictionary<string, Vector2> beltTrim = new Dictionary<string, Vector2>();
        /// <summary>Testfotos: Mitte und Richtung jedes sichtbaren Bandes.</summary>
        public List<(string id, Vector3 dir, Vector3 tan)> BeltViews()
        {
            var r = new List<(string, Vector3, Vector3)>();
            foreach (var kv in beltInfo) { var (b, w0, w1, s0, s1, H, rp, cum) = kv.Value; var p = PointAt(rp, cum, (s0 + s1) / 2, out var tan); var d = pd.PlanDir(p); r.Add((kv.Key, d, Tangent(d, tan))); }
            return r;
        }
        readonly Dictionary<string, List<Vector3>> bTris = new Dictionary<string, List<Vector3>>();
        readonly Dictionary<string, (BeltDef b, bool w0, bool w1, float s0, float s1, float H, Vector2[] rp, float[] cum)> beltInfo = new Dictionary<string, (BeltDef, bool, bool, float, float, float, Vector2[], float[])>();
        int pipeMiss; public readonly List<string> Notes = new List<string>();
        /// <summary>Basis-Prüfung: Bandenden an der Wand, kein Band/keine Stütze durch ein Gebäude, keine Bänder übereinander, Modelle innerhalb ihrer Grundfläche.</summary>
        public List<string> CheckBase()
        {
            var out_ = new List<string>(); Notes.Clear(); var ids = new List<string>(blds.Keys);
            if (ps.plan != null) { if (ps.plan.hasPad) Notes.Add("Landeplatz bei " + ps.plan.pad + " (" + (2 * ps.plan.padH + 1) + " m" + (ps.plan.padOutside ? ", Basis um " + ps.plan.grow.Count + " m² vergrößert" : "") + ")"); else out_.Add("Kein Platz für den Landeplatz – Schiffe würden schweben"); } if (ps.plan == null) out_.Add("Kein Fabrik-Plan"); else { foreach (var e in ps.plan.errors) out_.Add("Planer: " + e); Notes.Add("Fabrik-Planer " + ps.plan.ms + " ms, Lage " + ps.plan.rot + "/" + ps.plan.mir + " " + ps.plan.shift); }
            foreach (var kv in beltInfo)
            {
                var (b, w0, w1, s0, s1, H, rp, cum) = kv.Value; string nm = kv.Key + " (" + b.from + "→" + b.to + ")";
                // Bandenden dürfen nie angehoben sein (Brücke direkt am Ende = hängt in der Luft)
                string BrInfo() { var sbq = new System.Text.StringBuilder(" [s0 " + s0.ToString("0.0") + ", s1 " + s1.ToString("0.0") + ", Brücken"); if (bridges.TryGetValue(kv.Key, out var blq)) foreach (var wq in blq) sbq.Append(" " + wq.x.ToString("0.0") + "–" + wq.y.ToString("0.0") + "↑" + wq.z.ToString("0.0")); return sbq.Append("]").ToString(); }
                if (Lift(kv.Key, s0) > .05f) out_.Add(nm + ": Anfang hängt in der Luft (angehoben)" + BrInfo()); if (Lift(kv.Key, s1) > .05f) out_.Add(nm + ": Ende hängt in der Luft (angehoben)" + BrInfo());
                /* zu enge Kurve: Innenkante läuft sich selbst über (Zacken) */
                { float minR = 9; for (int i = 1; i + 1 < rp.Length; i++) { var u1 = rp[i] - rp[i - 1]; var u2 = rp[i + 1] - rp[i]; float l1 = u1.magnitude, l2 = u2.magnitude; if (l1 < 1e-4f || l2 < 1e-4f) continue; float an = Vector2.Angle(u1, u2) * Mathf.Deg2Rad; if (an < .05f) continue; minR = Mathf.Min(minR, Mathf.Min(l1, l2) / an); } if (minR < BW + .1f) out_.Add(nm + ": Kurve zu eng (Radius " + minR.ToString("0.00") + " m)"); }
                if (sharedEnd.TryGetValue(kv.Key, out var sw) && mergeEnd.ContainsKey(kv.Key) && beltInfo.TryGetValue(sw, out var oth))
                {
                    var pe = PointAt(rp, cum, s1, out _); float hb = H + Lift(kv.Key, s1), md = 1e9f, dh = 9;
                    for (float u = oth.s0; u <= oth.s1; u += .25f) { float d0 = (PointAt(oth.rp, oth.cum, u, out _) - pe).magnitude; if (d0 < md) { md = d0; dh = Mathf.Abs(oth.H + Lift(sw, u) - hb); } }
                    if (md > BW + .25f || dh > .15f) out_.Add(nm + ": Y-Anschluss an " + sw + " trifft das Band nicht (" + md.ToString("0.0") + " m daneben)"); else Notes.Add(nm + ": mündet als Y in " + sw);
                }
                if (!mergeStart.ContainsKey(kv.Key) && ps.lay.pos.ContainsKey(b.from) && GameData.Bld.ContainsKey(b.from) && (PointAt(rp, cum, Mathf.Min(s0 + PORT_OUT, cum[cum.Length - 1]), out _) - ps.lay.pos[b.from]).magnitude > PlatR(b.from) + .02f) out_.Add(nm + ": Anfang steht nicht auf der Plattform von " + b.from);
                if (!mergeEnd.ContainsKey(kv.Key) && ps.lay.pos.ContainsKey(b.to) && GameData.Bld.ContainsKey(b.to) && (PointAt(rp, cum, Mathf.Max(s1 - PORT_OUT, 0), out _) - ps.lay.pos[b.to]).magnitude > PlatR(b.to) + .02f) out_.Add(nm + ": Ende steht nicht auf der Plattform von " + b.to);
                if (!w0) Notes.Add(nm + ": Start über überdachten Zulauf mit " + b.from + " verbunden"); if (!w1) Notes.Add(nm + ": Ende über überdachten Zulauf mit " + b.to + " verbunden");
                /* Stützen: dieselben Plätze wie beim Bauen; Beine nie in einem anderen Band, angehobene Stücke nie länger als 6,5 m ohne Stütze */
                var sub = SubPath(rp, cum, s0, s1); var subCum = new float[sub.Length]; for (int i = 1; i < sub.Length; i++) subCum[i] = subCum[i - 1] + (sub[i] - sub[i - 1]).magnitude;
                var spots = sub.Length >= 2 ? SupportSpots(b, sub, subCum, s0, H) : new List<(Vector2 p, Vector2 tan, float top)>();
                foreach (var (p, tan, top) in spots)
                {
                    var nrm = new Vector2(-tan.y, tan.x);
                    foreach (var ok2 in beltInfo) { if (ok2.Key == kv.Key) continue; var O = ok2.Value; foreach (float sd in new[] { -1f, 1f }) { var lp = p + nrm * (BW - .1f) * sd; for (float u = O.s0; u <= O.s1; u += .2f) { if ((PointAt(O.rp, O.cum, u, out _) - lp).magnitude < BW + .09f + .07f && O.H + Lift(ok2.Key, u) + .2f > 0 && O.H + Lift(ok2.Key, u) - .32f < top) { out_.Add(nm + ": Stütze steht in Band " + ok2.Key); goto legDone; } } } }
                }
                legDone:;
                {
                    float last = -1; bool lifted = false; float runStart = 0; var sPos = new List<float>(); foreach (var sp in spots) { float best = 0, bd = 1e9f; for (float q = 0; q <= subCum[subCum.Length - 1]; q += .1f) { float dd = (PointAt(sub, subCum, q, out _) - sp.p).sqrMagnitude; if (dd < bd) { bd = dd; best = q; } } sPos.Add(best); }
                    for (float q = .5f; q < (s1 - s0) - .5f; q += .25f)
                    {
                        bool up = Lift(kv.Key, s0 + q) > .3f; bool hasSup = sPos.Any(x => Mathf.Abs(x - q) < .13f);
                        if (up && !lifted) { lifted = true; runStart = q; last = q; }
                        if (!up) lifted = false;
                        if (up && hasSup) last = q;
                        if (up && q - last > 6.5f) { out_.Add(nm + ": Brücke ohne Stütze bei " + (s0 + q).ToString("0.0") + " m (liegt nicht auf)"); break; }
                    }
                }
                // Band durch ein Gebäude? (Mitte, Banden, Rahmenunterkante) – an den eigenen Enden 0,1 m Spielraum
                foreach (var id in ids)
                {
                    var T = TrisOf(id); if (T.Count == 0) continue; bool hit = false;
                    float cs0 = beltWall.TryGetValue(kv.Key, out var bw0) ? Mathf.Max(s0, bw0.x) : s0, cs1 = beltWall.TryGetValue(kv.Key, out var bw1) ? Mathf.Min(s1, bw1.y) : s1; /* nach innen gerückte Enden stecken absichtlich im Gebäude */
                    for (float s = cs0 + .1f; s < cs1 - .1f && !hit; s += .25f)
                    {
                        float sb = Mathf.Min(s + .25f, s1 - .1f); var pa = PointAt(rp, cum, s, out var ta); var pb = PointAt(rp, cum, sb, out _); var na = new Vector2(-ta.y, ta.x);
                        float la = Lift(kv.Key, s), lb = Lift(kv.Key, sb);
                        foreach (float side in new[] { 0f, -BW - .09f, BW + .09f }) foreach (float h in new[] { H - .3f, H - .05f, H + .18f })
                            {
                                var A = pd.PlanDir(pa + na * side) * (pd.R + h + la); var B = pd.PlanDir(pb + na * side) * (pd.R + h + lb); var D = B - A; float len = D.magnitude; if (len < 1e-5f) continue; D /= len;
                                if (!hit && HitNear(id, A, D, len) <= len) hit = true;
                            }
                        if (hit) out_.Add(nm + ": läuft bei " + s.ToString("0.0") + " m durch " + id);
                    }
                    // Stützen (senkrecht vom Rahmen bis zum Boden)
                    foreach (var (p, tan, top) in spots)
                    {
                        if (hit) break; var nrm = new Vector2(-tan.y, tan.x);
                        foreach (float sd in new[] { -1f, 1f }) { var d = pd.PlanDir(p + nrm * (BW - .1f) * sd); var A = d * (pd.R + top); var D = -d; if (!hit && HitNear(id, A, D, top - .35f) <= top - .35f) hit = true; } /* Bodenplatten zählen nicht */
                        if (hit) out_.Add(nm + ": Stütze steht in " + id);
                    }
                }
            }
            // Bänder übereinander/nebeneinander zu eng (gleiche Höhe)
            var keys = new List<string>(beltInfo.Keys);
            for (int x = 0; x < keys.Count; x++) for (int y = x + 1; y < keys.Count; y++)
                {
                    var A = beltInfo[keys[x]]; var B = beltInfo[keys[y]]; bool clash = false; float at = 0; if ((A.b.to == B.b.to && (mergeEnd.ContainsKey(keys[x]) || mergeEnd.ContainsKey(keys[y]))) || (A.b.from == B.b.from && (mergeStart.ContainsKey(keys[x]) || mergeStart.ContainsKey(keys[y])))) continue; /* gewollte Y-Zusammenführung */ // Profil: Bandkante +0,2 m, Rahmen −0,32 m
                    for (float s = A.s0 + .8f; s < A.s1 - .8f && !clash; s += .5f) { var pa = PointAt(A.rp, A.cum, s, out _); float ha = A.H + Lift(keys[x], s); for (float u = B.s0 + .8f; u < B.s1 - .8f; u += .5f) if ((PointAt(B.rp, B.cum, u, out _) - pa).magnitude < BW * 2 + .15f && Mathf.Abs(B.H + Lift(keys[y], u) - ha) < .62f) { clash = true; at = s; break; } }
                    if (clash) out_.Add("Bänder " + keys[x] + " und " + keys[y] + " überschneiden sich (bei " + at.ToString("0.0") + " m)");
                }
            // Modelle: ragen sie über ihre Grundfläche hinaus oder berühren sie sich?
            var rad = new Dictionary<string, float>();
            foreach (var id in ids) { var T = TrisOf(id); if (T.Count == 0 || !ps.lay.pos.ContainsKey(id)) continue; var c = ps.lay.pos[id]; float r = 0; foreach (var v in T) r = Mathf.Max(r, (pd.PlanLocal(v.normalized) - c).magnitude); rad[id] = r; }
            foreach (var a in rad.Keys) foreach (var b in rad.Keys) if (string.CompareOrdinal(a, b) < 0 && (ps.lay.pos[a] - ps.lay.pos[b]).magnitude < rad[a] + rad[b] - .05f)
                    {
                        // genauer: liegt ein Eckpunkt von a innerhalb der Hülle von b? (Abstand zum Mittelpunkt kleiner als b's Ausdehnung in dieser Richtung)
                        out_.Add("Gebäude " + a + " und " + b + " kommen sich nahe (Abstand " + (ps.lay.pos[a] - ps.lay.pos[b]).magnitude.ToString("0.0") + " m, Ausdehnung " + rad[a].ToString("0.0") + " + " + rad[b].ToString("0.0") + " m)");
                    }
            // Anschlussrahmen am selben Gebäude zu dicht nebeneinander (Fabian 01.11.: Rahmen Kante an Kante)
            var wallPts = new List<(string bid, Vector2 p, string belt)>();
            foreach (var kv in beltInfo)
            {
                var (b, w0, w1, s0, s1, H, rp, cum) = kv.Value;
                if (w0 && !mergeStart.ContainsKey(kv.Key)) wallPts.Add((b.from, PointAt(rp, cum, s0, out _), kv.Key));
                if (w1 && !mergeEnd.ContainsKey(kv.Key)) wallPts.Add((b.to, PointAt(rp, cum, s1, out _), kv.Key));
            }
            for (int x = 0; x < wallPts.Count; x++) for (int y = x + 1; y < wallPts.Count; y++)
                    if (wallPts[x].bid == wallPts[y].bid && (wallPts[x].p - wallPts[y].p).magnitude < 1.6f)
                        out_.Add("Anschlussrahmen von " + wallPts[x].belt + " und " + wallPts[y].belt + " an " + wallPts[x].bid + " zu dicht (" + (wallPts[x].p - wallPts[y].p).magnitude.ToString("0.0") + " m)");
            /* Pipelines liegen seit 01.11. unsichtbar im Boden – keine Prüfung der Wandtreffer mehr */
            /* Fabian 01.11.: Anschlussrahmen nur an geraden Wandflächen; Ampeln und Laternen nie im Band oder in einem Gebäude */
            foreach (var kv in beltInfo)
            {
                var (b, w0, w1, s0, s1, H, rp, cum) = kv.Value;
                bool in0 = beltWall.TryGetValue(kv.Key, out var bwq) && bwq.x - s0 > .05f, in1 = beltWall.TryGetValue(kv.Key, out var bwr) && s1 - bwr.y > .05f; /* Ende rückt nach innen = größeres s */
                if (w0 && !in0 && blds.ContainsKey(b.from) && FlushShift(b.from, rp, cum, s0 - .36f, false, H) > .08f) out_.Add(kv.Key + ": Ausgang-Rahmen an " + b.from + " schneidet in die Wand");
                if (w1 && !in1 && blds.ContainsKey(b.to) && FlushShift(b.to, rp, cum, s1 + .36f, true, H) > .08f) out_.Add(kv.Key + ": Eingang-Rahmen an " + b.to + " schneidet in die Wand");
            }
            foreach (var id in AmpelIds) { if (!blds.TryGetValue(id, out var bp) || !bp.root) continue; if (SideSpot(bp, out var sp, out _) && !SpotFree(bp.root.transform.TransformPoint(sp), bp)) out_.Add("Ampel an " + id + " steht in einem Band oder Gebäude"); }
            foreach (var q in lampSpots.ToList()) { lampSpots.Remove(q); bool ok = SpotFree(pd.PlanDir(q) * pd.R, null); lampSpots.Add(q); if (!ok) { out_.Add("Laterne bei " + q.ToString("0.0") + " steht in einem Band oder Gebäude"); } }
            return out_;
        }
        /// <summary>Alle Dreiecke eines Gebäudemodells in Weltkoordinaten (ohne Bodenplatte/Lampe).</summary>
        /// <summary>Wie viel weiter vorn als in der Bandmitte die Wand über die Rahmenbreite (±0,67 m, Rahmenhöhe) liegt – um so viel muss der Rahmen vorrücken.</summary>
        float FlushShift(string id, Vector2[] rp, float[] cum, float sHit, bool atEnd, float H)
        {
            var p0 = PointAt(rp, cum, sHit, out var tan); if (!atEnd) tan = -tan; var nrm = new Vector2(-tan.y, tan.x); var start = p0 - tan * 2.3f; float dc = 2.3f, ahead = 0;
            foreach (float side in new[] { -.67f, -.33f, .33f, .67f }) foreach (float h in new[] { H - .3f, H + .1f, H + .55f })
                {
                    var A = pd.PlanDir(start + nrm * side) * (pd.R + h); var B = pd.PlanDir(start + nrm * side + tan * 2.5f) * (pd.R + h); var D = B - A; float len = D.magnitude; if (len < 1e-4f) continue; D /= len;
                    float t = HitNear(id, A, D, len); if (t <= len) ahead = Mathf.Max(ahead, dc - t);
                }
            return Mathf.Clamp(ahead, 0, 2.2f);
        }
        /// <summary>Wie weit das Gebäudemodell in Bodennähe (0–2 m) von seiner Mitte reicht – dort steht die Übergabesäule, wenn das Band keine Wand trifft.</summary>
        float ModelEdge(string id)
        {
            var T = TrisOf(id); var c = ps.lay.pos[id]; float r = 0, fp = GameData.Bld[id].fp;
            for (int i = 0; i < T.Count; i += 3) { var v = T[i]; float h = v.magnitude - pd.R; if (h < .05f || h > 2f) continue; float d = (pd.PlanLocal(v.normalized) - c).magnitude; if (d < fp * 1.6f) r = Mathf.Max(r, d); }
            return r > .5f ? r + .55f : fp * .92f; // Säule (0,7 m tief) steht knapp vor dem äußersten Teil
        }
        /// <summary>10.11.: echte Ausdehnung jedes Modells in der Planebene (bis 3,5 m Höhe) – für die Grundflächen des Fabrik-Planers.</summary>
        public string FootprintDump()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var id in blds.Keys.OrderBy(x => x))
            {
                var T = TrisOf(id); if (T.Count == 0 || !ps.lay.pos.ContainsKey(id)) continue; var c = ps.lay.pos[id]; float mx = 0, my = 0, r = 0, rl = 0;
                foreach (var v in T) { float h = v.magnitude - pd.R; var q = pd.PlanLocal(v.normalized) - c; r = Mathf.Max(r, q.magnitude); if (h > 3.5f) continue; mx = Mathf.Max(mx, Mathf.Abs(q.x)); my = Mathf.Max(my, Mathf.Abs(q.y)); rl = Mathf.Max(rl, q.magnitude); }
                sb.Append(id).Append(' ').Append(mx.ToString("0.0")).Append(' ').Append(my.ToString("0.0")).Append(" r ").Append(rl.ToString("0.0")).Append('/').Append(r.ToString("0.0")).Append(" fp ").Append(GameData.Bld.ContainsKey(id) ? GameData.Bld[id].fp.ToString("0.0") : "-").Append(" | ");
            }
            return sb.ToString();
        }
        List<Vector3> TrisOf(string id)
        {
            if (bTris.TryGetValue(id, out var T)) return T; T = new List<Vector3>(); bTris[id] = T;
            if (!blds.TryGetValue(id, out var bp) || !bp.root) return T;
            foreach (var mf in bp.root.GetComponentsInChildren<MeshFilter>())
            {
                var m = mf.sharedMesh; if (!m || mf.name == "Sockel" || mf.name == "Lampe") continue; Vector3[] v; int[] tr;
                try { if (!m.isReadable) continue; v = m.vertices; tr = m.triangles; } catch (System.Exception) { continue; }
                var M = mf.transform.localToWorldMatrix; for (int i = 0; i < tr.Length; i++) T.Add(M.MultiplyPoint3x4(v[tr[i]]));
            }
            return T;
        }
        // Räumliches Raster der Gebäudedreiecke (Plan-Koordinaten, 0,6-m-Zellen): ein Prüfstrahl testet nur die Dreiecke in seiner Nähe
        const float GridC = .6f;
        readonly Dictionary<string, (Dictionary<long, List<int>> cells, int[] stamp)> tGrid = new Dictionary<string, (Dictionary<long, List<int>>, int[])>();
        int gStamp;
        static long GKey(int x, int y) => ((long)x << 32) ^ (uint)y;
        (Dictionary<long, List<int>> cells, int[] stamp) GridOf(string id)
        {
            var T = TrisOf(id); if (tGrid.TryGetValue(id, out var g) && g.stamp.Length == T.Count / 3 + 1) return g;
            var cells = new Dictionary<long, List<int>>(); 
            for (int i = 0; i + 2 < T.Count; i += 3)
            {
                Vector2 a = pd.PlanLocal(T[i].normalized), b = pd.PlanLocal(T[i + 1].normalized), c = pd.PlanLocal(T[i + 2].normalized);
                int x0 = Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x)) / GridC), x1 = Mathf.FloorToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x)) / GridC), y0 = Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y)) / GridC), y1 = Mathf.FloorToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y)) / GridC);
                if ((x1 - x0) * (y1 - y0) > 400) { x1 = x0 + 20; y1 = y0 + 20; }
                for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) { long k = GKey(x, y); if (!cells.TryGetValue(k, out var l)) { l = new List<int>(); cells[k] = l; } l.Add(i); }
            }
            g = (cells, new int[T.Count / 3 + 1]); tGrid[id] = g; return g;
        }
        /// <summary>Kürzester Treffer (t ≤ len) eines Strahls von A Richtung D gegen das Gebäude, nur Dreiecke in der Nähe; 1e9 = kein Treffer.</summary>
        float HitNear(string id, Vector3 A, Vector3 D, float len)
        {
            var T = TrisOf(id); if (T.Count == 0) return 1e9f; var (cells, stamp) = GridOf(id); gStamp++;
            Vector2 a = pd.PlanLocal(A.normalized), b = pd.PlanLocal((A + D * len).normalized);
            int x0 = Mathf.FloorToInt((Mathf.Min(a.x, b.x) - .05f) / GridC), x1 = Mathf.FloorToInt((Mathf.Max(a.x, b.x) + .05f) / GridC), y0 = Mathf.FloorToInt((Mathf.Min(a.y, b.y) - .05f) / GridC), y1 = Mathf.FloorToInt((Mathf.Max(a.y, b.y) + .05f) / GridC);
            float best = 1e9f;
            for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++)
                {
                    if (!cells.TryGetValue(GKey(x, y), out var l)) continue;
                    foreach (int i in l) { int ti = i / 3; if (stamp[ti] == gStamp) continue; stamp[ti] = gStamp; if (RayTri(A, D, T[i], T[i + 1], T[i + 2], out float t) && t <= len && t < best) best = t; }
                }
            return best;
        }
        static bool RayTri(Vector3 o, Vector3 d, Vector3 a, Vector3 b, Vector3 c, out float t)
        {
            t = 0; var e1 = b - a; var e2 = c - a; var p = Vector3.Cross(d, e2); float det = Vector3.Dot(e1, p); if (Mathf.Abs(det) < 1e-9f) return false;
            float inv = 1 / det; var q = o - a; float u = Vector3.Dot(q, p) * inv; if (u < 0 || u > 1) return false; var r = Vector3.Cross(q, e1); float w = Vector3.Dot(d, r) * inv; if (w < 0 || u + w > 1) return false;
            t = Vector3.Dot(e2, r) * inv; return t >= 0;
        }
        /// <summary>Wo trifft das Band (von der Mitte her) auf die Wand des Gebäudes? Liefert die Bandposition s.</summary>
        bool WallHit(string id, Vector2[] rp, float[] cum, System.Func<float, float> Hs, bool atEnd, out float sHit)
        {
            sHit = 0; var T = TrisOf(id); if (T.Count == 0) return false; float L = cum[cum.Length - 1], st = .25f;
            for (int k = 0; k < 400; k++)
            {
                float sa = atEnd ? L * .5f + k * st : L * .5f - k * st, sb = atEnd ? sa + st : sa - st; if (atEnd ? sa >= L : sa <= 0) break; sb = Mathf.Clamp(sb, 0, L);
                var pa = PointAt(rp, cum, sa, out var ta); var pb = PointAt(rp, cum, sb, out _); var na = new Vector2(-ta.y, ta.x); float best = 2;
                float H = Hs(sa), Hb = Hs(sb);
                foreach (float side in new[] { 0f, -BW - .09f, BW + .09f }) foreach (float h in new[] { -.3f, -.05f, .18f })
                    {
                        var A = pd.PlanDir(pa + na * side) * (pd.R + H + h); var B = pd.PlanDir(pb + na * side) * (pd.R + Hb + h); var D = B - A; float len = D.magnitude; if (len < 1e-5f) continue; D /= len;
                        float th = HitNear(id, A, D, len); if (th <= len) best = Mathf.Min(best, th / len);
                    }
                if (best <= 1) { sHit = sa + (sb - sa) * best; return true; }
            }
            return false;
        }
        /// <summary>Anschluss am Gebäude: Rahmen mit dunkler Öffnung, halb in der Wand – das Band läuft sichtbar hinein bzw. heraus.
        /// Ohne Wandtreffer (Gebäude zu niedrig) steht dort eine Übergabesäule, damit das Band nie in der Luft endet.</summary>
        public const float PORT_OUT = .45f; readonly Dictionary<string, Vector2> beltWall = new Dictionary<string, Vector2>(); // 11.11.: Rahmen nach innen gerückt → steckt absichtlich in der Wand
        static float PlatR(string id) => GameData.Bld.ContainsKey(id) ? GameData.Bld[id].fp - .05f : 0;
        float OnPlat(string id, Vector2[] rp, float[] cum, float s, bool atEnd)
        {
            if (!ps.lay.pos.ContainsKey(id) || !GameData.Bld.ContainsKey(id)) return s; var c = ps.lay.pos[id]; float r = PlatR(id), L = cum[cum.Length - 1];
            for (int k = 0; k < 80; k++)
            {
                var q = PointAt(rp, cum, Mathf.Clamp(atEnd ? s - PORT_OUT : s + PORT_OUT, 0, L), out _); if ((q - c).magnitude <= r) break;
                s += atEnd ? .1f : -.1f; if (s <= 0 || s >= L) break;
            }
            return Mathf.Clamp(s, 0, L);
        }
        void Port(Vector2[] rp, float[] cum, float s, float H, bool atEnd, bool wall)
        {
            var p = PointAt(rp, cum, s, out var tan); if (!atEnd) tan = -tan; var d = pd.PlanDir(p); var fwd = Tangent(d, tan); var rot = Quaternion.LookRotation(fwd, d);
            var steel = MeshKit.Mat(GameData.Hex("#8a93a3"), .7f, .5f); var gold = MeshKit.Mat(GameData.Hex("#ffbf4d"), .25f, .45f); var dark = MeshKit.Mat(GameData.Hex("#101318"), 0, .1f);
            var g = new GameObject(wall ? "Anschluss" : "Übergabe"); g.transform.SetParent(beltRoot, false); g.transform.position = d * pd.R; g.transform.rotation = rot; var t = g.transform;
            float w = BW * 2 + .5f;
            /* Fabians Anschlussmodelle (gleiche Maße wie unten): Eingang am Bandende, Ausgang am Anfang, Übergabesäule ohne Wand */
            if (LcKit.Spawn(wall ? (atEnd ? "Foerderband/anschluss_eingang" : "Foerderband/anschluss_ausgang") : "Foerderband/uebergabe_saeule", t, new Vector3(0, H - .55f, 0), 0, GameData.Hex("#ffbf4d"))) return;
            if (wall)
            {
                // Rahmen: ragt 0,3 m aus der Wand und steckt 0,4 m darin
                MeshKit.Box(t, steel, new Vector3(0, H + .5f, .05f), new Vector3(w, .16f, .7f)); MeshKit.Box(t, steel, new Vector3(0, H - .36f, .05f), new Vector3(w, .12f, .7f));
                foreach (float sx in new[] { -1f, 1f }) MeshKit.Box(t, steel, new Vector3(sx * (w / 2 - .08f), H + .07f, .05f), new Vector3(.16f, .98f, .7f));
                MeshKit.Box(t, dark, new Vector3(0, H + .1f, .14f), new Vector3(w - .3f, .74f, .32f)); // Öffnung: dunkle Fläche knapp vor der Wand
                MeshKit.Box(t, gold, new Vector3(0, H + .6f, -.28f), new Vector3(w, .05f, .06f)); // Warnkante
                // Schutzlamellen über dem Einlauf
                for (int i = 0; i < 4; i++) MeshKit.Box(t, MeshKit.Mat(GameData.Hex("#2b3038"), .3f, .3f), new Vector3(-w / 2 + .3f + i * (w - .6f) / 3, H + .3f, -.22f), new Vector3(.08f, .4f, .02f));
            }
            else
            {
                MeshKit.Box(t, steel, new Vector3(0, (H + .35f) / 2, .25f), new Vector3(w, H + .35f, .7f)); MeshKit.Box(t, dark, new Vector3(0, H + .1f, -.08f), new Vector3(w - .3f, .5f, .06f));
                MeshKit.Box(t, gold, new Vector3(0, H + .38f, .25f), new Vector3(w + .04f, .06f, .74f));
            }
        }

        void Tunnel(Vector2[] rp, float[] cum, float a, float b, float H)
        {
            if (b - a < .3f) return; var sp = SubPath(rp, cum, a, b); var c = new float[sp.Length]; for (int i = 1; i < sp.Length; i++) c[i] = c[i - 1] + (sp[i] - sp[i - 1]).magnitude;
            bool lc = LcKit.HasBelt;
            AddPart(Extrude(sp, c, Box2(-BW - .25f, BW + .25f, H - .42f, H + .58f), true, false), lc ? LcKit.PalMat("LC_stahl", Color.white) : MeshKit.Mat(GameData.Hex("#aeb5c0"), .5f, .5f), "Zulauf");
            AddPart(Extrude(sp, c, Box2(-BW - .27f, BW + .27f, H + .5f, H + .62f), true, false), lc ? LcKit.PalMat("LC_akzent", GameData.Hex("#ffbf4d")) : MeshKit.Mat(GameData.Hex("#ffbf4d"), .25f, .45f), "Zulauf Dach");
        }
        // ---------- Brücken: kreuzen/berühren sich zwei Bänder auf gleicher Höhe, steigt das spätere Band darüber ----------
        readonly Dictionary<string, List<Vector3>> bridges = new Dictionary<string, List<Vector3>>(); // x = von s, y = bis s, z = Anhebung
        public float Lift(string id, float s)
        {
            if (!bridges.TryGetValue(id, out var L)) return 0; float best = 0;
            foreach (var w in L) { float k = s < w.x ? Mathf.SmoothStep(0, 1, 1 - (w.x - s) / 3f) : s > w.y ? Mathf.SmoothStep(0, 1, 1 - (s - w.y) / 3f) : 1; best = Mathf.Max(best, w.z * Mathf.Clamp01(k)); }
            return best;
        }
        // Zusammenführung: laufen zwei Bänder zum selben Gebäude (oder kommen vom selben) und berühren sich kurz davor,
        // mündet das spätere seitlich auf das andere (Weiche) statt daneben ineinander zu laufen.
        readonly Dictionary<string, float> mergeEnd = new Dictionary<string, float>(), mergeStart = new Dictionary<string, float>();
        readonly Dictionary<string, (Vector2[] rp, float[] cum, float k)> vis = new Dictionary<string, (Vector2[], float[], float)>();
        /// <summary>Geglättete Bandlinie (größere Kurvenradien, keine Selbstüberlappung in engen Kurven). k = Längenverhältnis zur Logiklinie.</summary>
        (Vector2[] rp, float[] cum, float k) Vis(BeltDef b)
        {
            if (vis.TryGetValue(b.id, out var v)) return v;
            if (routed.TryGetValue(b.id, out var rr)) { var c0 = new float[rr.Length]; for (int i = 1; i < rr.Length; i++) c0[i] = c0[i - 1] + (rr[i] - rr[i - 1]).magnitude; float Lr = 0; for (int i = 1; i < b.rp.Length; i++) Lr += (b.rp[i] - b.rp[i - 1]).magnitude; v = (rr, c0, c0[c0.Length - 1] / Mathf.Max(.01f, Lr)); vis[b.id] = v; return v; }
            var p = new List<Vector2>(b.rp);
            for (int it = 0; it < 3; it++) { var q = new List<Vector2> { p[0] }; for (int i = 0; i < p.Count - 1; i++) { q.Add(Vector2.Lerp(p[i], p[i + 1], .25f)); q.Add(Vector2.Lerp(p[i], p[i + 1], .75f)); } q.Add(p[p.Count - 1]); p = q; }
            // die ersten/letzten 1,5 m bleiben gerade (Anschluss an die Gebäudewand)
            var arr = p.ToArray(); var c = new float[arr.Length]; for (int i = 1; i < arr.Length; i++) c[i] = c[i - 1] + (arr[i] - arr[i - 1]).magnitude;
            float L0 = 0; for (int i = 1; i < b.rp.Length; i++) L0 += (b.rp[i] - b.rp[i - 1]).magnitude;
            v = (arr, c, c[c.Length - 1] / Mathf.Max(.01f, L0)); vis[b.id] = v; return v;
        }
        const float EndGuard = 4.8f; /* 1,6 m im Gebäude + 3 m Rampe + Rest: Bandenden bleiben am Boden */
        /// <summary>10.11.: keine Brücken mehr (alle Bänder auf einer Höhe, der Planer verhindert Kreuzungen). Hier nur: wo endet ein Zweig sichtbar auf seinem Hauptband?</summary>
        void PlanBridges()
        {
            bridges.Clear(); mergeEnd.Clear(); mergeStart.Clear(); vis.Clear();
            foreach (var kv in sharedEnd)
            {
                var b = ps.lay.belts.FirstOrDefault(x => x.id == kv.Key); if (b == null || ps.plan == null || !ps.plan.merge.TryGetValue(b.id, out var mg)) continue;
                var V = Vis(b); Vector2 m = mg.m; int best = 0; float bd = 1e9f; for (int i = 0; i < V.rp.Length; i++) { float d = (V.rp[i] - m).sqrMagnitude; if (d < bd) { bd = d; best = i; } }
                mergeEnd[b.id] = V.cum[best];
            }
        }
        /// <summary>Liegt der Punkt auf der Grundfläche eines Gebäudes (dort trägt das Gebäude das Band)?</summary>
        bool InFootprint(Vector2 p) { foreach (var id in ps.bld) if (ps.lay.pos.TryGetValue(id, out var c) && GameData.Bld.ContainsKey(id) && (p - c).magnitude < GameData.Bld[id].fp * (id == "sell" || id == "port" ? 1.4f : .95f)) return true; /* Raketenplattform ist eckig */ return false; }
        static float SegDist(Vector2 q, Vector2 a, Vector2 c) { var d = c - a; float l2 = d.sqrMagnitude; float t = l2 > 0 ? Mathf.Clamp01(Vector2.Dot(q - a, d) / l2) : 0; return (q - (a + d * t)).magnitude; }
        /// <summary>Liegt unter Punkt p (Plan) ein anderes, tieferes Band?</summary>
        /// <summary>Stützenplätze (alle ~3 m): nie auf Gebäudeflächen, und beide Beine weit genug neben tiefer liegenden Bändern.
        /// Ist der Regelplatz belegt, wird bis 1,4 m davor/dahinter gesucht – so hat auch eine Brücke Stützen direkt neben dem unteren Band.</summary>
        List<(Vector2 p, Vector2 tan, float top)> SupportSpots(BeltDef b, Vector2[] rp, float[] cum, float s0, float H)
        {
            var res = new List<(Vector2, Vector2, float)>(); float L = cum[cum.Length - 1];
            for (float s = 1f; s < L - .6f; s += 3f)
            {
                foreach (float o in new[] { 0f, .5f, -.5f, 1f, -1f, 1.4f, -1.4f })
                {
                    float q = s + o; if (q < .4f || q > L - .4f) continue;
                    var p = PointAt(rp, cum, q, out var tan); var nrm = new Vector2(-tan.y, tan.x); float hh = H + Lift(b.id, s0 + q);
                    if (InFootprint(p)) continue;
                    bool ok = true; foreach (float sd in new[] { -1f, 1f }) if (UnderBelt(b, p + nrm * (BW - .1f) * sd, hh, BW + .09f + .16f)) { ok = false; break; }
                    if (!ok) continue; res.Add((p, tan, hh - .32f)); break;
                }
            }
            return res;
        }
        bool UnderBelt(BeltDef me, Vector2 p, float H, float r)
        {
            foreach (var o in ps.lay.belts)
            {
                if (o.id == me.id || !Game.BeltLive(ps, o)) continue; var q = Vis(o).rp; float c = 0;
                for (int i = 1; i < q.Length; i++)
                {
                    var d = q[i] - q[i - 1]; float l = d.magnitude; float t = l > 0 ? Mathf.Clamp01(Vector2.Dot(p - q[i - 1], d) / (l * l)) : 0;
                    if ((p - (q[i - 1] + d * t)).magnitude < r && BeltDeck(o) + Lift(o.id, c + t * l) < H - .3f) return true; c += l;
                }
            }
            return false;
        }
        static Vector2[] SubPath(Vector2[] rp, float[] cum, float s0, float s1)
        {
            var o = new List<Vector2> { PointAt(rp, cum, s0, out _) }; for (int i = 1; i < rp.Length - 1; i++) if (cum[i] > s0 && cum[i] < s1) o.Add(rp[i]); o.Add(PointAt(rp, cum, s1, out _));
            return o.ToArray();
        }
        /// <summary>Linie mit Zwischenpunkten (höchstens step Meter Abstand).</summary>
        static Vector2[] Densify(Vector2[] rp, float step)
        {
            var o = new List<Vector2> { rp[0] };
            for (int i = 1; i < rp.Length; i++) { float l = (rp[i] - rp[i - 1]).magnitude; int k = Mathf.Max(1, Mathf.CeilToInt(l / step)); for (int j = 1; j <= k; j++) o.Add(Vector2.Lerp(rp[i - 1], rp[i], j / (float)k)); }
            return o.ToArray();
        }
        static Vector2[] Box2(float x0, float x1, float y0, float y1) => new[] { new Vector2(x0, y0), new Vector2(x1, y0), new Vector2(x1, y1), new Vector2(x0, y1) };
        void AddPart(Mesh mesh, Material mat, string name) { var g = new GameObject(name); g.transform.SetParent(beltRoot, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<MeshRenderer>().sharedMaterial = mat; }
        /// <summary>Zieht ein Querschnitt-Profil (x = seitlich, y = Höhe) entlang der Bandlinie. closed = geschlossener Körper mit Endkappen.</summary>
        /// <summary>10.11.: Abschnitte (Punkt-Indizes) einer Bande, die NICHT auf der Lauffläche eines über ein Y verbundenen Bandes liegen.</summary>
        List<(int a, int b)> RailRuns(BeltDef b, Vector2[] rp, float[] cum, int side)
        {
            int n = rp.Length; var res = new List<(int, int)>();
            var others = new List<Vector2[]>();
            foreach (var kv in sharedEnd)
            {
                string o = kv.Key == b.id ? kv.Value : kv.Value == b.id ? kv.Key : null; if (o == null) continue;
                var ob = ps.lay.belts.FirstOrDefault(x => x.id == o); if (ob == null) continue; var V = Vis(ob); float end = mergeEnd.TryGetValue(o, out var me) ? me + .45f : V.cum[V.cum.Length - 1];
                others.Add(SubPath(V.rp, V.cum, 0, end));
            }
            if (others.Count == 0) { res.Add((0, n - 1)); return res; }
            bool Gap(int i)
            {
                var t = (i < n - 1 ? rp[i + 1] - rp[i] : rp[i] - rp[i - 1]).normalized; var q = rp[i] + new Vector2(-t.y, t.x) * (BW + .045f) * side;
                foreach (var o in others) for (int k = 1; k < o.Length; k++) if (SegDist(q, o[k - 1], o[k]) < BW - .02f) return true;
                return false;
            }
            int st = -1;
            for (int i = 0; i < n; i++) { bool g = Gap(i); if (!g && st < 0) st = i; if ((g || i == n - 1) && st >= 0) { int e = g ? i - 1 : i; if (e > st) res.Add((st, e)); st = -1; } }
            return res;
        }
        static Vector2[] Sub(Vector2[] p, int a, int b) { var o = new Vector2[b - a + 1]; System.Array.Copy(p, a, o, 0, o.Length); return o; }
        static float[] SubCum(float[] c, int a, int b) { var o = new float[b - a + 1]; for (int i = 0; i < o.Length; i++) o[i] = c[a + i] - c[a]; return o; }
        Mesh Extrude(Vector2[] rp, float[] cum, Vector2[] prof, bool closed, bool uvAlong, System.Func<float, float> lift = null, float sOff = 0)
        {
            int n = rp.Length, k = prof.Length; var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            var frames = new (Vector3 o, Vector3 side, Vector3 up)[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 dir = (i < n - 1 ? rp[i + 1] - rp[i] : rp[i] - rp[i - 1]).normalized; float miter = 1;
                if (i > 0 && i < n - 1) { var a = (rp[i] - rp[i - 1]).normalized; var c = (rp[i + 1] - rp[i]).normalized; dir = (a + c).normalized; miter = 1 / Mathf.Max(.5f, Vector2.Dot(dir, a)); }
                var nrm2 = new Vector2(-dir.y, dir.x); var d = pd.PlanDir(rp[i]); var side = (pd.PlanDir(rp[i] + nrm2 * .5f) - d); side = (side - d * Vector3.Dot(side, d)).normalized * miter;
                frames[i] = (d * pd.R, side, d);
            }
            int segs = closed ? k : k - 1;
            for (int j = 0; j < segs; j++)
            {
                var p0 = prof[j]; var p1 = prof[(j + 1) % k]; int b0 = v.Count;
                for (int i = 0; i < n; i++)
                {
                    var f = frames[i];
                    float lh = lift != null ? lift(cum[i] + sOff) : 0; v.Add(f.o + f.side * p0.x + f.up * (p0.y + lh)); v.Add(f.o + f.side * p1.x + f.up * (p1.y + lh));
                    float along = cum[i] / 1.2f; uv.Add(uvAlong ? new Vector2(0, along) : new Vector2(0, cum[i])); uv.Add(uvAlong ? new Vector2(1, along) : new Vector2(1, cum[i]));
                }
                for (int i = 0; i < n - 1; i++) { int a = b0 + i * 2; t.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 }); }
            }
            if (closed)
                foreach (int e in new[] { 0, n - 1 })
                {
                    var f = frames[e]; int c0 = v.Count; float le = lift != null ? lift(cum[e] + sOff) : 0; foreach (var p in prof) { v.Add(f.o + f.side * p.x + f.up * (p.y + le)); uv.Add(Vector2.zero); }
                    for (int j = 1; j < k - 1; j++) t.AddRange(new[] { c0, c0 + j, c0 + j + 1 });
                }
            var mesh = new Mesh { name = "Band", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            // Außenseiten nach außen drehen (Profil-Umlaufrichtung ist beliebig)
            return DoubleSided(mesh);
        }
        static Mesh DoubleSided(Mesh m)
        {
            var v = m.vertices; var uv = m.uv; var t = m.triangles; int n = v.Length; var v2 = new Vector3[n * 2]; var uv2 = new Vector2[n * 2]; var t2 = new int[t.Length * 2];
            for (int i = 0; i < n; i++) { v2[i] = v[i]; v2[i + n] = v[i]; uv2[i] = uv[i]; uv2[i + n] = uv[i]; }
            for (int i = 0; i < t.Length; i += 3) { t2[i] = t[i]; t2[i + 1] = t[i + 1]; t2[i + 2] = t[i + 2]; t2[t.Length + i] = t[i] + n; t2[t.Length + i + 1] = t[i + 2] + n; t2[t.Length + i + 2] = t[i + 1] + n; }
            var r = new Mesh { name = m.name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; r.vertices = v2; r.uv = uv2; r.triangles = t2; r.RecalculateNormals(); r.RecalculateBounds(); return r;
        }
        Vector3 Tangent(Vector3 d, Vector2 tan) { var a = pd.PlanDir(Vector2.zero); var c = pd.cells[pd.baseCell]; var t3 = c.e1 * tan.x + c.e2 * tan.y; return (t3 - d * Vector3.Dot(t3, d)).normalized; }
        static Vector2 PointAt(Vector2[] rp, float[] cum, float s, out Vector2 tan)
        {
            int i = 1; while (i < cum.Length - 1 && cum[i] < s) i++; float seg = Mathf.Max(1e-5f, cum[i] - cum[i - 1]); float t = Mathf.Clamp01((s - cum[i - 1]) / seg);
            tan = (rp[i] - rp[i - 1]).normalized; return Vector2.Lerp(rp[i - 1], rp[i], t);
        }

        // ---------- Himmel ----------
        void BuildSky()
        {
            var th = ps.P.theme; var cam = Camera.main;
            var sky = SpaceSky.For(ps.pid, ps.P);
            if (cam) { cam.clearFlags = CameraClearFlags.Skybox; cam.backgroundColor = th.sky; } RenderSettings.skybox = sky.mat;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            // Umgebungslicht leicht in den Nebelfarben des Himmels getönt
            RenderSettings.ambientSkyColor = Color.Lerp(th.hemiSky, sky.neb1, .3f) * th.hemiI * 1.15f; RenderSettings.ambientEquatorColor = Color.Lerp(Color.Lerp(th.hemiSky, th.hemiGround, .5f), sky.neb2, .25f) * th.hemiI * .85f; RenderSettings.ambientGroundColor = Color.Lerp(th.hemiGround, sky.neb2, .2f) * th.hemiI * .7f;
            amb0 = RenderSettings.ambientSkyColor; amb1 = RenderSettings.ambientEquatorColor; amb2 = RenderSettings.ambientGroundColor;
            RenderSettings.fog = false;
            sun = FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(l => l.type == LightType.Directional && l.name != "Mondlicht");
            if (!sun) { var lg = new GameObject("Sonne"); sun = lg.AddComponent<Light>(); sun.type = LightType.Directional; }
            sun.color = th.sun; sunI0 = th.sunI * 1.15f; sun.intensity = sunI0; sun.shadows = LightShadows.Soft; sun.shadowStrength = .85f;
            // Sternlicht: zweites, farbiges Licht aus Richtung des hellsten Nebels – auch die Nachtseite bleibt sichtbar
            if (!starLight) { var sl = new GameObject("Sternlicht"); sl.transform.SetParent(skyRoot.parent, false); starLight = sl.AddComponent<Light>(); starLight.type = LightType.Directional; starLight.shadows = LightShadows.None; }
            starLight.color = Color.Lerp(sky.neb1, Color.white, .45f); starLight.intensity = .28f; starLight.transform.rotation = Quaternion.LookRotation(-sky.nebDir);
            UpdateSun();
            // Sterne (zusätzlich zum Himmelsbild: wenige funkelnde Punkte davor)
            int nS = 160; var v = new List<Vector3>(); var col = new List<Color>(); var t = new List<int>(); var r = new System.Random(7);
            for (int i = 0; i < nS; i++)
            {
                var d = new Vector3((float)r.NextDouble() * 2 - 1, (float)r.NextDouble() * 2 - 1, (float)r.NextDouble() * 2 - 1).normalized; var p = d * 1800;
                var a = Vector3.Cross(d, Mathf.Abs(d.y) < .9f ? Vector3.up : Vector3.right).normalized; var b = Vector3.Cross(d, a); float s = 1.5f + (float)r.NextDouble() * 3.5f;
                int k = v.Count; v.Add(p - a * s - b * s); v.Add(p + a * s - b * s); v.Add(p + a * s + b * s); v.Add(p - a * s + b * s);
                float br = .5f + (float)r.NextDouble() * .5f; var c = Color.Lerp(Color.white, i % 5 == 0 ? new Color(.7f, .8f, 1) : new Color(1, .9f, .8f), (float)r.NextDouble() * .5f) * br; for (int q = 0; q < 4; q++) col.Add(c);
                t.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
            }
            var sm = new Mesh { name = "Sterne", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; sm.SetVertices(v); sm.SetColors(col); sm.SetTriangles(t, 0); sm.bounds = new Bounds(Vector3.zero, Vector3.one * 4000);
            var sg = new GameObject("Sterne"); sg.transform.SetParent(skyRoot, false); sg.AddComponent<MeshFilter>().sharedMesh = sm;
            var smat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default")); smat.SetTexture("_BaseMap", MeshKit.GlowTex()); MeshKit.MakeTransparent(smat, true); smat.SetColor("_BaseColor", Color.white);
            sg.AddComponent<MeshRenderer>().sharedMaterial = smat;
            // Atmosphärenleuchten hinter dem Planeten
            BuildAtmo(th.hasGlow ? th.glow : new Color(.55f, .68f, .9f), th.hasGlow ? Mathf.Clamp01(.35f + th.glowOp * 2f) : .22f); // Atmosphärenring am Planetenrand (WorldView.Space.cs)
            // Nachbarkörper am Himmel: wie die echten Vorbilder (Erde, Jupiter, Saturn, Neptun, Monde, Sterne)
            BuildSkyBody(ps.pid, th.giant);
        }

        // ---------- sichtbares Wetter (wie im Browser: Teilchen um die Kamera, Nebel, Blitze) ----------
        const int SFX_N = 1400;
        void MakeStorm()
        {
            var g = new GameObject("Sturm"); g.transform.SetParent(transform, false); stormPs = g.AddComponent<ParticleSystem>();
            var main = stormPs.main; main.loop = false; main.playOnAwake = false; main.maxParticles = SFX_N; main.simulationSpace = ParticleSystemSimulationSpace.World; main.startLifetime = 1e6f; main.startSpeed = 0;
            var em = stormPs.emission; em.enabled = false; var sh = stormPs.shape; sh.enabled = false;
            var pr = stormPs.GetComponent<ParticleSystemRenderer>(); var m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default")); m.SetTexture("_BaseMap", MeshKit.GlowTex()); MeshKit.MakeTransparent(m, false); pr.sharedMaterial = m;
            stormP = new ParticleSystem.Particle[SFX_N]; stormSt = new Vector3[SFX_N]; var r = new System.Random(3);
            for (int i = 0; i < SFX_N; i++) stormSt[i] = new Vector3((float)r.NextDouble() * 2 - 1, (float)r.NextDouble() * 2 - 1, (float)r.NextDouble());
            stormI = 0; flash = 0;
        }
        void UpdateStorm()
        {
            if (!stormPs) return; GameData.Storm.TryGetValue(ps.pid, out var L); var st = ps.P.storm; float dt = Time.deltaTime;
            bool on = L != null && Game.StormOn(ps), soon = L != null && st != null && !on && Game.StormIn(ps) <= 30;
            float tgt = MapMode ? 0 : Mathf.Max(on ? (ps.shOn ? .45f : 1) : soon ? .22f : 0, (L != null && L.rad ? .3f : 0));
            stormI = Mathf.Lerp(stormI, tgt, 1 - Mathf.Exp(-1.5f * dt)); float I = stormI;
            if (L == null || I < .01f) { RenderSettings.fog = false; if (stormPs.particleCount > 0) stormPs.Clear(); flash = 0; return; }
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogColor = L.fog; RenderSettings.fogDensity = L.dens * I * .9f;
            var cam = Camera.main; if (!cam) return; var c = cam.transform.position.normalized; float camAlt = cam.transform.position.magnitude - pd.R;
            var e1 = Vector3.Cross(c, Mathf.Abs(c.y) < .9f ? Vector3.up : Vector3.right).normalized; var e2 = Vector3.Cross(c, e1);
            float S0 = Mathf.Max(25, camAlt * 1.6f), H = Mathf.Max(8, camAlt * .35f), R = pd.R; int n = Mathf.FloorToInt(SFX_N * Mathf.Min(1, .25f + I));
            var col = L.col; col.a = .9f * I; float size = L.size * 2.4f * (1 + camAlt / 40) * .35f;
            for (int i = 0; i < SFX_N; i++)
            {
                var s0 = stormSt[i]; float u = s0.x + L.wind * dt / S0 * (.7f + .6f * ((i * 7919) % 10) / 10f), h = s0.z - L.fall * dt / H; if (u > 1) u -= 2; if (h < 0) h += 1; if (h > 1) h -= 1; stormSt[i] = new Vector3(u, s0.y, h);
                float wx = u * S0, wy = s0.y * S0; var d = (c + (e1 * wx + e2 * wy) / R).normalized;
                stormP[i].position = d * (R + .3f + h * H); stormP[i].startSize = i < n ? size : 0; stormP[i].startColor = col; stormP[i].remainingLifetime = 1e5f; stormP[i].startLifetime = 1e6f;
            }
            stormPs.SetParticles(stormP, SFX_N);
            if (L.lightning && (on || L.rad && Random.value < .04f) && Random.value < dt * .8f) flash = 1;
            if (L.embers && on && Random.value < dt * 10) EmitDust((c + e1 * (Random.value - .5f) * S0 / R).normalized, Random.value < .5f ? new Color(1, .48f, .16f) : new Color(1, .69f, .3f), 2);
            if (L.geysers && on && Random.value < dt * 1.2f) EmitDust((c + e1 * (Random.value - .5f) * S0 / R + e2 * (Random.value - .5f) * S0 / R).normalized, new Color(.92f, .96f, 1), 26);
            if (L.rad && Random.value < dt * 3 * I) EmitDust((c + e1 * (Random.value - .5f) * S0 / R + e2 * (Random.value - .5f) * S0 / R).normalized, new Color(.49f, 1, .42f), 3);
            flash = Mathf.Max(0, flash - dt * 5);
            if (flash > 0) { var k = 1 + 2.2f * flash; RenderSettings.ambientSkyColor *= k; RenderSettings.ambientEquatorColor *= k; RenderSettings.ambientGroundColor *= k; }
        }

        void MakeDust()
        {
            var g = new GameObject("Staub"); g.transform.SetParent(transform, false); dust = g.AddComponent<ParticleSystem>();
            var main = dust.main; main.loop = false; main.playOnAwake = false; main.startLifetime = new ParticleSystem.MinMaxCurve(.5f, 1.1f); main.startSpeed = new ParticleSystem.MinMaxCurve(1f, 3f);
            main.startSize = new ParticleSystem.MinMaxCurve(.12f, .32f); main.gravityModifier = 0; main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 2500;
            var em = dust.emission; em.rateOverTime = 0; var sh = dust.shape; sh.shapeType = ParticleSystemShapeType.Hemisphere; sh.radius = .4f;
            var col = dust.colorOverLifetime; col.enabled = true; var grd = new Gradient(); grd.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(.9f, 0), new GradientAlphaKey(0, 1) }); col.color = grd;
            var pr = dust.GetComponent<ParticleSystemRenderer>(); var m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default")); m.SetTexture("_BaseMap", MeshKit.GlowTex()); MeshKit.MakeTransparent(m, false); pr.sharedMaterial = m;
        }
        public void EmitDust(Vector3 dir, Color c, int n)
        {
            if (!dust) return; var ep = new ParticleSystem.EmitParams { position = pd.Surf(dir, .2f), startColor = c, applyShapeToPosition = true };
            dust.transform.rotation = Quaternion.LookRotation(dir); dust.Emit(ep, n);
        }

        // ---------- pro Frame ----------
        void LateUpdate()
        {
            if (ps == null) return;
            if (builtFor != Game.S.planet) return;
            if (ps.baseVersion != builtVersion) BuildBase();
            foreach (var m in beltMats) { var off = m.GetTextureOffset("_BaseMap"); off.y -= Time.deltaTime * 2.4f * Game.Uv("bspeed", ps) * Mathf.Max(.25f, ps.ef) / 1.2f; m.SetTextureOffset("_BaseMap", off); }
            foreach (var (m, o) in pipeLamps) if (m) m.SetColor("_EmissionColor", GameData.Hex("#6ff2d2") * (o.busy ? 1.2f + 1.2f * Mathf.Sin(Time.time * 6) : .25f));
            UpdateSun(); UpdateStorm(); UpdateEndlager(); UpdateTrophy(); UpdateXmas(); UpdateWind(); UpdateWonder(); UpdateFlags(); UpdateBuild29(); UpdateBuild34(); DrawItems(); DrawDebris(); UpdateBeacon(); UpdateWeather(); UpdateCrew(); UpdateFx(); SyncLifters(); SyncVehicles(); UpdateCar(); UpdateMonster(); UpdateHint(); SyncDrones(); SyncCrystals(); SyncCart(); AnimateBuildings(); AnimateRigs(); AnimateRails();
        }

        /// <summary>Tag und Nacht: die Sonne kreist über der Basis (wie im Browser), nachts wird das Umgebungslicht schwächer.</summary>
        void UpdateSun()
        {
            if (!sun) return; var sd = Game.SunDir(ps); sun.transform.rotation = Quaternion.LookRotation(-sd);
            var cam = Camera.main; var cd = cam ? cam.transform.position.normalized : pd.cells[pd.baseCell].c;
            float k = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.14f, .3f, Vector3.Dot(sd, cd)));
            sun.intensity = sunI0; float a = .62f + .38f * k; /* Fabian 03.11.: Nachtseite heller (vorher 34 %) – nur über das Umgebungslicht, ein zweites Licht hätte auf dem Handy Leistung gekostet */
            var cool = new Color(.78f, .86f, 1.12f); float nk = 1 - k; /* nachts leicht kühl-bläulich wie Mondlicht */
            sun.shadowStrength = .85f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.12f, .45f, Vector3.Dot(sd, cd))); // tiefe Sonne: keine meterlangen Schattenstreifen über den Planeten
            RenderSettings.ambientSkyColor = amb0 * a * Color.Lerp(Color.white, cool, nk); RenderSettings.ambientEquatorColor = amb1 * a * Color.Lerp(Color.white, cool, nk); RenderSettings.ambientGroundColor = amb2 * a * Color.Lerp(Color.white, cool, nk * .7f);
            NightF = Mathf.Lerp(NightF, 1 - k, 1 - Mathf.Exp(-3 * Time.deltaTime)); float nf = Mathf.Clamp01((NightF - .2f) / .6f);
            foreach (var L in lamps) if (L) L.intensity = 4.6f * nf; /* hellere Laternen: die Basis liegt nachts im warmen Licht */
            if (lampHead) lampHead.SetColor("_EmissionColor", new Color(.92f, .96f, 1f) * (.1f + 3f * nf));
            foreach (var vp in vehs.Values) if (vp.head) { vp.head.intensity = 3f * nf; vp.head.enabled = nf > .02f; }
            foreach (var vp in vehs.Values) if (vp.headMat) vp.headMat.SetColor("_EmissionColor", new Color(1f, .94f, .78f) * (.15f + 2.85f * nf)); /* tagsüber nur schwach, nachts hell */
            glowRends.RemoveAll(r => !r); foreach (var r in glowRends) r.enabled = nf > .02f;
            if (poolMat) poolMat.SetColor("_BaseColor", new Color(.9f, .94f, 1f, .55f * nf)); if (beamMat) beamMat.SetColor("_BaseColor", new Color(.8f, .9f, 1f, .45f * nf));
        }

        void DrawItems()
        {
            foreach (var l in itemMx.Values) l.Clear();
            foreach (var b in ps.lay.belts)
            {
                if (!beltCum.TryGetValue(b.id, out var cum) || !ps.belts.TryGetValue(b.id, out var items)) continue;
                foreach (var it in items)
                {
                    float sp = it.s / Mathf.Max(.01f, b.L) * cum[cum.Length - 1]; if (beltTrim.TryGetValue(b.id, out var tr) && (sp < tr.x - .2f || sp > (mergeEnd.ContainsKey(b.id) ? cum[cum.Length - 1] - 2.4f : tr.y + .2f))) continue; // im Gebäude: unsichtbar; Zweig: über das Hauptband bis zum Eingang
                    var p = PointAt(Vis(b).rp, cum, sp, out var tan); var d = pd.PlanDir(p);
                    var M = GameData.Mats[it.m]; Vector3 sc = M.shape == "brick" ? new Vector3(.3f, .2f, .5f) : M.shape == "ingot" ? new Vector3(.22f, .16f, .55f) : M.shape == "gem" ? new Vector3(.3f, .3f, .3f) : M.shape == "barrel" ? new Vector3(.32f, .4f, .32f) : new Vector3(.42f, .34f, .42f);
                    var wb = LcKit.Ware(M.key); /* eigenes Warenmodell (Fabian): Ursprung unten, schon in Metern */
                    var mx = wb != null ? Matrix4x4.TRS(d * (pd.R + BeltDeck(b) + Lift(b.id, sp) + .02f), Quaternion.LookRotation(Tangent(d, tan), d), Vector3.one) : Matrix4x4.TRS(d * (pd.R + BeltDeck(b) + Lift(b.id, sp) + .02f + sc.y / 2), Quaternion.LookRotation(Tangent(d, tan), d), sc);
                    if (!itemMx.TryGetValue(it.m, out var list)) { list = new List<Matrix4x4>(); itemMx[it.m] = list; }
                    list.Add(mx);
                }
            }
            foreach (var kv in itemMx)
            {
                if (kv.Value.Count == 0) continue;
                var wm = LcKit.Ware(GameData.Mats[kv.Key].key); if (wm != null) { foreach (var mx in kv.Value) for (int sm = 0; sm < wm.mats.Length; sm++) Graphics.DrawMesh(wm.mesh, mx, wm.mats[sm], 0, null, sm); continue; }
                if (!itemMat.TryGetValue(kv.Key, out var mat)) { var M = GameData.Mats[kv.Key]; mat = M.shape == "gem" ? MeshKit.Mat(M.col, .1f, .9f, M.col * .5f) : MeshKit.Mat(M.col, M.shape == "ingot" ? .85f : .2f, M.shape == "ingot" ? .75f : .45f); itemMat[kv.Key] = mat; }
                var sh0 = GameData.Mats[kv.Key].shape; var mesh0 = sh0 == "barrel" ? MeshKit.CylMesh(.5f, .5f, 1f, 14) : sh0 == "gem" ? MeshKit.Sphere : itemMesh; /* Fässer rund, Kristalle als Kugel – sonst sehen Waren wie Stützen aus */
                foreach (var mx in kv.Value) Graphics.DrawMesh(mesh0, mx, mat, 0); /* einzeln statt Instancing: braucht keine Instancing-Shadervariante (die fehlte im Build – Waren waren unsichtbar) */
            }
        }

        /* Fabian 03.11.: Fahrzeuge fahren nicht mehr ineinander – sie stoßen sich ab und weichen seitlich aus (nur die Darstellung; die Simulation bleibt gleich) */
        readonly Dictionary<int, Vector3> vehOff = new Dictionary<int, Vector3>(); readonly List<(int id, Vector3 p, float r, bool fix)> vehNear = new List<(int, Vector3, float, bool)>();
        static readonly HashSet<string> VehFixed = new HashSet<string> { "unload", "unloadRoh", "rigload", "load", "liftwait", "lifted", "repair", "stdrop", "drop", "mineCr", "boom" };
        void VehAvoid()
        {
            vehNear.Clear();
            foreach (var v in ps.sv.veh) { var T = GameData.Veh[v.type]; if (T.fly || v.mode == "lifted") continue; vehNear.Add((v.id, v.d * pd.R, VehRadius(v.type), VehFixed.Contains(v.mode))); }
            float k = 1 - Mathf.Exp(-5f * Time.deltaTime);
            for (int i = 0; i < vehNear.Count; i++)
            {
                var a = vehNear[i]; vehOff.TryGetValue(a.id, out var off); if (a.fix) { vehOff[a.id] = Vector3.Lerp(off, Vector3.zero, k); continue; }
                Vector3 push = Vector3.zero, pa = a.p + off, up = a.p.normalized;
                for (int j = 0; j < vehNear.Count; j++)
                {
                    if (i == j) continue; var b = vehNear[j]; vehOff.TryGetValue(b.id, out var ob); var d = pa - (b.p + ob); d -= up * Vector3.Dot(d, up); float dist = d.magnitude, min = a.r + b.r;
                    if (dist >= min) continue; if (dist < 1e-3f) d = Vector3.Cross(up, Vector3.right + Vector3.forward * (a.id % 7)).normalized * .01f; push += d.normalized * (min - dist) * (b.fix ? 1f : .6f); /* stehende Fahrzeuge schieben stärker */
                }
                var want = Vector3.ClampMagnitude(off * .985f + push, 3.2f); want -= up * Vector3.Dot(want, up); vehOff[a.id] = Vector3.Lerp(off, want, k);
            }
        }
        static float VehRadius(string type) => type == "truck" || type == "kryokoloss" || type == "lavapanzer" ? 1.7f : type == "staubi" ? .9f : 1.25f;
        int vehSkin = -1;
        void SyncVehicles()
        {
            if (vehSkin != Platform.Version) { vehSkin = Platform.Version; foreach (var vp0 in vehs.Values) if (vp0?.root) Destroy(vp0.root); vehs.Clear(); vehOff.Clear(); } /* 11.11.: Goldene Flotte sofort nach dem Kauf */
            var alive = new HashSet<int>();
            Color acc = ps.P.col0; VehAvoid();
            foreach (var v in ps.sv.veh)
            {
                alive.Add(v.id);
                if (!vehs.TryGetValue(v.id, out var vp)) { vp = Models.Vehicle(GameData.Veh[v.type], acc); vp.root.transform.SetParent(vehRoot, false); vp.root.transform.position = v.d * pd.R; AddHeadlight(vp); AddUnderglow(vp.root, LcKit.BodyColor(GameData.Veh[v.type], acc), GameData.Veh[v.type].fly); vehs[v.id] = vp; }
                float air = v.mode == "lifted" && liftAlt.TryGetValue(v.lift, out var la) ? Mathf.Max(0, la - 2.8f) : 0;
                var tr = vp.root.transform; var target = pd.Surf(vehOff.TryGetValue(v.id, out var vo) ? (v.d * pd.R + vo).normalized : v.d, air); var mv = target - tr.position; var up = GameData.Veh[v.type].fly ? v.d : Vector3.Slerp(v.d, pd.SurfNormal(v.d), .85f); // Bodenfahrzeuge neigen sich mit dem Gelände
                var fwd = mv - up * Vector3.Dot(mv, up);
                Quaternion rot = fwd.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(fwd.normalized, up) : Quaternion.LookRotation(Vector3.ProjectOnPlane(tr.forward, up).normalized + up * 1e-4f, up);
                tr.position = target; tr.rotation = Quaternion.Slerp(tr.rotation, rot, 1 - Mathf.Exp(-8 * Time.deltaTime));
                float spin = mv.magnitude / Mathf.Max(.2f, .38f) * Mathf.Rad2Deg; foreach (var w in vp.wheels) w.Rotate(Vector3.up, spin, Space.Self);
                if (vp.tool) vp.tool.Rotate(Vector3.up, (v.mode == "clean" ? 900 : 60) * Time.deltaTime, Space.Self);
                for (int si = 0; si < vp.sweep.Length; si++) vp.sweep[si].Rotate(Vector3.up, (si % 2 == 0 ? 1 : -1) * (v.mode == "clean" || mv.sqrMagnitude > 1e-6f ? 900 : 120) * Time.deltaTime, Space.Self); /* 03.12.: Besen und Rotoren der Flotte drehen mit */
                if (v.mode == "clean" && Random.value < Time.deltaTime * 12) EmitDust(v.d, GameData.Dirt[pd.cells[v.cell >= 0 ? v.cell : 0].type].lightC, 2);
            }
            foreach (var id in vehs.Keys.Where(k => !alive.Contains(k)).ToList()) { Destroy(vehs[id].root); vehs.Remove(id); vehOff.Remove(id); }
        }

        Material PoolMat()
        {
            if (poolMat) return poolMat; poolMat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default")); poolMat.SetTexture("_BaseMap", MeshKit.GlowTex()); MeshKit.MakeTransparent(poolMat, true); poolMat.SetFloat("_Cull", 0); poolMat.SetColor("_BaseColor", new Color(1f, .78f, .5f, 0)); return poolMat;
        }
        Material BeamMat()
        {
            if (beamMat) return beamMat; beamMat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default")); beamMat.SetTexture("_BaseMap", MeshKit.GlowTex()); MeshKit.MakeTransparent(beamMat, true); beamMat.SetFloat("_Cull", 0); beamMat.SetColor("_BaseColor", new Color(.8f, .9f, 1f, 0)); return beamMat;
        }
        static void NoShadow(GameObject g) { var r = g.GetComponent<MeshRenderer>(); if (r) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; } }
        void AddHeadlight(Models.VehicleParts vp)
        {
            var beam = MeshKit.Part(vp.root.transform, MeshKit.Quad, BeamMat(), new Vector3(0, .06f, 3.2f), new Vector3(4.2f, 6.5f, 1), new Vector3(90, 0, 0)); beam.name = "Lichtkegel"; NoShadow(beam); glowRends.Add(beam.GetComponent<MeshRenderer>());
            var lg = new GameObject("Scheinwerfer"); lg.transform.SetParent(vp.root.transform, false); lg.transform.localPosition = new Vector3(0, 1.1f, .9f); lg.transform.localRotation = Quaternion.Euler(28, 0, 0);
            var L = lg.AddComponent<Light>(); L.type = LightType.Spot; L.range = 11; L.spotAngle = 70; L.innerSpotAngle = 35; L.color = new Color(.85f, .92f, 1f); L.intensity = 0; L.shadows = LightShadows.None; vp.head = L;
        }

        void SyncLifters()
        {
            var alive = new HashSet<int>();
            foreach (var L in ps.sv.lifters)
            {
                alive.Add(L.id);
                if (!lifters.TryGetValue(L.id, out var dp)) { dp = Models.Drone(GameData.Hex("#ffbf4d"), true); dp.root.name = "Lastdrohne"; if (!Kit.Has("space/craft_cargoB") && !LcKit.Has("Drohnen/lastdrohne")) dp.root.transform.localScale = Vector3.one * 2.1f; dp.root.transform.SetParent(vehRoot, false); dp.root.transform.position = L.d * (pd.R + 3); lifters[L.id] = dp; liftAlt[L.id] = 3; }
                float goal = L.mode == "idle" ? 3f : L.mode == "fetch" && ps.pd.Arc(L.d, ps.sv.veh.Find(x => x.id == L.veh)?.d ?? L.d) < 6 ? 4.2f : 14f;
                if (L.mode == "carry" && ps.sv.veh.Find(x => x.id == L.veh) is VehSave cv && ps.pd.Arc(L.d, ps.pd.cells[L.cell].c) < 8) goal = 4.2f;
                float alt = Mathf.Lerp(liftAlt[L.id], goal, 1 - Mathf.Exp(-2f * Time.deltaTime)); liftAlt[L.id] = alt;
                var tr = dp.root.transform; var target = pd.Surf(L.d, alt); var mv = target - tr.position; var up = L.d; var fwd = mv - up * Vector3.Dot(mv, up);
                tr.rotation = Quaternion.Slerp(tr.rotation, fwd.sqrMagnitude > 1e-5f ? Quaternion.LookRotation(fwd.normalized, up) : Quaternion.LookRotation(Vector3.ProjectOnPlane(tr.forward, up).normalized + up * 1e-4f, up), 1 - Mathf.Exp(-4 * Time.deltaTime));
                tr.position = target; foreach (var r in dp.rotors) r.Rotate(Vector3.up, (L.mode != "idle" ? 1800 : 240) * Time.deltaTime, Space.Self);
                if (dp.cargo) dp.cargo.gameObject.SetActive(false);
            }
            foreach (var id in lifters.Keys.Where(k => !alive.Contains(k)).ToList()) { Destroy(lifters[id].root); lifters.Remove(id); liftAlt.Remove(id); }
        }

        // ---------- Leuchtkristalle ----------
        readonly Dictionary<int, (GameObject go, Material glow, int t)> crys = new Dictionary<int, (GameObject, Material, int)>(); string crysFor;
        Material[] crMat, crPool;
        void SyncCrystals()
        {
            if (crysFor != ps.pid) { foreach (var c in crys.Values) if (c.go) Destroy(c.go); crys.Clear(); crysFor = ps.pid; }
            if (crMat == null)
            {
                int n = Game.CrystalTypes.Length; crMat = new Material[n]; crPool = new Material[n];
                for (int i = 0; i < n; i++) { var col = GameData.Hex(Game.CrystalTypes[i].col); crMat[i] = MeshKit.Mat(col * .55f, .1f, .95f, col * 2.2f); var pm = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default")); pm.SetTexture("_BaseMap", MeshKit.GlowTex()); MeshKit.MakeTransparent(pm, true); pm.SetFloat("_Cull", 0); pm.SetColor("_BaseColor", new Color(col.r, col.g, col.b, .55f)); crPool[i] = pm; }
            }
            var alive = new HashSet<int>();
            foreach (var c in ps.sv.crystals)
            {
                alive.Add(c.id);
                if (!crys.TryGetValue(c.id, out var cv))
                {
                    var g = new GameObject("Leuchtkristall"); g.transform.SetParent(vehRoot, false); var d = Game.CrystalDir(ps, c);
                    g.transform.position = pd.Surf(d); g.transform.rotation = Quaternion.FromToRotation(Vector3.up, pd.SurfNormal(d)) * Quaternion.Euler(0, c.id * 47 % 360, 0);
                    // Kristallbüschel: eigenes Modell (Kristallteile in der Farbe der Sorte) oder ein großer Mittelkristall und 6 schräge Spitzen auf einem dunklen Gesteinssockel
                    var lcc = LcKit.Spawn("Welt/leuchtkristall", g.transform, Vector3.zero, 0, crMat[c.t].color);
                    if (lcc) { foreach (var r in lcc.GetComponentsInChildren<Renderer>()) { var ms = r.sharedMaterials; for (int q = 0; q < ms.Length; q++) if (ms[q] && (ms[q].name.Contains("kristall") || ms[q].IsKeywordEnabled("_EMISSION"))) ms[q] = crMat[c.t]; r.sharedMaterials = ms; } lcc.transform.localScale *= 1.05f; }
                    else {
                    MeshKit.Cyl(g.transform, MeshKit.Mat(GameData.Hex("#3a3632"), 0, .15f), new Vector3(0, .08f, 0), .45f, .6f, .2f, 7);
                    MeshKit.Cyl(g.transform, crMat[c.t], new Vector3(0, .8f, 0), 0, .26f, 1.5f, 6);
                    for (int k = 0; k < 6; k++) { float tilt = 22 + (c.id * 13 + k * 29) % 24, len = .6f + ((c.id + k * 7) % 5) * .12f; var rot = Quaternion.Euler(0, k * 60 + c.id * 11, 0) * Quaternion.Euler(tilt, 0, 0); MeshKit.Cyl(g.transform, crMat[c.t], rot * new Vector3(0, len / 2, 0) + rot * Vector3.forward * .1f, 0, .14f, len, 5, rot.eulerAngles); }
                    }
                    { var sch = MeshKit.Part(g.transform, MeshKit.Quad, crPool[c.t], new Vector3(0, .05f, 0), new Vector3(4.5f, 4.5f, 1), new Vector3(90, 0, 0)); sch.name = "Schein"; NoShadow(sch); } /* der Leuchtschein wirft keinen eckigen Schatten */
                    cv = (g, crMat[c.t], c.t); crys[c.id] = cv;
                }
                float s = (.35f + .95f * c.g) * 1.5f; cv.go.transform.localScale = Vector3.one * s * (1 + .03f * Mathf.Sin(Time.time * 2 + c.id));
            }
            foreach (var id in crys.Keys.Where(k => !alive.Contains(k)).ToList()) { if (crys[id].go) { EmitDust(crys[id].go.transform.position.normalized, GameData.Hex(Game.CrystalTypes[crys[id].t].col), 18); Destroy(crys[id].go); } crys.Remove(id); }
            // leichtes Pulsieren der Leuchtkraft
            for (int i = 0; i < crMat.Length; i++) crMat[i].SetColor("_EmissionColor", GameData.Hex(Game.CrystalTypes[i].col) * (1.8f + .6f * Mathf.Sin(Time.time * 1.7f + i)));
        }
        void SyncDrones()
        {
            var alive = new HashSet<int>();
            foreach (var dr in ps.sv.drones)
            {
                alive.Add(dr.id);
                if (!drones.TryGetValue(dr.id, out var dp)) { dp = Models.Drone(ps.P.col0); dp.root.transform.SetParent(vehRoot, false); dp.root.transform.position = dr.d * (pd.R + 2); drones[dr.id] = dp; droneAlt[dr.id] = 2; }
                bool low = dr.mode == "load" || dr.mode == "stdrop" || dr.mode == "drop" || (dr.mode == "idle" && !dr.busy);
                float goal = dr.mode == "load" ? 3.2f : dr.mode == "stdrop" ? 7.5f : low ? 2.4f : 12f, alt = Mathf.Lerp(droneAlt[dr.id], goal, 1 - Mathf.Exp(-2.5f * Time.deltaTime)); droneAlt[dr.id] = alt;
                var tr = dp.root.transform; var target = pd.Surf(dr.d, alt + Mathf.Sin(Time.time * 2 + dr.id) * .15f); var mv = target - tr.position; var up = dr.d;
                var fwd = mv - up * Vector3.Dot(mv, up);
                if (fwd.sqrMagnitude > 1e-5f) tr.rotation = Quaternion.Slerp(tr.rotation, Quaternion.LookRotation(fwd.normalized, up) * Quaternion.Euler(Mathf.Min(14, fwd.magnitude / Mathf.Max(1e-3f, Time.deltaTime) * 1.2f), 0, 0), 1 - Mathf.Exp(-5 * Time.deltaTime));
                else tr.rotation = Quaternion.Slerp(tr.rotation, Quaternion.LookRotation(Vector3.ProjectOnPlane(tr.forward, up).normalized + up * 1e-4f, up), 1 - Mathf.Exp(-5 * Time.deltaTime));
                tr.position = target;
                foreach (var r in dp.rotors) r.Rotate(Vector3.up, (dr.busy || dr.mode != "idle" ? 2200 : 300) * Time.deltaTime, Space.Self);
                if (dp.cargo) dp.cargo.gameObject.SetActive(Game.Sum(dr.tank) > .05f);
            }
            foreach (var id in drones.Keys.Where(k => !alive.Contains(k)).ToList()) { Destroy(drones[id].root); drones.Remove(id); droneAlt.Remove(id); }
        }

        Models.DroneParts cartDp; bool cartFly; GameObject depotGo; Transform depotCrates; int depotN = -1; string depotFor; int depotVer = -1;
        void SyncCart()
        {
            var c = ps.sv.cart; bool fly = Game.Hard; SyncDepot(); UpdateWaveMark(); SyncPylons();
            if (!c.owned) { if (cartGo) Destroy(cartGo); cartGo = null; return; }
            if (cartGo && cartFly != fly) { Destroy(cartGo); cartGo = null; }
            if (!cartGo)
            {
                cartFly = fly;
                if (fly) { cartDp = Models.Drone(GameData.Hex("#ffbf4d"), false); cartGo = cartDp.root; cartGo.name = "Sammelshuttle"; cartGo.transform.localScale *= 1.6f; } /* Fabian 03.11.: Hard Mode – fliegendes Sammelshuttle */
                else { cartDp = null; cartGo = Models.Cart(); }
                cartGo.transform.SetParent(vehRoot, false); cartGo.transform.position = pd.Surf(c.d, fly ? 7 : 0);
            }
            var tr = cartGo.transform; bool low = c.mode == "wait" || c.mode == "drop"; float alt = !fly ? 0 : (low ? 3.2f : 7f) + Mathf.Sin(Time.time * 2.1f) * .25f;
            var target = pd.Surf(c.d, alt); var mv = target - tr.position; var fwd = mv - c.d * Vector3.Dot(mv, c.d);
            if (fwd.sqrMagnitude > 1e-6f) tr.rotation = Quaternion.Slerp(tr.rotation, Quaternion.LookRotation(fwd.normalized, c.d), 1 - Mathf.Exp(-8 * Time.deltaTime));
            else tr.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(tr.forward, c.d).normalized + c.d * 1e-4f, c.d);
            tr.position = fly ? Vector3.Lerp(tr.position, target, 1 - Mathf.Exp(-6 * Time.deltaTime)) : target;
            if (cartDp != null) foreach (var r in cartDp.rotors) if (r) r.Rotate(Vector3.up, 1800 * Time.deltaTime, Space.Self);
        }
        /// <summary>Zwischenlager des Sammelshuttles: Landeplatz mit Kisten, je voller, desto mehr Kisten.</summary>
        void SyncDepot()
        {
            bool show = Game.Hard; if (depotFor != ps.pid || depotVer != ps.baseVersion || (depotGo != null) != show) { if (depotGo) Destroy(depotGo); depotGo = null; depotN = -1; depotFor = ps.pid; depotVer = ps.baseVersion; }
            if (!show) return;
            if (!depotGo)
            {
                var p = Game.DepotPos(ps); var d = pd.PlanDir(p); depotGo = new GameObject("Zwischenlager"); depotGo.transform.SetParent(transform, false);
                depotGo.transform.position = pd.Surf(d, 0); depotGo.transform.rotation = Quaternion.FromToRotation(Vector3.up, d);
                var padM = MeshKit.Mat(new Color(.22f, .25f, .3f), .2f, .5f); MeshKit.Cyl(depotGo.transform, padM, new Vector3(0, .05f, 0), 2.4f, 2.5f, .12f, 24);
                var ring = MeshKit.Cyl(depotGo.transform, MeshKit.Glow(GameData.Hex("#ffbf4d"), 1.6f), new Vector3(0, .13f, 0), 2.1f, 2.1f, .03f, 24); NoShadow(ring);
                depotCrates = new GameObject("Kisten").transform; depotCrates.SetParent(depotGo.transform, false);
            }
            float cap = Mathf.Max(1, Game.CartCap()); int n = Mathf.Clamp(Mathf.CeilToInt(Game.DepotSum(ps) / cap * 2), 0, 12);
            if (n != depotN)
            {
                depotN = n; foreach (Transform t in depotCrates) Destroy(t.gameObject); var cm = MeshKit.Mat(new Color(.62f, .48f, .28f), 0, .6f);
                for (int i = 0; i < n; i++) { int layer = i / 4, k = i % 4; var pos = new Vector3((k % 2 - .5f) * 1.1f, .45f + layer * .85f, (k / 2 - .5f) * 1.1f); MeshKit.Box(depotCrates, cm, pos, new Vector3(.9f, .8f, .9f)); }
            }
        }

        // Leuchtsäule über einem Ereignis-Ort (z. B. Wrack-Absturz)
        GameObject beacon; Material beaconMat;
        void UpdateBeacon()
        {
            var p = Game.EventPlace(ps);
            if (!p.HasValue) { if (beacon) beacon.SetActive(false); return; }
            if (!beacon)
            {
                /* Fabian 01.11.: noch dezenter – ein feiner, durchsichtiger Goldschimmer mit aufsteigenden Funken statt eines grellen Strahls */
                beaconMat = MeshKit.Mat(new Color(1f, .8f, .45f), 0, .2f, new Color(1f, .72f, .35f) * .35f); beaconMat = new Material(beaconMat); MeshKit.MakeTransparent(beaconMat, true);
                beacon = MeshKit.Cyl(transform, beaconMat, Vector3.zero, .1f, .26f, 26, 16); beacon.name = "Ereignis";
                var r = beacon.GetComponent<MeshRenderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
                var sp = new GameObject("Funken"); sp.transform.SetParent(beacon.transform, false); sp.transform.localPosition = new Vector3(0, -12.6f, 0);
                var p2 = sp.AddComponent<ParticleSystem>(); p2.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var m = p2.main; m.loop = true; m.startLifetime = new ParticleSystem.MinMaxCurve(3f, 5f); m.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 2.6f); m.startSize = new ParticleSystem.MinMaxCurve(.07f, .17f); m.maxParticles = 80;
                m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, .85f, .4f, .9f), new Color(1f, 1f, .8f, .9f)); m.simulationSpace = ParticleSystemSimulationSpace.Local;
                var sh = p2.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 4; sh.radius = .35f; sh.rotation = new Vector3(-90, 0, 0);
                var em = p2.emission; em.rateOverTime = 7;
                var co = p2.colorOverLifetime; co.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .15f), new GradientAlphaKey(.7f, .6f), new GradientAlphaKey(0, 1) }); co.color = gr;
                var spm = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default")); spm.SetTexture("_BaseMap", MeshKit.GlowTex()); MeshKit.MakeTransparent(spm, true);
                var pr = p2.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = spm; pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; p2.Play();
            }
            beacon.SetActive(!MapMode); var d = p.Value; beacon.transform.position = pd.Surf(d, 13); beacon.transform.rotation = Quaternion.FromToRotation(Vector3.up, d);
            beaconMat.SetColor("_BaseColor", new Color(1f, .82f, .5f, .035f + .015f * Mathf.Sin(Time.time * 1.6f))); /* sanftes Atmen */
        }
        public void LaunchRocket() { rocketT = 0; }

        void AnimateBuildings()
        {
            float t = Time.time;
            if (blds.TryGetValue("presse", out var pr) && pr.piston) { bool on = ps.mach["presse"].cur >= 0; float y = on ? pr.pistonY - .5f * Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 1.6f)), 3) : pr.pistonY; pr.piston.localPosition = new Vector3(0, y, 0); }
            if (blds.TryGetValue("research", out var rs) && rs.spin) rs.spin.Rotate(Vector3.up, 20 * Time.deltaTime, Space.Self);
            foreach (var (sid, sp) in new[] { ("hangar", 45f), ("werkstatt", 8f), ("lifter", 6f) }) if (blds.TryGetValue(sid, out var sb) && sb.spin) sb.spin.Rotate(Vector3.up, sp * Time.deltaTime, Space.Self); // Radar, Kranhaken (eigene Modelle)
            if (blds.TryGetValue("sell", out var sl) && sl.rocket)
            {
                if (rocketT >= 0)
                {
                    rocketT += Time.deltaTime; float h = rocketT < .5f ? 0 : Mathf.Pow(rocketT - .5f, 2.2f) * 14;
                    sl.rocket.localPosition = new Vector3(0, sl.rocketY + h, 0);
                    if (rocketT < 3.5f && Random.value < .9f) EmitDust(sl.rocket.position.normalized, new Color(1, .7f, .35f), 3);
                    if (rocketT > 4) { rocketT = -1; landT = 0; sl.rocket.localPosition = new Vector3(0, sl.rocketY + 70, 0); }
                }
                else if (landT >= 0)
                {
                    // Landung: kommt von oben zurück, bremst mit Triebwerksfeuer ab und setzt sanft auf der Plattform auf
                    landT += Time.deltaTime; float k = Mathf.Clamp01((landT - 2f) / 5f); float h = 70 * Mathf.Pow(1 - k, 2.4f);
                    sl.rocket.localPosition = new Vector3(0, sl.rocketY + h, 0); sl.rocket.gameObject.SetActive(landT > 2f);
                    if (landT > 2f && h < 14 && h > .05f && Random.value < .8f) EmitDust(sl.rocket.position.normalized, new Color(1, .7f, .35f), 2);
                    if (k >= 1) { landT = -1; sl.rocket.localPosition = new Vector3(0, sl.rocketY, 0); }
                }
            }
        }
    }

    /// <summary>Leuchtschein dreht sich immer zur Kamera (bleibt, wo er ist).</summary>
    public class Billboard : MonoBehaviour
    {
        void LateUpdate() { var c = Camera.main; if (!c) return; transform.rotation = Quaternion.LookRotation(transform.position - c.transform.position, c.transform.up); }
    }
}
