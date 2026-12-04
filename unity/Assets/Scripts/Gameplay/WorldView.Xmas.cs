// Fabian 03.12.: Weihnachts-Ansicht – Schneefall um die Kamera, Lichterketten an allen Gebäuden, Weihnachtsbaum mit goldener Kugel
// an der Spitze, Rentierschlitten (fliegt ein, landet, lässt das Geschenk da, fliegt wieder ab) und das Geschenk selbst.
using System.Collections.Generic;
using LunarCleanup.Core;
using UnityEngine;

namespace LunarCleanup.Gameplay
{
    public partial class WorldView
    {
        Transform xmasRoot, giftGo, sleigh; ParticleSystem snow; string xmasKey; readonly List<Material> xmasLamps = new List<Material>();
        float sleighT = -1; Vector3 sleighTo; bool xmasHooked;

        void UpdateXmas()
        {
            if (!xmasHooked) { xmasHooked = true; Game.OnSleigh += d => { sleighTo = d; sleighT = 0; }; }
            bool on = Game.Xmas && !Game.Hard && ps != null;
            string key = on ? ps.pid + "|" + ps.baseVersion : "";
            if (key != xmasKey) { xmasKey = key; BuildXmas(on); }
            UpdateGift();
            if (!on) { if (snow) snow.gameObject.SetActive(false); return; }
            /* Schnee folgt der Kamera, nur nah an der Oberfläche */
            var cam = Camera.main;
            if (cam)
            {
                if (!snow) snow = MakeSnow();
                float alt = cam.transform.position.magnitude - pd.R; bool show = alt < pd.R * .9f; if (snow.gameObject.activeSelf != show) snow.gameObject.SetActive(show);
                snow.transform.position = cam.transform.position + cam.transform.forward * 12f; snow.transform.rotation = Quaternion.LookRotation(cam.transform.forward, cam.transform.position.normalized);
            }
            float tw = Time.time; for (int i = 0; i < xmasLamps.Count; i++) if (xmasLamps[i]) { var c = xmasLamps[i].GetColor("_BaseColor"); xmasLamps[i].SetColor("_EmissionColor", c * (1.2f + 1.0f * Mathf.Max(0, Mathf.Sin(tw * 2.2f + i * 2.1f)))); }
            UpdateSleigh();
        }

        void BuildXmas(bool on)
        {
            if (xmasRoot) Destroy(xmasRoot.gameObject); xmasRoot = null; xmasLamps.Clear(); if (!on) return;
            xmasRoot = new GameObject("Weihnachten").transform; xmasRoot.SetParent(baseRoot ? baseRoot.parent : transform, false);
            Color[] cols = { new Color(1f, .2f, .2f), new Color(.2f, 1f, .4f), new Color(1f, .8f, .3f), new Color(.4f, .7f, 1f) };
            var mats = new Material[cols.Length]; for (int i = 0; i < cols.Length; i++) { mats[i] = new Material(MeshKit.Glow(cols[i], 1.5f)); mats[i].SetColor("_BaseColor", cols[i]); xmasLamps.Add(mats[i]); }
            var lists = new List<CombineInstance>[cols.Length]; for (int i = 0; i < cols.Length; i++) lists[i] = new List<CombineInstance>();
            foreach (var kv in ps.lay.pos)
            {
                if (!GameData.Bld.ContainsKey(kv.Key) || !ps.bld.Contains(kv.Key)) continue; float r = GameData.Bld[kv.Key].fp * .95f; int n = Mathf.Clamp(Mathf.RoundToInt(r * 5), 8, 26);
                for (int k = 0; k < n; k++)
                {
                    float a = k / (float)n * Mathf.PI * 2; var p = kv.Value + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; var d = pd.PlanDir(p);
                    lists[k % cols.Length].Add(new CombineInstance { mesh = MeshKit.Sphere, transform = Matrix4x4.TRS(pd.Surf(d, .35f + .08f * Mathf.Sin(k * 1.7f)), Quaternion.identity, Vector3.one * .22f) });
                }
            }
            for (int i = 0; i < cols.Length; i++)
            {
                if (lists[i].Count == 0) continue; var me = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; me.CombineMeshes(lists[i].ToArray(), true, true);
                var go = new GameObject("Lichterkette"); go.transform.SetParent(xmasRoot, false); go.AddComponent<MeshFilter>().sharedMesh = me; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mats[i]; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            /* Weihnachtsbaum am Basisrand */
            float rb = BaseRadius() + 3.5f; float ang = 2.4f; var tp = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * rb; var td = pd.PlanDir(tp);
            var tree = new GameObject("Weihnachtsbaum").transform; tree.SetParent(xmasRoot, false); tree.position = pd.Surf(td, 0); tree.rotation = Quaternion.FromToRotation(Vector3.up, td);
            var green = MeshKit.Mat(new Color(.08f, .42f, .2f), 0, .3f); var trunk = MeshKit.Mat(new Color(.35f, .22f, .12f), 0, .2f); var gold = MeshKit.Mat(GameData.Hex("#ffd27a"), .9f, .8f, GameData.Hex("#ffd27a") * 1.5f);
            MeshKit.Cyl(tree, trunk, new Vector3(0, .6f, 0), .35f, .4f, 1.2f, 10);
            for (int k = 0; k < 4; k++) { float y = 1.4f + k * 1.25f, w = 2.4f - k * .5f; MeshKit.Cyl(tree, green, new Vector3(0, y + .75f, 0), .05f, w, 1.9f, 16); }
            MeshKit.Ball(tree, gold, new Vector3(0, 7.0f, 0), .55f);
            for (int k = 0; k < 14; k++) { float y = 1.6f + k * .38f, w = 2.3f - (y - 1.4f) * .36f, a = k * 2.3f; MeshKit.Ball(tree, mats[k % mats.Length], new Vector3(Mathf.Cos(a) * w * .8f, y, Mathf.Sin(a) * w * .8f), .25f); }
        }

        ParticleSystem MakeSnow()
        {
            var go = new GameObject("Schnee"); go.transform.SetParent(transform, false); var ps0 = go.AddComponent<ParticleSystem>(); ps0.Stop();
            var main = ps0.main; main.startLifetime = 6; main.startSpeed = 0; main.startSize = new ParticleSystem.MinMaxCurve(.08f, .2f); main.maxParticles = 1500; main.simulationSpace = ParticleSystemSimulationSpace.World; main.startColor = new Color(1, 1, 1, .9f);
            var em = ps0.emission; em.rateOverTime = 220; var sh = ps0.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(40, 40, 2);
            var vel = ps0.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.Local; vel.x = new ParticleSystem.MinMaxCurve(-.5f, .5f); vel.y = new ParticleSystem.MinMaxCurve(-1.6f, -.9f); vel.z = new ParticleSystem.MinMaxCurve(-.3f, .3f);
            var r = go.GetComponent<ParticleSystemRenderer>(); r.material = Glow(Color.white, .9f); /* 04.12. (Fabian: Schnee als Quadrate im Build): Partikel-Shader mit runder Textur wie Meteore */ r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps0.Play(); return ps0;
        }

        /* Geschenk (Weihnachten) bzw. Versorgungskiste (Frachter-Abwurf, ganzjährig) */
        string giftKindBuilt;
        void UpdateGift()
        {
            if (ps == null) return; bool g = ps.sv.giftOn && (ps.sv.giftKind != "" || sleighT < 0 || sleighT > 6.5f);
            if (g && (!giftGo || giftKindBuilt != ps.sv.giftKind)) { if (giftGo) Destroy(giftGo.gameObject); giftKindBuilt = ps.sv.giftKind; giftGo = giftKindBuilt == "kiste" ? MakeCrate() : MakeGift(); }
            if (!giftGo) return; giftGo.gameObject.SetActive(g); if (!g) return;
            var d = ps.sv.giftD; giftGo.position = pd.Surf(d, .05f); giftGo.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.forward, d).normalized + d * 1e-3f, d) * Quaternion.Euler(0, Time.time * 40, 0);
            giftGo.GetChild(0).localPosition = new Vector3(0, .5f + .2f * Mathf.Sin(Time.time * 2.5f), 0);
        }
        Transform MakeCrate()
        {
            var root = new GameObject("Versorgungskiste").transform; root.SetParent(transform, false); var box = new GameObject("Kiste").transform; box.SetParent(root, false);
            var grey = MeshKit.Mat(GameData.Hex("#8a93a3"), .7f, .5f); var orange = MeshKit.Mat(GameData.Hex("#ff8a2a"), .3f, .5f); var glow = MeshKit.Glow(GameData.Hex("#6ff2d2"), 2f);
            MeshKit.Box(box, grey, Vector3.zero, new Vector3(1.2f, .9f, 1.2f)); MeshKit.Box(box, orange, Vector3.zero, new Vector3(1.24f, .2f, 1.24f)); MeshKit.Ball(box, glow, new Vector3(0, .5f, 0), .2f);
            var beam = MeshKit.Part(root, MeshKit.CylMesh(.4f, .4f, 6f, 12), MeshKit.Unlit(new Color(.43f, .95f, .82f, .2f), true), new Vector3(0, 3f, 0), Vector3.one); NoShadow(beam);
            return root;
        }
        Transform MakeGift()
        {
            var root = new GameObject("Geschenk").transform; root.SetParent(transform, false); var box = new GameObject("Paket").transform; box.SetParent(root, false);
            var red = MeshKit.Mat(new Color(.8f, .1f, .12f), .2f, .6f); var gold = MeshKit.Mat(GameData.Hex("#ffd27a"), .9f, .8f, GameData.Hex("#ffd27a") * .8f);
            MeshKit.Box(box, red, Vector3.zero, new Vector3(1.1f, .9f, 1.1f)); MeshKit.Box(box, gold, Vector3.zero, new Vector3(1.14f, .94f, .18f)); MeshKit.Box(box, gold, Vector3.zero, new Vector3(.18f, .94f, 1.14f));
            MeshKit.Ball(box, gold, new Vector3(-.18f, .55f, 0), .32f); MeshKit.Ball(box, gold, new Vector3(.18f, .55f, 0), .32f);
            var beam = MeshKit.Part(root, MeshKit.CylMesh(.4f, .4f, 6f, 12), MeshKit.Unlit(new Color(1f, .3f, .3f, .2f), true), new Vector3(0, 3f, 0), Vector3.one); NoShadow(beam);
            return root;
        }

        /* Rentierschlitten: fliegt in 6 s vom Himmel herab, steht 1,5 s, fliegt in 5 s davon */
        void UpdateSleigh()
        {
            if (sleighT < 0) { if (sleigh) sleigh.gameObject.SetActive(false); return; }
            if (!sleigh) sleigh = MakeSleigh(); sleigh.gameObject.SetActive(true); sleighT += Time.deltaTime;
            var up = sleighTo.normalized; var side = Vector3.Cross(up, Vector3.up); if (side.sqrMagnitude < .01f) side = Vector3.Cross(up, Vector3.right); side.Normalize(); var fw = Vector3.Cross(side, up);
            Vector3 ground = pd.Surf(up, 0), from = ground - fw * 60 + up * 35, to = ground + fw * 60 + up * 40; Vector3 pos; Vector3 dir = fw;
            if (sleighT < 6f) { float t = Mathf.SmoothStep(0, 1, sleighT / 6f); pos = Vector3.Lerp(from, ground + up * .4f, t) + up * Mathf.Sin(t * Mathf.PI) * 4; }
            else if (sleighT < 7.5f) pos = ground + up * .4f;
            else if (sleighT < 12.5f) { float t = (sleighT - 7.5f) / 5f; pos = Vector3.Lerp(ground + up * .4f, to, t * t); }
            else { sleighT = -1; sleigh.gameObject.SetActive(false); return; }
            sleigh.position = pos; sleigh.rotation = Quaternion.LookRotation(dir, up);
            float hop = sleighT < 6f || sleighT > 7.5f ? Mathf.Sin(Time.time * 9) * .15f : 0; for (int i = 1; i < sleigh.childCount; i++) sleigh.GetChild(i).localPosition = new Vector3(sleigh.GetChild(i).localPosition.x, .9f + hop * (i % 2 == 0 ? 1 : -1), sleigh.GetChild(i).localPosition.z);
        }

        Transform MakeSleigh()
        {
            var root = new GameObject("Rentierschlitten").transform; root.SetParent(transform, false);
            var red = MeshKit.Mat(new Color(.75f, .08f, .1f), .3f, .7f); var gold = MeshKit.Mat(GameData.Hex("#ffd27a"), .9f, .8f); var brown = MeshKit.Mat(new Color(.42f, .27f, .15f), 0, .3f); var bone = MeshKit.Mat(new Color(.85f, .78f, .65f), 0, .4f);
            var sled = new GameObject("Schlitten").transform; sled.SetParent(root, false);
            MeshKit.Box(sled, red, new Vector3(0, .8f, 0), new Vector3(1.8f, .9f, 2.6f)); MeshKit.Box(sled, red, new Vector3(0, 1.4f, -1.0f), new Vector3(1.8f, .9f, .4f)); MeshKit.Box(sled, gold, new Vector3(0, 1.27f, 0), new Vector3(1.9f, .08f, 2.7f));
            foreach (float x in new[] { -.8f, .8f }) { MeshKit.Box(sled, gold, new Vector3(x, .15f, 0), new Vector3(.1f, .1f, 3.2f)); MeshKit.Box(sled, gold, new Vector3(x, .3f, 1.6f), new Vector3(.1f, .4f, .1f), new Vector3(30, 0, 0)); }
            MeshKit.Box(sled, MeshKit.Mat(new Color(.2f, .5f, .25f), 0, .5f), new Vector3(0, 1.45f, .2f), new Vector3(1.2f, .6f, 1.2f));
            for (int k = 0; k < 4; k++)
            {
                var deer = new GameObject("Rentier").transform; deer.SetParent(root, false); float x = (k % 2 == 0 ? -.55f : .55f), z = 3.2f + (k / 2) * 2.2f; deer.localPosition = new Vector3(x, .9f, z);
                MeshKit.Box(deer, brown, new Vector3(0, .3f, 0), new Vector3(.5f, .5f, 1.3f)); MeshKit.Box(deer, brown, new Vector3(0, .75f, .65f), new Vector3(.3f, .5f, .3f), new Vector3(-25, 0, 0)); MeshKit.Box(deer, brown, new Vector3(0, .95f, .9f), new Vector3(.3f, .3f, .5f));
                foreach (float lx in new[] { -.18f, .18f }) foreach (float lz in new[] { -.45f, .45f }) MeshKit.Box(deer, brown, new Vector3(lx, -.25f, lz), new Vector3(.1f, .65f, .1f), new Vector3(lz > 0 ? -25 : 25, 0, 0));
                foreach (float ax in new[] { -.15f, .15f }) { MeshKit.Box(deer, bone, new Vector3(ax, 1.35f, .8f), new Vector3(.05f, .5f, .05f), new Vector3(-20, 0, ax * 120)); MeshKit.Box(deer, bone, new Vector3(ax * 1.8f, 1.5f, .8f), new Vector3(.05f, .3f, .05f), new Vector3(-20, 0, ax * 300)); }
                if (k >= 2) MeshKit.Ball(deer, MeshKit.Glow(new Color(1f, .15f, .1f), 3f), new Vector3(0, .95f, 1.18f), .16f); /* rote Nase vorn */
            }
            return root;
        }
    }
}
