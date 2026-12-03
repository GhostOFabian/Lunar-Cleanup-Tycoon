// Fabian 02.12.: dein Putzflitzer in der Welt – parkt, wo du ausgestiegen bist; beim Fahren drehen Räder, Walze und Seitenbesen,
// nachts leuchten die Scheinwerfer (immer etwas, solange du fährst). Mit dem Upgrade „Putzgleiter“ wird daraus ein Fluggerät,
// das in 3 m Höhe schwebt, sich in Kurven neigt und beim Aussteigen landet. Wird bei jedem Planetenwechsel neu gebaut.
using LunarCleanup.Core;
using UnityEngine;

namespace LunarCleanup.Gameplay
{
    public partial class WorldView
    {
        int carSkinV = -1;
        /// <summary>03.12.: Polarlicht-Skin – Farbe wandert langsam durch den Regenbogen.</summary>
        static void UpdateSkinAurora() { var l = LcKit.AuroraMats; if (l.Count == 0) return; var c = Color.HSVToRGB(Mathf.Repeat(Time.time * .04f, 1), .5f, .95f); for (int i = l.Count - 1; i >= 0; i--) { if (!l[i]) { l.RemoveAt(i); continue; } l[i].SetColor("_BaseColor", c); l[i].color = c; } }
        /// <summary>Gründer-Flotte: alle paar Sekunden läuft ein Goldglanz über Kanten, Leisten und Wimpel.</summary>
        static void UpdateFounder() { var l = LcKit.FounderMats; if (l.Count == 0) return; float k = Mathf.Sin(Time.time * 1.3f); k = k > 0 ? Mathf.Pow(k, 10) : 0; var e = GameData.Hex("#ffb52e") * (.8f + 1.3f * k); for (int i = l.Count - 1; i >= 0; i--) { if (!l[i]) { l.RemoveAt(i); continue; } l[i].SetColor("_EmissionColor", e); } }
        Models.VehicleParts car; string carFor; int carTierShown = -1, carTierBuilt = -1; Transform carExtras; float toolW0 = -1;
        static readonly string[] CarColors = { "#6ff2d2", "#7fd8ff", "#b98cff", "#e3b341" }; /* Lackierung je Ausbaustufe */
        readonly System.Collections.Generic.List<(Models.VehicleParts vp, Transform bar)> trailers = new System.Collections.Generic.List<(Models.VehicleParts, Transform)>(); Vector3 carLast, carH; float carSpin, carAlt, carBank; bool carFly;
        public Vector3 CarPos => car != null && car.root ? car.root.transform.position : Vector3.zero;
        void UpdateCar()
        {
            if (ps == null) return; Skins.Tick(); UpdateSkinAurora(); UpdateFounder(); UpdateUnderglow(); UpdateCarJet();
            bool on = Game.DriveOpen, fly = on && Game.Flying;
            if (car != null && carSkinV != Platform.Version) { if (car.root) Destroy(car.root); car = null; carTierShown = -1; carLookSig = null; toolW0 = -1; ClearTrailers(); } /* 03.12.: Skin/Farbe gewechselt */
            if (car != null && (!on || carFor != ps.pid || !car.root || carFly != fly || (!fly && (carTierBuilt != Game.CarTier || carXLBuilt != Game.XL)))) { if (car.root) Destroy(car.root); car = null; carTierShown = -1; carLookSig = null; toolW0 = -1; ClearTrailers(); }
            if (!on) { ClearTrailers(); return; }
            if (car == null)
            {
                carTierBuilt = Game.CarTier; carXLBuilt = Game.XL; carSkinV = Platform.Version; var cc = Skins.CarColor >= 0 ? GameData.Hex(Skins.CarColors[Mathf.Clamp(Skins.CarColor, 0, Skins.CarColors.Length - 1)].hex) : GameData.Hex(CarColors[Mathf.Clamp(carTierBuilt, 0, 3)]); car = fly ? LcKit.Glider(Skins.CarColor >= 0 ? cc : GameData.Hex("#6ff2d2")) : LcKit.Car(cc); if (car != null && !fly) car.root.transform.localScale = Vector3.one * Game.CarScale; if (car == null) return; carFor = ps.pid; carFly = fly;
                car.root.transform.SetParent(vehRoot, false); AddHeadlight(car); AddUnderglow(car.root, cc, fly); if (fly) { var beam = car.root.transform.Find("Lichtkegel"); if (beam) { glowRends.Remove(beam.GetComponent<MeshRenderer>()); Destroy(beam.gameObject); } } /* kein Lichtkegel in der Luft */ Game.CarPose(ps, out var d0, out carH); carAlt = fly && Game.Driving ? 3.2f : 0; car.root.transform.position = pd.Surf(d0, carAlt); carLast = car.root.transform.position;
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
            if (xlRoll) xlRoll.Rotate(Vector3.up, -1100 * carSpin * Time.deltaTime, Space.Self);
            for (int i = 0; i < sideBr.Count; i++) if (sideBr[i]) sideBr[i].Rotate(Vector3.up, (i == 0 ? 1 : -1) * 900 * carSpin * Time.deltaTime, Space.Self);
            for (int i = 0; i < car.sweep.Length; i++) car.sweep[i].Rotate(Vector3.up, (i % 2 == 0 ? 1 : -1) * (fly ? 2400 : 720) * (fly ? Mathf.Max(carSpin, carAlt > .3f ? .6f : 0) : carSpin) * Time.deltaTime, Space.Self);
            float nf = Mathf.Clamp01((NightF - .2f) / .6f), lit = Game.Driving ? Mathf.Max(.35f, nf) : nf;
            if (car.head) { car.head.intensity = 3f * lit; car.head.enabled = lit > .02f; }
            if (!fly) { UpdateCarLook(); UpdateTrailers(d, h); } else ClearTrailers();
            if (Game.Driving && Game.DriveV > 1f && Random.value < Time.deltaTime * 14) { var c = pd.CellOf(d); if (c >= 0 && !ps.clean[c]) EmitDust(fly ? d : (d + h * 1.6f / pd.R).normalized, GameData.Dirt[pd.cells[c].type].lightC, 3); }
        }

        /* ---------- Fabian 03.12.: Aussehen ändert sich mit JEDEM Upgrade (vorher nur 4 Stufen) ---------- */
        string carLookSig; bool carXLBuilt; Transform xlRoll; readonly System.Collections.Generic.List<Transform> sideBr = new System.Collections.Generic.List<Transform>();
        void UpdateCarLook()
        {
            if (car.tool) { if (toolW0 < 0) toolW0 = car.tool.localScale.y; var sc = car.tool.localScale; sc.y = toolW0 * Game.Uv("cwidth"); car.tool.localScale = sc; } /* Walze wird mit „Breitere Walze“ sichtbar breiter */
            int sp = Game.Lvl("cspeed"), pw = Game.Lvl("cpower"), wd = Game.Lvl("cwidth"), st = Game.Lvl("csteer"), tk = Game.Lvl("ctank");
            bool xl = Game.XL; int sb = Game.Lvl("ctrail"); string sig = sp + "." + pw + "." + wd + "." + st + "." + tk + (xl ? ".xl" : "") + ".s" + sb; if (sig == carLookSig) return; carLookSig = sig; carTierShown = Game.CarTier;
            if (carExtras) Destroy(carExtras.gameObject); carExtras = new GameObject("Ausbau").transform; carExtras.SetParent(car.root.transform, false);
            var mint = MeshKit.Mat(GameData.Hex("#6ff2d2"), .3f, .6f, GameData.Hex("#6ff2d2") * .6f); var gold = MeshKit.Mat(GameData.Hex("#e3b341"), .85f, .75f); var dark = MeshKit.Mat(new Color(.12f, .13f, .16f), .5f, .5f);
            var chrome = MeshKit.Mat(new Color(.78f, .8f, .85f), .9f, .85f); var water = MeshKit.Mat(GameData.Hex("#7fd8ff"), .1f, .9f, GameData.Hex("#7fd8ff") * .5f);
            void B(Material m, Vector3 p, Vector3 s, Vector3 e = default) { var g = MeshKit.Part(carExtras, MeshKit.Cube, m, p, s, e); NoShadow(g); }
            void C(Material m, Vector3 p, float r, float h, Vector3 e) { var g = MeshKit.Part(carExtras, MeshKit.CylMesh(r, r, h, 12), m, p, Vector3.one, e); NoShadow(g); }
            /* Turbo-Antrieb: Auspuffrohre werden länger und mehr, ab 3 Rennstreifen, ab 6 Heckspoiler, ab 9 goldene Spoilerkante + Rücklichtleiste */
            if (sp >= 1) { int n = sp >= 5 ? 4 : 2; for (int k = 0; k < n; k++) { float x = (k - (n - 1) / 2f) * .2f; C(sp >= 8 ? gold : chrome, new Vector3(x, .38f, -1.36f - .02f * sp), .055f + .004f * sp, .2f + .04f * sp, new Vector3(90, 0, 0)); } }
            if (sp >= 3) foreach (float x in new[] { -.18f, .18f }) B(mint, new Vector3(x, 1.02f, .55f), new Vector3(.1f, .02f, .5f + .08f * sp));
            if (sp >= 6) { B(dark, new Vector3(0, .98f + .02f * sp, -1.22f), new Vector3(.9f + .05f * sp, .04f, .22f), new Vector3(-6, 0, 0)); foreach (float x in new[] { -.5f, .5f }) B(dark, new Vector3(x, .85f, -1.18f), new Vector3(.05f, .3f, .1f)); }
            if (sp >= 9) { B(gold, new Vector3(0, 1.0f + .02f * sp, -1.33f), new Vector3(1.4f, .03f, .03f)); B(MeshKit.Glow(new Color(1f, .25f, .2f), 2f), new Vector3(0, .62f, -1.42f), new Vector3(1.2f, .05f, .03f)); }
            /* Hochdruck-Bürsten: je Stufe eine Sprühdüse vorne (bis 6), ab 7 leuchten die Düsen, ab 10 zweite Reihe */
            int nz = Mathf.Min(pw, 6); for (int k = 0; k < nz; k++) { float x = (k - (nz - 1) / 2f) * .26f; C(pw >= 7 ? water : chrome, new Vector3(x, .5f, 1.32f), .045f, .16f, new Vector3(90, 0, 0)); }
            if (pw >= 10) for (int k = 0; k < 4; k++) C(water, new Vector3((k - 1.5f) * .3f, .72f, 1.28f), .04f, .14f, new Vector3(90, 0, 0));
            /* Breitere Walze: ab 3 Seitenschweller, ab 7 Schutzbügel vorne */
            if (wd >= 3) foreach (float x in new[] { -.92f, .92f }) B(wd >= 6 ? mint : dark, new Vector3(x, .32f, 0), new Vector3(.06f, .12f, 1.9f));
            if (wd >= 7) { B(chrome, new Vector3(0, .55f, 1.48f), new Vector3(1.5f + .05f * wd, .05f, .05f)); foreach (float x in new[] { -.6f, .6f }) B(chrome, new Vector3(x, .45f, 1.44f), new Vector3(.05f, .25f, .05f)); }
            /* Servolenkung: ab 1 Dachlichtleiste, ab 3 Spiegel, ab 5 Antenne mit Licht */
            if (st >= 1) { B(dark, new Vector3(0, 1.32f, .15f), new Vector3(1.0f, .08f, .22f)); for (int k = 0; k < Mathf.Min(st, 4); k++) B(mint, new Vector3(-.36f + k * .24f, 1.38f, .15f), new Vector3(.18f, .06f, .16f)); }
            if (st >= 3) foreach (float x in new[] { -.86f, .86f }) B(dark, new Vector3(x, .95f, .7f), new Vector3(.18f, .12f, .05f));
            if (st >= 5) { C(dark, new Vector3(.45f, 1.6f, -.6f), .015f, .7f, Vector3.zero); B(MeshKit.Glow(GameData.Hex("#6ff2d2"), 3f), new Vector3(.45f, 1.96f, -.6f), Vector3.one * .07f); }
            /* Bordtank: Tank hinten wächst mit, ab 5 zweiter Tank, ab 8 goldene Bänder */
            if (tk >= 1)
            {
                int nt = tk >= 5 ? 2 : 1; float r = .2f + .018f * tk, len = .7f + .05f * tk;
                for (int k = 0; k < nt; k++) { float x = nt == 1 ? 0 : (k == 0 ? -.3f : .3f); C(chrome, new Vector3(x, 1.0f + r * .5f, -.85f), r, len, new Vector3(0, 0, 90)); if (tk >= 8) foreach (float dz in new[] { -.25f, .25f }) C(gold, new Vector3(x + dz * len, 1.0f + r * .5f, -.85f), r * 1.06f, .05f, new Vector3(0, 0, 90)); }
            }
            /* 03.12. (Fabian): Endstufe Putzmobil XL statt Gleiter – zweite Walze hinten, Überrollbügel mit Scheinwerfern, breite Kotflügel, goldene Zierleiste */
            if (xl)
            {
                xlRoll = new GameObject("Walze2").transform; xlRoll.SetParent(carExtras, false); xlRoll.localPosition = new Vector3(0, .3f, -1.55f); xlRoll.localRotation = Quaternion.Euler(0, 0, 90); /* dreht sich wie die vordere Walze */
                NoShadow(MeshKit.Part(xlRoll, MeshKit.CylMesh(.26f, .26f, 1.7f, 12), dark, Vector3.zero, Vector3.one, Vector3.zero)); for (int k = 0; k < 6; k++) NoShadow(MeshKit.Part(xlRoll, MeshKit.Cube, mint, Quaternion.Euler(0, k * 60, 0) * new Vector3(.25f, 0, 0), new Vector3(.05f, 1.66f, .07f), new Vector3(0, k * 60, 0)));
                foreach (float x in new[] { -.88f, .88f }) C(mint, new Vector3(x, .3f, -1.55f), .28f, .05f, new Vector3(0, 0, 90));
                foreach (float x in new[] { -.55f, .55f }) B(chrome, new Vector3(x, 1.45f, -.15f), new Vector3(.07f, .5f, .07f)); B(chrome, new Vector3(0, 1.7f, -.15f), new Vector3(1.18f, .07f, .07f));
                for (int k = 0; k < 4; k++) B(MeshKit.Glow(new Color(1f, .95f, .8f), 2.2f), new Vector3(-.39f + k * .26f, 1.78f, -.1f), new Vector3(.16f, .1f, .06f));
                foreach (float x in new[] { -1.0f, 1.0f }) foreach (float z in new[] { -.8f, .8f }) B(dark, new Vector3(x, .62f, z), new Vector3(.18f, .08f, .7f));
                foreach (float x in new[] { -.99f, .99f }) B(gold, new Vector3(x, .48f, 0), new Vector3(.03f, .04f, 2.1f));
            }
            /* 03.12. (Fabian): Seitenbürsten statt Begleitfahrzeugen – zwei drehende Tellerbürsten vorn an den Ecken, größer je Stufe */
            sideBr.Clear();
            if (sb > 0) foreach (float x in new[] { -1f, 1f })
            {
                float r = .35f + .1f * sb; var hub = new GameObject("Seitenbuerste").transform; hub.SetParent(carExtras, false); hub.localPosition = new Vector3(x * (1.0f + r * .55f), .14f, 1.25f); sideBr.Add(hub);
                NoShadow(MeshKit.Part(hub, MeshKit.CylMesh(r * .35f, r * .35f, .14f, 12), dark, Vector3.zero, Vector3.one, Vector3.zero));
                for (int k = 0; k < 8; k++) NoShadow(MeshKit.Part(hub, MeshKit.Cube, mint, Quaternion.Euler(0, k * 45, 0) * new Vector3(r * .6f, -.03f, 0), new Vector3(r * .85f, .05f, .07f), new Vector3(0, k * 45, 0)));
                NoShadow(MeshKit.Part(carExtras, MeshKit.Cube, chrome, new Vector3(x * (.95f + r * .25f), .35f, 1.2f), new Vector3(r * .6f, .05f, .08f), Vector3.zero));
            }
            /* ab Gesamtstufe 3 dezentes Unterbodenlicht */
            /* 03.12.: Unterbodenlicht haben jetzt alle Fahrzeuge (WorldView.Underglow.cs) */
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
                var vp = LcKit.Vehicle(GameData.Veh[key], GameData.Hex(CarColors[Mathf.Clamp(Game.CarTier, 0, 3)])); if (vp == null) return; vp.root.transform.SetParent(vehRoot, false); AddUnderglow(vp.root, LcKit.BodyColor(GameData.Veh[key], GameData.Hex(CarColors[Mathf.Clamp(Game.CarTier, 0, 3)])), GameData.Veh[key].fly);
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
                for (int si = 0; si < vp.sweep.Length; si++) vp.sweep[si].Rotate(Vector3.up, (si % 2 == 0 ? 1 : -1) * 720 * carSpin * dt, Space.Self);
                if (Game.Driving && Game.DriveV > 1f && Random.value < dt * 6) { var c = pd.CellOf(tdir); if (c >= 0 && !ps.clean[c]) EmitDust(tdir, GameData.Dirt[pd.cells[c].type].lightC, 2); }
            }
        }
    }
}
