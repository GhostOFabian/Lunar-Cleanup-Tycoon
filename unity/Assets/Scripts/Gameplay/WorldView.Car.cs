// Fabian 02.12.: dein Putzflitzer in der Welt – parkt, wo du ausgestiegen bist; beim Fahren drehen Räder, Walze und Seitenbesen,
// nachts leuchten die Scheinwerfer (immer etwas, solange du fährst). Mit dem Upgrade „Putzgleiter“ wird daraus ein Fluggerät,
// das in 3 m Höhe schwebt, sich in Kurven neigt und beim Aussteigen landet. Wird bei jedem Planetenwechsel neu gebaut.
using LunarCleanup.Core;
using UnityEngine;

namespace LunarCleanup.Gameplay
{
    public partial class WorldView
    {
        Models.VehicleParts car; string carFor; int carTierShown = -1, carTierBuilt = -1; Transform carExtras; float toolW0 = -1;
        static readonly string[] CarColors = { "#6ff2d2", "#7fd8ff", "#b98cff", "#e3b341" }; /* Lackierung je Ausbaustufe */
        readonly System.Collections.Generic.List<(Models.VehicleParts vp, Transform bar)> trailers = new System.Collections.Generic.List<(Models.VehicleParts, Transform)>(); Vector3 carLast, carH; float carSpin, carAlt, carBank; bool carFly;
        public Vector3 CarPos => car != null && car.root ? car.root.transform.position : Vector3.zero;
        void UpdateCar()
        {
            if (ps == null) return;
            bool on = Game.DriveOpen, fly = on && Game.Flying;
            if (car != null && (!on || carFor != ps.pid || !car.root || carFly != fly || (!fly && carTierBuilt != Game.CarTier))) { if (car.root) Destroy(car.root); car = null; carTierShown = -1; toolW0 = -1; ClearTrailers(); }
            if (!on) { ClearTrailers(); return; }
            if (car == null)
            {
                carTierBuilt = Game.CarTier; car = fly ? LcKit.Glider(GameData.Hex("#6ff2d2")) : LcKit.Car(GameData.Hex(CarColors[Mathf.Clamp(carTierBuilt, 0, 3)])); if (car != null && !fly) car.root.transform.localScale = Vector3.one * Game.CarScale; if (car == null) return; carFor = ps.pid; carFly = fly;
                car.root.transform.SetParent(vehRoot, false); AddHeadlight(car); if (fly) { var beam = car.root.transform.Find("Lichtkegel"); if (beam) { glowRends.Remove(beam.GetComponent<MeshRenderer>()); Destroy(beam.gameObject); } } /* kein Lichtkegel in der Luft */ Game.CarPose(ps, out var d0, out carH); carAlt = fly && Game.Driving ? 3.2f : 0; car.root.transform.position = pd.Surf(d0, carAlt); carLast = car.root.transform.position;
            }
            Game.CarPose(ps, out var d, out var h);
            var tr = car.root.transform;
            carAlt = Mathf.Lerp(carAlt, fly && Game.Driving ? 3.2f + .15f * Mathf.Sin(Time.time * 2.1f) : 0, 1 - Mathf.Exp(-2.5f * Time.deltaTime));
            var up = fly ? d : Vector3.Slerp(d, pd.SurfNormal(d), .85f);
            if (fly) { float turn = Vector3.SignedAngle(carH, h, d) / Mathf.Max(Time.deltaTime, 1e-3f); carBank = Mathf.Lerp(carBank, Mathf.Clamp(-turn * .12f, -28, 28), 1 - Mathf.Exp(-5 * Time.deltaTime)); }
            carH = h;
            var f = h - up * Vector3.Dot(h, up);
            var target = pd.Surf(d, carAlt); tr.position = target;
            if (f.sqrMagnitude > 1e-6f) { var rot = Quaternion.LookRotation(f.normalized, up); if (fly) rot = rot * Quaternion.Euler(-Game.DriveV * 1.2f, 0, carBank); tr.rotation = Quaternion.Slerp(tr.rotation, rot, 1 - Mathf.Exp(-14 * Time.deltaTime)); }
            float mv = (target - carLast).magnitude; carLast = target;
            foreach (var w in car.wheels) w.Rotate(Vector3.up, mv / .36f * Mathf.Rad2Deg, Space.Self);
            /* 02.12. (Fabian): Walze, Seitenbesen und Propeller drehen sich, solange du drin sitzt – schneller, wenn du fährst */
            carSpin = Mathf.Lerp(carSpin, Game.Driving ? .35f + .65f * Mathf.Clamp01(Game.DriveV / 4f) : 0, 1 - Mathf.Exp(-4 * Time.deltaTime));
            if (car.tool) car.tool.Rotate(Vector3.up, (fly ? 600 : -1100) * carSpin * Time.deltaTime, Space.Self);
            for (int i = 0; i < car.sweep.Length; i++) car.sweep[i].Rotate(Vector3.up, (i % 2 == 0 ? 1 : -1) * (fly ? 2400 : 720) * (fly ? Mathf.Max(carSpin, carAlt > .3f ? .6f : 0) : carSpin) * Time.deltaTime, Space.Self);
            float nf = Mathf.Clamp01((NightF - .2f) / .6f), lit = Game.Driving ? Mathf.Max(.35f, nf) : nf;
            if (car.head) { car.head.intensity = 3f * lit; car.head.enabled = lit > .02f; }
            if (!fly) { UpdateCarLook(); UpdateTrailers(d, h); } else ClearTrailers();
            if (Game.Driving && Game.DriveV > 1f && Random.value < Time.deltaTime * 14) { var c = pd.CellOf(d); if (c >= 0 && !ps.clean[c]) EmitDust(fly ? d : (d + h * 1.6f / pd.R).normalized, GameData.Dirt[pd.cells[c].type].lightC, 3); }
        }

        /* ---------- Fabian 02.12.: Aussehen je Ausbaustufe ---------- */
        void UpdateCarLook()
        {
            if (car.tool) { if (toolW0 < 0) toolW0 = car.tool.localScale.y; var sc = car.tool.localScale; sc.y = toolW0 * Game.Uv("cwidth"); car.tool.localScale = sc; } /* Walze wird mit „Breitere Walze“ sichtbar breiter */
            int tier = Game.CarTier; if (tier == carTierShown) return; carTierShown = tier;
            if (carExtras) Destroy(carExtras.gameObject); carExtras = new GameObject("Ausbau").transform; carExtras.SetParent(car.root.transform, false);
            var mint = MeshKit.Mat(GameData.Hex("#6ff2d2"), .3f, .6f, GameData.Hex("#6ff2d2") * .6f); var gold = MeshKit.Mat(GameData.Hex("#e3b341"), .85f, .75f); var dark = MeshKit.Mat(new Color(.12f, .13f, .16f), .5f, .5f);
            void B(Material m, Vector3 p, Vector3 s, Vector3 e = default) { var g = MeshKit.Part(carExtras, MeshKit.Cube, m, p, s, e); NoShadow(g); }
            if (tier >= 1) /* Stufe 1: Lichtleiste auf dem Dach, Seitenschweller */
            {
                B(dark, new Vector3(0, 1.32f, .15f), new Vector3(1.0f, .08f, .22f)); B(mint, new Vector3(-.3f, 1.38f, .15f), new Vector3(.32f, .07f, .16f)); B(mint, new Vector3(.3f, 1.38f, .15f), new Vector3(.32f, .07f, .16f));
                foreach (float x in new[] { -.92f, .92f }) B(mint, new Vector3(x, .32f, 0), new Vector3(.06f, .12f, 1.9f));
            }
            if (tier >= 2) /* Stufe 2: Heckflügel und Doppelauspuff */
            {
                B(dark, new Vector3(0, 1.0f, -1.22f), new Vector3(1.3f, .04f, .24f), new Vector3(-6, 0, 0)); /* 03.12.: dezenter */
                foreach (float x in new[] { -.62f, .62f }) B(dark, new Vector3(x, .85f, -1.15f), new Vector3(.06f, .35f, .12f));
                foreach (float x in new[] { -.3f, .3f }) { var ex = MeshKit.Part(carExtras, MeshKit.CylMesh(.07f, .07f, .3f, 10), gold, new Vector3(x, .38f, -1.42f), Vector3.one, new Vector3(90, 0, 0)); NoShadow(ex); }
            }
            if (tier >= 3) /* Stufe 3: goldene Zierleisten und Unterbodenlicht */
            {
                foreach (float x in new[] { -.88f, .88f }) B(gold, new Vector3(x, .62f, .1f), new Vector3(.04f, .06f, 2.2f));
                var glow = MeshKit.Part(carExtras, MeshKit.Quad, MeshKit.Unlit(new Color(.43f, .95f, .82f, .14f), true), new Vector3(0, .05f, 0), new Vector3(1.8f, 2.6f, 1), new Vector3(90, 0, 0)); NoShadow(glow);
            }
        }
        /* ---------- Fabian 02.12.: Begleitflotte – 2 links, 2 rechts, je ein anderes Fahrzeug ---------- */
        static readonly string[] EscortKeys = { "buggy", "staubi", "sauger", "schwebe" };
        void ClearTrailers() { foreach (var t in trailers) if (t.vp?.root) Destroy(t.vp.root); trailers.Clear(); }
        void UpdateTrailers(Vector3 d, Vector3 h)
        {
            int want = Game.Trailers;
            while (trailers.Count > want) { var t = trailers[trailers.Count - 1]; if (t.vp?.root) Destroy(t.vp.root); trailers.RemoveAt(trailers.Count - 1); }
            var side = Vector3.Cross(d, h).normalized;
            while (trailers.Count < want)
            {
                string key = EscortKeys[trailers.Count % EscortKeys.Length]; if (!GameData.Veh.ContainsKey(key)) key = "buggy";
                var vp = LcKit.Vehicle(GameData.Veh[key], GameData.Hex(CarColors[Mathf.Clamp(Game.CarTier, 0, 3)])); if (vp == null) return; vp.root.transform.SetParent(vehRoot, false);
                var sl = Game.TrailerSlot(trailers.Count + 1); vp.root.transform.position = pd.Surf((d - h * (sl.y / pd.R) + side * (sl.x / pd.R)).normalized, GameData.Veh[key].fly ? .6f : 0); vp.root.transform.rotation = car.root.transform.rotation;
                trailers.Add((vp, null));
            }
            float dt = Time.deltaTime;
            for (int i = 0; i < trailers.Count; i++)
            {
                var vp = trailers[i].vp; var tr = vp.root.transform; var sl = Game.TrailerSlot(i + 1);
                var tdir = (d - h * (sl.y / pd.R) + side * (sl.x / pd.R)).normalized; var target = pd.Surf(tdir, 0);
                var old = tr.position; tr.position = Vector3.Lerp(tr.position, target, 1 - Mathf.Exp(-5 * dt)); /* fahren leicht verzögert mit */
                var tup = Vector3.Slerp(tdir, pd.SurfNormal(tdir), .85f).normalized; var f = h - tup * Vector3.Dot(h, tup);
                if (f.sqrMagnitude > .01f) tr.rotation = Quaternion.Slerp(tr.rotation, Quaternion.LookRotation(f.normalized, tup), 1 - Mathf.Exp(-4 * dt));
                float mv = (tr.position - old).magnitude; foreach (var w in vp.wheels) w.Rotate(Vector3.up, mv / .38f * Mathf.Rad2Deg, Space.Self);
                if (vp.tool) vp.tool.Rotate(Vector3.up, 900 * carSpin * dt, Space.Self);
                if (Game.Driving && Game.DriveV > 1f && Random.value < dt * 6) { var c = pd.CellOf(tdir); if (c >= 0 && !ps.clean[c]) EmitDust(tdir, GameData.Dirt[pd.cells[c].type].lightC, 2); }
            }
        }
    }
}
